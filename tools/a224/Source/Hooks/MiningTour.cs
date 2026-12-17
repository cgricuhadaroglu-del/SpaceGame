using Godot;
using Uzay.Game;
using Uzay.Sim.Data;
using Uzay.Sim.Flight;
using Uzay.Sim.Ships;
using Uzay.Sim.World;
using WorldVector = System.Numerics.Vector2;

namespace SpaceNext;

public static partial class Hooks
{
    // Select a real deposit on the edge of a belt. Leave room for the barge
    // and its approach to the fragment without displacing neighbouring rocks.
    static (StarSystem system, Asteroid rock, WorldVector start, float yaw)? MineSite(
        Galaxy galaxy, ShipDesign design, string good, bool finish)
    {
        (StarSystem, Asteroid, WorldVector, float)? best = null;
        float score = float.NegativeInfinity;
        int laser = Enumerable.Range(0, design.Parts.Count).First(i => design.Parts[i].Def.Category == PartCategory.MiningLaser);
        var emitter = design.PartCenterLocal(laser);
        // A void-shard belt can be completely covered by a fog bank.
        bool rare = good == "void_shard";
        float[] turns = [0, -.25f, .25f, MathF.PI, .65f, -.65f, MathF.PI + .5f, MathF.PI - .5f];
        foreach (var sys in galaxy.Systems)
        foreach (var rock in sys.Asteroids)
        {
            if (rock.Good != good || rock.Amount <= 0) continue;
            if (sys.Weather.Any(w => (!rare || w.Kind != "fog") && WorldVector.Distance(w.Center, rock.Position) < w.Radius + 25)) continue;
            if (sys.Hazard is {} hazard && WorldVector.Distance(hazard.Center, rock.Position) < hazard.Radius + 25) continue;
            if (sys.NestAlive && WorldVector.Distance(sys.NestPosition, rock.Position) < 100) continue;
            if (sys.Nebula is {} cloud && WorldVector.Distance(cloud.Center, rock.Position) < cloud.Radius + 25) continue;
            float baseYaw = good switch { "copper_ore" => .18f, "ice" => -.25f, "crystal" => .09f, _ => -.12f };
            foreach (float turn in turns)
            {
                float yaw = baseYaw + turn;
                var start = rock.Position - FlightModel.Rotate(WorldVector.UnitX, yaw) * (rock.Radius + 10);
                var muzzle = start + FlightModel.Rotate(emitter, yaw);
                // If the rock runs out during a multi-tick frame, there must
                // be no second target in range of the same held mining input.
                float reach = finish ? design.Parts[laser].Def.Range :
                    WorldVector.Distance(muzzle, rock.Position) - rock.Radius + .25f;
                float clearance = 14;
                foreach (var other in sys.Asteroids)
                {
                    if (other == rock) continue;
                    if (WorldVector.Distance(other.Position, muzzle) - other.Radius <= reach ||
                        WorldVector.Distance(other.Position, start) - other.Radius < design.Radius + 1)
                    {
                        clearance = 0;
                        break;
                    }
                    clearance = Math.Min(clearance, WorldVector.Distance(other.Position, rock.Position) - other.Radius);
                    clearance = Math.Min(clearance, WorldVector.Distance(other.Position, start) - other.Radius);
                    clearance = Math.Min(clearance, WorldVector.Distance(other.Position, WorldVector.Lerp(start, rock.Position, .5f)) - other.Radius);
                }
                if (clearance < (rare ? 3 : 7)) continue;
                float value = clearance - sys.Danger * .4f + (finish ? -rock.StartAmount : 4 * rock.Radius)
                    - (turn == 0 ? 0 : 1 + Math.Abs(turn));
                if (value <= score) continue;
                score = value;
                best = (sys, rock, start, yaw);
            }
        }
        return best;
    }

    // Only in the --autopilot --mine-tour test world. Mine, release the
    // controls for a moment, then fly under thrust into normal salvage range.
    static void MiningTour(Main main)
    {
        if (Session.Data is not {} data || Session.Sim is not { PlayerShip: not null } sim) return;
        var args = Args();
        const string choice = "--ore-kind=";
        var good = args.FirstOrDefault(a => a.StartsWith(choice, StringComparison.Ordinal))?[choice.Length..] ?? "iron_ore";
        bool close = args.Contains("--mine-close"), finish = args.Contains("--mine-break");
        bool collect = args.Contains("--mine-collect") && !finish, log = args.Contains("--perf-log");
        var plan = data.Blueprints.Single(bp => bp.Id == "mining_barge");
        var design = ShipBuilder.Build(plan, data.Catalog, data.Build).Design ?? throw new InvalidDataException(plan.Id);
        if (MineSite(sim.Galaxy, design, good, finish) is not {} site)
        {
            GD.PushWarning($"[MiningTour] No accessible {good} in seed {sim.Galaxy.Seed}");
            return;
        }
        var (sys, rock, start, yaw) = site;
        // Bypass the trading autopilot, while keeping the usual simulation,
        // pause and input routing for automated flights.
        PilotStage(main) = 99;
        HoldSupplyView(main) = false;
        sim.PiratesEnabled = sim.TrafficEnabled = sim.EventsEnabled = false;
        sim.Mech.PatrolTimer = -1;
        sim.DebugEnterSystem(sys.Id, start);
        var ship = sim.ReplacePlayerShip(design);
        ship.Teleport(start, yaw);
        sim.CrewTotal = Crew.Needed(ship);
        if (finish) rock.Amount = Math.Min(rock.Amount, 4.45f);
        if (args.Contains("--clean"))
            foreach (var panel in main.GetChildren().OfType<QuestTracker>()) panel.Visible = false;

        float initial = rock.Amount, epoch = WorldSeconds(sim);
        float initialCargo = ship.CargoUsed;
        float release = float.PositiveInfinity;
        int nextId = sim.NextWreckId;
        int last = -1;
        Wreck? fragment = null;
        bool recovered = false;
        var timer = new Godot.Timer { WaitTime = 1d / 60, Autostart = true };
        void Frame()
        {
            if (sim != Session.Sim || ship != sim.PlayerShip || ship.Destroyed || sim.CurrentSystem != sys)
            {
                SupplyCamera(main) = null;
                timer.QueueFree();
                return;
            }
            float t = WorldSeconds(sim) - epoch;
            if (fragment == null && sys.Wrecks.FirstOrDefault(w => w.Fragment && w.Id >= nextId) is {} piece)
            {
                fragment = piece;
                release = t;
                if (log) GD.Print($"[MiningTour] fragment t={t:F2} id={piece.Id} pos={piece.Position} units={piece.Total:F2}");
            }
            ship.Control.Mine = t >= .35f && rock.Amount > 0 && !(collect && fragment != null);
            if (collect && fragment != null && t >= release + 1.2f)
            {
                FlyToFragment(ship, fragment.Position);
                if (!recovered && fragment.Total < .001f && ship.CargoUsed - initialCargo > initial - rock.Amount + .1f)
                {
                    recovered = true;
                    if (log) GD.Print($"[MiningTour] pickup t={t:F2} bonus={ship.CargoUsed - initialCargo - (initial - rock.Amount):F2}");
                }
            }
            var view = main.GetViewportRect().Size;
            var aim = WorldVector.Lerp(start, rock.Position, .42f);
            float height = 18.8f - 3.7f * Mathf.SmoothStep(-.3f, 8.5f, t);
            if (close)
            {
                aim = rock.Position - FlightModel.Rotate(WorldVector.UnitX, yaw) * rock.Radius * .29f;
                height = rock.Radius * (3.08f - .62f * Mathf.SmoothStep(-.3f, 9, t));
                if (finish) height *= 1 - .55f * Mathf.SmoothStep(.2f, 6.4f, t);
            }
            if (collect && fragment != null)
            {
                float pan = Mathf.SmoothStep(0, 1.5f, t - release);
                var center = WorldVector.Lerp(ship.Position, fragment.Position, .44f);
                aim = WorldVector.Lerp(aim, center, pan);
                height = Mathf.Lerp(height, Math.Max(15, MathF.Abs(ship.Position.Y - fragment.Position.Y) + 11), pan);
            }
            SupplyCamera(main) = WorldPoint(aim);
            SupplyZoom(main) = Math.Min(view.Y, view.X * 9 / 16) / (height * DecorUnit);
            if (log && last != (int)(t * 2))
            {
                last = (int)(t * 2);
                GD.Print($"[MiningTour] t={t:F2} target={ship.MiningTargetId} pos={ship.Position} mined={initial-rock.Amount:F2} remaining={rock.Amount:F2} cargo={ship.CargoUsed:F2} spawned={sim.FragmentsSpawned} recovered={recovered}");
            }
        }
        GD.Print($"[MiningTour] system={sys.Name} ore={good} id={rock.Id} rock={rock.Position} start={start} radius={rock.Radius:F2}");
        Frame();
        timer.Timeout += Frame;
        main.AddChild(timer);
    }

    static void FlyToFragment(Ship ship, WorldVector target)
    {
        var delta = target - ship.Position;
        float distance = delta.Length();
        var desired = distance > .01f ? delta / distance * Math.Clamp((distance - ship.Design.Radius - 1f) * 1.55f, 0, 5) : WorldVector.Zero;
        var error = FlightModel.Rotate(desired - ship.Velocity, -ship.Angle);
        ship.Control.TargetAngle = MathF.Atan2(delta.Y, delta.X);
        ship.Control.Thrust = Math.Clamp(error.X * .52f, -1, 1);
        ship.Control.Strafe = Math.Clamp(error.Y * .52f, -1, 1);
    }
}
