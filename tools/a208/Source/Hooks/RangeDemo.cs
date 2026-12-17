using Godot;
using Uzay.Sim;
using Uzay.Sim.Combat;
using Uzay.Sim.Flight;
using Uzay.Sim.Ships;
using Uzay.Sim.World;
using Cell = System.Numerics.Vector2;

namespace SpaceNext;

public static partial class Hooks
{
    // Opt-in range for the recording world. Neither the guns' cooldowns nor
    // their buffers are scripted. Normal crew dispatch services both batteries.
    static void PilotRange(Simulation sim,Ship ship,ShipDesign targetModel,bool report)
    {
        sim.Clock.Speed=.5;
        Roster.Active(sim,ship);
        Cell anchor=ship.Position;
        Cell at=anchor+new Cell(33,0);
        var target=sim.Spawn(targetModel,at,MathF.PI,1);
        ship.Control=default;
        ship.Control.TargetId=target.Id;
        long start=sim.Clock.Tick, frame=-1;
        int cursor=0, shells=0, energy=0;
        int deliveries=ship.Deliveries;
        void Step(long tick)
        {
            if(ship.Destroyed || sim.PlayerShip!=ship || target.Destroyed)
            {
                ship.Control.Fire=false;
                ship.Control.TargetId=null;
                sim.Stepped-=Step;
                return;
            }
            target.Teleport(at,MathF.PI);
            target.Velocity=default;
            target.AngularVelocity=0;
            // One short burst every two simulation seconds. Leave a quiet
            // interval between bursts to see the carriage return and reload.
            long elapsed=tick-start;
            long phase=elapsed%(2*SimClock.TicksPerSecond);
            ship.Control.Fire=phase>=SimClock.TicksPerSecond/2 && phase<SimClock.TicksPerSecond*4/3;
            if(!report)return;
            // Events span all simulation steps of this Update. Consume each once.
            if(frame!=sim.Clock.Tick){frame=sim.Clock.Tick;cursor=0;}
            while(cursor<sim.Events.Count)
            {
                var e=sim.Events[cursor++];
                if(e.Kind!=CombatEventKind.Fired || e.ShipId!=ship.Id)continue;
                if(e.WeaponId=="cannon")shells++;
                if(e.WeaponId=="laser")energy++;
                GD.Print($"[Range] tick={elapsed} weapon={e.WeaponId} part={e.PartIndex}");
            }
            if(phase==0)GD.Print($"[Range] tick={elapsed} cannons={shells} lasers={energy} deliveries={ship.Deliveries-deliveries}");
        }
        sim.Stepped+=Step;
    }
}
