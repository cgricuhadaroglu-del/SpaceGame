using Uzay.Sim;
using Uzay.Sim.Flight;
using Uzay.Sim.World;

namespace SpaceNext;

// Feed is measured in the same 128-unit local frame as the room's SVG.
// No independent timer or draw history: a paused or loaded order keeps its pose.
internal readonly record struct ProductionCycle(float Progress, string? Product)
{
    internal static ProductionCycle Sample(Simulation? sim, Ship ship, int room)
    {
        if (sim?.PlayerShip != ship || ship.Destroyed || ship.Disabled || !ship.PowerOk ||
            ship.PowerRatio <= 0 || !ship.IsPartAlive(room) || ArmorState.Broken(ship.Cells,room))
            return default;
        var work = sim.Mech;
        if (work.WorkSeconds <= 0 || Manufacturing.Current(work) is not {} recipe ||
            recipe.Room != ship.Design.Parts[room].Def.Id) return default;
        // Do not move a pallet on another machine of the same type. Verify
        // all deliveries, including split loads and stale revisions after refit.
        foreach (var (good, required) in recipe.Inputs)
        {
            float quantity = 0;
            foreach (var load in work.WorkDelivered)
                if (load.Room == room && load.ShipId == ship.Id && load.Revision == work.WorkRevision &&
                    load.Good == good) quantity += load.Count;
            if (quantity + .0001f < required) return default;
        }
        return new(Math.Clamp(work.WorkSeconds / Manufacturing.Duration(recipe),0,1),recipe.Output);
    }

    internal float Ramp(float start, float end)
    {
        float k = Math.Clamp((Progress-start)/(end-start),0,1);
        return k*k*(3-2*k);
    }

    // The two sections advance by seven pitches each, stopping both
    // independently while the jaws close on the centre station.
    internal float Infeed => 42*Ramp(.01f,.32f);
    internal float Outfeed => 42*Ramp(.68f,.99f);
    internal float PalletY => 22 + Infeed + Outfeed;
    internal float Stroke => Ramp(.34f,.42f) - Ramp(.43f,.51f)
                           + Ramp(.51f,.59f) - Ramp(.60f,.68f);
    internal float Visible => Ramp(.01f,.10f) - Ramp(.90f,.99f);
    internal float Pressed => Ramp(.56f,.60f);
}
