using System.Runtime.CompilerServices;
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

    [UnsafeAccessor(UnsafeAccessorKind.Method, Name = "get_Roof")]
    static extern float InteriorRoof(ShipView view);

    static float SuitHeight(bool poyraz) => (poyraz ? .56f : .47f) * DeckUnit;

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

    // A square room can use the entire artwork. Rectangular rooms repeat it
    // on deck cells. A fill boundary clips both rectangles at the same ratio.
    static void DeckSquares(CanvasItem target, Texture2D texture, Rect2 area, Color tint,
                            float filled = 1f, float unit = DeckUnit)
    {
        if (unit <= 0 || area.Size.X <= 0 || area.Size.Y <= 0) return;
        float side = area.Size.X == area.Size.Y ? area.Size.X : unit;
        float end = area.Size.X * Mathf.Clamp(filled, 0f, 1f);
        int rows = Mathf.RoundToInt(area.Size.Y / side);
        int cols = Mathf.RoundToInt(area.Size.X / side);
        for (int col = 0; col < cols; ++col)
        {
            float x = col * side;
            float width = Mathf.Min(side, end - x);
            if (width <= 0) break;
            for (int row = 0; row < rows; ++row)
            {
                float y = row * side;
                var box = new Rect2(area.Position + new Vector2(x, y), new Vector2(width, side));
                if (width == side)
                    target.DrawTextureRect(texture, box, false, tint);
                else
                    target.DrawTextureRectRegion(texture, box,
                        new Rect2(Vector2.Zero, texture.GetSize() * new Vector2(width / side, 1f)), tint);
            }
        }
    }

    static void DeckImage(CanvasItem target, ShipDesign design, PlacedPart p, float hp,
                          int slot, Color tint, float filled = 1f)
    {
        var bounds = DeckBounds(design, p);
        var tintHp = hp <= 0f ? new Color(.36f, .32f, .31f)
                   : hp < .5f ? new Color(.89f, .70f, .63f) : Colors.White;
        var size = new Vector2(p.Def.Width, p.Def.Height) * DeckUnit;
        var rect = new Rect2(-size * .5f, size);
        target.DrawSetTransform(bounds.GetCenter(), Mathf.DegToRad(p.Rot), Vector2.One);
        if (filled < 1f)
            DeckSquares(target, GridTexture("corridor"), rect, tintHp);
        if (filled > 0f)
        {
            // Keep the same storage artwork up to and including 100% full.
            // The launcher rack is a 2:1 weapon sprite, the magazine is square.
            string art = slot switch
            {
                4 when size.X != size.Y => "cell",
                8 when size.X != size.Y => "cargo",
                12 when size.X != size.Y => "magazine",
                _ => ModuleArt197(p.Def, null)
            };
            var texture = GridTexture(art);
            if (texture.GetWidth() == texture.GetHeight())
                DeckSquares(target, texture, rect, tint * tintHp, filled);
            else
                FitGrid(target, texture, rect, tint * tintHp);
        }
        if (hp < .5f && slot != 13)
            DeckSquares(target, GridTexture("soot"), rect, new Color(1f, 1f, 1f, hp <= 0f ? .82f : .42f));
        target.DrawSetTransform(Vector2.Zero, 0f, Vector2.One);
    }

    public static bool CrewDeck196(ShipView view, ShipDesign design, PlacedPart p, float hp, CanvasItem? target)
    {
        // ShipBody196 owns the pilot deck. A handled part skips the room fallback.
        if (HasFleetArt(design) || view.Ship is {} craft && RaiderHull(craft)) return true;
        bool corridor = Logistics.IsCorridor(p.Def);
        if (!corridor && !Logistics.IsQuarters(p.Def)) return false;
        DeckImage(target ?? view, design, p, hp, corridor ? 13 : 1, Colors.White);
        return true;
    }

    public static bool Cabin196(CanvasItem target, ShipDesign design, PlacedPart p, float hp,
                                int room, float cargo, float supplies, bool lod)
    {
        if (HasFleetArt(design)) return true;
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
            if (HasFleetArt(ship.Design)) return;
            float maximum = Capacitors.Max(ship);
            if (maximum <= 0f || ship.Charge <= 0f) return;
            var size = new Vector2(p.Def.Width, p.Def.Height) * DeckUnit;
            float power = Mathf.Clamp(ship.Charge / maximum, 0f, 1f);
            target.DrawSetTransform(DeckBounds(ship.Design, p).GetCenter(), Mathf.DegToRad(p.Rot), Vector2.One);
            DeckSquares(target, GridTexture("cell"), new Rect2(-size * .5f, size),
                        new Color(.46f, 1.4f, 1.85f, power));
            target.DrawSetTransform(Vector2.Zero, 0f, Vector2.One);
            return;
        }
        // Low-detail simulations have no agent list. Occupy the bridge in this
        // case only, so a simulated crew member is never drawn twice.
        if (kind != CabinType.Bridge || ship.Agents is { Count: > 0 } || ship.Crew <= 0) return;
        bool poyraz = HasFleetArt(ship.Design)||RaiderHull(ship);
        CourierArt.DrawSuit(target, DeckBounds(ship.Design, p).GetCenter(), SuitHeight(poyraz),
                            Mathf.DegToRad(p.Rot), Colors.White, poyraz: poyraz);
    }

    public static void Interior196(ShipView view, CanvasItem target, float time, bool detail)
    {
        var ship = view.Ship;
        if (ship == null) return;
        var design = ship.Design;
        bool poyraz = HasFleetArt(design)||RaiderHull(ship);
        float height = SuitHeight(poyraz);
        // Match RoomLife's visibility cutoff even when called via the old DrawCrew delegate.
        if (poyraz && InteriorRoof(view) >= .75f) return;
        if (poyraz && !ship.Disabled && !ship.Destroyed)
        {
            float pulse = .425f + .275f * Mathf.Sin(time * 2.5f);
            for (int i = 0; i < design.Parts.Count; i++)
            {
                var part = design.Parts[i];
                if (part.Def.Id != "reactor_small" || !ship.IsPartAlive(i) || Separated196(ship.Cells, i)) continue;
                Mount197(target, "pr_core_light", DeckBounds(design, part), Mathf.DegToRad(part.Rot),
                         new Color(Colors.White, pulse));
            }
        }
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
                CourierArt.DrawCrew(target, agent, pos, height, poyraz);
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
                    CourierArt.DrawLoad(target, agent, Units.ToPixels(design.CellToLocal(agent.Pos)), height, poyraz);
        }
    }
}
