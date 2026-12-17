using System.Runtime.CompilerServices;
using Godot;
using Uzay.Game;
using Uzay.Sim;
using Uzay.Sim.World;

namespace SpaceNext;

public static partial class Hooks
{
    // The simulation owns hit radii and positions. Sprite margins affect only the image.
    static Vector2 WorldPoint(System.Numerics.Vector2 p) => new(p.X * DecorUnit, p.Y * DecorUnit);
    static float WorldSeconds(Simulation sim) =>
        (float)(sim.Clock.SimSeconds + sim.Clock.Alpha * SimClock.StepSeconds);

    static void WorldSprite(WorldDecor world, string sheet, int slot, Vector2 p, float half,
                            float angle = 0f, Color? color = null)
    {
        if (half <= 0 || OutsideDecor(world, p, half * 1.42f, half * 1.42f)) return;
        if (angle == 0f)
        {
            Place(world, sheet, slot, new Rect2(p.X - half, p.Y - half, half * 2, half * 2), color);
            return;
        }
        world.DrawSetTransform(p, angle, Vector2.One);
        Place(world, sheet, slot, new Rect2(-half, -half, half * 2, half * 2), color);
        world.DrawSetTransform(Vector2.Zero, 0f, Vector2.One);
    }

    // Keep the game's exact font, camera scaling, text outlines and visibility checks.
    [UnsafeAccessor(UnsafeAccessorKind.Method, Name = "WorldLabel")]
    static extern void WorldCaption(WorldDecor world, Vector2 p, string text, Color color, int size = 22);

    public static bool WorldRock(WorldDecor world, Asteroid rock, float radius, Vector2 center, Color ore)
    {
        float span = rock.Radius * DecorUnit;
        if (!OutsideDecor(world, center, span, span) && Session.Sim is {} sim)
            MiningArt.Rock(world, sim, rock, center, gentle || Settings.VfxScale < .45f);
        return true;
    }

    public static void WorldGas(WorldDecor world, Asteroid a, Simulation sim)
    {
        if (!OutsideCloud(world, a))
            MiningArt.Gas(world, sim, a, Color.FromString(sim.Good(a.Good).Color, Colors.White));
    }

    static int PortSlot(string? style) => style switch
    {
        "mavi" or "yolcu" => 1, "korsan" => 2, "orun" or "filiz" => 3,
        "kul" or "kor" or "gri" => 4, "orgu" => 5, _ => 0
    };

    public static void WorldPort(WorldDecor world, Station station, Simulation sim)
    {
        if (OutsideStation(world, station)) return;
        var c = WorldPoint(station.Position);
        float r = station.Def.Radius * DecorUnit;
        void Port(string type, int rank, Rect2 area, Color ink, int frame)
        {
            var icon=GridTexture("station_"+type);
            if(icon==Panel197('#')) icon=GridTexture("station_trade");
            if(frame>0)world.DrawTextureRect(GridTexture(frame switch{1=>"outrigger",2=>"orbital",_=>"garden"}),area,false,ink);
            if(rank>=2) world.DrawTextureRect(GridTexture("dock"),area,false,ink);
            if(rank>=3) world.DrawTextureRect(GridTexture("dock"),area,false,ink,true);
            world.DrawTextureRect(icon,area,false,ink);
            if(rank>=4) world.DrawTextureRect(GridTexture("hub"),area,false,ink);
        }
        if (WorldDecor.DemoStationGrid > 0)
        {
            if (station != sim.Stations.FirstOrDefault()) return;
            // The preview must not modify live station levels or faction overrides.
            for (int row = 0; row < WorldDecor.GridStyles.Length; row++)
            for (int col = 0; col < WorldDecor.GridKinds.Length; col++)
            {
                var at = c+new Vector2(col,row)*(r*WorldDecor.GridStep);
                Port(WorldDecor.GridKinds[col],1+row%4,Square196(at,r*3.16f),Colors.White,row%4);
                CivicPort.Draw(world,at,r*1.58f,WorldDecor.GridStyles[row],WorldSeconds(sim),true,WorldDecor.GridKinds[col]);
            }
            return;
        }

        string? style = WorldDecor.DemoStationStyle ?? (WorldDecor.StationArtKind(station) == "alien"
            ? "orun" : sim.Galaxy.Faction(sim.CurrentSystem.Owner).ArtStyle);
        bool dock = world.HighlightStation == station.Id;
        int level = Mathf.Clamp(station.Level, 1, 4);
        uint seed = 23;
        foreach (char ch in station.Id) seed = unchecked(seed * 37 + ch);
        float half = station.Grid.Span(r, level) * .5f;
        string kind = PortType(station);
        var tint = dock ? new Color(.83f,1.15f,.95f) : PortSlot(style) switch
        {
            1 => new Color("80caff"), 2 => new Color("ff8d73"), 3 => new Color("97efaf"),
            4 => new Color("ffc482"), 5 => new Color("c0a4ff"), _ => Colors.White
        };
        Port(kind,level,Square196(c,half*2),Colors.White.Lerp(tint,.32f),(int)((seed+(uint)sim.CurrentSystem.Id)%4));

        CivicPort.Draw(world,c,half,style ?? "kehribar",WorldSeconds(sim),gentle || Settings.VfxScale < .45f,kind);
        if (world.ZoomTier <= 1 && !OutsideDecor(world, c, 3.6f * r, 3.6f * r))
        {
            PortTraffic(world, c, r, sim.Clock.SimSeconds + sim.Clock.Alpha * SimClock.StepSeconds, station);
        }

        // The docking threshold is fixed even as the visible port changes with level.
        if (dock || world.ZoomTier <= 1)
            Boundary(world, c, r, dock ? new Color(.5f, 1f, .6f, .88f)
                : new Color(1, 1, 1, .15f));
        string label = WorldDecor.DemoStationStyle is { } culture && WorldDecor.DemoStationKind == SignaturePort(culture)
            ? L("CIVIC_"+culture.ToUpperInvariant())
            : WorldDecor.DemoStationKind is { } demo && demo != station.Grid.Kind
            ? TranslationServer.Translate("STATION_ARCH_" + demo.ToUpperInvariant()).ToString().Replace("{0}", "").Trim()
            : WorldDecor.StationName(station);
        if (station.Level > 1) label += "  " + new string('◆', station.Level - 1);
        // The close drydock camera can put a partial station name on a frame edge.
        if (WorldDecor.DemoStationKind != null && Args().Contains("--autopilot") &&
            Args().Contains("--shipyard") && Args().Contains("--clean")) return;
        WorldCaption(world, c + Vector2.Up * (half + 12), label,
                     dock ? new Color(.6f, 1, .7f) : new Color(1, .92f, .8f));
    }

    public static void WorldGate(WorldDecor world, Gate gate, Simulation sim, Dictionary<string, float> spins)
    {
        if (OutsideGate(world, gate, sim)) return;
        var c = WorldPoint(gate.Position);
        float r = sim.Galaxy.Def.GateRadius * DecorUnit;
        // SyncGateClock continues during the jump while the simulation is paused.
        var (label, light) = StarGates.Flight(world, gate, sim, c, r, spins.GetValueOrDefault(gate.Id));
        WorldCaption(world, c + Vector2.Up * (r * 1.72f + 10), label, light);
    }

    public static void WorldStarName(WorldDecor world, Vector2 anchor, string text, Color color, int size)
    {
        if (Session.Sim is {} sim)
        {
            var sys = sim.CurrentSystem;
            float radius = (sim.Galaxy.Def.StarTypes.FirstOrDefault(t => t.Id == sys.StarType)?.Size ?? 26) * DecorUnit;
            anchor = WorldPoint(sys.StarPosition) + Vector2.Up * (radius * 1.36f + 15);
        }
        WorldCaption(world, anchor, text, color, size);
    }

    public static void WorldCelestials(WorldDecor world, StarSystem system, Simulation sim)
    {
        var starDef = sim.Galaxy.Def.StarTypes.FirstOrDefault(t => t.Id == system.StarType);
        float starRadius = (starDef?.Size ?? 26) * DecorUnit;
        var star = WorldPoint(system.StarPosition);
        float seconds = WorldSeconds(sim);
        if (system.Id==sim.CurrentSystem.Id && CampaignGuide.Read(sim) is {Point:{} route} guide)
        {
            var targetPoint=WorldPoint(route);
            var badge=targetPoint+Vector2.Up*DecorUnit*(guide.Jump?15f:5f);
            Mount197(world,"pr_mission_pin",Square196(badge,DecorUnit*4),0,Colors.White);
            WorldCaption(world,badge+Vector2.Up*DecorUnit*3,L("MS_GUIDE")+"  ·  "+Objective(guide),gold,17);
        }
        if(sim.MainStory.Echo is {Active:true,Pinned:true} echo && EchoLog.Destination(sim)==system.Id&&!echo.Returning)
        {
            var target=EchoLog.Point(sim);
            var signal=WorldPoint(target);
            var span=EchoLog.Radius*DecorUnit;
            if(!OutsideDecor(world,signal,span,span))
            {
                Mount197(world,"echo",Square196(signal,2*span),seconds*.12f,
                    sim.PlayerShip is {Destroyed:false} ship&&System.Numerics.Vector2.DistanceSquared(ship.Position,target)<=EchoLog.Radius*EchoLog.Radius?mint:gold);
                WorldCaption(world,signal+Vector2.Up*(span+18),L(EchoLog.Key(echo)),gold,17);
            }
        }
        if (sim.CurrentSystem.Id==system.Id && !LastWatch.Returning(LastWatch.Phase(sim))
            && LastWatch.Target(sim) is {} point244)
        {
            var marker = WorldPoint(point244);
            var radius244 = LastWatch.Radius * DecorUnit;
            if (!OutsideDecor(world,marker,radius244,radius244))
            {
                var stage = LastWatch.Phase(sim);
                bool dock = LastWatch.Detour(stage);
                bool secure = LastWatch.InRange(sim) && (!dock || LastWatch.Stable(sim));
                var ink = secure ? mint : gold;
                // Scale only the hardware. The outer range ring still spans exactly 24 metres.
                float span = radius244 * (dock ? .41f : stage == LastWatch.Stage.Relay ? 1f : .72f);
                Mount197(world,"pr_beacon_trace",Square196(marker,2*radius244),seconds*.19f,ink);
                if (dock)
                {
                    float distance = sim.PlayerShip is {} player ?
                        System.Numerics.Vector2.Distance(player.Position,point244) : 100;
                    float deploy = 1 - Mathf.SmoothStep(LastWatch.Radius,2*LastWatch.Radius,distance);
                    float arm = span * .57f;
                    float light = Settings.Bloom && Settings.ScreenShake && Settings.VfxQuality > 0 ?
                        .62f + .36f * Mathf.Cos(seconds * 4) : .52f;
                    for (int sign = -1; sign <= 1; sign += 2)
                    {
                        var axis = Vector2.Right * sign;
                        var hub = marker + axis * span * (.32f + .31f * deploy);
                        Mount197(world,"pr_watch_wing",Square196(hub,arm),sign < 0 ? Mathf.Pi : 0,Colors.White);
                        Mount197(world,"pr_watch_ping",Square196(hub + axis * arm * .3125f,arm),
                            0,new Color(ink, light));
                    }
                }
                Mount197(world,WatchIcon(stage),Square196(marker,span),0,Colors.White);
                WorldCaption(world,marker + Vector2.Up*(radius244+18),L(LastWatch.Instruction(LastWatch.Phase(sim))),gold,17);
            }
        }
        foreach(var z in system.Weather)
        {
            bool solar=z.Kind=="solar";
            var point=WorldPoint(z.Center);
            float radius=z.Radius*DecorUnit;
            if(OutsideDecor(world,point,radius,radius))continue;
            var ink=solar?gold:new Color("92d6ff");
            if (!solar) NebulaArt.Fog(world,point,radius,system.Id,seconds);
            Boundary(world,point,radius,new Color(ink,solar?.55f:.42f));
            WorldCaption(world,point+Vector2.Down*(radius+15),L(solar?"SOLAR":"FOG"),ink,19);
        }
        if (!OutsideDecor(world, star, starRadius * 1.7f, starRadius * 1.7f))
            StellarArt.Draw(world, star, starRadius, system.StarType,
                Color.FromString(starDef?.Color ?? "#ffd76a", Colors.White).Lightened(.45f), seconds,
                gentle || Settings.VfxScale < .45f, Settings.VfxScale < .3f);
        PlanetScene.Draw(world,system,sim.Galaxy.Seed,star,DecorUnit,
            sim.Clock.SimSeconds + sim.Clock.Alpha * SimClock.StepSeconds, gentle || Settings.VfxScale < .45f);
    }

    public static void WorldNebula(WorldDecor world, Nebula nebula, Simulation sim)
    {
        if (OutsideNebula(world, nebula)) return;
        var c = WorldPoint(nebula.Center);
        float r = nebula.Radius * DecorUnit;
        bool ion = nebula.Kind == "ion";
        var tint = ion ? new Color(.45f, .76f, 1f) : new Color(1f, .72f, .42f);
        NebulaArt.Draw(world, c, r, ion, WorldSeconds(sim), sim.CurrentSystem.Id,
            gentle || Settings.VfxScale < .45f, Settings.VfxScale < .3f);
        Boundary(world, c, r, new Color(tint, .52f));
        WorldCaption(world, c + Vector2.Up * (r + 14f), TranslationServer.Translate(ion ? "NEBULA_ION" : "NEBULA_DUST"),
                     tint.Lightened(.3f), 20);
    }

    public static void WorldHazard(WorldDecor world, Hazard hazard, Simulation sim)
    {
        if (OutsideHazard(world, hazard)) return;
        var c = WorldPoint(hazard.Center);
        float r = hazard.Radius * DecorUnit;
        bool rad = hazard.Kind == "radiation";
        var tint = rad ? new Color(.78f, .95f, .25f) : new Color(.7f, .45f, 1);
        float angle = rad ? WorldSeconds(sim) * .04f : (float)(sim.Clock.Tick * SimClock.StepSeconds * Hazards.StormTurn);
        WorldSprite(world, rad ? "fx" : "world", rad ? 7 : 11, c, r * 1.15f, angle, new Color(tint, .55f));
        Boundary(world, c, r, new Color(tint, .5f));
        WorldCaption(world, c + Vector2.Up * (r + 12f),
                     TranslationServer.Translate(rad ? "HAZARD_RADIATION" : "HAZARD_STORM"), tint.Lightened(.3f), 20);
    }

    public static void WorldHulk(WorldDecor world, string hull, string style, Vector2 c, float r,
                                 float angle, uint seed, float age, float alpha, bool glowRing, int pieces,
                                 float spreadMul, float heatMul)
    {
        if (OutsideDecor(world, c, r * 1.8f, r * 1.8f)) return;
        Wreckage.Hull(world, c, r, angle, seed, age, alpha, style, pieces > 2, spreadMul, Soften(heatMul));
    }

    public static void WorldSalvage(WorldDecor world, Wreck w, Simulation sim)
    {
        if (OutsideWreck(world, w)) return;
        var c = WorldPoint(w.Position);
        float t = WorldSeconds(sim);
        string good = w.Cargo.Count == 0 ? "" : w.Cargo.Keys.First();
        if (w.Fragment)
        {
            float fade = Mathf.Clamp(w.Life * .125f, .25f, 1f);
            var ink=new Color(Colors.White,fade);
            if (MiningArt.Mineral(good))
                c = MiningArt.Fragment(world, sim, w, good, gentle || Settings.VfxScale < .45f);
            else Mount197(world,good=="alloy"?"armor_block":"crate",Square196(c,1.7f*DecorUnit),w.Id+t*.35f,ink);
            if(good!="" && world.ZoomTier<=1)
                WorldCaption(world,c+Vector2.Up*DecorUnit*1.35f,Good200(good)+$" ×{w.Total:0.##}",ink,15);
            return;
        }
        float r = Wreckage.SalvageHull(world, w, Soften(1f));
        if (good.Length == 0) return;
        var p = c + Vector2.Up * (r * 1.5f + 18f - Mathf.Sin(t * 2f + w.Id) * 3f);
        if (ShipArt.Icon("goods_" + good) is {} icon)
            world.DrawTextureRect(icon, new Rect2(p.X - 13, p.Y - 13, 26, 26), false);
        else WorldSprite(world, "world", 10, p, 16f);
    }

    public static void WorldRescue(WorldDecor world, RescueBeacon b, Simulation sim)
    {
        if (OutsideBeacon(world, b)) return;
        var c = WorldPoint(b.Position);
        float blink = .88f + .12f * Mathf.Sin(WorldSeconds(sim) * 3f);
        WorldSprite(world, "world", 12, c, 2.5f * DecorUnit, 0, new Color(blink, 1f, blink));
        WorldCaption(world, c + Vector2.Up * (3f * DecorUnit),
                     string.Format(TranslationServer.Translate("WORLD_BEACON"), b.Officers.Count, b.Crew),
                     new Color(.6f, 1f, .7f), 20);
    }

    public static void WorldTrader(WorldDecor world, Simulation sim)
    {
        if (sim.Mech.Merchant is not {} m || m.System != sim.CurrentSystem.Id || m.Sold >= 2) return;
        var c = new Vector2(m.X, m.Y) * DecorUnit;
        WorldSprite(world, "world", 8, c, 42f, .07f * Mathf.Sin(WorldSeconds(sim) * .34f));
        WorldCaption(world, c + Vector2.Up * 46f, TranslationServer.Translate("MERCHANT_LABEL"),
                     new Color(1f, .85f, .45f), 14);
    }

    public static void WorldPods(WorldDecor world, Simulation sim)
    {
        float t = WorldSeconds(sim);
        foreach (var pod in sim.Mech.Castaways)
        {
            if (pod.Done || pod.System != sim.CurrentSystem.Id) continue;
            var c = new Vector2(pod.X, pod.Y) * DecorUnit;
            WorldSprite(world, "world", 9, c, 25f, .15f * Mathf.Sin(t * .43f), new Color(.95f, 1f + .16f * Mathf.Sin(t * 4), 1f));
            WorldCaption(world, c + Vector2.Up * 31f, TranslationServer.Translate("CASTAWAY_LABEL"),
                         new Color(.6f, 1f, .65f), 14);
        }
    }

    public static void WorldAbandoned(WorldDecor world, Simulation sim)
    {
        float t = WorldSeconds(sim);
        foreach (var d in Derelicts.Here(sim))
        {
            if (d.Done || Fleet.FindDesign(sim, d.Design) is not {} design) continue;
            var c = new Vector2(d.X, d.Y) * DecorUnit;
            float r = design.Radius * DecorUnit;
            if (OutsideDecor(world, c, r * 1.8f + 128, r * 1.8f + 128)) continue;
            Wreckage.Hull(world, c, r, d.Angle + t * .01f, (uint)(d.X * 13 + d.Y * 7),
                          999f, 1f, null, true, .12f, 0f);
            WorldCaption(world, c + Vector2.Up * (r * 1.2f + 8),
                TranslationServer.Translate("DERELICT_LABEL") + ": " + TranslationServer.Translate(design.Blueprint.NameKey),
                new Color(.75f, .8f, .9f), 14);
        }
    }

    public static void WorldRifts(WorldDecor world, Simulation sim)
    {
        float t = WorldSeconds(sim);
        foreach (var a in Anomalies.Here(sim))
        {
            var c = new Vector2(a.X, a.Y) * DecorUnit;
            float r = Anomalies.Radius * DecorUnit;
            var tint = a.Kind switch
            {
                "gravity" => new Color(.75f, .5f, 1f), "wormhole" => new Color(1f, .45f, .85f),
                "ion_storm" => new Color(.4f, .85f, 1f), _ => new Color(.6f, 1f, .7f)
            };
            WorldSprite(world, "world", 11, c, 1.1f * r, t * .22f, new Color(tint, a.Scanned ? .25f : 1f));
            if (!a.Scanned)
                WorldCaption(world, c + Vector2.Up * (r + 8),
                             TranslationServer.Translate("ANOMALY_" + a.Kind.ToUpperInvariant()), tint, 14);
        }
    }

    public static void WorldUnique(WorldDecor world, Simulation sim)
    {
        float t = WorldSeconds(sim);
        foreach (var u in Uniques.Here(sim))
        {
            var c = new Vector2(u.X, u.Y) * DecorUnit;
            float r = Uniques.Reach * DecorUnit;
            var pink = new Color(1f, .45f, .85f);
            WorldSprite(world, "world", 11, c, r, -.18f * t, pink);
            WorldSprite(world, "world", 14, c, r * .42f, .2f * t);
            WorldCaption(world, c + Vector2.Up * (r + 16),
                         TranslationServer.Translate("UNIQUE_" + u.Id.ToUpperInvariant()), pink, 24);
        }
    }

    public static void WorldMega(WorldDecor world, StarSystem system, Simulation sim)
    {
        if (system.Mega is not ("broken_ring" or "sun_cage")) return;
        var c = WorldPoint(system.MegaPosition);
        bool cage = system.Mega == "sun_cage";
        float r = (cage ? 58f : 120f) * DecorUnit;
        var color = cage ? new Color(1f, .74f, .32f) : new Color(.76f, .72f, .7f);
        WorldSprite(world, "world", 6, c, r * 1.18f, WorldSeconds(sim) * (cage ? .03f : .004f),
                    new Color(color, cage ? .6f : .72f));
        WorldCaption(world, c + Vector2.Up * (r * 1.1f + 10f * DecorUnit),
                     TranslationServer.Translate(cage ? "MEGA_SUN_CAGE" : "MEGA_BROKEN_RING"), color, 24);
    }

    // Existing DrawLoreSites owns discovery, reading, storyline visibility and progress.
    public static void WorldInscription(WorldDecor world, Vector2 c, float r, int count, int seed,
                                        Color color, float angle) =>
        WorldSprite(world, "glow", 12, c, r, angle, color);

    public static void WorldRuin(WorldDecor world, Vector2 c, int id, bool unread, float t)
    {
        var color = unread ? new Color(.45f, .95f, 1) : new Color(.7f, .66f, .63f);
        WorldSprite(world, "world", 14, c, 12.8f * DecorUnit, id * .37f,
                    unread ? Colors.White : color);
        WorldCaption(world, c + Vector2.Up * (14.3f * DecorUnit), TranslationServer.Translate("WORLD_RUIN"), color, 20);
    }

    public static void WorldSilentGate(WorldDecor world, Vector2 c, bool awake, float t)
    {
        var color = awake ? new Color(.45f, .95f, 1) : new Color(.75f, .7f, .65f);
        StarGates.Silent(world, c, 56f * DecorUnit, awake, t);
        WorldCaption(world, c + Vector2.Up * (30f * DecorUnit), TranslationServer.Translate("MEGA_SILENT_GATE"), color, 24);
    }

    public static void WorldAsh(WorldDecor world, Vector2 c, bool fresh, float t) =>
        WorldSprite(world, "fx", 7, c, 12f * DecorUnit, .07f * t,
                    new Color(1f, .43f, .6f, fresh ? .7f + .25f * Mathf.Sin(t * 2.5f) : .35f));
}
