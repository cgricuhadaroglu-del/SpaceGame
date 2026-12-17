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
        CourierArt.DrawSuit(target, DeckBounds(ship.Design, p).GetCenter(), .47f * DeckUnit, Mathf.DegToRad(p.Rot), Colors.White);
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
                CourierArt.DrawCrew(target, agent, pos, .47f * DeckUnit);
                if (detail && agent.Task == 3 && agent.Wait > 0f)
                {
                    var facing = new Vector2(agent.Facing.X, agent.Facing.Y);
                    bool breach = agent.Part == -2;
                    int index = ((int)(time * 11f) & 3) + (breach ? 4 : 12);
                    Place(target, "fx", index, DeckSprite(pos + facing * (.39f * DeckUnit), DeckUnit * .5f),
                        breach ? new Color(.45f, .91f, 1.38f) : Colors.White);
                }
            }
            // Draw loads last so a passing crewmate cannot cover a delivery.
            foreach (var agent in agents)
                if (agent.Carry != 0)
                    CourierArt.DrawLoad(target, agent, Units.ToPixels(design.CellToLocal(agent.Pos)), .47f * DeckUnit);
        }
    }
}
