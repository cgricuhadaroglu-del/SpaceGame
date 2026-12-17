using System.Numerics;

namespace Uzay.Sim.World;

// No second quest state. Rebuild the current leg from the active story and open gates.
public sealed record CampaignGuide(string Step, int Index, int Count, int System, Vector2? Point, bool Jump)
{
    // The compass stays visible before discovery. Never expose an unexplored
    // system's coordinates or replace the captain's own selected route.
    public bool Unknown(Simulation sim) => !sim.Galaxy[System].Known && System!=sim.CurrentSystem.Id;
    public int MarkerSystem(Simulation sim) => Unknown(sim) ? sim.CurrentSystem.Id : System;

    public static CampaignGuide? Read(Simulation sim)
    {
        if (!sim.MainStory.On || StoryBook.Main is not {} story ||
            MainStory.State(sim, MainStory.MainId) is not {Known:true,Done:false} arc ||
            MainStory.CurrentStep(sim,arc) is not {} step) return null;
        int here=sim.CurrentSystem.Id;
        int destination=MainStory.TargetSystem(sim,arc);
        var point=MainStory.Target(sim);
        bool jump=false;
        if (destination>=0 && destination!=here)
        {
            point=null;
            var path=Route.Plan(sim,destination);
            if (path is {Count:>0})
            {
                point=sim.CurrentSystem.Gates.FirstOrDefault(g=>g.ToSystem==path[0] && !GateClosure.Blocks(sim,g))?.Position;
                jump=point.HasValue;
            }
        }
        return new(step.Id,arc.Step+1,story.Steps.Count,destination<0?here:destination,point,jump);
    }
}
