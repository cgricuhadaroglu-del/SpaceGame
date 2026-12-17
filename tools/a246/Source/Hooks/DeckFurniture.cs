using Godot;
using System.Runtime.CompilerServices;
using Uzay.Sim.Data;
using Uzay.Sim.Flight;
using Uzay.Sim.Ships;
using Uzay.Sim.World;

namespace SpaceNext;

public static partial class Hooks
{
    // These are mounts on the real room perimeter. Do not infer doorways from
    // the appearance of the hull, or store mutable stock, lighting or crew here.
    readonly record struct RoomMount(int Owner, int X, int Y, int Side, string Tile);
    static readonly ConditionalWeakTable<ShipDesign, RoomMount[]> roomMounts = new();

    static RoomMount[] LocateRoomMounts(ShipDesign design)
    {
        var plan = Doors.For(design);
        var mounts = new List<RoomMount>();
        var hull = design.Hull;
        bool stockArt = HasFleetArt(design);
        for (int i = 0; i < design.Parts.Count; ++i)
        {
            var part = design.Parts[i];
            var def = part.Def;
            bool lane = Logistics.IsCorridor(def);
            if (def.Shape != null || (!lane && (!plan.Room[i] || def.IsGun))) continue;
            string? tile = lane ? "pr_deck_sill" : Logistics.IsQuarters(def) ? "pr_line_berth" :
                def.Category switch
                {
                    PartCategory.Bridge or PartCategory.Scanner => "pr_deck_console",
                    PartCategory.Reactor => "pr_deck_conduit",
                    PartCategory.Shield => "pr_line_coil",
                    PartCategory.Cargo => "pr_deck_locker",
                    PartCategory.Utility when def.Id == "repair_bay" => "pr_line_tools",
                    PartCategory.Utility when def.Id is "refinery" or "fabricator" => "pr_deck_console",
                    _ => null
                };
            if (tile == null) continue;
            // One fitting per long bulkhead. A conveyor on the aft wall must
            // retain its complete stroke even in a rotated supply room.
            int sides = 0;
            foreach (var (x, y) in Logistics.CellsOf(part, hull.Width, hull.Height))
            {
                if (!plan.Walkable(x,y) || plan.Owner[x,y] != i) continue;
                if (!stockArt && design.Blueprint.Deck?.Paint.Any(mark => mark.X == x && mark.Y == y) == true)
                    continue;
                if (lane && (x + y) % 5 == 0) mounts.Add(new(i,x,y,-1,"pr_deck_tread"));
                for (int side = 0; side < 4; ++side)
                {
                    int localSide = (side - part.Rot / 90 + 4) & 3;
                    if (!lane && ((localSide & 1) != 0 || (sides & (1 << side)) != 0)) continue;
                    int a = x + (side == 1 ? 1 : side == 3 ? -1 : 0);
                    int b = y + (side == 2 ? 1 : side == 0 ? -1 : 0);
                    if (plan.Walkable(a,b) && !plan.Wall(x,y,a,b)) continue;
                    mounts.Add(new(i,x,y,side,tile));
                    sides |= 1 << side;
                }
            }
        }
        return mounts.ToArray();
    }

    // Live cutaways render below racks, workers and their loads. A static
    // cutaway shows unpowered metal and leaves the instruments dark.
    static void DeckFurniture228(CanvasItem layer, ShipDesign design, Vector2 origin, float unit,
                                 Ship? ship, bool detail)
    {
        if (!detail || unit <= 0 || ship?.Destroyed == true) return;
        float power = ship == null || ship.Disabled ? 0 : Mathf.Clamp(ship.PowerRatio, 0, 1);
        float phase = MachineTime * 2.4f;
        foreach (var mount in roomMounts.GetValue(design, LocateRoomMounts))
        {
            int i = mount.Owner;
            if (ship != null && (!ship.IsPartAlive(i) || ArmorState.Broken(ship.Cells,i) ||
                               ship.Cells?.IsAlive(mount.X,mount.Y) == false)) continue;
            var area = new Rect2(origin + new Vector2(mount.X,mount.Y)*unit, Vector2.One*unit);
            float angle = Math.Max(0,mount.Side)*Mathf.Pi*.5f;
            float health = ship == null ? 1 : Mathf.Clamp(ship.PartHp[i]/Math.Max(1f,design.Parts[i].Def.Hp),0,1);
            var shade = Colors.White.Darkened(.55f*(1-health));
            if (mount.Tile=="pr_deck_tread") shade.A=.28f;
            if (mount.Tile=="pr_deck_sill") shade.A=.56f;
            Mount197(layer,mount.Tile,area,angle,shade);
            if (power <= 0 || mount.Tile is not ("pr_deck_sill" or "pr_deck_console")) continue;
            bool alarm = ship?.CrewLog?.Fire is {} fire && i < fire.Length && fire[i] > 0;
            float wave = Soften(.5f+.5f*Mathf.Sin(phase + .64f*mount.X + .41f*mount.Y));
            var light = alarm ? new Color(1f,.26f,.11f) : new Color(.73f,1f,1f);
            light.A = health*power*(.73f+.27f*wave);
            Mount197(layer,mount.Tile == "pr_deck_sill" ? "pr_deck_guides" : "pr_deck_readout",area,angle,light);
        }
    }
}
