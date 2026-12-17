using System.Runtime.CompilerServices;
using Uzay.Game;
using Godot;
using Uzay.Sim.Flight;
using Uzay.Sim.Data;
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
        {
            var def = d.Parts[i].Def;
            // Fabricators have a moving production line in this same footprint.
            if ((RoomStores.IsSource(def) && !def.HasTag("fabricator")) ||
                CrewDispatch.Engine(def) || def.Id is "cannon" or "laser" or "missile_rack")
                indices.Add(i);
        }
        return indices.ToArray();
    }

    static Color FeedHue(int kind) => kind switch
    {
        1 => new Color("ffb344"), 2 => new Color("50ffae"),
        3 => new Color("ff6754"), _ => new Color("75deff")
    };

    static string ReadyItem(int kind) => kind switch
    {
        1 => "pr_bin_shell", 2 => "pr_bin_cell", _ => "pr_bin_rocket"
    };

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
            bool engine = CrewDispatch.Engine(part.Def);
            bool receiver = engine || part.Def.Id is "cannon" or "laser" or "missile_rack";
            bool reactor = part.Def.Category == PartCategory.Reactor;
            bool battery = part.Def.Capacity > 0;
            int filter = receiver ? 0 : RoomStores.Filter(design,i);
            int kind = receiver ? CrewDispatch.LoadKind(part.Def) : filter is >= 1 and <= 3 ? filter :
                reactor || battery ? 2 : part.Def.Id == "missile_magazine" ? 3 : 1;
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
                if (engine) pixel *= Math.Min(part.Def.Width,part.Def.Height)*.45f;
                float shots = Mathf.Clamp(log.Buffer[i],0,Logistics.BufferShots);
                if(kind==1)shots=Math.Min(shots,ship.Ammo);
                float empty = 1 - shots/Logistics.BufferShots;
                // A narrow strip on the aft rim leaves moving barrels unobstructed.
                for (int j = 0; j < Logistics.BufferShots; ++j)
                {
                    var at = center + (axis * -52 + normal * ((j-1.5f)*10))*pixel;
                    float fill = Mathf.Clamp(shots-j,0,1);
                    var box = Square196(at,18*pixel);
                    Mount197(layer,"pr_bin_socket",box,angle+Mathf.Pi*.5f,Colors.White);
                    if (fill>0)
                        Mount197(layer,ReadyItem(kind),box,angle+Mathf.Pi*.5f,new Color(Colors.White,fill));
                    var light = new Color("192835").Lerp(colour, lampPower * fill);
                    Mount197(layer,"pr_stow_lamp",Square196(at-axis*9*pixel,4*pixel),angle,light);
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
            // All offsets are in the unrotated room. A small capacitor and
            // the one-cell field store have shorter travel than a magazine.
            pixel *= Mathf.Min(1, Mathf.Min(part.Def.Width,part.Def.Height)*.5f);
            var home = center - axis * (31*pixel);
            int limit = RoomStores.Limit(part.Def,kind);
            var selection = RackLedger.Read(log.Prepared,i,kind,limit,loading);
            bool staged = loading && (kind == 4 || selection.SlotInMotion >= 0);
            var source = home;
            float sourceTurn = angle;
            float sourceSize = 17*pixel;
            // Physical slots, even when empty. Isolated filters may enable
            // only a single bank. Receivers above display shots, not loads.
            void Bank(int load, int side, float bias)
            {
                if (!RoomStores.Allows(design,i,load)) return;
                int capacity = RoomStores.Limit(part.Def,load);
                var ledger = RackLedger.Read(log.Prepared,i,load,capacity,loading && load==kind);
                float turn = angle + (side<0 ? Mathf.Pi : 0);
                var tone = new Color(.55f,.59f,.63f).Lerp(Colors.White,lampPower);
                for (int j=0; j<capacity; ++j)
                {
                    var (x,y,pitch) = RackLedger.Seat(capacity,j);
                    var at = home + (axis*(bias+x) + normal*(side*y))*pixel;
                    float size = 2*pitch*pixel;
                    Mount197(layer,"pr_bin_socket",Square196(at,size),turn,Colors.White);
                    if (j==ledger.SlotInMotion)
                    {
                        source=at;
                        sourceTurn=turn;
                        sourceSize=size;
                        continue;
                    }
                    float ready = ledger.Fill(j);
                    if (ready<=0) continue;
                    var insert = at+normal*(side*(1-ready)*2*pixel);
                    Mount197(layer,ReadyItem(load),Square196(insert,size),turn,new Color(tone,ready));
                }
            }
            if (battery) Bank(2,-1,0);
            else if (reactor)
            {
                Bank(2,-1,0);
                Bank(1,1,-8);
                Bank(3,1,8);
            }
            else
            {
                Bank(1,-1,0);
                Bank(3,1,0);
            }
            Mount197(layer,"pr_stow_guide",Square196(home,48*pixel),angle,Colors.White);
            int windows = Math.Min(5,limit);
            for (int j=0; j<windows; j++)
            {
                var at = home + (axis * -17.5f + normal * ((j-(windows-1)*.5f)*5.6f))*pixel;
                float ready = Mathf.Clamp(selection.Quantity*windows/limit-j,0,1);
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
                float pull = Mathf.SmoothStep(0,.58f,reach);
                var start = source.Lerp(head+axis*4*pixel,pull);
                var palm = Units.ToPixels(design.CellToLocal(handler.Pos)) +
                    CourierArt.PickupMount(handler, suitHeight);
                var at = start.Lerp(palm,lift);
                float facing = Mathf.Atan2(handler.Facing.Y,handler.Facing.X);
                float turn = Mathf.LerpAngle(Mathf.LerpAngle(sourceTurn,angle,pull),facing,lift);
                float size = Mathf.Lerp(Mathf.Lerp(sourceSize,20*pixel,pull),suitHeight,lift);
                string item = kind == 4 || pull >= 1 ? CourierArt.Package(kind) : ReadyItem(kind);
                Mount197(layer,item,Square196(at,size),turn,Colors.White);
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
