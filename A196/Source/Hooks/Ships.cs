using Godot;
using Uzay.Game;
using Uzay.Sim;
using Uzay.Sim.Combat;
using Uzay.Sim.Data;
using Uzay.Sim.Ships;

namespace SpaceNext;

public static partial class Hooks
{
    // Stable rows: neutral, Mavi, Korsan, Orun, Kul, Orgu. Columns follow
    // physical hull size, independent of camera zoom and part condition.
    static int HullIndex196(ShipDesign design, string? style)
    {
        int row = (string.IsNullOrEmpty(style) ? design.Blueprint.Look ?? design.Blueprint.Race : style) switch
        {
            "mavi" or "yolcu" => 1,
            "korsan" => 2,
            "orun" or "filiz" => 3,
            "kul" or "kor" or "gri" => 4,
            "orgu" => 5,
            _ => 0
        };
        return 4 * row + Math.Min(3, DisplaySize(design.Hull));
    }

    static Rect2 ModuleBox196(ShipDesign d, PlacedPart part)
    {
        var r = part.Rect;
        return new Rect2(Units.ToPixels(d.CellToLocal(new(r.X, r.Y))),
                         new Vector2(r.W, r.H) * Units.PixelsPerUnit);
    }

    static Rect2 Square196(Vector2 center, float span) =>
        new Rect2(center - Vector2.One * (.5f * span), Vector2.One * span);

    static int FixedModule196(string id)
    {
        if (id.StartsWith("missile", StringComparison.Ordinal) ||
            id.StartsWith("rocket", StringComparison.Ordinal) ||
            id.StartsWith("torpedo", StringComparison.Ordinal)) return 11;
        return id.Contains("cannon", StringComparison.Ordinal) ||
               id.StartsWith("gatling", StringComparison.Ordinal) ||
               id.StartsWith("sniper", StringComparison.Ordinal) ? 9 : 10;
    }

    // Match ShipView.Gone: a broken component moves into the detached section
    // when at least half its cells have separated, even on a rotated mount.
    static bool Separated196(HullCells? cells, int i)
    {
        if (cells == null || cells.Alive == cells.D.Count) return false;
        var occupied = cells.D.PartCells[i];
        int missing = 0;
        foreach (int index in occupied) if (cells.Hp[index] <= 0) missing++;
        return occupied.Length > 0 && missing * 2 >= occupied.Length;
    }

    // A complete hull takes one texture command. Once a section detaches,
    // omit only its cells. Empty layout margins stay intact, so the surviving
    // ship keeps the artist's silhouette instead of snapping to a grid.
    static void Skin196(CanvasItem target, ShipDesign design, string? style,
                        Color? paint, float health, HullCells? cells)
    {
        var hull = design.Hull;
        int width = DisplayWidth(hull);
        if (width <= 0 || hull.Height <= 0) return;
        int index = HullIndex196(design, style);
        var origin = Units.ToPixels(design.CellToLocal(default));
        var size = new Vector2(width, hull.Height) * Units.PixelsPerUnit;
        Color tint = paint is { } c ? Colors.White.Lerp(c, .42f) : Colors.White;
        tint = tint.Lerp(new Color(.54f, .36f, .31f), (1f - health) * .66f);
        if (hull.Custom)
        {
            // Custom blueprints must keep their editable cell silhouette, including
            // holes. The artwork is the authored metal-plate sprite, never geometry.
            var plate = Art("parts",12);
            float u = Units.PixelsPerUnit;
            for(int y=0;y<hull.Height;y++)
            {
                var row=hull.Layout[y];
                for(int x=0;x<row.Length;x++)
                {
                    if(row[x]=='.' || (cells!=null && !cells.IsAlive(x,y))) continue;
                    target.DrawTextureRect(plate,new Rect2(origin+new Vector2(x*u,y*u),new Vector2(u,u)),false,tint);
                }
            }
            return;
        }
        if (cells == null || cells.Alive >= cells.D.Count)
        {
            Place(target, "ships", index, new Rect2(origin, size), tint);
            return;
        }

        var tex = Art("ships", index);
        if (tex == null) return;
        Vector2 unit = tex.GetSize() / new Vector2(width, hull.Height);
        int full = 0;
        void Region(int x, int y, int w, int h)
        {
            if (w <= 0 || h <= 0) return;
            var at = new Vector2(x, y);
            var span = new Vector2(w, h);
            target.DrawTextureRectRegion(tex,
                new Rect2(origin + at * Units.PixelsPerUnit, span * Units.PixelsPerUnit),
                new Rect2(at * unit, span * unit), tint);
        }
        for (int y = 0; y < hull.Height; y++)
        {
            var row = hull.Layout[y];
            int start = 0;
            for (int x = 0; x < row.Length; x++)
            {
                if (row[x] == '.' || cells.IsAlive(x, y)) continue;
                if (start == 0) Region(0, full, width, y - full);
                Region(start, y, x - start, 1);
                start = x + 1;
            }
            if (start == 0) continue;
            Region(start, y, width - start, 1);
            full = y + 1;
        }
        Region(0, full, width, hull.Height - full);
    }

    public static void Template196(CanvasItem target, ShipDesign design, Color? paint,
                                   string? style, HullCells? cells) =>
        Skin196(target, design, style, paint, 1f, cells);

    // Position a complete authored module about its local mounting point.
    static void Mount196(CanvasItem target, int index, Rect2 r, float angle, Color tint)
    {
        if (Mathf.IsZeroApprox(angle)) { Place(target, "parts", index, r, tint); return; }
        target.DrawSetTransform(r.GetCenter(), angle, Vector2.One);
        Place(target, "parts", index, new Rect2(r.Size * -.5f, r.Size), tint);
        target.DrawSetTransform(Vector2.Zero, 0, Vector2.One);
    }

    public static void ShipBody196(ShipView view, float roof, bool distant)
    {
        if (view.Ship is not { } ship) return;
        var d = ship.Design;
        float hp = Mathf.Clamp(ship.HullHp / Mathf.Max(1f, ship.HullMax), 0f, 1f);
        Skin196(view, d, ship.Style, view.Paint, hp, ship.Cells);
        if (distant || CompactView(view)) return;
        bool open = roof < .75f;
        // The closed hull already includes cockpit, conduits and plating.
        // Keep only physical attachment points and condition overlays.
        for (int i = 0; i < d.Parts.Count; i++)
        {
            var part = d.Parts[i];
            var def = part.Def;
            var cat = def.Category;
            var r = ModuleBox196(d, part);
            if (!ship.IsPartAlive(i))
            {
                if (Separated196(ship.Cells, i)) continue;
                Place(view, "parts", 14, r, new Color(.83f, .76f, .71f));
                continue;
            }
            float ratio = def.Hp > 0 ? Mathf.Clamp(ship.PartHp[i] / def.Hp, 0f, 1f) : 1f;
            int index = cat switch
            {
                PartCategory.Engine => 4,
                PartCategory.Reactor when open => 1,
                PartCategory.Turret => 8,
                PartCategory.Weapon => FixedModule196(def.Id),
                PartCategory.MiningLaser => 10,
                _ => -1
            };
            if (index >= 0)
            {
                // PlacedPart.Rect is post-rotation. Convert back to the local
                // frame before rotating the sprite, including vertical engines.
                float angle = index is 8 or 1 ? 0f : Mathf.DegToRad(part.Rot);
                if (angle != 0 && part.Rot % 180 != 0)
                {
                    var raw = new Vector2(r.Size.Y, r.Size.X);
                    r = new Rect2(r.GetCenter() - raw * .5f, raw);
                }
                var mod = Colors.White.Lerp(new Color(.59f, .34f, .25f), 1f - ratio);
                Mount196(view, index, r, angle, mod);
            }
            if (ratio < .65f)
                Place(view, "parts", 15, Square196(r.GetCenter(), Math.Max(r.Size.X, r.Size.Y)),
                      new Color(1, 1, 1, 1f - ratio));
        }
    }

    // Reuse the additive lamps layer. Three cached light sprites are enough
    // to read port, starboard and stern when the deck has closed.
    public static void ShipLights196(ShipView view, CanvasItem lamps, bool distant)
    {
        if (distant || CompactView(view) || view.Ship is not { } ship ||
            ship.Disabled || ship.Destroyed) return;
        var d = ship.Design;
        var origin = Units.ToPixels(d.CellToLocal(default));
        var extent = new Vector2(DisplayWidth(d.Hull), d.Hull.Height) * Units.PixelsPerUnit;
        float span = Mathf.Clamp(extent.Y * .15f, 7f, 16f);
        var port = origin + extent * new Vector2(.34f, .18f);
        var starboard = origin + extent * new Vector2(.34f, .82f);
        var stern = origin + extent * new Vector2(.09f, .50f);
        Place(lamps, "glow", 0, Square196(port, span), new Color(1, .12f, .08f, .86f));
        Place(lamps, "glow", 0, Square196(starboard, span), new Color(.14f, 1, .42f, .86f));
        Place(lamps, "glow", 0, Square196(stern, span), new Color(.82f, .94f, 1, .55f));
    }

    public static void ShipLive196(ShipView view, CanvasItem layer, bool distant, float zoom,
                                   float now, float[] shot, float[] damageUntil)
    {
        if (distant || CompactView(view) || view.Ship is not { } ship) return;
        var d = ship.Design;
        var log = ship.CrewLog;
        var fire = log?.Fire;
        int budget = Budget(24);
        int phase = (int)(now * 15f);
        float rotation = view.Rotation;
        for (int i = 0; i < d.Parts.Count; i++)
        {
            var p = d.Parts[i];
            var category = p.Def.Category;
            bool turret = category == PartCategory.Turret;
            bool gun = turret || category is PartCategory.Weapon or PartCategory.MiningLaser;
            float age = gun && i < shot.Length ? now - shot[i] : 1f;
            bool kick = age >= 0 && age < .18f;
            bool burning = fire != null && i < fire.Length && fire[i] > 0f;
            float hit = i < damageUntil.Length ? damageUntil[i] - now : 0;
            bool low = log != null && i < log.Buffer.Length && log.Buffer[i] < 1f &&
                       Uzay.Sim.World.Logistics.IsSupplied(p.Def);
            if (!turret && !kick && !burning && hit <= 0 && !low) continue;
            bool alive = ship.IsPartAlive(i);
            if (!alive && Separated196(ship.Cells, i)) continue;
            var r = ModuleBox196(d, p);
            var center = r.GetCenter();
            float span = Math.Max(r.Size.X, r.Size.Y);
            int frame = (phase + i) & 3;
            if (alive && (turret || kick))
            {
                float angle = turret ? ship.TurretAngle[i] - rotation : Mathf.DegToRad(p.Rot);
                var facing = Vector2.FromAngle(angle);
                if (turret)
                {
                    float recoil = kick ? .12f * span * (1 - age / .18f) : 0;
                    Mount196(layer, 9, Square196(center - facing * recoil, span * 1.15f),
                             angle, Colors.White);
                }
                if (kick && age < .10f && budget > 0)
                {
                    int frameIndex = Mathf.Min((int)(age * 40f), 3);
                    Place(layer, "fx", 12 + frameIndex,
                          Square196(center + facing * span * .58f, span * .94f),
                          new Color(1f, .85f, .62f, 1f - age * 10f));
                    budget--;
                }
            }
            if (hit > 0 && budget > 0)
            {
                Place(layer, "glow", 14, Square196(center, span * 1.35f),
                      new Color(1f, .7f, .43f, Mathf.Clamp(hit * 6f, 0, 1)));
                budget--;
            }
            if (burning && budget > 0)
            {
                Place(layer, "fx", frame, Square196(center, span * .95f));
                if (zoom > .75f)
                    Place(layer, "fx", 4 + ((frame + 1) & 3),
                          Square196(center + Vector2.Up * span * .43f, span),
                          new Color(.8f, .81f, .88f, .58f));
                budget--;
            }
            if (alive && low)
            {
                float k = Mathf.Clamp(zoom, .5f, 1.6f);
                var color = new Color(1f, .43f + .38f * log!.Buffer[i], .18f,
                                      .8f + .2f * Mathf.Sin(now * 12f));
                Place(layer, "parts", 6,
                      Square196(new Vector2(r.End.X, r.Position.Y), 13f / k), color);
            }
        }
    }

    // Editor palette, placement preview and world rendering share the same plate.
    public static void Armor196(CanvasItem layer, Rect2 rect, Color? mod) =>
        Place(layer, "parts", 12, rect, mod);

    // The five hull brushes are editor controls. Use their localized names
    // to distinguish the brushes that share a single armor tile.
    public static void BrushLabel196(Button chip, char shape, Color _)
    {
        int family = shape == '#' ? 0 : 1 + (shape - 'a') / 4;
        string key = "EDITOR_SHAPE_" + family;
        string name = chip.Tr(key).Trim();
        int end = name.IndexOfAny([' ', '\n', '(', ':']);
        if (name == key || name.Length == 0) name = (family + 1).ToString();
        else if (end > 0) name = name[..end];
        chip.ClipText = true;
        chip.Text = name;
    }

    static ImageTexture? plateIcon196;
    public static ImageTexture ArmorIcon196()
    {
        if (plateIcon196 != null && GodotObject.IsInstanceValid(plateIcon196))
            return plateIcon196;
        var source = Art("parts", 12);
        if (source is ImageTexture image) return image;
        using var pixels = source.GetImage();
        return plateIcon196 = ImageTexture.CreateFromImage(pixels);
    }

    public static void ShipDebris196(CanvasItem layer, Simulation? simulation)
    {
        if (simulation == null || simulation.Chunks.Count == 0) return;
        float alpha = (float)simulation.Clock.Alpha;
        var pieces = simulation.Chunks;
        for (int j = 0; j < pieces.Count; j++)
        {
            var piece = pieces[j];
            var design = piece.Design;
            int width = DisplayWidth(design.Hull);
            if (width <= 0 || design.Hull.Height <= 0) continue;
            var sprite = Art("ships", HullIndex196(design, piece.Style));
            if (sprite == null) continue;
            var pos = Units.ToPixels(System.Numerics.Vector2.Lerp(piece.PrevPosition, piece.Position, alpha));
            var angle = Mathf.LerpAngle(piece.PrevAngle, piece.Angle, alpha);
            layer.DrawSetTransform(pos, angle, Vector2.One);
            var tint = new Color(.64f, .59f, .58f, Mathf.Clamp(piece.Life / 6f, 0, 1));
            var pivot = Units.ToPixels(piece.Pivot);
            var step = sprite.GetSize() / new Vector2(width, design.Hull.Height);
            float heat = Mathf.Clamp(1f - (piece.MaxLife - piece.Life) / 8f, 0, 1);
            var cells = piece.Cells;
            for (int i = 0; i < cells.Length; i++)
            {
                int first = cells[i];
                int row = first / width;
                int col = first % width;
                while (i + 1 < cells.Length && cells[i+1] == cells[i] + 1 && cells[i+1] / width == row) i++;
                var at = new Vector2(col, row);
                var span = new Vector2(cells[i] - first + 1, 1);
                var box = new Rect2(at * Units.PixelsPerUnit - pivot, span * Units.PixelsPerUnit);
                layer.DrawTextureRectRegion(sprite, box, new Rect2(at * step, span * step), tint);
                if (heat > 0 && (i == 0 || i == cells.Length - 1))
                    Place(layer, "glow", 14, Square196(box.GetCenter(), Units.PixelsPerUnit * 1.4f),
                          new Color(1f, .48f, .26f, heat * tint.A));
            }
            layer.DrawSetTransform(Vector2.Zero, 0, Vector2.One);
        }
    }
}
