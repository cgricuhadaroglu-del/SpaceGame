using System.Runtime.CompilerServices;
using Uzay.Game;
using Godot;
using Uzay.Sim.Flight;
using Uzay.Sim.Ships;
using Uzay.Sim.World;

namespace SpaceNext;

public static partial class Hooks
{
    // Only static room indices are cached. Re-read cargo, orders and stock every draw.
    static readonly ConditionalWeakTable<ShipDesign,int[]> transferRooms = new();

    static int[] TransferIndices(ShipDesign d)
    {
        var indices = new List<int>();
        for (int i = 0; i < d.Parts.Count; ++i)
            if (d.Parts[i].Def.Id is "missile_magazine" or "reactor_small" or "cargo_bay"
                or "repair_bay" or "cannon" or "laser" or "missile_rack")
                indices.Add(i);
        return indices.ToArray();
    }

    static Color FeedHue(int kind) => kind switch
    {
        1 => new Color("ffb344"), 2 => new Color("50ffae"),
        3 => new Color("ff6754"), _ => new Color("75deff")
    };

    // RoomStores.Quantity would initialise the store. Uninitialised stores are full.
    // Freight is job cargo and must never read the next room's first stock slot.
    static float OnShelf(float[]? prepared, int i, int kind, int limit)
    {
        int slot = 3*i + kind - 1;
        return kind is >= 1 and <= 3 && prepared != null && (uint)slot < prepared.Length
            ? Mathf.Clamp(prepared[slot],0,limit) : limit;
    }

    static void Stowage210(Ship ship, CanvasItem layer, bool detail, float suitHeight)
    {
        if (!detail || ship.Disabled || ship.Destroyed || ship.CrewLog is not {} log ||
            ship.Agents is not { Count: > 0 } crew) return;

        int rooms = Budget(16);
        var design = ship.Design;
        var parts = design.Parts;
        var lampPower = Mathf.Clamp(ship.PowerRatio, 0, 1);
        foreach (int i in transferRooms.GetValue(design, TransferIndices))
        {
            if (rooms <= 0) break;
            if (!ship.IsPartAlive(i) || ArmorState.Broken(ship.Cells,i) ||
                (uint)i < log.Fire.Length && log.Fire[i] > 0) continue;
            var part = parts[i];
            bool receiver = part.Def.Id is "cannon" or "laser" or "missile_rack";
            bool reactor = part.Def.Id == "reactor_small";
            int filter = receiver ? 0 : RoomStores.Filter(design,i);
            int kind = receiver ? CrewDispatch.LoadKind(part.Def) : filter is >= 1 and <= 3 ? filter :
                reactor ? 2 : part.Def.Id == "missile_magazine" ? 3 : 1;
            float reach = 0;
            bool loading = false;
            CrewAgent? handler = null;
            // The carriage extends only for a courier approaching this exact bay.
            // A pickup transfers the item to the hands and starts the return stroke.
            foreach (var agent in crew)
            {
                if ((uint)agent.Part >= parts.Count || !DeckLife.Aboard(ship,agent.Pos) ||
                    !ship.IsPartAlive(agent.Part) || ArmorState.Broken(ship.Cells,agent.Part)) continue;
                if (receiver ? (agent.Task != 2 || agent.Part != i || agent.Carry != kind) :
                    (agent.Source != i || agent.Task is not (1 or 2 or 5 or 6))) continue;
                bool returning = !receiver && agent.Task is 2 or 6;
                float amount = DeckLife.TrayReach(agent,returning);
                if (amount <= reach) continue;
                reach = amount;
                kind = agent.Task is 5 or 6 ? 4 : CrewDispatch.LoadKind(parts[agent.Part].Def);
                loading = !returning;
                handler = agent;
            }
            var center = ModuleBox196(design,part).GetCenter();
            float angle = Mathf.DegToRad(part.Rot);
            float pixel = DeckUnit / 64f;
            var axis = Vector2.FromAngle(angle);
            var normal = new Vector2(-axis.Y,axis.X);
            var colour = FeedHue(kind);
            if (receiver)
            {
                if ((uint)i >= log.Buffer.Length) continue;
                float shots = Mathf.Clamp(log.Buffer[i],0,Logistics.BufferShots);
                float empty = 1 - shots/Logistics.BufferShots;
                // A narrow strip on the aft rim leaves moving barrels unobstructed.
                for (int j = 0; j < Logistics.BufferShots; ++j)
                {
                    var at = center + (axis * -55 + normal * ((j-1.5f)*7))*pixel;
                    var light = new Color("192835").Lerp(colour, lampPower * Mathf.Clamp(shots-j,0,1));
                    Mount197(layer,"pr_stow_lamp",Square196(at,6*pixel),angle,light);
                }
                for (int side = -1; side <= 1; side += 2)
                {
                    var at = center + (axis * -44 + normal * (side * (8 + 6*empty + 8*reach))) * pixel;
                    Mount197(layer,"pr_stow_catch",Square196(at,17*pixel),angle,Colors.White);
                }
                rooms--;
                continue;
            }

            if (kind != 4 && !RoomStores.Allows(design,i,kind)) continue;
            var home = center - axis * (34*pixel);
            int limit = RoomStores.Limit(part.Def,kind);
            float quantity = OnShelf(log.Prepared,i,kind,limit);
            bool staged = loading && (kind == 4 || quantity >= 1);
            Mount197(layer,"pr_feed_well",Square196(home,56*pixel),angle,Colors.White);
            // Two live shelves flank the ratchet. Dedicated stores use one bank.
            // Reactors have two single round synthesis sockets below the cells.
            void Bank(int load, int side, float bias)
            {
                if (!RoomStores.Allows(design,i,load)) return;
                int capacity = RoomStores.Limit(part.Def,load);
                float count = OnShelf(log.Prepared,i,load,capacity);
                if (staged && load == kind) count -= 1;
                string id = load switch { 1 => "pr_feed_shell", 2 => "pr_feed_cell", _ => "pr_feed_rocket" };
                float spacing = capacity == 5 ? 9.25f : 11.5f;
                var tone = new Color(.45f,.51f,.55f).Lerp(Colors.White, lampPower);
                for (int j=0; j<capacity && j<count; ++j)
                {
                    // The fractional slot is sliding into the bank as it is assembled.
                    float ready = Mathf.Clamp(count-j,0,1);
                    float x = bias + (j - (capacity-1)*.5f)*spacing;
                    float y = side * (19 + 5*(1-ready));
                    var at = home + (axis*x + normal*y)*pixel;
                    Mount197(layer,id,Square196(at,(capacity==5 ? 14 : 16)*pixel),
                             angle + (side<0 ? Mathf.Pi : 0),new Color(tone,ready));
                }
            }
            Bank(reactor ? 2 : 1,-1,0);
            if (reactor) Bank(1,1,-7);
            Bank(3,1,reactor ? 7 : 0);
            Mount197(layer,"pr_stow_guide",Square196(home,48*pixel),angle,Colors.White);
            for (int j=0; j<limit; j++)
            {
                var at = home + (axis * -17.5f + normal * ((j-(limit-1)*.5f)*5.6f))*pixel;
                float ready = Mathf.Clamp(quantity-j,0,1);
                var lamp = new Color("26323a").Lerp(colour,lampPower * ready);
                Mount197(layer,"pr_stow_lamp",Square196(at,5*pixel),angle,lamp);
            }
            var head = center - axis * ((35 - 22 * reach) * pixel);
            Mount197(layer,"pr_stow_cradle",Square196(head,21*pixel),angle,Colors.White);
            if (staged && handler != null)
            {
                // Guide the single withdrawn item to the same mounting point
                // used by the gloves. No visual stock survives the pickup tick.
                float lift = Mathf.SmoothStep(.69f,1f,reach);
                var start = head+axis*4*pixel;
                var palm = Units.ToPixels(design.CellToLocal(handler.Pos)) +
                    CourierArt.PickupMount(handler, suitHeight);
                var at = start.Lerp(palm,lift);
                float facing = Mathf.Atan2(handler.Facing.Y,handler.Facing.X);
                float turn = Mathf.LerpAngle(angle,facing,lift);
                float size = Mathf.Lerp(17*pixel,suitHeight,lift);
                Mount197(layer,CourierArt.Package(kind),Square196(at,size),turn,Colors.White);
            }
            // Opposed gate leaves use the same courier travel as the carriage.
            for (int side = -1; side <= 1; side+=2)
            {
                var at = home + (axis*15 + normal*side*(6+9*reach))*pixel;
                Mount197(layer,"pr_feed_leaf",Square196(at,19*pixel),
                         angle+(side>0 ? Mathf.Pi : 0),Colors.White);
            }
            rooms--;
        }
    }
}
