using Uzay.Sim.Flight;
using Uzay.Sim.Ships;
namespace Uzay.Sim.World;

/// <summary>Assigned modules use identity and location, never a mutable list index.</summary>
public sealed record CrewOrders(int Supply, int Repair, int Operate, string? Target = null, float X = 0, float Y = 0)
{
    static readonly CrewOrders Hauler = new(3,0,0), Engineer = new(1,3,0), Gunner = new(1,0,3);
    public static CrewOrders Default(CrewRole role) => role switch
    {
        CrewRole.Engineer => Engineer, CrewRole.Gunner => Gunner, _ => Hauler
    };

    public CrewOrders Assign(PlacedPart part) => this with { Target = part.Def.Id, X = part.CX, Y = part.CY };

    public string? Depot { get; init; }
    public float DepotX { get; init; }
    public float DepotY { get; init; }
    public CrewOrders From(PlacedPart part) => this with { Depot=part.Def.Id, DepotX=part.CX, DepotY=part.CY };
    public int Resolve(Ship ship) => Locate(ship, Target, X, Y);
    public int ResolveDepot(Ship ship) => Locate(ship, Depot, DepotX, DepotY);

    static int Locate(Ship ship, string? id, float x, float y)
    {
        if (id == null) return -1;
        for (int i=0; i<ship.Design.Parts.Count; i++)
        {
            var p = ship.Design.Parts[i];
            if (p.Def.Id == id && p.CX == x && p.CY == y && ship.IsPartAlive(i)) return i;
        }
        return -1;
    }
}
