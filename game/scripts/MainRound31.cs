using System.Collections.Generic;
using System.Linq;
using Godot;
using Uzay.Sim;
using Uzay.Sim.AI;
using Uzay.Sim.Flight;
using Uzay.Sim.World;
using NVec = System.Numerics.Vector2;

namespace Uzay.Game;

/// <summary>
/// 31-35. tur arayüzü (görev 727-826): korsan kampları ve görülecek yerler, yakındakiler listesi, füze kilidi ve stok,
/// ateş modları, kondansatör, tayfa paneli, uzay öğeleri (kara delik, pulsar, kuyruklu yıldız, çift yıldız, kuşak),
/// kopan gövde parçaları, amiral çağrısı, yeniden kurma ve ayırıcı.
/// </summary>
public partial class Main
{
    private World31Layer _world31 = null!;
    private Hud31Layer _hud31 = null!;
    private VBoxContainer _nearbyBox = null!;
    private PanelContainer _nearbyPanel = null!;
    private CrewPanel _crewPanel = null!;
    private double _nearbyTimer;
    private NVec? _nav;
    private string _navKind = "";
    private float _lockWarnCd, _pulseWarnCd, _horizonCd;
    private PanelContainer _hailCard = null!;
    private Label _hailText = null!;
    private Button _hailPay = null!;
    private bool _pausedBeforeHail;

    internal Simulation? Sim31 => _sim;
    internal NVec? Nav31 => _nav;

    private void SetupRound31()
    {
        _world31 = new World31Layer { Main = this, ZIndex = -1 };
        AddChild(_world31);
        AddChild(new HullPieceLayer { Main = this, ZIndex = -1 });
        var hud = GetNode("Hud");
        _hud31 = new Hud31Layer { Main = this, MouseFilter = Control.MouseFilterEnum.Ignore };
        _hud31.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        hud.AddChild(_hud31);

        _nearbyPanel = new PanelContainer
        {
            AnchorLeft = 0, AnchorRight = 0, AnchorTop = 1, AnchorBottom = 1,
            // 14.12: yükseklik içeriğe göre (önceden sabit 230 px, çoğu boştu)
            OffsetLeft = 14, OffsetRight = 262, OffsetTop = -70, OffsetBottom = -70, GrowVertical = Control.GrowDirection.Begin,
        };
        _nearbyPanel.AddThemeStyleboxOverride("panel", UiTheme.HudBox(8));
        _nearbyBox = new VBoxContainer();
        _nearbyBox.AddThemeConstantOverride("separation", 2);
        _nearbyPanel.AddChild(_nearbyBox);
        hud.AddChild(_nearbyPanel);

        // kamp selamı: lider adıyla tek seçimlik kart (haraç / meydan oku / geri çekil)
        _hailCard = new PanelContainer { Visible = false, AnchorLeft = 0.5f, AnchorRight = 0.5f, AnchorTop = 0.18f, AnchorBottom = 0.18f, OffsetLeft = -250, OffsetRight = 250, GrowHorizontal = Control.GrowDirection.Both };
        var hs = new StyleBoxFlat { BgColor = new Color(0.08f, 0.05f, 0.05f, 0.94f), BorderColor = new Color(1f, 0.45f, 0.3f, 0.9f) };
        hs.SetBorderWidthAll(2); hs.SetCornerRadiusAll(8); hs.SetContentMarginAll(14);
        _hailCard.AddThemeStyleboxOverride("panel", hs);
        var hv = new VBoxContainer(); hv.AddThemeConstantOverride("separation", 10);
        _hailText = new Label { AutowrapMode = TextServer.AutowrapMode.WordSmart, CustomMinimumSize = new Vector2(470, 0) };
        hv.AddChild(_hailText);
        var hb = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center }; hb.AddThemeConstantOverride("separation", 10);
        _hailPay = new Button(); _hailPay.Pressed += () => AnswerHail(0);
        var dare = new Button { Text = Tr("CAMP_DARE"), TooltipText = Tr("CAMP_DARE_TIP") }; dare.Pressed += () => AnswerHail(1);
        var back = new Button { Text = Tr("CAMP_BACK"), TooltipText = Tr("CAMP_BACK_TIP") }; back.Pressed += () => AnswerHail(2);
        hb.AddChild(_hailPay); hb.AddChild(dare); hb.AddChild(back);
        hv.AddChild(hb); _hailCard.AddChild(hv); hud.AddChild(_hailCard);

        _crewPanel = new CrewPanel();
        AddChild(_crewPanel);

        // eylem çubuğu: yeni eylemler (tuşla aynı yol)
        AddAction("fire_mode", "ACT_FIRE_MODE", () => null);
        AddAction("missile_type", "ACT_MISSILE_TYPE", () => Player is { } p && !Missiles.HasLauncher(p) && !Uzay.Sim.World.Fleet.Members(_sim).Any(Missiles.HasLauncher) ? Tr("WHY_NO_LAUNCHER") : null);
        AddAction("rally", "ACT_RALLY", () => Uzay.Sim.World.Fleet.Count(_sim) == 0 ? Tr("WHY_NO_FLEET") : _sim.Mech.RallyCd > 0 ? string.Format(Tr("WHY_COOLDOWN"), _sim.Mech.RallyCd) : null);
        AddAction("crew", "ACT_CREW", () => null);
    }

    private void AnswerHail(int choice)
    {
        var h = _sim.Mech.CampHail;
        if (!Camps.Answer(_sim, choice)) return;
        _hailCard.Visible = false; _sim.Clock.Paused = _pausedBeforeHail;
        if (h is null) return;
        Toast(string.Format(Tr(choice == 0 ? "TOAST_CAMP_PAID" : choice == 1 ? "TOAST_CAMP_DARED" : "TOAST_CAMP_BACK"), h.Leader, h.Toll), choice != 2);
    }

    private bool HandleRound31Key(InputEventKey key)
    {
        if (_hailCard.Visible) { if (key.Keycode == Key.Escape) { AnswerHail(2); return true; } }
        if (_crewPanel.Visible && key.Keycode == Key.Escape) { _crewPanel.Visible = false; return true; }
        if (Keybinds.Is(key, "crew")) { _crewPanel.Toggle(_sim); return true; }
        if (Player is not { } p) return false;
        if (Keybinds.Is(key, "mine") && !key.Echo)
        {
            // F = etkileşim: kapıdaysan atla, limandaysan pazarı aç; yoksa (basılı tutunca) kaz
            if (_sim.PlayerGate() is { } gate) { StartJump(gate); return true; }
            if (_sim.DockedStation(p) is not null && !_trade.IsOpen) { ToggleTrade(); return true; }
            return false;
        }
        if (Keybinds.Is(key, "fire_mode"))
        {
            int group = key.ShiftPressed ? (_sim.Mech.ActiveGroup > 0 ? _sim.Mech.ActiveGroup : -1) : 0;
            int mode = FireModes.Cycle(_sim, group);
            string who = group == 0 ? Tr("FIRE_WHO_SHIP") : group < 0 ? Tr("FIRE_WHO_FLEET") : string.Format(Tr("FIRE_WHO_GROUP"), group);
            Toast(string.Format(Tr("TOAST_FIRE_MODE"), who, Tr(FireModes.Keys[mode])));
            AudioDirector.Ui("ui_click");
            return true;
        }
        if (Keybinds.Is(key, "missile_type"))
        {
            if (key.ShiftPressed)
            {
                _sim.Mech.MissileSaver = !_sim.Mech.MissileSaver;
                Toast(Tr(_sim.Mech.MissileSaver ? "TOAST_MISSILE_SAVER_ON" : "TOAST_MISSILE_SAVER_OFF"));
            }
            else
            {
                var before = (MissileType)_sim.Mech.MissileType;
                var t = Missiles.Cycle(_sim);
                Toast(t == before ? Tr("TOAST_MISSILE_ONLY_HE") : string.Format(Tr("TOAST_MISSILE_TYPE"), Tr(Missiles.TypeKeys[(int)t])));
            }
            AudioDirector.Ui("ui_click");
            return true;
        }
        if (Keybinds.Is(key, "rally"))
        {
            int n = Rally.Call(_sim);
            Toast(n > 0 ? string.Format(Tr("TOAST_RALLY"), n) : Tr(_sim.Mech.RallyCd > 0 ? "TOAST_RALLY_WAIT" : "WHY_NO_FLEET"));
            if (n > 0) AudioDirector.Ui("ui_confirm");
            return true;
        }
        if (Keybinds.Is(key, "jettison"))
        {
            int part = Jettison.Worst(p);
            if (part < 0) Toast(Tr("TOAST_JETTISON_NONE"));
            else { string name = PartNames.Name(p.Design.Parts[part].Def.Id); Jettison.Part(_sim, p, part); Toast(string.Format(Tr("TOAST_JETTISON"), name), true); }
            return true;
        }
        if (key.ShiftPressed && Keybinds.Is(key, "repair_kit"))
        {
            int need = Rebuild.KitsNeeded(p) + Uzay.Sim.World.Fleet.Members(_sim).Sum(Rebuild.KitsNeeded);
            if (need == 0) { Toast(Tr("TOAST_REBUILD_NONE")); return true; }
            if (_sim.Battle is not null) { Toast(Tr("TOAST_REBUILD_BATTLE")); return true; }
            int n = Rebuild.All(_sim, p);
            foreach (var w in Uzay.Sim.World.Fleet.Members(_sim)) n += Rebuild.All(_sim, w);
            Toast(n > 0 ? string.Format(Tr("TOAST_REBUILD"), n) : string.Format(Tr("TOAST_REBUILD_KITS"), need), n > 0);
            if (n > 0) AudioDirector.Ui("ui_confirm");
            return true;
        }
        return false;
    }

    /// <summary>Bulutta görsel kontrol: --camp-demo, --celestial-demo=tür, --missile-demo.</summary>
    private void Round31Demo()
    {
        var args = OS.GetCmdlineUserArgs();
        if (Player is not { } p) return;
        if (args.Contains("--race-lineup"))
        {
            // bulutta görsel kontrol (14.12 eleştiri 6): aynı tasarımlar her ırk stilinde yan yana, dünya duraklatılmış
            _holdStill = true;
            GetTree().CreateTimer(0.4).Timeout += () =>
            {
                if (Player is not { } lp) return;
                var ids = new[] { "heavy_frigate", "strike_destroyer", "heavy_cruiser" };
                var styles = new[] { "", "mavi", "orun", "kul", "orgu", "korsan" };
                float gapX = 20f, gapY = 17f, lineupOff = -23f;
                if (args.FirstOrDefault(a => a.StartsWith("--lineup=")) is { } la)
                {
                    // --lineup=a,b[:aralıkX:aralıkY]: istenen tasarımlar her ırk stilinde (v0.55: biçimli gövdeli gemiler)
                    var seg = la.Substring("--lineup=".Length).Split(':');
                    ids = seg[0].Split(',');
                    lineupOff = 0f; if (seg.Length > 3) styles = styles.Take(int.Parse(seg[3])).ToArray();
                    if (seg.Length > 2) { gapX = float.Parse(seg[1], System.Globalization.CultureInfo.InvariantCulture); gapY = float.Parse(seg[2], System.Globalization.CultureInfo.InvariantCulture); }
                }
                for (int si = 0; si < styles.Length; si++)
                    for (int di = 0; di < ids.Length; di++)
                        if (Design(ids[di]) is { } rd)
                        {
                            var rs = _sim.Spawn(rd, lp.Position + new NVec((si - (styles.Length - 1) / 2f) * gapX, lineupOff + (di - (ids.Length - 1) / 2f) * gapY), 0f, 0, Uzay.Sim.AI.AiKind.None);
                            rs.Style = styles[si];
                        }
                _sim.Clock.Paused = true;
            };
        }
        if (args.FirstOrDefault(a => a.StartsWith("--elder-demo=")) is { } ed)
        {
            // bulutta görsel kontrol (v0.57): kadim ırkın (ash = Kül, tally = Sayıcılar) başkent sistemi: istasyon + kendi devriyesi ve yük gemileri
            string fid = ed.Substring("--elder-demo=".Length);
            if (_sim.Galaxy.Systems.FirstOrDefault(s => s.Owner == fid && s.Stations.Count > 0) is { } es)
            {
                var est = es.Stations[0];
                _sim.DebugEnterSystem(es.Id, est.Position + new NVec(-58, 26));
                _holdStill = true; ResetViews();
                GD.Print($"[Uzay] elder-demo {fid}: sistem {es.Name}, {es.Stations.Count} istasyon ({string.Join(",", es.Stations.Select(s => s.Def.Kind))}), toplam {_sim.Galaxy.Systems.Count(s => s.Owner == fid)} sistem");
                GetTree().CreateTimer(0.4).Timeout += () =>
                {
                    if (Player is not { } ep) return;
                    string style = _sim.Galaxy.Faction(fid).ArtStyle;
                    string[] roles = { "frigate", "corvette", "hauler", "cruiser" };
                    for (int i = 0; i < roles.Length; i++)
                        if (Uzay.Sim.World.RaceKit.Ship(_sim, style, roles[i]) is { } d)
                        {
                            var s = _sim.Spawn(d, ep.Position + new NVec(-26 + (i % 2) * 44, -34 + i * 17), 0f, 0, Uzay.Sim.AI.AiKind.None);
                            s.Style = style;
                        }
                    _sim.Clock.Paused = true;
                };
            }
        }
        if (args.FirstOrDefault(a => a.StartsWith("--race-fleet=")) is { } rf)
        {
            // bulutta görsel kontrol (v0.57): altı ırkın aynı sınıftaki KENDİ gemileri yan yana. --race-fleet=corvette,frigate[:aralıkX:aralıkY]
            _holdStill = true;
            GetTree().CreateTimer(0.4).Timeout += () =>
            {
                if (Player is not { } lp) return;
                lp.Teleport(lp.Position + new NVec(0, -600), 0); lp.Velocity = NVec.Zero; // istasyondan uzak, boş uzay
                var seg = rf.Substring("--race-fleet=".Length).Split(':');
                var roles = seg[0].Split(',');
                float gx = seg.Length > 1 ? float.Parse(seg[1], System.Globalization.CultureInfo.InvariantCulture) : 22f;
                float gy = seg.Length > 2 ? float.Parse(seg[2], System.Globalization.CultureInfo.InvariantCulture) : 18f;
                var races = seg.Length > 3 ? seg[3].Split(',') : new[] { "kehribar", "mavi", "korsan", "orun", "kul", "orgu" };
                int cols = seg.Length > 4 ? int.Parse(seg[4]) : races.Length;
                for (int ri = 0; ri < races.Length; ri++)
                    for (int di = 0; di < roles.Length; di++)
                        if (Uzay.Sim.World.RaceKit.Ship(_sim, races[ri], roles[di]) is { } rd)
                        {
                            int col = ri % cols, row = ri / cols + di * ((races.Length + cols - 1) / cols);
                            int rows = roles.Length * ((races.Length + cols - 1) / cols);
                            var rs = _sim.Spawn(rd, lp.Position + new NVec((col - (cols - 1) / 2f) * gx, (row - (rows - 1) / 2f) * gy), 0f, 0, Uzay.Sim.AI.AiKind.None);
                            rs.Style = races[ri];
                        }
                _sim.Clock.Paused = true;
            };
        }
        if (args.Contains("--orgu-demo") && _sim.NpcDesigns.TryGetValue("orgu_igne", out var ig))
        {
            _sim.Mech.ResearchAll = true;
            p.Teleport(p.Position + new NVec(0, -400), 0); p.Velocity = NVec.Zero;
            int band = ++_sim.Mech.BandSerial; int n = 0, lead = 0;
            var ctr = p.Position + new NVec(46, 0);
            foreach (var hid in new[] { "orgu_cekirdek", "orgu_dugum" })
                if (_sim.NpcDesigns.TryGetValue(hid, out var hd))
                {
                    var h = _sim.Spawn(hd, ctr + new NVec(n * 26, n * 18 - 8), Mathf.Pi, 1, Uzay.Sim.AI.AiKind.Pirate);
                    h.Style = "orgu"; h.Band = band; if (lead == 0) { h.Leader = true; lead = h.Id; } n++;
                }
            for (int i = 0; i < 9; i++)
            {
                var s2 = _sim.Spawn(ig, ctr + new NVec(-14 + (i % 3) * 7, -18 + (i / 3) * 18), Mathf.Pi, 1, Uzay.Sim.AI.AiKind.Pirate);
                s2.Style = "orgu"; s2.Band = band; n++;
            }
            _sim.Mech.Bands.Add(new BandInfo(band, n, lead, false));
            foreach (var id in new[] { "heavy_cruiser", "destroyer" })
                if (_sim.ShipyardDesigns.FirstOrDefault(d => d.Blueprint.Id == id) is { } md2) Uzay.Sim.World.Fleet.Add(_sim, md2, p.Position, p.Style);
            Uzay.Sim.World.Fleet.Regroup(_sim, p.Position, 0);
            _sim.Mech.God = true;
        }
        if (args.FirstOrDefault(a => a.StartsWith("--planet-demo")) is { } pd)
        {
            string want = pd.Contains('=') ? pd[(pd.IndexOf('=') + 1)..] : "gas";
            // aylı gezegeni seç (14.12 ay görseli): bu türden en çok ayı olan, başlangıca yakın sistemlerden
            var cand = _sim.Galaxy.Systems.Take(60).SelectMany(s => s.Planets.Select((x, i) => (s, x, i))).Where(q => q.x.Type == want)
                .OrderByDescending(q => Uzay.Sim.World.Moons.For(_sim.Galaxy.Seed, q.s, q.i).Count).ThenBy(q => q.s.Id).FirstOrDefault();
            var psys = cand.s ?? _sim.CurrentSystem;
            var pl = cand.x ?? psys.Planets.First();
            var pp = psys.StarPosition + new NVec(Mathf.Cos(pl.Angle), Mathf.Sin(pl.Angle)) * pl.Orbit;
            _sim.DebugEnterSystem(psys.Id, pp + (args.Contains("--planet-side") ? new NVec(pl.Size * 1.42f + 1.5f, pl.Size * 0.25f) : args.Contains("--planet-close") ? new NVec(pl.Size * 0.2f, pl.Size * 1.15f) : new NVec(pl.Size + 22, 6))); _holdStill = true; ResetViews();
        }
        if (args.Contains("--gate-demo") && _sim.CurrentSystem.Gates.FirstOrDefault() is { } gd)
        { p.Teleport(gd.Position + new NVec(34, 8), 0); p.Velocity = NVec.Zero; _holdStill = true; }
        if (args.Contains("--star-demo")) { p.Teleport(_sim.CurrentSystem.StarPosition + new NVec(70, 30), 0); p.Velocity = NVec.Zero; _holdStill = true; }
        if (args.FirstOrDefault(a => a.StartsWith("--mood=")) is { } md0) _background.Mood = md0[7..];
        if (args.Contains("--portrait-demo"))
        {
            var layer = new CanvasLayer { Layer = 90 };
            AddChild(layer);
            var panel = new PanelContainer { Position = new Vector2(40, 40) };
            layer.AddChild(panel);
            var grid = new GridContainer { Columns = 10 };
            panel.AddChild(grid);
            for (int i = 0; i < 20; i++)
                grid.AddChild(new PortraitView { CustomMinimumSize = new Vector2(140, 160), Officer = new Officer("Subay " + i, (OfficerRole)(i % 4), 1 + i % 5, i, "human") });
            foreach (var (who, ex) in new[] { ("usta", "calm"), ("usta", "grin"), ("usta", "worried"), ("vela", "polite"), ("vela", "cold"), ("noor", "stern"), ("noor", "alarmed"), ("kuzgun", "smug"), ("kuzgun", "furious"), ("kuzgun", "laugh") })
            {
                var sp = new StoryPortrait { CustomMinimumSize = new Vector2(140, 160) };
                sp.Set(who, ex); grid.AddChild(sp);
            }
            foreach (var (who, ex) in new[] { ("tally", "calm"), ("dort_can", "bright"), ("whisper", "calm"), ("whisper", "hunger"), ("whisper", "keeper"), ("choir", "calm"), ("debt", "calm"), ("slow", "calm"), ("carrier", "calm"), ("nehir", "calm"), ("nehir", "smile"), ("nehir", "grief"), ("nehir", "cold"), ("nehir", "broken") })
            {
                var sp = new StoryPortrait { CustomMinimumSize = new Vector2(140, 160) };
                sp.Set(who, ex); grid.AddChild(sp);
            }
        }
        if (args.Contains("--camp-demo"))
        {
            _sim.Mech.ResearchAll = true;
            var sys = _sim.Galaxy.Systems.Where(s => s.Id != _sim.Galaxy.StartSystem).OrderByDescending(s => Camps.Sites(_sim, s).Count(c => !c.Roaming)).First();
            var site = Camps.Sites(_sim, sys).First(c => !c.Roaming);
            _sim.DebugEnterSystem(sys.Id, site.Pos + new NVec(62, 10));
            foreach (var id in new[] { "heavy_cruiser", "heavy_cruiser", "interceptor_mk2" })
                if (_sim.ShipyardDesigns.FirstOrDefault(d => d.Blueprint.Id == id) is { } md) Uzay.Sim.World.Fleet.Add(_sim, md, p.Position, p.Style);
            Uzay.Sim.World.Fleet.Regroup(_sim, p.Position, 0);
            _camera.StepZoom(1); _sim.Mech.God = true; _holdStill = true;
        }
        if (args.FirstOrDefault(a => a.StartsWith("--celestial-demo=")) is { } cd)
        {
            string kind = cd["--celestial-demo=".Length..];
            foreach (var sys in _sim.Galaxy.Systems)
                if (Celestials.For(_sim, sys).FirstOrDefault(c => c.Kind == kind) is { } c)
                {
                    var at = kind == "belt" ? c.Pos + new NVec(c.Radius - 30, 0) : kind == "comet" ? c.Pos : c.Pos + new NVec(kind == "blackhole" ? 95 : 70, 30);
                    _sim.DebugEnterSystem(sys.Id, at);
                    if (kind == "comet") { _sim.Update(0.02); p.Teleport(Celestials.CometPos(_sim, c) + new NVec(40, 20), 0); }
                    break;
                }
            _sim.PiratesEnabled = false; _holdStill = true; _camera.StepZoom(1); _sim.Mech.God = true;
        }
        if (args.Contains("--missile-demo"))
        {
            foreach (var t in Research.Techs) _sim.Mech.Techs.Add(t.Id);
            p.Teleport(p.Position + new NVec(0, -260), 0); p.Velocity = NVec.Zero;
            foreach (var id in new[] { "missile_frigate", "missile_frigate", "heavy_cruiser_mk2" })
                if (_sim.ShipyardDesigns.FirstOrDefault(d => d.Blueprint.Id == id) is { } md) Uzay.Sim.World.Fleet.Add(_sim, md, p.Position, p.Style);
            Uzay.Sim.World.Fleet.Regroup(_sim, p.Position, 0);
            for (int i = 0; i < 5; i++) _sim.SpawnPirateAt(p.Position + new NVec(75, i * 12 - 24), Mathf.Pi);
            _sim.Mech.God = true;
        }
    }

    private static string SightName(string kind) => TranslationServer.Translate("NEAR_" + kind.ToUpperInvariant());

    /// <summary>Adlı yer: "tür|ad" → "Sarven Geçidi" (14.12: her sistemin kendine özgü adlı yerleri).</summary>
    public static string LandmarkName(string kindName)
    {
        var a = kindName.Split('|');
        return a.Length < 2 ? kindName : string.Format(TranslationServer.Translate("LANDMARK_KIND_" + a[0].ToUpperInvariant()), a[1]);
    }

    private int _traitSys = -1;

    private void Round31Toasts()
    {
        var m = _sim.Mech;
        float dt = (float)GetProcessDeltaTime();
        if (Keybinds.LayoutReset && !_title.IsOpen) { Keybinds.LayoutReset = false; Settings.Save(); Toast(string.Format(Tr("TOAST_KEYS_RESET"), Keybinds.Label("help")), true); }
        _lockWarnCd -= dt; _pulseWarnCd -= dt; _horizonCd -= dt;
        ShipView.CrewDetail = _camera.ZoomIndex <= 1;
        _world31.QueueRedraw();
        _hud31.QueueRedraw();
        if (m.CampHail is { } hail && !_hailCard.Visible && !_autopilot)
        {
            _pausedBeforeHail = _sim.Clock.Paused; _sim.Clock.Paused = true;
            _hailText.Text = string.Format(Tr("CAMP_HAIL"), hail.Leader, hail.Ships, hail.Toll);
            _hailPay.Text = string.Format(Tr("CAMP_PAY"), hail.Toll);
            _hailPay.Disabled = _sim.Credits < hail.Toll;
            _hailPay.TooltipText = Tr(_hailPay.Disabled ? "CAMP_PAY_NO" : "CAMP_PAY_TIP");
            _hailCard.Visible = true;
        }
        else if (m.CampHail is not null && _autopilot) Camps.Answer(_sim, 2);
        if (m.LastCamp is { } camp)
        {
            m.LastCamp = null;
            var a = camp.Split('|');
            Toast(string.Format(Tr(a[2] == "1" ? "TOAST_REGION_CLEARED" : "TOAST_CAMP_CLEARED"), a[0], a[1]), true);
            AudioDirector.Ui("fanfare");
        }
        if (m.LastTactic is { } tac)
        {
            m.LastTactic = null;
            var a = tac.Split('|');
            string who = a.Length > 2 && a[2].Length > 0 ? a[2] : Tr("TACTIC_ENEMY");
            switch (a[0])
            {
                case "1": Toast(string.Format(Tr("TOAST_TACTIC_ATTACK"), who), true); break;
                case "2": Toast(string.Format(Tr("TOAST_TACTIC_HOLD"), who)); break;
                case "3": Toast(string.Format(Tr("TOAST_TACTIC_WITHDRAW"), who)); break;
                case "4":
                    string to = a.Length > 3 && int.TryParse(a[3], out int ts) && ts >= 0 ? _sim.Galaxy.Systems[ts].Name : "";
                    Toast(to.Length > 0 ? string.Format(Tr("TOAST_TACTIC_FLEE_TO"), who, a[1], to) : string.Format(Tr("TOAST_TACTIC_FLEE"), who, a[1]), true);
                    AudioDirector.Ui("ui_tick");
                    break;
                case "8": Toast(string.Format(Tr("TOAST_ESCAPED_HERE"), a[1]), true); break;
                case "9": Toast(Tr("TOAST_NET_BROKEN"), true); break;
            }
        }
        if (m.LastTacticHelp) { m.LastTacticHelp = false; Toast(Tr("TOAST_TACTIC_HELP"), true); AudioDirector.Ui("ui_error"); }
        if (_sim.CurrentSystem.Id != _traitSys)
        {
            // sistem karakteri: her girişte tek satır (aynı karakter 2 atlama içinde tekrarlamaz)
            bool first = _traitSys < 0; _traitSys = _sim.CurrentSystem.Id;
            var trait = SystemTraits.Of(_sim.Galaxy, _sim.CurrentSystem);
            if (!first && trait.Id != "plain")
                Toast(string.Format(Tr("TOAST_SYSTRAIT"), _sim.CurrentSystem.Name, Tr("SYSTRAIT_" + trait.Id.ToUpperInvariant()), Tr("SYSTRAIT_" + trait.Id.ToUpperInvariant() + "_TEXT")));
        }
        if (m.LastLandmark is { } lm)
        {
            m.LastLandmark = null;
            Toast(string.Format(Tr("TOAST_LANDMARK"), LandmarkName(lm), Tr("LANDMARK_NOTE_" + lm.Split('|')[0].ToUpperInvariant())), true);
            AudioDirector.Ui("ui_confirm");
        }
        if (m.LastAftermath is { } am)
        {
            m.LastAftermath = null;
            var a = am.Split('|');
            if (a[0] == "begin") Toast(Tr("TOAST_AFTER_BEGIN") + " " + string.Format(Tr("TOAST_AFTER_PREP"), a.Length > 1 ? a[1] : Aftermath.TideDays.ToString()), true);
            else if (a[0] == "soon") { Toast(string.Format(Tr("TOAST_AFTER_SOON"), a[1], a[2]), true); AudioDirector.Ui("ui_error"); }
            else if (a[0] == "relief") Toast(string.Format(Tr("TOAST_AFTER_RELIEF"), a[1], a[2]), true);
            else if (a[0] == "tide") Toast(string.Format(Tr("TOAST_AFTER_TIDE"), a[1]), true);
            else if (a[0] == "region") { Toast(string.Format(Tr("TOAST_AFTER_REGION"), Tr("CODEX_LORE_HOUSE_" + a[1].ToUpperInvariant()), a[2], Aftermath.PacifyDays), true); AudioDirector.Ui("ui_confirm"); }
        }
        if (m.LastSight is { } sight) { m.LastSight = null; Toast(string.Format(Tr("TOAST_SIGHT_DONE"), SightName(sight))); }
        if (m.LastRestock is { } rs) { m.LastRestock = null; var a = rs.Split('|'); Toast(string.Format(Tr("TOAST_MISSILE_RESTOCK"), a[0], a[1])); }
        if (m.LastCrewLevel is { } lv) { m.LastCrewLevel = null; var a = lv.Split('|'); Toast(string.Format(Tr("TOAST_CREW_LEVEL"), a[0], a[1])); }
        if (m.LastCrewLost is { } lost) { m.LastCrewLost = null; Toast(string.Format(Tr("TOAST_CREW_LOST"), lost), true); AudioDirector.Ui("ui_error"); }
        if (m.LastCrewJoined > 0) { Toast(string.Format(Tr("TOAST_CREW_JOINED"), m.LastCrewJoined)); m.LastCrewJoined = 0; }
        if (m.LastFab is { } fab) { m.LastFab = null; Toast(Tr("TOAST_FAB_" + fab.ToUpperInvariant())); }
        if (m.LastCelestial is { } cel)
        {
            m.LastCelestial = null;
            if (cel == "comet_harvest") Toast(Tr("TOAST_COMET"));
            else { var a = cel.Split('|'); Toast(string.Format(Tr("TOAST_CELESTIAL"), SightName(a[0]), a[1]), true); AudioDirector.Ui("ui_confirm"); }
        }
        if (m.LastPulse) { m.LastPulse = false; Toast(Tr("TOAST_PULSE")); _world31.Pulse(); AudioDirector.Ui("ui_error"); }
        if (m.HorizonWarn) { m.HorizonWarn = false; if (_horizonCd <= 0) { Toast(Tr("TOAST_HORIZON"), true); _horizonCd = 3f; } }
        float pin = Celestials.PulseIn(_sim);
        if (pin >= 0 && pin < Celestials.PulseWarn && _pulseWarnCd <= 0) { Toast(Tr("TOAST_PULSE_WARN")); _pulseWarnCd = Celestials.PulsePeriod - 1f; }
        if (Player is { } p && _lockWarnCd <= 0 && _sim.Ships.Any(s => s.Faction != 0 && s.LockId == p.Id && s.LockProgress > 0.5f && s.Missiles > 0 && !s.Destroyed))
        { Toast(Tr("TOAST_LOCK_WARN")); AudioDirector.Ui("ui_error"); _lockWarnCd = 8f; }
        _world31.TakeChunks(_sim);
        UpdateNearby();
        if (_crewPanel.Visible) _crewPanel.Refresh(_sim);
    }

    private void UpdateNearby()
    {
        _nearbyTimer -= GetProcessDeltaTime();
        bool visible = Player is not null && !_title.IsOpen && !_photo && !_menu.IsOpen && !_map.IsOpen && !_trade.IsOpen && !_codex.IsOpen && !_jump.Running && Settings.ActionBar
            && !(Sade && _sim.Battle is not null); // Sade: çatışmada yakındakiler listesi çekilir
        _nearbyPanel.Visible = visible;
        if (!visible || _nearbyTimer > 0) return;
        _nearbyTimer = 0.5;
        // 14.12: satırlar her yarım saniyede yeniden yaratılmaz, yerinde güncellenir (üzerine gelme ve ipucu kaybolmasın)
        // çocuklar: 0 başlık, 1 "yakında bir şey yok", 2.. satır düğmeleri
        if (_nearbyBox.GetChildCount() == 0)
        {
            var title = new Label { Text = Tr("NEARBY_TITLE") };
            title.AddThemeFontSizeOverride("font_size", 12);
            title.AddThemeFontOverride("font", UiTheme.Strong);
            title.AddThemeColorOverride("font_color", UiTheme.Accent);
            _nearbyBox.AddChild(title);
            var none = new Label { Text = Tr("NEARBY_NONE") };
            none.AddThemeColorOverride("font_color", new Color(0.68f, 0.66f, 0.62f));
            _nearbyBox.AddChild(none);
        }
        var items = Nearby.List(_sim, 6);
        ((Control)_nearbyBox.GetChild(1)).Visible = items.Count == 0;
        int row = 0;
        foreach (var it in items)
        {
            string name = it.Kind == "landmark" ? LandmarkName(it.Name) : SightName(it.Kind) + (it.Count > 1 ? $" ({it.Count})" : "");
            Button b;
            if (row + 2 < _nearbyBox.GetChildCount()) b = (Button)_nearbyBox.GetChild(row + 2);
            else
            {
                b = new Button { Alignment = HorizontalAlignment.Left, FocusMode = Control.FocusModeEnum.None, Flat = true };
                b.AddThemeFontSizeOverride("font_size", 14);
                var hov = UiTheme.Box(new Color(1, 1, 1, 0.07f), 4, null, 0, 6, 2);
                b.AddThemeStyleboxOverride("hover", hov); b.AddThemeStyleboxOverride("pressed", hov);
                b.AddThemeStyleboxOverride("normal", UiTheme.Box(Colors.Transparent, 4, null, 0, 6, 2));
                var me = b;
                me.Pressed += () =>
                {
                    var gv = (Vector2)me.GetMeta("pos");
                    var pos = new NVec(gv.X, gv.Y); string kind = (string)me.GetMeta("kind");
                    if (_nav is { } cur && NVec.Distance(cur, pos) < 5f) _nav = null; else { _nav = pos; _navKind = kind; }
                    AudioDirector.Ui("ui_click");
                };
                _nearbyBox.AddChild(b);
            }
            b.Visible = true;
            b.Text = $"{name}   {it.Distance:0}";
            b.TooltipText = Tr("NEAR_TIP_" + it.Kind.ToUpperInvariant());
            var kc = World31Layer.KindColor(it.Kind);
            bool active = _nav is { } nv0 && NVec.Distance(nv0, it.Pos) < 5f;
            b.AddThemeColorOverride("font_color", active ? Colors.White : kc);
            b.AddThemeColorOverride("font_hover_color", kc.Lightened(0.3f));
            b.SetMeta("pos", new Vector2(it.Pos.X, it.Pos.Y));
            b.SetMeta("kind", it.Kind);
            row++;
        }
        for (int i = row + 2; i < _nearbyBox.GetChildCount(); i++) ((Control)_nearbyBox.GetChild(i)).Visible = false;
        if (_nav is { } n2 && Player is { } pl && NVec.Distance(pl.Position, n2) < 25f) _nav = null; // varınca ok kalkar
    }

    private string Round31Hud(Ship player)
    {
        var sb = new System.Text.StringBuilder();
        int fm = FireModes.Of(_sim, player);
        if (fm != FireModes.Free) sb.Append(string.Format(Tr("HUD_FIRE_MODE"), Tr(FireModes.Keys[fm]), Keybinds.Label("fire_mode"))).Append('\n');
        if (Missiles.HasLauncher(player))
        {
            string lockTxt = "";
            if (player.LockId != 0 && player.LockProgress > 0) lockTxt = player.LockProgress >= 1f ? "  " + Tr("HUD_LOCKED") : "  " + string.Format(Tr("HUD_LOCKING"), player.LockProgress * 100f);
            sb.Append(string.Format(Tr("HUD_MISSILES"), player.Missiles, Missiles.Max(_sim, player), Tr(Missiles.TypeKeys[(int)Missiles.TypeOf(_sim, player)]))).Append(lockTxt).Append(_sim.Mech.MissileSaver ? "  " + Tr("HUD_MISSILE_SAVER") : "").Append('\n');
        }
        if (player.HasCapacitor) sb.Append(string.Format(Tr("HUD_CAPACITOR"), Capacitors.Fraction(player) * 100f)).Append(player.CapFeed > 0 ? "  " + Tr("HUD_CAP_FEEDING") : "").Append('\n');
        int camps = Camps.Active(_sim, _sim.CurrentSystem).Count;
        if (camps > 0) sb.Append(string.Format(Tr("HUD_CAMPS"), camps, Camps.Hostiles(_sim, _sim.CurrentSystem))).Append('\n');
        if (player.Agents is { } ag)
        {
            int busy = ag.Count(a => a.Task is 1 or 2), fix = ag.Count(a => a.Task == 3);
            sb.Append(string.Format(Tr("HUD_CREW_WORK"), ag.Count, busy, fix, Keybinds.Label("crew"))).Append('\n');
        }
        float pin = Celestials.PulseIn(_sim);
        if (pin >= 0) sb.Append(string.Format(Tr("HUD_PULSE_IN"), pin)).Append('\n');
        return sb.ToString();
    }

    /// <summary>Dünya katmanı: uzay öğeleri, kamp ve görülecek yer işaretleri, kilit halkası, çekici ışın, kopan gövde parçaları.</summary>
    private partial class World31Layer : Node2D
    {
        public Main Main = null!;
        private const float U = Units.PixelsPerUnit;
        private readonly List<(HullChunk C, double Born)> _chunks = new();
        private double _pulseAt = -10;
        private Font _font = ThemeDB.FallbackFont;

        public static Color KindColor(string kind) => kind switch
        {
            "camp" or "hunters" or "nest" => new Color(1f, 0.42f, 0.36f),
            "station" => new Color(1f, 0.85f, 0.5f),
            "wreckfield" or "depot" or "derelict" => new Color(0.7f, 0.85f, 1f),
            "skirmish" => new Color(1f, 0.7f, 0.35f),
            "blackhole" => new Color(0.8f, 0.6f, 1f),
            "pulsar" => new Color(0.55f, 0.95f, 1f),
            "comet" => new Color(0.75f, 0.95f, 1f),
            "binary" => new Color(1f, 0.8f, 0.55f),
            "landmark" => new Color(0.72f, 0.95f, 0.7f),
            _ => new Color(0.85f, 0.85f, 0.85f),
        };

        public void Pulse() => _pulseAt = Time.GetTicksMsec() / 1000.0;

        public void TakeChunks(Simulation sim)
        {
            double now = Time.GetTicksMsec() / 1000.0;
            foreach (var c in sim.Mech.Chunks) _chunks.Add((c, now));
            sim.Mech.Chunks.Clear();
            _chunks.RemoveAll(x => now - x.Born > 14);
        }

        public override void _Draw()
        {
            var sim = Main.Sim31;
            if (sim is null) return;
            float t = Time.GetTicksMsec() / 1000f;
            var sys = sim.CurrentSystem;
            foreach (var c in Celestials.Here(sim)) DrawCelestial(sim, c, t);
            // kamp yerleri: canlı gemisi olan kampın merkezi ve saldırı çemberi
            foreach (var site in Camps.Active(sim, sys))
            {
                if (!sim.Mech.CampLive.ContainsKey(site.Index)) continue;
                var ships = sim.Ships.Where(s => s.Camp == site.Index + 1 && !s.Destroyed).ToList();
                if (ships.Count == 0) continue;
                var ctr = NVec.Zero;
                foreach (var s in ships) ctr += s.Position;
                var p = Units.ToPixels(ctr / ships.Count);
                var col = new Color(1f, 0.35f, 0.3f);
                DrawArc(p, 120 * U, 0, Mathf.Tau, 96, new Color(col, 0.10f + 0.04f * Mathf.Sin(t * 2f)), 3f, true);
                for (int k = 0; k < 24; k++)
                {
                    float a0 = k * Mathf.Tau / 24 + t * 0.05f;
                    DrawArc(p, 120 * U, a0, a0 + Mathf.Tau / 60, 4, new Color(col, 0.35f), 4f, true);
                }
                if (Main._camera.ZoomIndex >= 2)
                {
                    string label = site.Roaming ? $"{TranslationServer.Translate("NEAR_HUNTERS")} ({ships.Count})" : $"{Camps.Leader(sim, sim.CurrentSystem, site.Index)} {TranslationServer.Translate("CAMP_OF")} ({ships.Count})";
                    DrawString(_font, p + new Vector2(-220, -36 * U * 0.2f - 30), label, HorizontalAlignment.Center, 440, 26, col);
                }
                // niyet göstergesi (v0.44): grup ne yapıyor, oyuncu okuyabilsin
                var intent = ships[0].Routed ? Intent.Flee : ships.Max(s => s.Intent);
                if (intent != Intent.None)
                {
                    var icol = intent switch { Intent.Attack => new Color(1f, 0.4f, 0.3f), Intent.Hold => new Color(1f, 0.8f, 0.35f), Intent.Withdraw => new Color(0.6f, 0.85f, 1f), _ => new Color(0.85f, 0.85f, 0.9f) };
                    var ip = p + new Vector2(0, -36 * U * 0.2f - 62);
                    float pulse = 0.75f + 0.25f * Mathf.Sin(t * 5f);
                    var pts = intent switch
                    {
                        Intent.Attack => new[] { ip + new Vector2(-9, 7), ip + new Vector2(0, -9), ip + new Vector2(9, 7) },
                        Intent.Hold => new[] { ip + new Vector2(-8, -8), ip + new Vector2(8, -8), ip + new Vector2(8, 8), ip + new Vector2(-8, 8) },
                        Intent.Withdraw => new[] { ip + new Vector2(-9, -7), ip + new Vector2(0, 9), ip + new Vector2(9, -7) },
                        _ => new[] { ip + new Vector2(-10, 0), ip + new Vector2(0, -6), ip + new Vector2(10, 0), ip + new Vector2(0, 6) },
                    };
                    DrawColoredPolygon(pts, new Color(icol, pulse));
                    DrawString(_font, ip + new Vector2(16, 8), TranslationServer.Translate("INTENT_" + (int)intent), HorizontalAlignment.Left, 300, 20, icol);
                }
            }
            // kaçan gemiler: kapıya giden kesik iz
            foreach (var fs in sim.Ships)
            {
                if (!fs.Routed || fs.Destroyed || fs.FleeTo is not { } ft) continue;
                var a = Units.ToPixels(fs.Position); var b = Units.ToPixels(ft);
                DrawDashedLine(a, b, new Color(0.85f, 0.85f, 0.9f, 0.35f), 2f, 14f);
                DrawArc(a, 26f, 0, Mathf.Tau, 20, new Color(0.9f, 0.9f, 1f, 0.5f + 0.3f * Mathf.Sin(t * 6f)), 2f, true);
            }
            {
            }
            // adlı yerler: görülmemiş olan parlak halka, görülen soluk etiket (yakın zumda)
            foreach (var lm in SystemTraits.Marks(sim.Galaxy, sys))
            {
                bool seen = SystemTraits.Seen(sim, sys, lm.Index);
                var lp = Units.ToPixels(lm.Pos);
                var lc = new Color(KindColor("landmark"), seen ? 0.35f : 0.8f);
                float lr = 30f + (seen ? 0f : 4f * Mathf.Sin(t * 2f));
                DrawArc(lp, lr, 0, Mathf.Tau, 28, lc, seen ? 1.5f : 2.5f, true);
                DrawArc(lp, lr * 0.45f, 0, Mathf.Tau, 16, new Color(lc, lc.A * 0.6f), 1.5f, true);
                if (Main._camera.ZoomIndex >= 1)
                    DrawString(_font, lp + new Vector2(-140, -lr - 10), LandmarkName(lm.Kind + "|" + lm.Name), HorizontalAlignment.Center, 280, Main._camera.ZoomIndex >= 2 ? 26 : 15, lc);
            }
            // görülecek yerler
            foreach (var s in Sights.Open(sim, sys))
            {
                var p = Units.ToPixels(s.Pos);
                var col = KindColor(s.Kind);
                float r = (12f + 2f * Mathf.Sin(t * 3f)) * U * 0.25f + 14f;
                DrawArc(p, r * 2.2f, 0, Mathf.Tau, 32, new Color(col, 0.35f), 2f, true);
                DrawColoredPolygon(new[] { p + new Vector2(0, -r), p + new Vector2(r * 0.7f, 0), p + new Vector2(0, r), p + new Vector2(-r * 0.7f, 0) }, new Color(col, 0.55f));
                if (Main._camera.ZoomIndex >= 1)
                    DrawString(_font, p + new Vector2(-80, -r * 2.2f - 8), TranslationServer.Translate("NEAR_" + s.Kind.ToUpperInvariant()), HorizontalAlignment.Center, 160, Main._camera.ZoomIndex >= 2 ? 26 : 15, col);
            }
            // kopan gövde parçaları: gövde dokusunun dilimleri sürüklenir, döner, söner
            double now = Time.GetTicksMsec() / 1000.0;
            foreach (var (c, born) in _chunks)
            {
                float age = (float)(now - born);
                var art = ShipArt.Hull(c.Hull, c.Style);
                if (art is null) continue;
                var tex = art.Damaged ?? art.Lit;
                var size = tex.GetSize();
                float w = size.X / c.Pieces;
                var src = new Rect2(c.Piece * w, 0, w, size.Y);
                var pos = Units.ToPixels(c.Pos + c.Vel * age) ;
                float scale = 0.5f; // @2x sprite
                DrawSetTransform(pos, c.Angle + c.Spin * age, Vector2.One);
                var dst = new Rect2((c.Piece - c.Pieces / 2f) * w * scale, -size.Y * scale / 2, w * scale, size.Y * scale);
                float fade = Mathf.Clamp(1.2f - age / 12f, 0, 1);
                DrawTextureRectRegion(tex, dst, src, new Color(0.55f, 0.5f, 0.5f, fade));
                DrawSetTransform(Vector2.Zero, 0, Vector2.One);
                if (age < 4f) DrawCircle(pos, (6f + age * 5f) * (1 + c.Piece % 2), new Color(1f, 0.6f, 0.2f, 0.25f * (1 - age / 4f)));
            }
            if (sim.PlayerShip is not { } pl) return;
            // füze kilidi: hedefin çevresinde dolan halka
            if (pl.LockId != 0 && pl.LockProgress > 0 && sim.FindShip(pl.LockId) is { Destroyed: false } tg)
            {
                var p = Units.ToPixels(tg.Position);
                float r = (tg.Design.Radius + 3f) * U;
                bool locked = pl.LockProgress >= 1f;
                var col = locked ? new Color(1f, 0.25f, 0.2f) : new Color(1f, 0.85f, 0.3f);
                DrawArc(p, r, -Mathf.Pi / 2, -Mathf.Pi / 2 + Mathf.Tau * pl.LockProgress, 48, col, 3f, true);
                float rot = locked ? t * 2f : 0;
                for (int k = 0; k < 4; k++)
                {
                    var d = Vector2.FromAngle(rot + k * Mathf.Pi / 2 + Mathf.Pi / 4);
                    float inner = locked ? r * 0.85f : r * (1.25f - 0.3f * pl.LockProgress);
                    DrawLine(p + d * inner, p + d * (inner + 10f), col, 3f, true);
                }
            }
            // çekici ışın
            foreach (var s in sim.Ships)
            {
                if (s.TractorTarget == 0 || sim.FindShip(s.TractorTarget) is not { } tt) continue;
                var a = Units.ToPixels(s.Position); var b = Units.ToPixels(tt.Position);
                DrawLine(a, b, new Color(0.3f, 1f, 0.85f, 0.25f), 7f, true);
                DrawLine(a, b, new Color(0.7f, 1f, 0.95f, 0.6f + 0.3f * Mathf.Sin(t * 14f)), 2f, true);
            }
            // seçili yakın hedefe rota çizgisi
            if (Main.Nav31 is { } nav)
            {
                var a = Units.ToPixels(pl.Position); var b = Units.ToPixels(nav);
                var dir = (b - a);
                float len = dir.Length();
                if (len > 40)
                {
                    dir /= len;
                    for (float d = 30 + (t * 40f) % 28f; d < len - 10; d += 28f) DrawLine(a + dir * d, a + dir * (d + 12f), new Color(1f, 0.85f, 0.4f, 0.45f), 2.5f, true);
                    DrawArc(b, 18f, 0, Mathf.Tau, 24, new Color(1f, 0.85f, 0.4f, 0.7f), 2f, true);
                }
            }
        }

        private void DrawCelestial(Simulation sim, Celestial c, float t)
        {
            var p = Units.ToPixels(Celestials.PosOf(sim, c));
            switch (c.Kind)
            {
                case "blackhole":
                {
                    float r = c.Radius * U;
                    // çekim alanı: içe akan soluk halkalar
                    for (int k = 0; k < 5; k++)
                    {
                        float ph = (t * 0.12f + k / 5f) % 1f;
                        DrawArc(p, r * (1f + (1f - ph) * (Celestials.PullRange / c.Radius - 1f)), 0, Mathf.Tau, 96, new Color(0.6f, 0.45f, 1f, 0.07f * ph), 2f, true);
                    }
                    // birikim diski (sanat turu v0.44): eğik, yumuşak ışıklı disk; önce arka yarı, sonra olay ufku, sonra ön yarı
                    Glow.Disc(this, p, r * 6.5f, new Color(1f, 0.55f, 0.25f, 0.22f));
                    void Disk(bool back)
                    {
                        DrawSetTransform(p, 0.35f, new Vector2(1f, 0.34f));
                        float b0 = back ? Mathf.Pi : 0f;
                        for (int k = 0; k < 16; k++)
                        {
                            float rr = r * (1.5f + k * 0.2f);
                            var col = new Color(1f, 0.6f + k * 0.018f, 0.22f + k * 0.04f, 0.5f - k * 0.026f);
                            DrawArc(Vector2.Zero, rr, b0, b0 + Mathf.Pi, 48, new Color(1f, 0.46f + k * 0.022f, 0.12f + k * 0.03f, 0.62f - k * 0.034f), r * 0.205f, false); // üst üste binen geniş şeritler: plak çizgisi yerine yumuşak geçiş
                            // diskte dönen parlak düğümler
                            float a0 = t * (1.8f - k * 0.09f) + k * 1.7f;
                            float am = Mathf.PosMod(a0, Mathf.Tau);
                            if ((am > Mathf.Pi) == back) Glow.Disc(this, Vector2.FromAngle(am) * rr, r * 0.5f, new Color(1f, 0.9f, 0.7f, 0.55f - k * 0.025f), Glow.Hot);
                        }
                        DrawSetTransform(Vector2.Zero, 0, Vector2.One);
                    }
                    Disk(true);
                    // merceklenme: ufkun üstünden ve altından dolanan ışık yayı
                    // ışık bükülmesi (sanat turu v0.44, 5. bölüm): diskin arka yarısı ufkun üstünden ve altından kıvrılıp görünür
                    for (int k = 0; k < 7; k++)
                    {
                        float lr = r * (1.16f + k * 0.085f);
                        float la = 0.62f - k * 0.08f;
                        DrawArc(p, lr, Mathf.Pi * 1.03f, Mathf.Pi * 1.97f, 48, new Color(1f, 0.62f + k * 0.03f, 0.22f + k * 0.04f, la), r * 0.088f, false);
                        if (k < 3) DrawArc(p, lr, Mathf.Pi * 0.12f, Mathf.Pi * 0.88f, 32, new Color(1f, 0.6f, 0.25f, la * 0.5f), r * 0.088f, false);
                    }
                    // çevredeki yıldız ışığı da bükülür: ufuk çevresinde yavaş dönen kısa yaylar
                    for (int k = 0; k < 9; k++)
                    {
                        float a0 = k * 0.7f + t * 0.07f * (k % 2 == 0 ? 1 : -1);
                        float lr = r * (2.1f + (k % 3) * 0.28f);
                        DrawArc(p, lr, a0, a0 + 0.22f + (k % 3) * 0.08f, 8, new Color(0.85f, 0.9f, 1f, 0.28f), 1.4f, true);
                    }
                    Glow.Shock(this, p, r * 1.75f, new Color(1f, 0.8f, 0.55f, 0.75f));
                    Glow.Disc(this, p, r * 1.5f, new Color(1f, 0.85f, 0.6f, 0.9f), Glow.Hot);
                    DrawCircle(p, r, new Color(0.004f, 0.004f, 0.008f));
                    DrawArc(p, r * 1.03f, 0, Mathf.Tau, 64, new Color(1f, 0.94f, 0.8f, 0.95f), 2.5f, true);
                    Disk(false);
                    break;
                }
                case "pulsar":
                {
                    float r = c.Radius * U;
                    float spin = t * 5f;
                    for (int k = 0; k < 2; k++)
                    {
                        var d = Vector2.FromAngle(spin + k * Mathf.Pi);
                        var side = d.Orthogonal();
                        float len = 150 * U;
                        Glow.Streak(this, p + d * len, d, len, r * 5f, new Color(0.5f, 0.9f, 1f, 0.3f));
                        Glow.Streak(this, p + d * len * 0.8f, d, len * 0.8f, r * 1.4f, new Color(0.85f, 0.98f, 1f, 0.75f), Glow.Hot);
                    }
                    Glow.Disc(this, p, r * 7f, new Color(0.5f, 0.85f, 1f, 0.35f));
                    Glow.Disc(this, p, r * 2.6f, new Color(0.7f, 0.95f, 1f, 0.9f), Glow.Hot);
                    DrawCircle(p, r, new Color(0.75f, 0.95f, 1f));
                    DrawCircle(p, r * 0.6f, Colors.White);
                    // darbe dalgası ve yaklaşan darbe uyarısı
                    float since = (float)(Time.GetTicksMsec() / 1000.0 - _pulseAt);
                    if (since < 1.6f) DrawArc(p, Celestials.PulseRange * U * (since / 1.6f), 0, Mathf.Tau, 96, new Color(0.7f, 0.95f, 1f, 0.7f * (1 - since / 1.6f)), 10f, true);
                    float pin = Celestials.PulseIn(sim);
                    DrawArc(p, Celestials.PulseRange * U, 0, Mathf.Tau, 128, new Color(0.5f, 0.9f, 1f, pin < Celestials.PulseWarn ? 0.35f + 0.25f * Mathf.Sin(t * 18f) : 0.06f), 2f, true);
                    break;
                }
                case "comet":
                {
                    var tail = Celestials.CometTail(sim, c);
                    var d = new Vector2(tail.X, tail.Y);
                    var side = d.Orthogonal();
                    float r = c.Radius * U;
                    DrawColoredPolygon(new[] { p + side * r * 0.9f, p + d * r * 16f + side * r * 3.2f, p + d * r * 19f, p + d * r * 16f - side * r * 3.2f, p - side * r * 0.9f }, new Color(0.6f, 0.9f, 1f, 0.10f));
                    DrawColoredPolygon(new[] { p + side * r * 0.6f, p + d * r * 11f, p - side * r * 0.6f }, new Color(0.8f, 0.97f, 1f, 0.18f));
                    for (int k = 0; k < 10; k++)
                    {
                        float ph = (t * 0.5f + k * 0.1f) % 1f;
                        DrawCircle(p + d * r * (1f + ph * 13f) + side * r * Mathf.Sin(k * 2.3f) * (0.4f + ph * 2f), 2f + 3f * (1 - ph), new Color(0.85f, 0.97f, 1f, 0.5f * (1 - ph)));
                    }
                    Glow.Streak(this, p - d * r * 2f, -d, r * 22f, r * 7f, new Color(0.6f, 0.9f, 1f, 0.3f));
                    Glow.Streak(this, p - d * r, -d, r * 13f, r * 3f, new Color(0.85f, 0.97f, 1f, 0.5f), Glow.Hot);
                    Glow.Disc(this, p, r * 3.2f, new Color(0.7f, 0.95f, 1f, 0.6f));
                    DrawCircle(p, r, new Color(0.82f, 0.9f, 0.95f));
                    DrawCircle(p - d * r * 0.25f, r * 0.6f, new Color(0.97f, 1f, 1f));
                    break;
                }
                case "binary":
                {
                    float r = c.Radius * U;
                    var col = new Color(1f, 0.62f, 0.38f);
                    Glow.Disc(this, p, r * 5f, new Color(col, 0.2f));
                    Glow.Disc(this, p, r * 1.5f + Mathf.Sin(t * 1.7f) * 2f, new Color(col.Lightened(0.25f), 0.75f), Glow.Hot);
                    DrawCircle(p, r, col);
                    DrawCircle(p, r * 0.68f, col.Lightened(0.4f));
                    // iki yıldız arasında madde köprüsü
                    var star = Units.ToPixels(sim.CurrentSystem.StarPosition);
                    for (int k = 0; k < 8; k++)
                    {
                        float ph = (t * 0.25f + k / 8f) % 1f;
                        DrawCircle(p.Lerp(star, ph) + (star - p).Orthogonal().Normalized() * Mathf.Sin(ph * Mathf.Pi) * 14f, 4f + 4f * Mathf.Sin(ph * Mathf.Pi), new Color(1f, 0.8f, 0.5f, 0.22f));
                    }
                    break;
                }
                case "belt":
                {
                    float r = c.Radius * U, w = Celestials.BeltWidth * U;
                    DrawArc(p, r, 0, Mathf.Tau, 160, new Color(0.6f, 0.52f, 0.42f, 0.06f), w * 2f, true);
                    var rng = new RandomNumberGenerator { Seed = (ulong)(sim.CurrentSystem.Id * 977 + 5) };
                    int n = 260;
                    for (int k = 0; k < n; k++)
                    {
                        float a = rng.Randf() * Mathf.Tau + t * 0.004f * (0.6f + rng.Randf());
                        float rr = r + (rng.Randf() + rng.Randf() - 1f) * w;
                        float sz = 3f + rng.Randf() * rng.Randf() * 20f;
                        var q = p + Vector2.FromAngle(a) * rr;
                        float sh = 0.32f + rng.Randf() * 0.2f;
                        float rot = rng.Randf() * Mathf.Tau;
                        var pts = new Vector2[6];
                        for (int j = 0; j < 6; j++) pts[j] = q + Vector2.FromAngle(rot + j * Mathf.Tau / 6) * sz * (0.7f + 0.3f * ((k * 7 + j * 13) % 5) / 4f);
                        DrawColoredPolygon(pts, new Color(sh, sh * 0.92f, sh * 0.82f));
                        if (sz > 9f) DrawPolyline(new[] { pts[0], pts[1], pts[2] }, new Color(sh + 0.25f, sh + 0.22f, sh + 0.18f), 1.5f, true);
                    }
                    break;
                }
            }
        }
    }

    /// <summary>HUD katmanı: mini haritada kamp, görülecek yer ve uzay öğesi işaretleri; seçili hedefe ekran kenarı oku.</summary>
    private partial class Hud31Layer : Control
    {
        public Main Main = null!;
        private const float Map = 170f;

        public override void _Draw()
        {
            var sim = Main.Sim31;
            if (sim?.PlayerShip is not { } p) return;
            var vp = GetViewportRect();
            var xf = GetViewport().GetCanvasTransform();
            if (Main.Nav31 is { } nav)
            {
                var sp = xf * Units.ToPixels(nav);
                if (!vp.Grow(-30).HasPoint(sp))
                {
                    var center = vp.Size / 2;
                    var dir = (sp - center).Normalized();
                    float k = Mathf.Min((center.X - 60) / Mathf.Max(0.001f, Mathf.Abs(dir.X)), (center.Y - 60) / Mathf.Max(0.001f, Mathf.Abs(dir.Y)));
                    var tip = center + dir * k;
                    var side = dir.Orthogonal();
                    var col = new Color(1f, 0.85f, 0.4f, 0.95f);
                    DrawColoredPolygon(new[] { tip + dir * 16, tip - dir * 9 + side * 11, tip - dir * 3, tip - dir * 9 - side * 11 }, col);
                    DrawString(ThemeDB.FallbackFont, tip - dir * 34 + new Vector2(-30, 5), $"{NVec.Distance(nav, p.Position):0}", HorizontalAlignment.Center, 60, 14, col);
                }
            }
            if (!Settings.Minimap) return;
            var sys = sim.CurrentSystem;
            float extent = 300f;
            foreach (var g in sys.Gates) extent = Mathf.Max(extent, NVec.Distance(g.Position, sys.StarPosition));
            foreach (var st in sim.Stations) extent = Mathf.Max(extent, NVec.Distance(st.Position, sys.StarPosition));
            extent *= 1.1f;
            var o = new Vector2(vp.Size.X - Map / 2 - 16, vp.Size.Y - Map / 2 - 96);
            float sc = Map / 2 / extent;
            Vector2 M(NVec w) => o + new Vector2(w.X - sys.StarPosition.X, w.Y - sys.StarPosition.Y) * sc;
            bool In(Vector2 q) => q.DistanceTo(o) <= Map / 2;
            foreach (var c in Celestials.Here(sim))
            {
                var q = M(Celestials.PosOf(sim, c));
                var col = World31Layer.KindColor(c.Kind);
                if (c.Kind == "belt") { DrawArc(o, c.Radius * sc, 0, Mathf.Tau, 48, new Color(0.7f, 0.62f, 0.5f, 0.35f), 3f, true); continue; }
                if (!In(q)) continue;
                if (c.Kind == "blackhole") { DrawCircle(q, 5f, new Color(0.6f, 0.4f, 1f, 0.5f)); DrawCircle(q, 3f, Colors.Black); }
                else DrawCircle(q, 3f, col);
            }
            foreach (var site in Camps.Active(sim, sys))
            {
                var ships = sim.Ships.Where(s => s.Camp == site.Index + 1 && !s.Destroyed).ToList();
                var q = M(ships.Count > 0 ? ships[0].Position : site.Pos);
                if (!In(q)) continue;
                DrawColoredPolygon(new[] { q + new Vector2(0, -6), q + new Vector2(5.5f, 4.5f), q + new Vector2(-5.5f, 4.5f) }, new Color(1f, 0.3f, 0.25f, 0.95f));
            }
            foreach (var s in Sights.Open(sim, sys))
            {
                var q = M(s.Pos);
                if (!In(q)) continue;
                var col = World31Layer.KindColor(s.Kind);
                DrawColoredPolygon(new[] { q + new Vector2(0, -4.5f), q + new Vector2(3.5f, 0), q + new Vector2(0, 4.5f), q + new Vector2(-3.5f, 0) }, col);
            }
            if (Main.Nav31 is { } nv && In(M(nv))) DrawArc(M(nv), 7f, 0, Mathf.Tau, 16, new Color(1f, 0.85f, 0.4f), 1.5f, true);
        }
    }
}
