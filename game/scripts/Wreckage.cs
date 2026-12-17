using Godot;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Uzay.Sim;
using Uzay.Sim.Combat;
using Uzay.Sim.Ships;
using Uzay.Sim.World;

namespace Uzay.Game;

/// <summary>Enkaz atlaslarındaki her 64 × 64 alan bir gövde hücresidir.</summary>
internal static class Wreckage
{
    private const float Unit = Units.PixelsPerUnit;
    private const float TexelSpan = 64f;

    private static Color Metal(string? style, float opacity) => style switch
    {
        "mavi" => new(.85f, .96f, 1.09f, opacity),
        "korsan" => new(1.08f, .87f, .81f, opacity),
        "orun" => new(.82f, 1.06f, .89f, opacity),
        "kul" => new(.93f, .78f, .76f, opacity),
        "orgu" => new(.98f, .87f, 1.09f, opacity),
        _ => new(1f, 1f, 1f, opacity)
    };

    internal static float SalvageHull(CanvasItem layer, Wreck wreck, float heatScale = 1f)
    {
        uint seed = unchecked((uint)(wreck.Id * 7919 + 13));
        float radius = (wreck.Radius > 0 ? wreck.Radius : 3.2f + seed % 3) * Unit;
        float age = (wreck.FromPlayer ? Salvage.PlayerWreckLife : Salvage.LootLife) - wreck.Life;
        float angle = wreck.Radius > 0 ? wreck.Angle : seed % 7;
        // Let fragments clear the flash before the remaining salvage becomes
        // visible. Saved wrecks without initial dimensions have no launch event.
        float reveal = wreck.Radius > 0 ? Mathf.SmoothStep(0, 1.25f, age) : 1;
        Hull(layer, Units.ToPixels(wreck.Position), radius, angle, seed, age,
             reveal * Mathf.Clamp(wreck.Life / 4f, 0f, 1f), wreck.Style, radius > 6 * Unit, heatScale: heatScale, player: wreck.FromPlayer);
        return radius;
    }

    // Kalıcı enkaz kayıtlarında hücre listesi bulunmuyor. Üç ayrı karo grubu aynı
    // ızgarada başlar. Her grubun genişliği, yüksekliği ve ısı konumu hücre cinsinden.
    internal static void Hull(CanvasItem layer, Vector2 center, float radius, float angle,
                              uint seed, float age, float opacity, string? style, bool splitKeel,
                              float spread = 1f, float heatScale = 1f, bool player = false)
    {
        if (opacity <= .001f || radius <= 0) return;
        age = Mathf.Max(age, 0);
        // A short initial impulse followed by a much slower drift. Settled hulks
        // retain their final silhouette, including the armour fragments.
        float drift = (1 - .55f * Mathf.Exp(-age * .85f) - .45f * Mathf.Exp(-age * .14f)) * spread;
        float sign = (seed & 1) == 0 ? 1f : -1f;
        float heat = Cooling(age, 17) * Mathf.Clamp(heatScale, 0, 1);
        var tint = player ? new Color(1.1f, 1f, .82f, opacity) : Metal(style, opacity);
        // Rust and burnt metal remain visible after the wreck goes cold.
        tint *= new Color(.78f, .84f, .89f).Lerp(new Color(1f, .82f, .63f), heat);
        float coil = Cooling(age, 24) * Mathf.Clamp(heatScale, 0, 1);
        var coilLight = new Color(Glow(age * .68f), coil * opacity);
        float pitch = radius * 1.88f / (splitKeel ? 11 : 9);

        void Group(string atlas, float x, float y, float turn, int hotX = -1, int hotY = -1)
        {
            var texture = GridArt.Get(atlas);
            var size = texture.GetSize() / TexelSpan;
            var pos = center + new Vector2(x, y * sign).Rotated(angle) * pitch;
            layer.DrawSetTransform(pos, angle + turn * sign, Vector2.One * pitch);
            layer.DrawTextureRect(texture, new Rect2(-size / 2, size), false, tint);
            // Fixed mounts use the same local cell frame as the wreck atlas.
            // No additional fragments are spawned. Only the two surviving
            // machinery sockets retain heat longer than the severed edges.
            void Mount(string id, int col, int row, float span, Color color)
            {
                var box = new Rect2(new Vector2(col, row) - size / 2, Vector2.One * span);
                layer.DrawTextureRect(GridArt.Get(id), box, false, color);
            }
            if (atlas == "wreck")
            {
                Mount("pr_wreck_spar", 1, 2, 2, tint);
                Mount("pr_wreck_sever", 1, 1, 1, tint);
            }
            else if (atlas is "wreck_drive" or "wreck_keel")
            {
                bool drive = atlas == "wreck_drive";
                int cx = drive ? 2 : 1, cy = drive ? 3 : 1;
                if (drive)
                    Mount("pr_wreck_spar", 1, 1, 2, tint);
                Mount("pr_wreck_pump", cx, cy, 1, tint);
                if (coil > .01f)
                    Mount("pr_wreck_afterheat", cx, cy, 1, coilLight);
            }
            if (hotX >= 0 && heat > .01f)
                layer.DrawTextureRect(GridArt.Get("wreck_heat"),
                    new Rect2(new Vector2(hotX, hotY) - size / 2, Vector2.One), false,
                    new Color(Glow(age), heat * opacity));
        }

        float gap = (splitKeel ? 1 : 0) + 1.5f * drift;
        if (splitKeel) Group("wreck_keel", -.5f, -1.6f * drift, .53f * drift);
        Group("wreck_drive", -2.5f - gap, .72f * drift, -.24f * drift, 3, 1);
        Group("wreck", 2f + gap, 1.1f * drift, .18f * drift, 0, 3);
        if (spread > .2f)
        {
            Group("wreck_shard", -1f - gap, -2.5f - 2f * drift, -2.2f * drift);
            Group("wreck_shard", gap, 2.5f + 1.2f * drift, 1.46f * drift);
            Vector2 axis = Vector2.Up.Rotated(angle) * sign;
            Spall(layer, center + axis * (2.1f * pitch), axis, pitch, age, opacity, heatScale, seed);
            Spall(layer, center - axis * (2.4f * pitch), -axis, pitch, age, opacity, heatScale, seed + 3);
        }
        layer.DrawSetTransform(Vector2.Zero, 0, Vector2.One);
    }

    private static float Cooling(float age, float duration)
    {
        float t = Mathf.Clamp(age / duration, 0, 1);
        return (1 - t) * (1 - t);
    }

    private static Color Glow(float age) =>
        Colors.White.Lerp(new Color(1, .32f, .1f), 1 - Mathf.Exp(-age * .48f));

    // All shards are individual authored tiles. Their positions and angles
    // are evaluated from the simulation age, without a second particle clock.
    private static void Spall(CanvasItem layer, Vector2 origin, Vector2 axis, float pitch,
                              float age, float opacity, float heat, uint seed)
    {
        if (age >= 7) return;
        float side = (seed & 1) == 0 ? 1f : -1f;
        float speed = 1f + (seed % 5) * .09f;
        float travel = (1 - Mathf.Exp(-age * .4f)) * speed;
        float fade = Mathf.Clamp((7 - age) * .5f, 0, 1) * opacity;
        var metal = new Color(Colors.White.Lerp(new Color(.49f, .59f, .68f), 1 - Cooling(age, 5)), fade);
        void Cast(string sprite, float size, float direction, float distance, float spin, Color color)
        {
            var pos = origin + axis.Rotated(direction * side) * (distance * pitch);
            layer.DrawSetTransform(pos, axis.Angle() + spin * side * travel, Vector2.One * (pitch * size));
            layer.DrawTextureRect(GridArt.Get(sprite), new Rect2(-.5f, -.5f, 1, 1), false, color);
        }
        Cast("pr_debris_strut", .78f, .63f, 3.2f * travel, 4.8f, metal);
        Cast("pr_debris_plate", .65f, -.48f, 2.35f * travel, -3.2f, metal);
        if (age >= 1.8f || heat <= 0) return;
        var ember = new Color(Glow(age * 2), Cooling(age, 1.8f) * fade * heat);
        Cast("pr_debris_cinder", .36f, -.87f, age * speed * 2.6f, -5f, ember);
        Cast("pr_debris_cinder", .28f, .2f, age * speed * 4.6f, 6f, ember);
        Cast("pr_debris_cinder", .23f, .95f, age * speed * 3.5f, 4f, ember);
    }

    internal readonly record struct Tile(Vector2 Position, Texture2D Texture, Rect2 Source, float Rotation,
                                        int CutEdges, int EjectSide, bool Shaped = false);
    internal sealed class Fragment
    {
        internal readonly Tile[] Tiles;
        internal readonly WreckSplit? Split;
        internal Fragment(HullPiece piece)
        {
            Tiles = GetTiles(piece);
            var design = DesignCells.For(piece.Design);
            Split = WreckSplit.Create(piece.Cells, design.W, design.Edges, piece.Id);
        }
    }

    private static readonly ConditionalWeakTable<HullPiece, Fragment> Fragments = new();
    internal static Fragment Surface(HullPiece piece) =>
        Fragments.GetValue(piece, static p => new Fragment(p));

    // Resolve both bearings just once per frame. The transform used by the
    // surviving tile also drives its hot joint and its broken socket.
    internal readonly struct Bearings
    {
        private readonly Transform2D first, second;
        private readonly float firstAngle, secondAngle;
        private readonly WreckSplit? split;
        private readonly float elapsed;
        internal Bearings(Fragment surface, Vector2 center, float angle, float spin, float age)
        {
            split = surface.Split;
            elapsed = split == null ? -1 : age - split.Delay;
            var pair = split?.At(age, angle, spin) ?? default;
            firstAngle = angle + pair.First.Angle;
            secondAngle = angle + pair.Second.Angle;
            first = new Transform2D(firstAngle, center + Units.ToPixels(pair.First.Offset));
            second = new Transform2D(secondAngle, center + Units.ToPixels(pair.Second.Offset));
        }

        internal Vector2 Place(int i, Vector2 local, out float angle)
        {
            bool right = elapsed > 0 && split!.Joints[i].Second;
            angle = right ? secondAngle : firstAngle;
            return (right ? second : first) * local;
        }

        internal void Seam(CanvasItem layer, int index, Vector2 at, float turn, Color metal, float heatScale)
        {
            if (split == null || elapsed < -.23f) return;
            int edges = split.Joints[index].Edges;
            if (edges == 0) return;
            float open = Mathf.SmoothStep(-.23f, .13f, elapsed);
            float fire = open * Cooling(elapsed, 4.8f) * heatScale * metal.A;
            var box = new Rect2(-Unit / 2, -Unit / 2, Unit, Unit);
            for (int side = 0; side < 4; side++)
            {
                if ((edges & (1 << side)) == 0) continue;
                layer.DrawSetTransform(at, turn + side * Mathf.Pi * .5f, Vector2.One);
                layer.DrawTextureRect(GridArt.Get("pr_ember_scar"), box, false, new Color(metal, metal.A * open));
                if (fire > .01f)
                    layer.DrawTextureRect(GridArt.Get("pr_ember_core"), box, false,
                        new Color(Glow(Mathf.Max(0, elapsed) * 2), fire));
            }
        }
    }

    private static string? Module(string id, bool raider, string? finish) => id switch
    {
        "engine_small" or "engine_medium" => (raider ? "raider_" : "pr_") + id,
        "cannon" => raider ? "raider_gun" : "pr_cannon",
        "laser" => raider ? "raider_laser" : "pr_laser",
        "bridge" => raider ? "raider_bridge" : "pr_canopy",
        "reactor_small" => raider ? "raider_core" : "pr_heat",
        "quarters" when raider => "raider_vent",
        "quarters" => finish switch
        {
            "poyraz" => "pr_fairing",
            "skate" or "dart" or "kestrel" => "pr_aero",
            _ => "pr_cabin"
        },
        "refinery" => "pr_foundry",
        "repair_bay" => "pr_rescue",
        "fabricator" => "pr_mill",
        "cargo_bay" => raider ? "raider_vent" : "pr_freight",
        "shield_generator" => "pr_coil",
        "scanner" or "mining_laser" or "point_defense" => "pr_" + id,
        _ => null
    };

    // Inverse-rotate each surviving cell into its original module. A fragment
    // of a 2×2 engine retains that quadrant, never a miniature complete engine.
    private static Tile[] GetTiles(HullPiece piece)
    {
        var design = DesignCells.For(piece.Design);
        var blueprint = piece.Design.Blueprint;
        bool raider = blueprint.Race == "korsan" || blueprint.Id.StartsWith("korsan_") ||
                      blueprint.Id.StartsWith("pirate_") || piece.Style == "korsan";
        string? finish = blueprint.Deck?.Finish ?? piece.Design.Hull.DraftDeck?.Finish;
        var cells = new HashSet<int>(piece.Cells);
        var parts = new HashSet<int>(piece.Parts);
        var result = new Tile[piece.Cells.Length];
        int bursts = 0;
        for (int i = 0; i < result.Length; i++)
        {
            int cell = piece.Cells[i];
            int x = cell % design.W, y = cell / design.W;
            var center = new Vector2(x + .5f, y + .5f);
            var offset = (center - new Vector2(piece.Pivot.X, piece.Pivot.Y)) * Unit;
            char shape = piece.Design.Hull.CellAt(x, y);
            if (CellShapes.IsShaped(shape))
            {
                var corner = GridArt.Get(CellShapes.Family(shape) switch
                {
                    0 => "pr_chine", 1 => "pr_tri", 2 => "pr_bevel", _ => "pr_round"
                });
                result[i] = new Tile(offset, corner, new Rect2(Vector2.Zero, corner.GetSize()),
                                     CellShapes.Orient(shape) * Mathf.Pi * .5f, 0, -1, true);
                continue;
            }

            int cut = 0, eject = -1;
            void Edge(int side, int neighbour)
            {
                if ((design.Edges[neighbour] & (1 << ((side + 2) % 4))) == 0 || cells.Contains(neighbour)) return;
                cut |= 1 << side;
                if (eject < 0 && bursts < 2 && (bursts == 0 || (piece.Id + cell) % 3 == 0))
                {
                    eject = side;
                    bursts++;
                }
            }
            if (y > 0) Edge(0, cell - design.W);
            if (x + 1 < design.W) Edge(1, cell + 1);
            if (y + 1 < design.H) Edge(2, cell + design.W);
            if (x > 0) Edge(3, cell - 1);

            float rotation = 0;
            string tile = "pr_truss";
            Rect2? crop = null;
            if (design.CellParts[cell] is { } candidates)
                foreach (int index in candidates)
                {
                    if (!parts.Contains(index)) continue;
                    var part = piece.Design.Parts[index];
                    rotation = Mathf.DegToRad(part.Rot);
                    var local = (center - new Vector2(part.CX, part.CY)).Rotated(-rotation);
                    string id = part.Def.Id;
                    if (id is "armor_plate" or "corridor")
                    {
                        int variant = (x * 7 + System.Math.Min(y, design.H - 1 - y) * 13) % 20;
                        tile = (raider ? "raider_plate" : "pr_skin") +
                               (variant < 11 ? "" : variant < 17 ? "_b" : "_c");
                    }
                    else if (id == "missile_magazine") tile = "pr_hatch";
                    else if (finish == "poyraz" && id is "cargo_bay" or "shield_generator")
                        tile = local.X < 0 ? "pr_keel" : "pr_radiator";
                    else if (Module(id, raider, finish) is { } name)
                    {
                        var texture = GridArt.Get(name);
                        var footprint = new Vector2(part.Def.Width, part.Def.Height);
                        var span = texture.GetSize() / footprint;
                        var cellOrigin = local + .5f * (footprint - Vector2.One);
                        if (Mathf.IsEqualApprox(span.X, span.Y) && cellOrigin.IsEqualApprox(cellOrigin.Round()))
                        {
                            tile = name;
                            crop = new Rect2(cellOrigin.Round() * span, span);
                        }
                    }
                    break;
                }
            var surface = GridArt.Get(tile);
            result[i] = new Tile(offset, surface, crop ?? new Rect2(Vector2.Zero, surface.GetSize()), rotation, cut, eject);
        }
        return result;
    }

    internal static void Debris(CanvasItem layer, Simulation? sim, float heatScale = 1f)
    {
        if (sim == null || sim.Chunks.Count == 0) return;
        float alpha = (float)sim.Clock.Alpha;
        var box = new Rect2(-Unit / 2, -Unit / 2, Unit, Unit);
        foreach (var piece in sim.Chunks)
        {
            var surface = Surface(piece);
            var pos = Units.ToPixels(System.Numerics.Vector2.Lerp(piece.PrevPosition, piece.Position, alpha));
            float angle = Mathf.LerpAngle(piece.PrevAngle, piece.Angle, alpha);
            float age = Mathf.Max(0, piece.MaxLife - piece.Life - (1 - alpha) * (float)SimClock.StepSeconds);
            float heat = Cooling(age, 10f) * heatScale;
            var tint = Metal(piece.Style, Mathf.Clamp(piece.Life / 6f, 0, 1));
            tint *= new Color(.50f, .58f, .65f).Lerp(new Color(1, .85f, .69f), heat);
            var bearings = new Bearings(surface, pos, angle, piece.Spin, age);
            for (int i = 0; i < surface.Tiles.Length; i++)
            {
                var tile = surface.Tiles[i];
                Vector2 center = bearings.Place(i, tile.Position, out float turn);
                layer.DrawSetTransform(center, turn + tile.Rotation, Vector2.One);
                layer.DrawTextureRectRegion(tile.Texture, box, tile.Source, tint);
                // A shaped tile has no rectangular sill for the exposed conductor.
                if (!tile.Shaped) bearings.Seam(layer, i, center, turn, tint, heatScale);
                for (int side = 0; side < 4 && tile.CutEdges != 0; side++)
                {
                    if ((tile.CutEdges & (1 << side)) == 0) continue;
                    float edge = turn + side * Mathf.Pi * .5f;
                    layer.DrawSetTransform(center, edge, Vector2.One);
                    // The two severance patterns share one heat mask. Never add
                    // both patterns to a cut or cover a shaped corner.
                    string damage = side == tile.EjectSide ? "pr_wreck_sever" : "pr_torn";
                    layer.DrawTextureRect(GridArt.Get(damage), box, false, tint);
                    if (heat > .01f)
                        layer.DrawTextureRect(GridArt.Get("pr_debris_seam"), box, false,
                                              new Color(Glow(age), heat * tint.A));
                    if (side != tile.EjectSide || age >= 7) continue;
                    // A detached rail inherits tangential velocity at release,
                    // then flies freely instead of orbiting its former parent.
                    float spin = piece.Spin;
                    var axis = Vector2.Up.Rotated(angle + side * Mathf.Pi * .5f - spin * age);
                    var release = tile.Position.Rotated(angle - spin * age) + axis * (.5f * Unit);
                    var tangent = new Vector2(-release.Y, release.X) * spin;
                    var origin = pos + release + tangent * ((1 - Mathf.Exp(-.08f * age)) / .08f);
                    Spall(layer, origin, axis, Unit, age, tint.A, heatScale, (uint)(piece.Id + side));
                }
            }
        }
        layer.DrawSetTransform(Vector2.Zero, 0, Vector2.One);
    }
}
