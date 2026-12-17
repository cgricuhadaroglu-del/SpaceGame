using Godot;
using Uzay.Sim;
using Uzay.Sim.Combat;
using Uzay.Sim.Data;
using Uzay.Sim.Flight;
using Uzay.Sim.Ships;
using Uzay.Sim.World;
using Cell = System.Numerics.Vector2;

namespace SpaceNext;

public static partial class Hooks
{
    // These three drills run in the opt-in recording world at half speed.
    // Schedule by simulation tick. Camera redraws never cause additional hits.
    static void BattleDrill(Simulation sim, Ship player, int seconds, Action<int> at)
    {
        sim.Clock.Speed = .5;
        Roster.Active(sim, player);
        player.Control = default;
        long start = sim.Clock.Tick;
        void Step(long tick)
        {
            long elapsed = tick - start;
            if (player.Destroyed || sim.PlayerShip != player || elapsed > seconds * SimClock.TicksPerSecond / 2)
            {
                sim.Stepped -= Step;
                return;
            }
            at((int)elapsed);
        }
        sim.Stepped += Step;
    }

    static void PilotShield(Simulation sim, Ship ship)
    {
        const int second = SimClock.TicksPerSecond / 2;
        const int approach = 20;
        bool broken = false, restored = false;
        BattleDrill(sim, ship, 18, tick =>
        {
            int arrival = tick + approach;
            if (arrival is 2 * second or 4 * second or 6 * second)
            {
                bool port = arrival != 4 * second;
                float load = arrival == 2 * second ? 6 : port ? 26.5f : 8;
                var outward = new Cell(.6f, port ? -.8f : .8f);
                var target = ship.Position + ship.Design.CellToLocal(new Cell(14.5f, port ? 4.5f : 8.5f));
                var muzzle = target + outward * 8;
                LaunchTestRound(sim, new Projectile {
                    Faction = 1, Size = Gunnery.TargetSize(ship), Type = DamageType.Energy,
                    WeaponId = "laser", Damage = load / sim.Combat.DamageScale,
                    Position = muzzle, PrevPosition = muzzle, Velocity = -outward * 22.5f,
                    Life = 1, Life0 = 1
                });
            }
            if (!broken && ship.Shield <= 0)
            {
                GD.Print($"[ShieldDrill] collapse tick={tick}");
                broken = true;
            }
            if (broken && !restored && ship.Shield > 0)
            {
                GD.Print($"[ShieldDrill] recharge tick={tick}");
                restored = true;
            }
        });
    }

    static void PilotFire(Simulation sim, Ship ship)
    {
        const int second = SimClock.TicksPerSecond / 2;
        var crew = Logistics.State(ship);
        var parts = ship.Design.Parts;
        var owner = Doors.For(ship.Design).Owner;
        int nozzleTicks = 0;
        // Stage local equipment failures. Actual navigation, time on site,
        // fire spread, repair speed and suppression belong to the normal crew.
        void Ignite(int tick, int x, int y, float damage)
        {
            int i = owner[x,y];
            if (i < 0 || !ship.IsPartAlive(i)) throw new InvalidDataException($"Missing Poyraz room {x},{y}");
            var at = ship.Position + ship.Design.PartCenterLocal(i);
            ship.Shield = 0;
            CombatModel.ApplyHit(sim, ship, at, i, parts[i].Def.Hp * damage, DamageType.Energy, "laser");
            crew.Fire[i] = DamageControl.FireWork;
            ship.FireStarted = true;
            GD.Print($"[FireDrill] tick={tick} room={parts[i].Def.Id} part={i} hp={ship.PartHp[i]:F1}");
        }
        BattleDrill(sim, ship, 23, tick =>
        {
            if (tick == 2 * second) Ignite(tick, 7, 7, .47f);
            if (tick == 5 * second) Ignite(tick, 3, 4, .47f);
            if (tick == 9 * second) Ignite(tick, 7, 4, .56f);
            if (ship.Agents != null)
                foreach (var a in ship.Agents)
                    if (a.Task == 3 && a.Path == null && a.Wait > 0 && a.Part >= 0 && crew.Fire[a.Part] > 0)
                        nozzleTicks++;
            if (tick % (2 * second) == 0)
                GD.Print($"[FireDrill] tick={tick} active={crew.Fire.Count(x => x > 0)} out={ship.FiresOut} spray={nozzleTicks}");
        });
    }

    static Ship PilotDoom(Simulation sim, Ship ship, ShipDesign design)
    {
        const int second = SimClock.TicksPerSecond / 2;
        var at = ship.Position + new Cell(55,0);
        var enemy = sim.Spawn(design, at, 0, 1);
        var parts = design.Parts;
        int magazine = Enumerable.Range(0, parts.Count).Single(i => parts[i].Def.Id == "missile_magazine");
        int[] reactors = Enumerable.Range(0, parts.Count).Where(i => parts[i].Def.Category == PartCategory.Reactor)
            .OrderBy(i => parts[i].CX).ToArray();
        if (reactors.Length != 2) throw new InvalidDataException("Expected the twin-reactor pirate cruiser");

        void Strike(int tick, int i)
        {
            var center = enemy.Position + design.PartCenterLocal(i);
            CombatModel.ApplyHit(sim, enemy, center, i, enemy.PartHp[i] + 1, DamageType.Kinetic, "cannon");
            GD.Print($"[DoomDrill] tick={tick} room={parts[i].Def.Id} part={i} alive={enemy.IsPartAlive(i)}");
        }
        BattleDrill(sim, ship, 16, tick =>
        {
            if (enemy.Destroyed) return;
            enemy.AngularVelocity = 0;
            enemy.Velocity = default;
            enemy.Teleport(at, 0);
            if (tick == second)
                CombatModel.ApplyHit(sim, enemy, at, -1, enemy.Shield / sim.Combat.ShieldVsEnergy, DamageType.Energy, "laser");
            if (tick == 2 * second) Strike(tick, magazine);
            if (tick == 5 * second) Strike(tick, reactors[0]);
            if (tick == 8 * second)
            {
                // Three connecting cells support the whole upper battery.
                for (int x = 10; x <= 12; x++) HullDamage.DestroyCell(sim, enemy, x, 4);
                GD.Print($"[DoomDrill] tick={tick} detached={sim.Chunks.Count}");
            }
            if (tick == 11 * second) Strike(tick, reactors[1]);
            if (tick == 14 * second)
            {
                var d = DesignCells.For(design);
                for (int i = 0; i < d.Core.Length; i++)
                    if (d.Core[i]) HullDamage.DestroyCell(sim, enemy, i % d.W, i / d.W);
                HullDamage.Fate(sim, enemy);
                GD.Print($"[DoomDrill] tick={tick} destroyed={enemy.Destroyed} chunks={sim.Chunks.Count}");
            }
        });
        return enemy;
    }
}
