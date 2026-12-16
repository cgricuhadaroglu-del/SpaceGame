using Godot;
using Uzay.Game;
using Uzay.Sim;
using Uzay.Sim.Data;
using Uzay.Sim.Ships;
using Uzay.Sim.World;

namespace SpaceNext;

public static partial class Hooks
{
    const float DeckUnit = Units.PixelsPerUnit;

    // Keep this order in sync with ShipView.Room. The game owns classification,
    // crew navigation, damage, cabin caching and the roof fade.
    enum CabinType
    {
        None, Bridge, Cargo, Ore, Magazine, Smuggler, Capacitor, Refinery,
        Fabricator, RepairBay, Supply, Lab, Decoder, Market, Dig, Sensor,
        Shield, Hangar, Radiator, Beam, Probe
    }

    static Rect2 DeckBounds(ShipDesign design, PlacedPart part)
    {
        var r = part.Rect;
        return new Rect2(Units.ToPixels(design.CellToLocal(new(r.X, r.Y))),
                         new Vector2(r.W, r.H) * DeckUnit);
    }

    static Rect2 DeckSprite(Vector2 center, float side) =>
        new(center - Vector2.One * (side * .5f), Vector2.One * side);

    static void DeckImage(CanvasItem target, ShipDesign design, PlacedPart p, float hp,
                          int slot, Color tint, float filled = 1f)
    {
        var bounds = DeckBounds(design, p);
        var tintHp = hp <= 0f ? new Color(.36f, .32f, .31f)
                   : hp < .5f ? new Color(.89f, .70f, .63f) : Colors.White;
        var size = new Vector2(p.Def.Width, p.Def.Height) * DeckUnit;
        var rect = new Rect2(-size * .5f, size);
        target.DrawSetTransform(bounds.GetCenter(), Mathf.DegToRad(p.Rot), Vector2.One);
        if (filled >= 1f)
            target.DrawTextureRect(GridTexture(ModuleArt197(p.Def,null)),rect,false,tint*tintHp);
        else
        {
            // An empty hold shows bare deck. Reveal only the occupied portion
            // of the storage artwork without stretching the crates.
            Place(target, "rooms", 13, rect, tintHp);
            if (filled > 0f && Art("rooms", slot) is { } storage)
            {
                var visible = new Vector2(filled, 1f);
                target.DrawTextureRectRegion(storage, new Rect2(rect.Position, size * visible),
                    new Rect2(Vector2.Zero, storage.GetSize() * visible), tint * tintHp);
            }
        }
        if (hp < .5f && slot != 13)
            Place(target, "parts", 15, rect, new Color(1f, 1f, 1f, hp <= 0f ? .82f : .42f));
        target.DrawSetTransform(Vector2.Zero, 0f, Vector2.One);
    }

    public static bool CrewDeck196(ShipView view, ShipDesign design, PlacedPart p, float hp, CanvasItem? target)
    {
        bool corridor = Logistics.IsCorridor(p.Def);
        if (!corridor && !Logistics.IsQuarters(p.Def)) return false;
        DeckImage(target ?? view, design, p, hp, corridor ? 13 : 1, Colors.White);
        return true;
    }

    public static bool Cabin196(CanvasItem target, ShipDesign design, PlacedPart p, float hp,
                                int room, float cargo, float supplies, bool lod)
    {
        var kind = (CabinType)room;
        if (lod || kind == CabinType.None) return false;
        int slot = kind switch
        {
            CabinType.Bridge => 0,
            CabinType.Market => 2,
            CabinType.Supply => 3,
            CabinType.Capacitor => 4,
            CabinType.Radiator => 5,
            CabinType.Shield or CabinType.Beam => 6,
            CabinType.Sensor or CabinType.Decoder => 7,
            CabinType.Cargo or CabinType.Ore or CabinType.Smuggler => 8,
            CabinType.Refinery or CabinType.Fabricator or CabinType.RepairBay => 9,
            CabinType.Lab or CabinType.Dig or CabinType.Probe => 10,
            CabinType.Hangar => 11,
            CabinType.Magazine => 12,
            _ => 13
        };
        var tint = kind switch
        {
            CabinType.Ore => new Color(1.08f, .81f, .64f),
            CabinType.Smuggler => new Color(.73f, .67f, .92f),
            CabinType.Magazine => new Color(1.15f, .71f, .56f),
            CabinType.Beam or CabinType.RepairBay => new Color(.67f, 1f, .87f),
            CabinType.Decoder or CabinType.Probe => new Color(.79f, .69f, 1.12f),
            CabinType.Refinery or CabinType.Dig => new Color(1.11f, .79f, .49f),
            _ => Colors.White
        };
        float occupied = kind switch
        {
            CabinType.Cargo or CabinType.Ore => Mathf.Floor(cargo * 16f) / 16f,
            CabinType.Magazine => Mathf.Floor(supplies * 12f) / 12f,
            _ => 1f
        };
        DeckImage(target, design, p, hp, slot, tint, occupied);
        return true;
    }

    public static void Hatch196(CanvasItem target, Vector2 a, Vector2 b, float open, bool gate, bool locked)
    {
        var span = b - a;
        float width = span.Length();
        if (width < .01f) return;
        float depth = gate ? DeckUnit * 1.15f : DeckUnit * .41f;
        var rect = new Rect2(-width * .5f, -depth * .5f, width, depth);
        var tint = locked && open < .05f ? new Color(1.6f, .24f, .18f) : Colors.White;
        target.DrawSetTransform((a + b) * .5f, span.Angle(), Vector2.One);
        if (open <= .002f)
            Place(target, "rooms", 14, rect, tint);
        else
        {
            Place(target, "rooms", 15, rect);
            if (open < .998f && Art("rooms", 14) is { } door)
            {
                // Slide the two painted leaves into the frame. Crop on the
                // outside edge so neither leaf overlaps adjacent compartments.
                var pixels = door.GetSize();
                float half = (1f - open) * .5f;
                var piece = new Vector2(width * half, depth);
                var sample = new Vector2(pixels.X * half, pixels.Y);
                target.DrawTextureRectRegion(door, new Rect2(rect.Position, piece),
                    new Rect2(pixels.X * (.5f - half), 0f, sample.X, sample.Y), tint);
                target.DrawTextureRectRegion(door, new Rect2(rect.End - piece, piece),
                    new Rect2(pixels.X * .5f, 0f, sample.X, sample.Y), tint);
            }
        }
        target.DrawSetTransform(Vector2.Zero, 0f, Vector2.One);
    }

    static void Suit196(CanvasItem target, Vector2 position, float heading, int row, int frame,
                        int carry = 0, int work = 0, float time = 0f)
    {
        var uniform=row switch {1=>new Color("ffcd64"),2=>new Color("65ceff"),3=>new Color("ff8271"),_=>Colors.White};
        target.DrawSetTransform(position,heading,Vector2.One);
        var size=new Vector2(.39f,.47f)*DeckUnit;
        float stride=frame==1?.024f:frame==3?-.024f:0;
        target.DrawTextureRect(GridTexture("suit"),new Rect2(-size*.5f+Vector2.Down*stride*DeckUnit,size),false,uniform);
        if(carry!=0)
        {
            var load=GridTexture(carry switch{2=>"battery",3=>"rocket",4=>"crate",_=>"shell"});
            target.DrawTextureRect(load,DeckSprite(Vector2.Right*.27f*DeckUnit,.3f*DeckUnit),false);
        }
        if (work != 0)
        {
            int index = ((int)(time * 11f) & 3) + (work == 1 ? 12 : 4);
            Place(target, "fx", index, DeckSprite(Vector2.Right * (.39f * DeckUnit), DeckUnit * .5f),
                  work == 1 ? Colors.White : new Color(.45f, .91f, 1.38f));
        }
        target.DrawSetTransform(Vector2.Zero, 0f, Vector2.One);
    }

    public static void Station196(ShipView view, CanvasItem target, PlacedPart p, int room)
    {
        var ship = view.Ship;
        if (ship == null) return;
        var kind = (CabinType)room;
        if (kind == CabinType.Capacitor)
        {
            float maximum = Capacitors.Max(ship);
            if (maximum <= 0f || ship.Charge <= 0f) return;
            var area = DeckBounds(ship.Design, p);
            float power = Mathf.Clamp(ship.Charge / maximum, 0f, 1f);
            Place(target, "rooms", 4, area, new Color(.46f, 1.4f, 1.85f, power));
            return;
        }
        // Low-detail simulations have no agent list. Occupy the bridge in this
        // case only, so a simulated crew member is never drawn twice.
        if (kind != CabinType.Bridge || ship.Agents is { Count: > 0 } || ship.Crew <= 0) return;
        Suit196(target, DeckBounds(ship.Design, p).GetCenter(), Mathf.DegToRad(p.Rot), 0, 0);
    }

    public static void Interior196(ShipView view, CanvasItem target, float time, bool detail)
    {
        var ship = view.Ship;
        if (ship == null) return;
        var design = ship.Design;
        if (ship.CrewLog is { } log)
        {
            foreach (var breach in log.Holes)
            {
                var pos = Units.ToPixels(design.CellToLocal(breach));
                Place(target, "glow", 14, DeckSprite(pos, DeckUnit * 1.65f),
                      new Color(.52f, .86f, 1.2f, .84f + .14f * Mathf.Sin(time * 5f + breach.X)));
            }
        }
        if (ship.Agents is { } agents)
        {
            foreach (var agent in agents)
            {
                var pos = Units.ToPixels(design.CellToLocal(agent.Pos));
                var facing = new Vector2(agent.Facing.X, agent.Facing.Y);
                float angle = facing.LengthSquared() < .01f ? 0f : facing.Angle();
                int frame = !detail || agent.Path == null ? 0 : (int)(agent.Walk * (36f / Mathf.Tau)) & 3;
                int row = (int)agent.Role switch { 0 => 1, 1 => 2, 2 => 3, _ => 0 };
                int work = detail && agent.Task == 3 && agent.Wait > 0f ? (agent.Part == -2 ? 2 : 1) : 0;
                Suit196(target, pos, angle, row, frame, agent.Carry, work, time);
            }
            return;
        }
        if (ship.CrewLog == null || ship.Disabled) return;
        foreach (var (part, phase) in Logistics.Runners(ship, time))
        {
            if ((uint)part >= (uint)design.Parts.Count) continue;
            var dest = DeckBounds(design, design.Parts[part]).GetCenter();
            bool energy = design.Parts[part].Def.DamageType == DamageType.Energy;
            float best = float.MaxValue;
            var source = Vector2.Zero;
            for (int i = 0; i < design.Parts.Count; i++)
            {
                var item = design.Parts[i];
                if (energy ? item.Def.Category != PartCategory.Reactor : !Logistics.IsAmmoSource(item.Def)) continue;
                var candidate = DeckBounds(design, item).GetCenter();
                float distance = candidate.DistanceSquaredTo(dest);
                if (distance < best) { best = distance; source = candidate; }
            }
            if (best == float.MaxValue) continue;
            Suit196(target, source.Lerp(dest, phase), (dest - source).Angle(),
                    energy ? 2 : 1, detail ? (int)(phase * 16f) & 3 : 0, energy ? 2 : 1);
        }
    }
}
