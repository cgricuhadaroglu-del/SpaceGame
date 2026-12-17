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
        if (DrawHullSurface(view,distant?1:Mathf.Clamp(roof,0,1))) return;
        var root=Units.ToPixels(d.CellToLocal(default));
        LowerHull(view,d,root,Units.PixelsPerUnit,ship);
        Skin196(view, d, ship.Style, view.Paint, ship.Cells==null?hp:1f, ship.Cells);
        for (int i = 0; i < d.Parts.Count; i++)
        {
            var part = d.Parts[i];
            var def = part.Def;
            var cat = def.Category;
            var r = ModuleBox196(d, part);
            // An intact multi-cell roof cannot cover a breach in its mounting.
            if (ArmorState.Broken(ship.Cells,i)) continue;
            if (!ship.IsPartAlive(i))
            {
                DeckSquares(view, def.Shape==null ? GridTexture("pr_truss") : Panel197(part.ShapeChar),
                            r, new Color(.62f,.50f,.48f));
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
                // Recessed service grates sit along the perimeter, away from
                // hatch openings. Keep the middle of the travel lane clear.
                if (art=="pr_corridor" && !distant && roof<.75f)
                {
                    int x=(int)part.CX,y=(int)part.CY;
                    if ((3*x+5*y)%4==1)
                    {
                        var map=Uzay.Sim.World.Doors.For(d);
                        for(int k=0;k<4;k++)
                        {
                            int a=x+(k==1?-1:k==3?1:0), b=y+(k==0?1:k==2?-1:0);
                            if(map.Walkable(a,b))continue;
                            Mount197(view,"pr_lane_grate",r,k*Mathf.Pi*.5f,mod);
                            break;
                        }
                    }
                }
                if(pilot && (distant||CompactView(view)))FleetWeapon(view,part,r.GetCenter(),Units.PixelsPerUnit,mod);
            }
        }
        if(view.GetParent() is EditorScreen)return;
        var origin=Units.ToPixels(d.CellToLocal(default));
        float cover=distant?1:Mathf.Clamp(roof,0,1);
        if(pilot&&cover<1)FleetWalls(view,d,origin,Units.PixelsPerUnit,ship);
        if(raider && cover>0) FleetHull(view,d,origin,Units.PixelsPerUnit,cover,ship);
        else Exterior200(view,d,origin,Units.PixelsPerUnit,cover,ship);
        FleetShell(view,d,origin,Units.PixelsPerUnit,cover,ship);
        HullRelief(view,d,origin,Units.PixelsPerUnit,cover,ship);
        Paint200(view,d.Hull,d.Blueprint.Deck,origin,Units.PixelsPerUnit,ship.Cells,cover,ship);
        FinishPlates(view,d,origin,Units.PixelsPerUnit,cover,ship);
        HullWounds(view,ship,origin,Units.PixelsPerUnit);
    }

    // Reuse the additive lamps layer. Three cached light sprites are enough
    // to read port, starboard and stern when the deck has closed.
    public static void ShipLights196(ShipView view, CanvasItem lamps, bool distant)
    {
        // The preview uses the same ship view. Running lights can mask door indicators there.
        if (view.GetParent() is EditorScreen || distant || CompactView(view) || view.Ship is not { } ship ||
            ship.Disabled || ship.Destroyed) return;
        BreachLights(view,lamps,ship);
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
        SyncCover(view,distant);
        if (distant || CompactView(view) || view.Ship is not { } ship) return;
        var geometry=FlightGeometry.For(ship.Design);
        bool hidden=HiddenFittings(view,geometry);
        MachineDeck(view,layer,false,hidden);
        if(hidden)return;
        FleetLamps(view,layer,ship);
        var d = ship.Design;
        bool raider=RaiderHull(ship);
        bool pilot=raider||HasFleetArt(d);
        var log = ship.CrewLog;
        var fire = log?.Fire;
        int budget = Budget(24);
        float rotation = view.Rotation;
        var weapons = log == null && !FlightGeometry.HasHit(damageUntil,now) ? geometry.Weapons : null;
        int count = weapons?.Length ?? d.Parts.Count;
        for (int slot = 0; slot < count; slot++)
        {
            int i = weapons == null ? slot : weapons[slot];
            var p = d.Parts[i];
            var category = p.Def.Category;
            bool turret = category == PartCategory.Turret;
            bool gun = turret || category is PartCategory.Weapon or PartCategory.MiningLaser;
            bool burning = fire != null && i < fire.Length && fire[i] > 0f;
            float hit = i < damageUntil.Length ? damageUntil[i] - now : 0;
            bool low = log != null && i < log.Buffer.Length && log.Buffer[i] < 1f &&
                       Uzay.Sim.World.CrewDispatch.Consumer(p.Def);
            bool fault = zoom > .75f && (p.Def.PowerDraw > 0 || p.Def.PowerOutput > 0)
                         && ship.PowerRatio > 0 && ship.PartHp[i] < p.Def.Hp*.7f;
            if (!gun && !burning && !fault && hit <= 0 && !low) continue;
            if(ArmorState.Broken(ship.Cells,i))continue;
            bool alive = ship.IsPartAlive(i);
            var r = ModuleBox196(d, p);
            var center = r.GetCenter();
            float span = Math.Max(r.Size.X, r.Size.Y);
            if (alive && gun)
            {
                float angle = turret ? ship.TurretAngle[i] - rotation : Mathf.DegToRad(p.Rot);
                float age = i < shot.Length ? MachineTime - shot[i] : float.PositiveInfinity;
                WeaponMotion(layer, ship, i, center, angle, MachineTime, age, low, pilot, raider, zoom, ref budget);
            }
            if (hit > 0 && budget > 0)
            {
                Place(layer, "glow", 14, Square196(center, span * 1.35f),
                      new Color(1f, .7f, .43f, Soften(Mathf.Clamp(hit * 6f, 0, 1))));
                budget--;
            }
            if ((burning || fault) && alive && budget > 0 && InteriorRoof(view) >= .75f)
            {
                HotFitting(ship,layer,i,r,burning ? fire![i] : 0f,zoom > .75f);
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
        Wreckage.Debris(layer, simulation, Soften(1f));
}
