using System.Numerics;

namespace Uzay.Sim.World;

// A local, optional investigation. Store only stable integers in the campaign's
// existing save fields. Flight and journal read the same target and eligibility.
public static class LastWatch
{
    public enum Stage { Silent, Offer, Relay, Tow, Records, ReturnTow, ReturnRecords, Rescued, Published, Lifeboat, Recorder }
    // The two optional stages are appended to preserve all existing save values.
    public const int ExtraPay = 120;
    const string ExtraKey = "last_watch_extra";
    public static bool RecoveredExtra(Simulation sim) => MainStory.Count(sim, ExtraKey) == 1;
    public static bool Detour(Stage stage) => stage is Stage.Lifeboat or Stage.Recorder;
    public static bool Rescue(Stage stage) => stage is Stage.Tow or Stage.ReturnTow or Stage.Lifeboat or Stage.Rescued;
    public static int Payment(Simulation sim) => Reward(Phase(sim)) + (RecoveredExtra(sim) ? ExtraPay : 0);

    public const int Radius = 12;
    const string StateKey = "last_watch_stage";
    const string OriginKey = "last_watch_origin";
    const string SourceKey = "last_watch_source";

    public static Stage Phase(Simulation sim) => (Stage)MainStory.Count(sim, StateKey);
    public static bool Active(Stage phase) => Detour(phase) || phase is >= Stage.Relay and <= Stage.ReturnRecords;
    public static bool Returning(Stage phase) => phase is Stage.ReturnTow or Stage.ReturnRecords;
    public static int Source(Simulation sim) => Math.Clamp(MainStory.Count(sim, SourceKey),0,3);
    public static int Reward(Stage phase) => phase switch
    {
        Stage.Tow or Stage.ReturnTow or Stage.Rescued or Stage.Lifeboat => 360,
        Stage.Records or Stage.ReturnRecords or Stage.Published or Stage.Recorder => 240,
        _ => 0
    };
    public static string Instruction(Stage phase) => phase switch
    {
        Stage.Lifeboat => "LW_POD",
        Stage.Recorder => "LW_BOX",
        Stage.Tow => "LW_TOW",
        Stage.Records => "LW_RECORDS",
        Stage.ReturnTow or Stage.ReturnRecords => "LW_PORT",
        _ => "LW_RELAY"
    };

    public static bool HasPort(Simulation sim) => sim.PlayerShip is { Destroyed:false, Disabled:false }
        && sim.CurrentSystem.Visited && sim.Stations.Count > 0 && !Elders.ClosedHere(sim);

    // Do not advance the calendar or draw additional random numbers. Existing
    // incidents determine which transmission first escapes the relay.
    internal static void Intercept(Simulation sim, EventRecord incident)
    {
        if (Phase(sim) != Stage.Silent || !HasPort(sim)) return;
        int signal = incident.Kind switch { "Distress"=>1, "Convoy"=>2, "RichVein"=>3, _=>0 };
        if (signal == 0) return;
        sim.MainStory.Counters[OriginKey] = sim.CurrentSystem.Id;
        sim.MainStory.Counters[SourceKey] = signal;
        sim.MainStory.Counters[StateKey] = (int)Stage.Offer;
    }

    public static StarSystem? Origin(Simulation sim)
    {
        if (!sim.MainStory.Counters.TryGetValue(OriginKey,out int id) ||
            (uint)id >= sim.Galaxy.Systems.Count) return null;
        var sys = sim.Galaxy[id];
        return sys.Visited && sys.Stations.Count > 0 ? sys : null;
    }

    // A local radio sweep offers the same investigation if random events are off.
    public static bool Accept(Simulation sim)
    {
        if (sim.PlayerShip is not { Destroyed:false, Disabled:false }) return false;
        if (Phase(sim) == Stage.Silent)
        {
            if (!HasPort(sim)) return false;
            sim.MainStory.Counters[OriginKey] = sim.CurrentSystem.Id;
        }
        else if (Phase(sim) != Stage.Offer || Origin(sim) == null) return false;
        sim.MainStory.Counters[StateKey] = (int)Stage.Relay;
        return true;
    }

    public static Vector2? Target(Simulation sim)
    {
        Stage stage = Phase(sim);
        if (!Active(stage) || Origin(sim) is not {} sys || sim.CurrentSystem.Id != sys.Id) return null;
        var home = sys.Stations[0].Position;
        if (Returning(stage)) return home;
        uint code = unchecked((uint)sim.Galaxy.Seed * 2654435761u + (uint)sys.Id * 179u + (uint)Source(sim) * 631u);
        float bearing = (code % 4096) * (MathF.Tau / 4096);
        bearing += stage switch { Stage.Lifeboat => 2.7f, Stage.Recorder => -2.7f, Stage.Tow => 1.8f, Stage.Records => -1.8f, _ => 0 };
        float radius = stage switch { Stage.Lifeboat => 197, Stage.Recorder => 222, Stage.Tow => 108, Stage.Records => 149, _ => 64 };
        // Each stage occupies a distinct orbital band. Never mark a gate
        // aperture or place the receiver inside the star or another station.
        float gateClearance = MathF.Max(30,sim.Galaxy.Def.GateRadius + Radius);
        static float Clearance(Station port) => MathF.Max(34,port.Def.Radius + Radius);
        bool Safe(Vector2 point)
        {
            if (Vector2.DistanceSquared(sys.StarPosition,point) < 100*100) return false;
            foreach (var gate in sys.Gates)
                if (Vector2.DistanceSquared(gate.Position,point) < gateClearance*gateClearance) return false;
            foreach (var port in sys.Stations)
            {
                float gap = Clearance(port);
                if (Vector2.DistanceSquared(port.Position,point) < gap*gap) return false;
            }
            return true;
        }
        for (int i = 0; i < 32; i++)
        {
            float angle = bearing + i * (MathF.Tau / 32);
            var point = home + new Vector2(MathF.Cos(angle),MathF.Sin(angle)) * radius;
            if (Safe(point)) return point;
        }
        // Keep the original fallback if safe. Otherwise project past every
        // exclusion zone along the outward ray, preserving stage separation.
        var ray = home == sys.StarPosition ? Vector2.UnitY : Vector2.Normalize(home - sys.StarPosition);
        var fallback = home + ray * (radius + 110);
        if (Safe(fallback)) return fallback;
        float edge = 100;
        foreach (var gate in sys.Gates)
            edge = MathF.Max(edge, Vector2.Dot(gate.Position-home,ray) + gateClearance);
        foreach (var port in sys.Stations)
            edge = MathF.Max(edge, Vector2.Dot(port.Position-home,ray) + Clearance(port));
        return home + ray * (edge + radius + 1);
    }

    public static bool InRange(Simulation sim)
    {
        if (sim.PlayerShip is not { Destroyed:false, Disabled:false } ship || Target(sim) is not {} point)
            return false;
        return Returning(Phase(sim)) ? sim.DockedStation(ship) == sim.Stations[0] :
            Vector2.DistanceSquared(ship.Position,point) <= Radius*Radius;
    }

    public static bool Choose(Simulation sim, bool tow)
    {
        if (Phase(sim) != Stage.Relay || !InRange(sim)) return false;
        sim.MainStory.Counters[StateKey] = (int)(tow ? Stage.Tow : Stage.Records);
        return true;
    }

    public static bool Recover(Simulation sim)
    {
        var stage = Phase(sim);
        if (stage is not (Stage.Tow or Stage.Records) || !InRange(sim)) return false;
        sim.MainStory.Counters[StateKey] = (int)(stage == Stage.Tow ? Stage.ReturnTow : Stage.ReturnRecords);
        return true;
    }

    public static bool ToggleDetour(Simulation sim)
    {
        var stage = Phase(sim);
        if ((!Returning(stage) && !Detour(stage)) || RecoveredExtra(sim)
            || sim.PlayerShip is not { Destroyed:false, Disabled:false } || Target(sim) == null)
            return false;
        var next = stage switch
        {
            Stage.ReturnTow => Stage.Lifeboat,
            Stage.ReturnRecords => Stage.Recorder,
            Stage.Lifeboat => Stage.ReturnTow,
            _ => Stage.ReturnRecords
        };
        sim.MainStory.Counters[StateKey] = (int)next;
        return true;
    }

    public static bool Stable(Simulation sim) => sim.PlayerShip is { Destroyed:false, Disabled:false } ship
        && ship.Velocity.LengthSquared() <= sim.Economy.DockSpeed * sim.Economy.DockSpeed;

    public static bool RetrieveExtra(Simulation sim)
    {
        var stage = Phase(sim);
        if (!Detour(stage) || RecoveredExtra(sim) || !Stable(sim) || !InRange(sim)) return false;
        sim.MainStory.Counters[ExtraKey] = 1;
        sim.MainStory.Counters[StateKey] = (int)(Rescue(stage) ? Stage.ReturnTow : Stage.ReturnRecords);
        return true;
    }

    public static bool Deliver(Simulation sim)
    {
        var stage = Phase(sim);
        if (!Returning(stage) || !InRange(sim)) return false;
        bool tow = stage == Stage.ReturnTow;
        sim.MainStory.Counters[StateKey] = (int)(tow ? Stage.Rescued : Stage.Published);
        sim.Credits += Payment(sim);
        if (tow) sim.Morale = Math.Min(100,sim.Morale+6);
        else sim.Mech.ResearchExtra += 18;
        MainStory.ApplyFlags(sim,tow ? "watch_rescued" : "watch_published");
        Career.Add(sim,"last_watch");
        return true;
    }
}
