using Godot;
using Uzay.Game;
using Uzay.Sim;
using Uzay.Sim.Combat;
using Uzay.Sim.Data;
using Uzay.Sim.Ships;

namespace SpaceNext;

public static partial class Hooks
{
    static Rect2 ModuleBox196(ShipDesign d, PlacedPart part)
    {
        var r = part.Rect;
        return new Rect2(Units.ToPixels(d.CellToLocal(new(r.X, r.Y))),
                         new Vector2(r.W, r.H) * Units.PixelsPerUnit);
    }

    static Rect2 Square196(Vector2 center, float span) =>
        new Rect2(center - Vector2.One * (.5f * span), Vector2.One * span);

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

    static void Skin196(CanvasItem target, ShipDesign design, string? style,
                        Color? paint, float health, HullCells? cells)
    {
        var hull=design.Hull;
        var origin=Units.ToPixels(design.CellToLocal(default));
        const float u=Units.PixelsPerUnit;
        var tint=Colors.White.Lerp(paint ?? Colors.White,.38f)
            .Lerp(new Color(.54f,.36f,.31f),(1-health)*.66f);
        bool raider=target is ShipView {Ship:{} s}?RaiderHull(s):RaiderModel(design);
        bool pilot=raider||HasFleetArt(design);
        var owner=design.Blueprint.Shape==null?null:Uzay.Sim.World.Doors.For(design).Owner;
        for(int y=0;y<hull.Height;y++)
        {
            var row=hull.Layout[y];
            for(int x=0;x<row.Length;x++)
            {
                if(row[x]=='.' || (cells!=null && !cells.IsAlive(x,y))) continue;
                if(pilot && CellShapes.IsShaped(row[x]))
                {
                    Mount197(target,FleetCorner(row[x]),new Rect2(origin+new Vector2(x,y)*u,Vector2.One*u),
                             CellShapes.Orient(row[x])*Mathf.Pi*.5f,tint);
                    continue;
                }
                bool open=owner!=null && owner[x,y]==-1;
                if(raider && !open)
                {
                    target.DrawTextureRect(GridTexture(PlateAt(x,y,hull.Height,true)),new Rect2(origin+new Vector2(x*u,y*u),Vector2.One*u),false,tint);
                    continue;
                }
                var floor=pilot?GridTexture(open?"pr_truss":"pr_armor_plate"):
                    row[x]=='#'?GridTexture(open?"truss":"deck"):Panel197(row[x]);
                target.DrawTextureRect(floor,new Rect2(origin+new Vector2(x*u,y*u),Vector2.One*u),false,tint);
            }
        }
    }

    public static void Template196(CanvasItem target, ShipDesign design, Color? paint,
                                   string? style, HullCells? cells) =>
        Skin196(target, design, style, paint, 1f, cells);

    static void Mount197(CanvasItem target, string id, Rect2 box, float angle, Color tint)
    {
        target.DrawSetTransform(box.GetCenter(),angle,Vector2.One);
        FitGrid(target,GridTexture(id),new Rect2(box.Size*-.5f,box.Size),tint);
        target.DrawSetTransform(Vector2.Zero,0,Vector2.One);
    }

    public static void ShipBody196(ShipView view, float roof, bool distant)
    {
        if (view.Ship is not { } ship) return;
        var d = ship.Design;
        bool raider=RaiderHull(ship);
        bool pilot=raider||HasFleetArt(d);
        float hp = Mathf.Clamp(ship.HullHp / Mathf.Max(1f, ship.HullMax), 0f, 1f);
        LightShip(view,distant?1:Mathf.Clamp(roof,0,1),true);
        var root=Units.ToPixels(d.CellToLocal(default));
        LowerHull(view,d,root,Units.PixelsPerUnit,ship);
        Skin196(view, d, ship.Style, view.Paint, hp, ship.Cells);
        for (int i = 0; i < d.Parts.Count; i++)
        {
            var part = d.Parts[i];
            var def = part.Def;
            var cat = def.Category;
            var r = ModuleBox196(d, part);
            if (!ship.IsPartAlive(i))
            {
                if (Separated196(ship.Cells, i)) continue;
                DeckSquares(view, Panel197(part.ShapeChar), r, new Color(.37f, .31f, .32f));
                if (def.Shape == null) DeckSquares(view, GridTexture("fracture"), r, Colors.White);
                continue;
            }
            float ratio = def.Hp > 0 ? Mathf.Clamp(ship.PartHp[i] / def.Hp, 0f, 1f) : 1f;
            var finish=def.Tier switch {2=>new Color("bce3ff"),3=>new Color("fff4c5"),4=>new Color("e0b9ff"),>=5=>new Color("fff0a1"),_=>Colors.White};
            var mod=finish.Lerp(new Color(.59f,.34f,.25f),1-ratio);
            var art=raider?RaiderPart(def):pilot?FleetPart(def):ModuleArt197(def,ship.Style);
            if(art=="raider_plate")art=PlateAt((int)part.Rect.X,(int)part.Rect.Y,d.Hull.Height,true);
            if(def.Shape != null)
                Mount197(view,art,r,Mathf.DegToRad(part.Rot),mod.Lightened(.15f));
            else if(cat!=PartCategory.Turret || distant || CompactView(view))
            {
                var raw=new Vector2(def.Width,def.Height)*Units.PixelsPerUnit;
                var local=new Rect2(r.GetCenter()-raw*.5f,raw);
                Mount197(view,art,local,Mathf.DegToRad(part.Rot),mod);
                if(pilot && (distant||CompactView(view)))FleetWeapon(view,part,r.GetCenter(),Units.PixelsPerUnit,mod);
            }
            if(ratio<.9f && def.Shape==null)
                DeckSquares(view, GridTexture("fracture"), r, new Color(Colors.White, 1-ratio*.85f));
            if (ratio < .65f)
                Place(view, "parts", 15, Square196(r.GetCenter(), Math.Max(r.Size.X, r.Size.Y)),
                      new Color(1, 1, 1, 1f - ratio));
        }
        if(view.GetParent() is EditorScreen)return;
        var origin=Units.ToPixels(d.CellToLocal(default));
        float cover=distant?1:Mathf.Clamp(roof,0,1);
        if(pilot&&cover<1)FleetWalls(view,d,origin,Units.PixelsPerUnit,ship);
        if(raider && cover>0) FleetHull(view,d,origin,Units.PixelsPerUnit,cover,ship);
        else Exterior200(view,d,origin,Units.PixelsPerUnit,cover,ship);
        Paint200(view,d.Hull,d.Blueprint.Deck,origin,Units.PixelsPerUnit,ship.Cells,cover,ship);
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
        bool raider=RaiderHull(ship);
        bool pilot=raider||HasFleetArt(d);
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
                       Uzay.Sim.World.CrewDispatch.Consumer(p.Def);
            if(pilot && gun && ship.IsPartAlive(i))
                FleetWeapon(layer,p,ModuleBox196(d,p).GetCenter(),Units.PixelsPerUnit,Colors.White,
                            kick?1-age/.18f:0,low?.08f:kick?1f:.58f+.16f*Mathf.Sin(now*4+i));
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
                if(kick)MuzzleBounce(view,p,angle,age);
                if (turret)
                {
                    float recoil = kick ? .12f * span * (1 - age / .18f) : 0;
                    Mount197(layer, raider?RaiderPart(p.Def):pilot?FleetPart(p.Def):ModuleArt197(p.Def,ship.Style), Square196(center - facing * recoil, span),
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
                Place(layer, "fx", frame, Square196(center, span * (.43f+.055f*frame)));
                if (zoom > .75f)
                    Place(layer, "fx", 4 + ((frame + 1) & 3),
                          Square196(center + Vector2.Up * span * .32f, span*.7f),
                          new Color(.8f, .81f, .88f, .58f));
                budget--;
            }
            if (alive && low)
            {
                float k = Mathf.Clamp(zoom, .5f, 1.6f);
                var color = new Color(1f, .43f + .38f * log!.Buffer[i], .18f,
                                      .8f + .2f * Mathf.Sin(now * 12f));
                layer.DrawTextureRect(GridTexture(Uzay.Sim.World.CrewDispatch.LoadKind(p.Def) switch{2=>"battery",3=>"rocket",_=>"shell"}),
                      Square196(new Vector2(r.End.X, r.Position.Y), 13f / k), false,color);
            }
        }
    }

    // Editor palette, placement preview and world rendering share the same plate.
    public static void Armor196(CanvasItem layer, Rect2 rect, Color? mod) =>
        Armor197(layer, rect, '#', mod);

    public static void BrushLabel196(Button chip, char shape, Color _)
    {
        chip.Icon=Panel197(shape);
        chip.ExpandIcon=true;
        chip.Text="";
    }

    public static ImageTexture ArmorIcon196() => Panel197('#');

    public static void ShipDebris196(CanvasItem layer, Simulation? simulation) =>
        Wreckage.Debris(layer, simulation);
}
