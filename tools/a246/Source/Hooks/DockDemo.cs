using Godot;
using Uzay.Sim;
using Uzay.Sim.Combat;
using Uzay.Sim.Flight;
using Uzay.Sim.World;

namespace SpaceNext;

public static partial class Hooks
{
    // Recording world only. Load the hold and place real orders. The crew
    // must collect and deliver every shipment before the machine can start.
    static void PilotFactory(Simulation sim,Ship ship)
    {
        Roster.Active(sim,ship);
        sim.Clock.Speed=1;
        int last=Manufacturing.Recipes.Count-1;
        foreach(int index in Args().Contains("--case-press") ? new[]{last,last} : new[]{0,3,0,3})
        {
            var recipe=Manufacturing.Recipes[index];
            foreach(var (good,n) in recipe.Inputs)ship.AddCargo(good,n);
            if(!Manufacturing.Enqueue(sim.Mech,recipe))
                throw new InvalidOperationException("Unable to queue "+recipe.Output);
        }
        long start=sim.Clock.Tick;
        int remaining=sim.Mech.WorkOrders.Count;
        void Step(long tick)
        {
            if(ship.Destroyed || sim.PlayerShip!=ship){sim.Stepped-=Step;return;}
            if(remaining==sim.Mech.WorkOrders.Count)return;
            remaining=sim.Mech.WorkOrders.Count;
            GD.Print($"[Factory] tick={tick-start} remaining={remaining} alloy={ship.CargoOf("alloy")} electronics={ship.CargoOf("electronics")} cases={ship.CargoOf(Uzay.Sim.World.Ordnance.Case)}");
            if(remaining==0)sim.Stepped-=Step;
        }
        sim.Stepped+=Step;
    }

    // Release each outer engine pod, then the inner stern assembly. Only
    // the severed cells are scripted. Connectivity, spin and drift belong to
    // HullDamage, exactly as when these same cells are lost in combat.
    static void PilotBreak(Simulation sim,Ship ship)
    {
        Roster.Active(sim,ship);
        sim.Clock.Speed=.5;
        long start=sim.Clock.Tick;
        void Step(long tick)
        {
            if(ship.Destroyed || sim.PlayerShip!=ship){sim.Stepped-=Step;return;}
            long elapsed=tick-start;
            int previous=sim.Chunks.Count;
            if(elapsed==SimClock.TicksPerSecond || elapsed==3*SimClock.TicksPerSecond)
            {
                int y=elapsed==SimClock.TicksPerSecond?1:10;
                HullDamage.DestroyCell(sim,ship,2,y);
                HullDamage.DestroyCell(sim,ship,2,y+1);
            }
            else if(elapsed==5*SimClock.TicksPerSecond)
            {
                for(int y=0;y<ship.Design.Hull.Height;y++)HullDamage.DestroyCell(sim,ship,4,y);
                sim.Stepped-=Step;
            }
            else return;
            int detached=sim.Chunks.Skip(previous).Sum(chunk=>chunk.Cells.Length);
            GD.Print($"[Break] tick={elapsed} chunks={sim.Chunks.Count} detached={detached} alive={ship.Cells?.Alive}");
        }
        sim.Stepped+=Step;
    }
}
