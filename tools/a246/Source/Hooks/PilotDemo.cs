using Godot;
using System.Globalization;
using Uzay.Game;
using Uzay.Sim.AI;
using Uzay.Sim;
using Uzay.Sim.Data;
using Uzay.Sim.Flight;
using Uzay.Sim.Ships;
using Uzay.Sim.World;
using Cell = System.Numerics.Vector2;

namespace SpaceNext;

public static partial class Hooks
{
    [System.Runtime.CompilerServices.UnsafeAccessor(System.Runtime.CompilerServices.UnsafeAccessorKind.Field,Name="_autoStage")]
    static extern ref int PilotStage(Main main);
    static bool pilotCover;
    // Only invoked in the opt-in autopilot recording world. Read the shipped
    // blueprint so edits to the deck, hatches, equipment and livery carry over.
    static void PilotDemo(Main main)
    {
        if (Session.Data is not { } data || Session.Sim is not { PlayerShip: { } previous } sim)
            throw new InvalidOperationException("Poyraz recording needs an active world");
        var fleet = GameCatalog.Parse<Blueprint[]>(File.ReadAllText(Path.Combine(gridRoot, "fleet.json")));
        const string choose="--pilot-ship=";
        var selected=Args().FirstOrDefault(a=>a.StartsWith(choose,StringComparison.Ordinal))?[choose.Length..]??"poyraz";
        var plan = fleet.Single(p => p.Id == "deck_"+selected);
        var loadout = Args().FirstOrDefault(a=>a.StartsWith("--armory=",StringComparison.Ordinal))?[9..];
        if (loadout != null)
        {
            if (selected!="poyraz" || !Args().Contains("--pilot-range") ||
                loadout is not ("mixed" or "standard"))
                throw new ArgumentException("Use --armory=mixed or --armory=standard with --pilot-range");
            // All replacements use the original 2x1 footprints and real loaders.
            // Keep the campaign blueprint untouched and validate the clone below.
            if (loadout=="mixed")
                plan=plan with { Parts=plan.Parts.Select(p=>p.Part switch
                {
                    "laser" => p with { Part=p.Y<6 ? "cannon_t3" : "missile_rack" },
                    "cannon" when p.Y<6 => p with { Part="gatling" },
                    _ => p
                }).ToList() };
        }
        var built = ShipBuilder.Build(plan, data.Catalog, data.Build);
        if (!built.IsValid || built.Design == null)
            throw new InvalidDataException(plan.Id + ": " + string.Join(", ", built.Issues));

        pilotCover=Args().Contains("--pilot-exterior");
        bool battle = Args().Contains("--pilot-battle");
        bool salvo = Args().Contains("--pilot-salvo");
        bool range = Args().Contains("--pilot-range");
        bool machines = Args().Contains("--pilot-machines");
        bool factory = Args().Contains("--pilot-factory");
        bool split = Args().Contains("--pilot-break");
        var drills = Args().Where(a => a is "--pilot-shield" or "--pilot-fire" or "--pilot-doom").ToArray();
        if (drills.Length > 1 || drills.Length == 1 && (selected != "poyraz" || battle || salvo || range ||
            machines || factory || split || Args().Contains("--pilot-run") || Args().Contains("--pilot-tour")))
            throw new ArgumentException("Use one battle drill with a stationary Poyraz");
        var deckModes = Args().Where(DeckDemo.IsDrill).ToArray();
        if (deckModes.Length > 1 || deckModes.Length == 1 && (drills.Length != 0 || selected != "poyraz" ||
            pilotCover || battle || salvo || range || machines || factory || split || Args().Contains("--pilot-run") ||
            Args().Contains("--pilot-tour") || Args().Contains("--pilot-melt")))
            throw new ArgumentException("Choose a single deck drill with stationary Poyraz in interior view");
        var drill = drills.SingleOrDefault();
        if (drill is "--pilot-shield" or "--pilot-doom") pilotCover = true;
        if(machines && (selected!="poyraz" || battle || salvo || range || split || Args().Contains("--pilot-run") || Args().Contains("--pilot-tour")))
            throw new ArgumentException("--pilot-machines requires a stationary Poyraz");
        if((factory || split) && (factory && split || selected!=(factory?"cinder":"poyraz") ||
            battle || salvo || range || Args().Contains("--pilot-run") || Args().Contains("--pilot-tour")))
            throw new ArgumentException("Use --pilot-factory with stationary cinder or --pilot-break with stationary poyraz");
        if(range && (selected!="poyraz" || battle || salvo || Args().Contains("--pilot-run") || Args().Contains("--pilot-tour")))
            throw new ArgumentException("--pilot-range requires a stationary Poyraz with the range camera");
        if(salvo && (selected!="poyraz" || battle || Args().Contains("--pilot-run")))
            throw new ArgumentException("--pilot-salvo requires the stationary Poyraz test flight");
        const string option = "--pilot-distance=";
        float zoom = 0;
        if (Args().FirstOrDefault(a => a.StartsWith(option, StringComparison.Ordinal)) is { } arg &&
            (!float.TryParse(arg[option.Length..], NumberStyles.Float, CultureInfo.InvariantCulture, out zoom) ||
             !float.IsFinite(zoom) || zoom <= 0))
            throw new ArgumentException("Expected a positive camera zoom, e.g. --pilot-distance=.78");

        sim.PiratesEnabled = sim.TrafficEnabled = sim.EventsEnabled = false;
        sim.Mech.PatrolTimer = -1;
        var origin = previous.Position + new Cell(0, -400);
        var ship = sim.ReplacePlayerShip(built.Design);
        ship.Teleport(origin, 0);
        bool circuit=!battle && Args().Contains("--pilot-run");
        HoldSupplyView(main) = !battle && !circuit && !range;
        var timer = new Godot.Timer { WaitTime = 1d / 60, Autostart = true };
        Ship? testCruiser = null;
        DeckDemo? deck = null;
        if (deckModes.Length != 0)
        {
            PilotStage(main) = 99;
            deck = new DeckDemo(sim, ship, deckModes[0], Args().Contains("--perf-log") ? s => GD.Print(s) : null);
        }
        else if (drill != null)
        {
            PilotStage(main) = 99;
            if (drill == "--pilot-fire") PilotFire(sim, ship);
            else if (drill == "--pilot-shield") PilotShield(sim, ship);
            else
            {
                var cruiser = data.Blueprints.Single(x => x.Id == "korsan_cruiser");
                var design = ShipBuilder.Build(cruiser, data.Catalog, data.Build).Design
                    ?? throw new InvalidDataException(cruiser.Id);
                testCruiser = PilotDoom(sim, ship, design);
            }
        }
        else if (battle)
        {
            // Leave Main.Autopilot, weapons, damage, stores and crew orders live.
            Ship lead;
            const string vs="--pilot-opponent=";
            var opponent=Args().FirstOrDefault(a=>a.StartsWith(vs,StringComparison.Ordinal))?[vs.Length..];
            if(opponent==null)
            {
                lead=sim.SpawnPirateAt(origin+new Cell(31,-4),MathF.PI)
                    ?? throw new InvalidDataException("Missing pirate design");
                sim.SpawnPirateAt(origin+new Cell(43,10),MathF.PI);
            }
            else
            {
                if(!RaiderPlans.Contains(opponent))throw new InvalidDataException(opponent);
                var bp=data.Blueprints.Single(x=>x.Id==opponent);
                var enemy=ShipBuilder.Build(bp,data.Catalog,data.Build).Design
                    ?? throw new InvalidDataException(opponent);
                float distance=Math.Max(27,enemy.Radius+ship.Design.Radius+6);
                lead=sim.Spawn(enemy,origin+new Cell(distance,-4),MathF.PI,1,
                    opponent==sim.Economy.PirateNest?AiKind.Nest:AiKind.Pirate);
                GD.Print($"OPPONENT {lead.Design.Blueprint.Id} cells={lead.Design.Hull.Width}x{lead.Design.Hull.Height}");
            }
            ship.CurrentTargetId = lead.Id;
            ship.Control.TargetId = lead.Id;
        }
        else if(machines)
        {
            PilotStage(main)=99;
            Roster.Active(sim,ship);
            sim.Clock.Speed=1;
        }
        else if(factory)PilotFactory(sim,ship);
        else if(split)PilotBreak(sim,ship);
        else if(range)
        {
            // Yield pilot input to the fixed-step range controller.
            PilotStage(main)=99;
            var bp=data.Blueprints.Single(x=>x.Id=="korsan_battleship");
            var target=ShipBuilder.Build(bp,data.Catalog,data.Build).Design
                ?? throw new InvalidDataException(bp.Id);
            PilotRange(sim,ship,target,Args().Contains("--perf-log"));
        }
        else if(circuit)
        {
            // The stock pilot yields the controls at stage 99. Keep physics,
            // power consumption, spool time, cooling and emissions running.
            PilotStage(main)=99;
            Roster.Active(sim,ship);
        }
        else
        {
            sim.Clock.Speed = .5;
            if(salvo)PilotSalvo(sim,ship);
            else if(selected=="poyraz")PilotSupply(sim,ship,timer);
            else Roster.Active(sim,ship);
        }

        // Hull coordinates are relative to the center of mass, which need not
        // be the visual center. Include the rotated footprint of each ship.
        static Rect2 Bounds(Ship s)
        {
            var hull = s.Design.Hull;
            var local = s.Design.CellToLocal(new Cell(hull.Width * .5f, hull.Height * .5f));
            var center = Units.ToPixels(s.Position) + Units.ToPixels(local).Rotated(s.Angle);
            var axis = Vector2.FromAngle(s.Angle).Abs();
            var span = (axis * hull.Width + new Vector2(axis.Y, axis.X) * hull.Height) * Units.PixelsPerUnit;
            return new Rect2(center - span * .5f, span);
        }

        var lens=Args().FirstOrDefault(a=>a.StartsWith("--battery=",StringComparison.Ordinal))?[10..];
        bool tour=Args().Contains("--pilot-tour")&&!battle&&!circuit;
        double start=sim.Clock.SimSeconds;
        void Follow(bool initial)
        {
            if(circuit)
            {
                float t=(float)(sim.Clock.SimSeconds-start);
                ship.Control.Thrust=Mathf.SmoothStep(.7f,2.6f,t)-Mathf.SmoothStep(6,7.8f,t)
                    +.86f*(Mathf.SmoothStep(10,11.7f,t)-Mathf.SmoothStep(14.5f,16,t));
                ship.Control.TargetAngle=Mathf.Tau*Mathf.SmoothStep(2.3f,16.8f,t);
            }
            else if(!battle)
            {
                // Hold the inspection ship at its mooring even if the autopilot turns to a marker.
                ship.AngularVelocity=0;
                ship.Velocity=default;
                ship.Teleport(origin,0);
            }
            var frame = Bounds(ship);
            if (battle)
            {
                var enemy = ship.CurrentTargetId is int id ? sim.FindShip(id) : null;
                if (enemy == null || enemy.Destroyed || enemy.Disabled)
                {
                    enemy = sim.Ships.Where(s => s.Faction != ship.Faction && !s.Destroyed && !s.Disabled)
                        .MinBy(s => System.Numerics.Vector2.DistanceSquared(ship.Position, s.Position));
                    ship.Control.TargetId = enemy?.Id;
                }
                if (enemy != null) frame = frame.Merge(Bounds(enemy));
            }
            var viewport = main.GetViewportRect().Size;
            float fit = Mathf.Min(viewport.X / frame.Size.X, viewport.Y / frame.Size.Y);
            float goal = zoom > 0 ? zoom : fit * (battle ? .78f : .90f);
            var center = frame.GetCenter();
            if (deck != null)
            {
                center = Units.ToPixels(origin + ship.Design.CellToLocal(deck.Center));
                if (zoom <= 0) goal = Mathf.Min(viewport.X * 9/16,viewport.Y)/(deck.Height * Units.PixelsPerUnit);
            }
            else if (drill == "--pilot-shield")
            {
                float radius = (ship.Design.Radius - ship.Design.Stats.CenterOfMass.Length()) * Units.PixelsPerUnit + 6;
                if (zoom <= 0) goal = Mathf.Min(viewport.X, viewport.Y) * .427f / radius;
            }
            else if (drill == "--pilot-fire")
            {
                center = Units.ToPixels(origin + ship.Design.CellToLocal(new Cell(6.9f, 6.1f)));
                if (zoom <= 0) goal = Mathf.Min(viewport.X / 12.1f, viewport.Y / 6.8f) / Units.PixelsPerUnit;
            }
            else if (testCruiser != null)
            {
                // Follow the fragments after the bridge fails, even after the
                // doomed vessel has been removed from the active ship list.
                center = Bounds(testCruiser).GetCenter();
                float elapsed = (float)(sim.Clock.SimSeconds - start) * 2;
                float height = 16.5f + 10 * Mathf.SmoothStep(4, 18, elapsed);
                if (zoom <= 0) goal = Mathf.Min(viewport.X * 9 / 16, viewport.Y) / (height * Units.PixelsPerUnit);
            }
            else if(machines)
            {
                center=Units.ToPixels(origin+ship.Design.CellToLocal(new Cell(5.45f,4.6f)));
                if(zoom<=0)goal=Mathf.Min(viewport.X/15f,viewport.Y/8.45f)/Units.PixelsPerUnit;
            }
            else if(factory)
            {
                center=Units.ToPixels(origin+ship.Design.CellToLocal(new Cell(7,3)));
                if(zoom<=0)goal=Mathf.Min(viewport.X/13.2f,viewport.Y/7.5f)/Units.PixelsPerUnit;
            }
            else if(split)
            {
                // Gradually open the frame as the stern sections coast away.
                float elapsed=2f*(float)(sim.Clock.SimSeconds-start);
                float reach=Mathf.SmoothStep(1,21,elapsed);
                center=Units.ToPixels(origin+ship.Design.CellToLocal(new Cell(7.3f-reach*3,6.5f)));
                float h=15.5f+reach*7;
                if(zoom<=0)goal=Mathf.Min(viewport.X/(h*16/9),viewport.Y/h)/Units.PixelsPerUnit;
            }
            else if(range)
            {
                // Hold the upper battery, paired lasers and space in front of
                // their muzzles. The point is in hull cells, not mass coordinates.
                float t=2f*(float)(sim.Clock.SimSeconds-start);
                float k=Mathf.SmoothStep(.1f,5.5f,t);
                var (cell,span)=lens switch
                {
                    "bow" => (new Cell(18.8f+.7f*k,6.5f),4.55f-.68f*k),
                    "port" => (new Cell(11.65f+.45f*k,2.60f),3.65f-.6f*k),
                    "trace" => (new Cell(18+18*k,6.2f),9.8f),
                    _ => (new Cell(15.5f,4.85f),7.5f)
                };
                center=Units.ToPixels(origin+ship.Design.CellToLocal(cell));
                if(zoom<=0)goal=Mathf.Min(viewport.X*9/16,viewport.Y)/(span*Units.PixelsPerUnit);
            }
            else if(tour)
            {
                // Camera-only tracking, measured in game time at half speed.
                float t=(float)(sim.Clock.SimSeconds-start)*2;
                float ease=Mathf.SmoothStep(2,8,t)-Mathf.SmoothStep(24,30,t);
                goal*=1f+.86f*ease;
                if(salvo)
                {
                    // Both impact rows and their neighbours stay inside the frame.
                    center+=Vector2.Right*(4.55f*Units.PixelsPerUnit*ease);
                }
                else
                {
                    float reach=ship.Design.Hull.Width*.19f;
                    float x=Mathf.Lerp(-reach,reach,Mathf.SmoothStep(9,21,t));
                    center+=new Vector2(x,-Mathf.Min(1.15f,ship.Design.Hull.Height*.10f))*Units.PixelsPerUnit*ease;
                }
            }
            if(circuit && !initial)
            {
                goal = Mathf.Lerp(SupplyZoom(main),goal,.18f);
            }
            if (battle && !initial && SupplyCamera(main) is { } last)
            {
                center = last.Lerp(center, .16f);
                goal = Mathf.Lerp(SupplyZoom(main), goal, .10f);
            }
            SupplyCamera(main) = center;
            SupplyZoom(main) = goal;
        }

        Follow(true);
        GD.Print($"PILOT ship={ship.Id} plan={plan.Id} battle={battle} zoom={SupplyZoom(main):0.00}");
        timer.Timeout += () =>
        {
            if (sim.PlayerShip != ship || ship.Destroyed) { timer.QueueFree(); return; }
            Follow(false);
        };
        main.AddChild(timer);
    }

    static void PilotSupply(Simulation sim, Ship ship, Godot.Timer timer)
    {
        var parts = ship.Design.Parts;
        var guns = Enumerable.Range(0, parts.Count)
            .Where(i => parts[i].Def.Id is "cannon" or "laser")
            .OrderBy(i => parts[i].Def.Id, StringComparer.Ordinal)
            .ThenBy(i => parts[i].CY).ToArray();
        if (guns.Length != 4 || guns.Count(i => parts[i].Def.Id == "laser") != 2)
            throw new InvalidDataException("Poyraz needs two cannons and two lasers");
        if (!Roster.Active(sim, ship) || ship.Agents is not { Count: >= 4 } crew)
            throw new InvalidDataException("Poyraz needs four active couriers");

        foreach (var member in sim.Mech.Roster) Roster.SetOrders(sim, member.Id, new CrewOrders(0, 0, 0));
        var supply = Logistics.State(ship);
        var seen = new bool[guns.Length];
        var deliveries = new int[guns.Length];
        for (int i = 0; i < guns.Length; ++i)
        {
            int gun = guns[i];
            int depot = CrewDispatch.FindSource(ship.Design, gun, ship);
            if (depot < 0) throw new InvalidDataException($"No connected supply source for gun {gun}");
            var order = new CrewOrders(3, 0, 0).From(parts[depot]).Assign(parts[gun]);
            Roster.SetOrders(sim, crew[i].Member, order);
            supply.Buffer[gun] = 1;
        }

        // Only create demand. The normal roster must travel, collect the load,
        // consume actual depot inventory and replenish each weapon buffer.
        double nextReport = sim.Clock.SimSeconds + 5;
        bool firstCycle = true;
        timer.Timeout += () =>
        {
            if (sim.PlayerShip != ship || ship.Destroyed) return;
            foreach (var agent in crew)
            {
                if (agent.Task != 2) continue;
                int i = Array.IndexOf(guns, agent.Part);
                if (i >= 0 && agent.Carry == CrewDispatch.LoadKind(parts[agent.Part].Def)) seen[i] = true;
            }
            for (int i = 0; i < guns.Length; ++i)
            {
                int gun = guns[i];
                if (supply.Buffer[gun] < Logistics.BufferShots - .5f) continue;
                if (!seen[i]) throw new InvalidDataException($"No matching carried load for gun {gun}");
                deliveries[i]++;
                seen[i] = false;
                supply.Buffer[gun] = 1;
            }
            bool complete = firstCycle && deliveries.All(n => n > 0);
            if (!complete && sim.Clock.SimSeconds < nextReport) return;
            if (complete) firstCycle = false;
            nextReport = sim.Clock.SimSeconds + 5;
            GD.Print($"PILOT supply total={ship.Deliveries} shells={deliveries[0]},{deliveries[1]} " +
                     $"energy={deliveries[2]},{deliveries[3]} allServed={!firstCycle}");
        };
    }
}
