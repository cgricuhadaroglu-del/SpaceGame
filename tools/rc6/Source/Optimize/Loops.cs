using System.Numerics;
using Uzay.Sim;
using Uzay.Sim.World;
using Uzay.Sim.Ships;
using Uzay.Sim.Flight;

internal static class Loops
{
    public static bool Rocks(Simulation sim, Vector2 position)
    {
        List<Asteroid> items = sim.CurrentSystem.Asteroids;
        for (int i = 0; i < items.Count; i++)
        {
            var a = items[i];
            if (Vector2.DistanceSquared(a.Position, position) < a.Radius * a.Radius * 0.8f)
                return true;
        }
        return false;
    }

    public static int Needed(Ship ship)
    {
        var parts = ship.Design.Parts;
        int count = 0;
        for (int i = 0; i < parts.Count; i++)
            count = checked(count + Crew.Needed(parts[i].Def));
        return count;
    }
}
