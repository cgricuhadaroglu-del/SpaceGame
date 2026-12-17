using System.Runtime.CompilerServices;
using Godot;
using Uzay.Sim;
using Uzay.Sim.Combat;
using Uzay.Sim.Data;
using Uzay.Sim.Flight;
using Uzay.Sim.World;
using Cell = System.Numerics.Vector2;

namespace SpaceNext;

public static partial class Hooks
{
    // Range fixture only. Submit rounds to the same queue as live guns, leaving
    // collision, shield loss, plate HP, cell separation and events to the sim.
    [UnsafeAccessor(UnsafeAccessorKind.Method, Name = "AddProjectile")]
    static extern void LaunchTestRound(Simulation sim, Projectile round);

    static void PilotSalvo(Simulation sim, Ship ship)
    {
        Roster.Active(sim,ship);
        bool melt=Args().Contains("--pilot-melt");
        // Optional test-flight loadout. Keep the original opening volley,
        // collision path and shield depletion, then alternate real gun types.
        var catalog = Args().Contains("--pilot-signatures")
            ? sim.Catalog ?? Uzay.Game.Session.Data?.Catalog ?? throw new InvalidDataException("Missing salvo catalog")
            : null;
        var owner = Doors.For(ship.Design).Owner;
        long start = sim.Clock.Tick;
        const int approach = 20;
        // Times in seconds of half-speed footage. Opposing flanks are exposed
        // to simultaneous hits. The last wave opens a gap on one flank only.
        (int time, int x, int y, float load)[] shots =
        [
            (2,14,4,20), (2,14,8,20),  // energy to drain the shield
            (4,14,4,7.7f), (4,14,8,7.7f),
            (6,13,4,9), (6,15,8,9),
            (8,14,4,11.6f), (8,14,8,11.6f),
            (10,15,4,8), (10,13,8,8),
            (12,14,4,14.2f), (12,14,8,14.2f),
            (14,13,4,10), (14,15,8,10),
            (16,14,4,21)
        ];
        foreach(var shot in shots)
        {
            int part = owner[shot.x,shot.y];
            if(part < 0 || ship.Design.Parts[part].Def.Id != "armor_plate")
                throw new InvalidDataException($"Missing Poyraz plate at {shot.x},{shot.y}");
        }

        int launched = 0, checkedHits = 0;
        int At(int seconds) => seconds * SimClock.TicksPerSecond / 2;
        void Step(long tick)
        {
            if(ship.Destroyed || sim.PlayerShip != ship) { sim.Stepped -= Step; return; }
            long elapsed = tick-start;
            while(launched < shots.Length && elapsed >= At(shots[launched].time)-approach)
            {
                var (time,x,y,load) = shots[launched++];
                var outward = new Cell(.6f, y < 6 ? -.8f : .8f);
                var target = ship.Position + ship.Design.CellToLocal(new Cell(x+.5f,y+.5f));
                var muzzle = target + outward*8;
                var type = time==2 || (melt && y==4) ? DamageType.Energy : DamageType.Kinetic;
                string id = type == DamageType.Energy ? "laser" : "cannon";
                PartDef? gun = null;
                if (catalog != null && time > 2)
                {
                    id = (time % 6, y < 6) switch
                    {
                        (4, true) => "laser", (4, false) => "cannon",
                        (0, true) => "cannon_t3", (0, false) => "missile_rack",
                        (_, true) => "ion_cannon", _ => "turret_plasma"
                    };
                    gun = catalog.Parts[id];
                    type = gun.DamageType;
                }
                // Calibrated test loads, independent of frame rate. Avoid a
                // critical roll by matching the hull's own (0..2) size class.
                LaunchTestRound(sim,new Projectile {
                    Faction=1, Size=Gunnery.TargetSize(ship), Type=type,
                    WeaponId=id, Gun=gun, Rail=gun?.HasTag("rail") == true,
                    Plasma=gun?.HasTag("plasma") == true, Ion=gun?.HasTag("ion") == true,
                    Missile=gun?.HasTag("missile") == true,
                    Damage=load / sim.Combat.DamageScale,
                    Position=muzzle, PrevPosition=muzzle, Velocity=-outward*22.5f,
                    Life=1, Life0=1
                });
            }
            while(checkedHits < shots.Length && elapsed >= At(shots[checkedHits].time)+2)
            {
                var shot = shots[checkedHits++];
                int i = owner[shot.x,shot.y];
                var lost = ship.Cells is {} cells ? cells.D.Count-cells.Alive : 0;
                GD.Print($"SALVO t={shot.time} tick={tick} cell={shot.x},{shot.y} part={i} " +
                         $"hp={ship.PartHp[i]:0.0}/{ship.Design.Parts[i].Def.Hp} shield={ship.Shield:0.0} lost={lost}");
            }
            if(elapsed < At(21))return;
            sim.Stepped -= Step;
            // Exercise the same repair/reset path as a shipyard. This fixture
            // is not a player command and never runs in a career session.
            ship.RepairAll();
            bool intact = ship.Cells == null && shots.All(s => {
                int i=owner[s.x,s.y];
                return ship.PartHp[i] == ship.Design.Parts[i].Def.Hp;
            });
            GD.Print($"SALVO t=21 tick={tick} restored={intact} shield={ship.Shield:0.0}");
        }
        sim.Stepped += Step;
    }
}
