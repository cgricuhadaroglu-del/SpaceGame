using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Uzay.Sim;
using Uzay.Sim.Data;
using Uzay.Sim.World;

namespace Uzay.Game;

/// <summary>
/// Galaksi haritası (karar 387, 388, 226, 327, 336): stilize sistem simgeleri, kapı hatları,
/// sahip bölgeleri, keşif sisi; siyaset ve ekonomi katmanı. Bir kapıdayken keşfedilmiş sisteme hızlı atlama.
/// </summary>
public partial class GalaxyMap : CanvasLayer
{
    public enum Mode { Politics, Economy, Danger, Relations, Character }

    private Simulation _sim = null!;
    private Control _canvas = null!;
    private PanelContainer _info = null!;
    private Label _infoTitle = null!;
    private Label _infoBody = null!;
    private Button _travel = null!, _route = null!;
    private Label _travelNote = null!;
    private Button _modePolitics = null!, _modeEconomy = null!;
    private int _hover = -1, _selected = -1;
    private Mode _mode = Mode.Politics;
    private Button _modeDanger = null!, _modeRelations = null!;

    /// <summary>Tehlike rengi: 0 yeşil, 1 sarı, 2 turuncu, 3 kırmızı.</summary>
    public static Color DangerColor(int d) => d switch { <= 0 => new Color(0.4f, 0.9f, 0.5f), 1 => new Color(1f, 0.85f, 0.35f), 2 => new Color(1f, 0.55f, 0.25f), _ => new Color(1f, 0.28f, 0.25f) };
    private Rect2 _area;
    private Vector2 _min, _max;

    public event Action<int>? FastTravelRequested;
    /// <summary>İşaretçiler arası atlama (görev 486-488).</summary>
    public event Action<int>? BeaconJumpRequested;
    public event Action? Closed;
    public bool IsOpen => _canvas.Visible;

    private static readonly Dictionary<string, Color> KindColors = new()
    {
        ["mining"] = new Color("#c98a4a"), ["forge"] = new Color("#b0b6c0"), ["farm"] = new Color("#7cbf4a"),
        ["trade"] = new Color("#e0c050"), ["frontier"] = new Color("#6fd3e0"), ["refinery"] = new Color("#d8b46a"), ["factory"] = new Color("#5a87a8"), ["alien"] = new Color("#5ac8b0"), [""] = new Color("#e8e0d0"),
    };

    public override void _Ready()
    {
        Layer = 25;
        _canvas = new Control { AnchorRight = 1, AnchorBottom = 1, Visible = false, MouseFilter = Control.MouseFilterEnum.Stop };
        _canvas.Draw += DrawMap;
        _canvas.GuiInput += OnInput;
        AddChild(_canvas);

        var top = new HBoxContainer { OffsetLeft = 24, OffsetTop = 18 };
        top.AddThemeConstantOverride("separation", 10);
        _canvas.AddChild(top);
        var title = new Label { Text = Tr("MAP_TITLE") };
        title.AddThemeFontSizeOverride("font_size", 28);
        title.AddThemeColorOverride("font_color", UiTheme.TextStrong);
        top.AddChild(title);
        _modePolitics = new Button { Text = Tr("MAP_MODE_POLITICS"), ToggleMode = true, ButtonPressed = true };
        _modeEconomy = new Button { Text = Tr("MAP_MODE_ECONOMY"), ToggleMode = true };
        _modePolitics.Pressed += () => SetMode(Mode.Politics);
        _modeEconomy.Pressed += () => SetMode(Mode.Economy);
        top.AddChild(_modePolitics);
        top.AddChild(_modeEconomy);
        // tehlike katmanı (görev 260, 264): sistem tehlikesi + korsan yuvası + akın, hatlar tehlikeye göre renkli
        _modeDanger = new Button { Text = Tr("MAP_MODE_DANGER"), ToggleMode = true, TooltipText = Tr("MAP_MODE_DANGER_TIP") };
        _modeDanger.Pressed += () => SetMode(Mode.Danger);
        top.AddChild(_modeDanger);
        // ilişki katmanı (karar 524, görev 610): cumhuriyetlerle tutum + kendi üs/koloni ağın
        _modeRelations = new Button { Text = Tr("MAP_MODE_RELATIONS"), ToggleMode = true, TooltipText = Tr("MAP_MODE_RELATIONS_TIP") };
        _modeRelations.Pressed += () => SetMode(Mode.Relations);
        top.AddChild(_modeRelations);
        // karakter katmanı (14.12): sistem karakteri eskiden yalnız sisteme girince yazıyordu
        _modeCharacter = new Button { Text = Tr("MAP_MODE_CHARACTER"), ToggleMode = true, TooltipText = Tr("MAP_MODE_CHARACTER_TIP") };
        _modeCharacter.Pressed += () => SetMode(Mode.Character);
        top.AddChild(_modeCharacter);
        var close = new Button { Text = Tr("MAP_CLOSE") };
        close.Pressed += Close;
        top.AddChild(close);

        _info = new PanelContainer
        {
            AnchorLeft = 1, AnchorRight = 1, OffsetLeft = -380, OffsetRight = -20, OffsetTop = 70, OffsetBottom = 560,
        };
        Paper.Apply(_info);
        _canvas.AddChild(_info);
        var box = new VBoxContainer();
        box.AddThemeConstantOverride("separation", 8);
        _info.AddChild(box);
        _infoTitle = Paper.Title("", 24);
        box.AddChild(_infoTitle);
        _infoBody = new Label { AutowrapMode = TextServer.AutowrapMode.WordSmart, CustomMinimumSize = new Vector2(320, 0) };
        box.AddChild(_infoBody);
        _travel = Paper.Button(Tr("MAP_TRAVEL"), () => { if (_selected >= 0) FastTravelRequested?.Invoke(_selected); });
        box.AddChild(_travel);
        _route = Paper.Button(Tr("MAP_ROUTE_SET"), ToggleRoute);
        box.AddChild(_route);
        _travelNote = new Label { AutowrapMode = TextServer.AutowrapMode.WordSmart, Modulate = new Color(1, 1, 1, 0.75f) };
        box.AddChild(_travelNote);
        // sonda (görev 241): bilinen komşu sistemi uzaktan keşfet
        _probe = Paper.Button(Tr("MAP_PROBE"), () =>
        {
            if (_selected >= 0 && Probes.Launch(_sim, _selected)) { AudioDirector.Ui("ui_confirm"); UpdateInfo(); }
        });
        _probe.TooltipText = Tr("MAP_PROBE_TIP");
        box.AddChild(_probe);
        _beaconJump = Paper.Button(Tr("MAP_BEACON_JUMP"), () => { if (_selected >= 0) BeaconJumpRequested?.Invoke(_selected); });
        box.AddChild(_beaconJump);
    }

    private Button _probe = null!;
    private Button _modeCharacter = null!;
    public void ShowCharacter() => SetMode(Mode.Character);
    /// <summary>Bulutta görsel kontrol: imleç bu sistemin üstündeymiş gibi ipucunu göster.</summary>
    public void DemoHover(int system) { _hover = system; _demoHover = true; _canvas.QueueRedraw(); }
    private bool _demoHover;

    /// <summary>Karakter kümesi rengi (renk körü dostu: her kümenin ayrı BİÇİMİ de var, karar 305).</summary>
    public static Color TraitColor(string group) => group switch
    {
        "wreck" => new Color(0.72f, 0.8f, 0.92f),
        "danger" => new Color(1f, 0.47f, 0.32f),
        "calm" => new Color(0.5f, 0.92f, 0.6f),
        "signal" => new Color(0.42f, 0.88f, 1f),
        "riches" => new Color(1f, 0.82f, 0.36f),
        _ => new Color(0.8f, 0.62f, 1f), // ancient
    };

    /// <summary>Karakter simgesi: enkaz = kırık çift çizgi, tehlike = dört uçlu yıldız, sakin = halka, sinyal = yaylar, zenginlik = dolu elmas, kadim = içi noktalı altıgen.</summary>
    private void DrawTrait(Vector2 c, string group, float r, float alpha, bool outlineOnly = false)
    {
        var col = new Color(TraitColor(group), alpha);
        var ink = new Color(0.04f, 0.04f, 0.07f, alpha);
        float w = Mathf.Max(1.5f, r * 0.3f);
        switch (group)
        {
            case "wreck":
                foreach (float off in new[] { -0.45f, 0.45f })
                {
                    var a = c + new Vector2(-r * 0.8f + off * r, r * 0.9f); var b = c + new Vector2(r * 0.2f + off * r, -r * 0.9f);
                    _canvas.DrawLine(a, b, ink, w + 2.5f, true); _canvas.DrawLine(a, b, col, w, true);
                }
                break;
            case "danger":
            {
                var pts = new Vector2[8];
                for (int q = 0; q < 8; q++) pts[q] = c + Vector2.FromAngle(-Mathf.Pi / 2 + q * Mathf.Pi / 4) * (q % 2 == 0 ? r * 1.25f : r * 0.42f);
                if (!outlineOnly) _canvas.DrawColoredPolygon(pts, col);
                _canvas.DrawPolyline(pts.Append(pts[0]).ToArray(), outlineOnly ? col : ink, 1.5f, true);
                break;
            }
            case "calm":
                _canvas.DrawArc(c, r * 0.85f, 0, Mathf.Tau, 20, ink, w + 2.5f, true);
                _canvas.DrawArc(c, r * 0.85f, 0, Mathf.Tau, 20, col, w, true);
                break;
            case "signal":
                for (int k = 1; k <= 3; k++)
                {
                    _canvas.DrawArc(c + new Vector2(-r * 0.7f, r * 0.7f), r * 0.62f * k, -Mathf.Pi / 2, 0, 10, ink, w + 2f, true);
                    _canvas.DrawArc(c + new Vector2(-r * 0.7f, r * 0.7f), r * 0.62f * k, -Mathf.Pi / 2, 0, 10, col, w * 0.85f, true);
                }
                break;
            case "riches":
            {
                var pts = new[] { c + new Vector2(0, -r * 1.15f), c + new Vector2(r * 0.95f, 0), c + new Vector2(0, r * 1.15f), c + new Vector2(-r * 0.95f, 0) };
                if (!outlineOnly) _canvas.DrawColoredPolygon(pts, col);
                _canvas.DrawPolyline(pts.Append(pts[0]).ToArray(), outlineOnly ? col : ink, 1.5f, true);
                break;
            }
            default:
            {
                var pts = new Vector2[7];
                for (int q = 0; q < 7; q++) pts[q] = c + Vector2.FromAngle(q * Mathf.Pi / 3) * r;
                _canvas.DrawPolyline(pts, ink, w + 2.5f, true);
                _canvas.DrawPolyline(pts, col, w, true);
                if (!outlineOnly) _canvas.DrawCircle(c, r * 0.3f, col);
                break;
            }
        }
    }

    private string TraitName(StarSystem s) => Tr("SYSTRAIT_" + SystemTraits.Of(_sim.Galaxy, s).Id.ToUpperInvariant());
    private Button _beaconJump = null!;

    private void SetMode(Mode m)
    {
        _mode = m;
        _modePolitics.ButtonPressed = m == Mode.Politics;
        _modeEconomy.ButtonPressed = m == Mode.Economy;
        _modeDanger.ButtonPressed = m == Mode.Danger;
        _modeRelations.ButtonPressed = m == Mode.Relations;
        _modeCharacter.ButtonPressed = m == Mode.Character;
        if (_sim is not null && _selected >= 0) UpdateInfo(); // karakter açıklaması yalnız Karakter kipinde yazılır
        _canvas.QueueRedraw();
    }

    public void Open(Simulation sim)
    {
        _sim = sim;
        _selected = sim.CurrentSystem.Id;
        _canvas.Visible = true;
        UpdateInfo();
        _canvas.QueueRedraw();
    }

    public void Close()
    {
        if (!_canvas.Visible) return;
        _canvas.Visible = false;
        Closed?.Invoke();
    }

    public static Color RelationColor(float rep, bool ally) => ally ? new Color(1f, 0.82f, 0.35f)
        : rep < 0 ? new Color(1f, 0.3f, 0.25f) : rep < 30 ? new Color(0.7f, 0.7f, 0.75f) : rep < Round25.AllyRep ? new Color(0.45f, 0.9f, 0.5f) : new Color(0.4f, 0.85f, 1f);

    public void ShowEconomy() => SetMode(Mode.Economy);
    public void ShowRelations() => SetMode(Mode.Relations);

    /// <summary>Otomatik deneme için: sistemi seç ve hızlı atlamayı iste.</summary>
    public void SelectAndTravel(int system)
    {
        _selected = system;
        UpdateInfo();
        if (!_travel.Disabled) FastTravelRequested?.Invoke(system);
    }

    public override void _Process(double delta)
    {
        if (IsOpen) _canvas.QueueRedraw(); // nabız animasyonu
    }

    // ------------------------------------------------------------------ yerleşim

    private void Layout()
    {
        var size = _canvas.Size;
        _area = new Rect2(60, 90, size.X - 60 - 420, size.Y - 90 - 60);
        // bilinen sistemlere sığdır; çok az sistem bilinirken aşırı yakınlaşmasın diye en az galaksinin %45'i
        var all = _sim.Galaxy.Systems.Select(s => s.MapPosition).ToList();
        var known = _sim.Galaxy.Systems.Where(s => s.Known).Select(s => s.MapPosition).ToList();
        if (known.Count == 0) known = all;
        float fullSpan = Mathf.Max(all.Max(p => p.X) - all.Min(p => p.X), all.Max(p => p.Y) - all.Min(p => p.Y));
        var kmin = new Vector2(known.Min(p => p.X), known.Min(p => p.Y));
        var kmax = new Vector2(known.Max(p => p.X), known.Max(p => p.Y));
        var center = (kmin + kmax) / 2;
        var half = (kmax - kmin) / 2 * 1.15f;
        float minHalf = fullSpan * 0.45f / 2;
        half = new Vector2(Mathf.Max(half.X, minHalf), Mathf.Max(half.Y, minHalf));
        _min = center - half;
        _max = center + half;
    }

    private Vector2 ToScreen(System.Numerics.Vector2 p)
    {
        var span = _max - _min;
        float scale = Mathf.Min(_area.Size.X / Mathf.Max(span.X, 1), _area.Size.Y / Mathf.Max(span.Y, 1));
        var used = span * scale;
        var origin = _area.Position + (_area.Size - used) / 2;
        return origin + (new Vector2(p.X, p.Y) - _min) * scale;
    }

    private int SystemAt(Vector2 screen)
    {
        int best = -1;
        float bestD = 22;
        foreach (var s in _sim.Galaxy.Systems)
        {
            if (!s.Known) continue;
            float d = ToScreen(s.MapPosition).DistanceTo(screen);
            if (d < bestD) { bestD = d; best = s.Id; }
        }
        return best;
    }

    private void OnInput(InputEvent e)
    {
        if (e is InputEventMouseMotion mm)
        {
            int h = SystemAt(mm.Position);
            if (h != _hover && !_demoHover) { _hover = h; _canvas.QueueRedraw(); }
        }
        else if (e is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left } mb)
        {
            int h = SystemAt(mb.Position);
            if (h >= 0) { _selected = h; UpdateInfo(); }
        }
    }

    // ------------------------------------------------------------------ bilgi paneli

    /// <summary>Kapalı güç (Kül) sistemi, oyuncu girene kadar haritada sahipsiz görünür: cumhuriyet haritaları orayı bilmez.</summary>
    private string Shown(StarSystem s) => !s.Visited && Elders.Closed(_sim.Galaxy, s) ? "none" : s.Owner;
    private string FactionName(string owner) => Tr(_sim.Galaxy.Faction(owner).NameKey);

    /// <summary>Seçili sisteme rota çiz ya da mevcut rotayı kaldır (World.Route).</summary>
    private void ToggleRoute()
    {
        if (_selected < 0) return;
        if (_sim.RouteTarget == _selected) Route.Clear(_sim);
        else Route.Set(_sim, _selected);
        UpdateInfo();
    }

    private void UpdateInfo()
    {
        var g = _sim.Galaxy;
        if (_selected < 0) { _info.Visible = false; return; }
        _info.Visible = true;
        var s = g[_selected];
        if (!s.Visited)
        {
            _infoTitle.Text = Tr("MAP_UNKNOWN");
            // belirsiz ipucu (karar 327): sahibin türüne göre sinyal
            var kind = g.Faction(Shown(s)).Kind;
            _infoBody.Text = Tr(kind switch
            {
                FactionKind.Pirate => "MAP_HINT_PIRATE",
                FactionKind.Republic => "MAP_HINT_REPUBLIC",
                _ => "MAP_HINT_NONE",
            }) + (_sim.Mech.Rumors.Contains(s.Id) ? "\n" + Tr("MAP_RUMOR_INFO") : "")
               + (SystemTraits.Revealed(_sim, s) ? "\n" + string.Format(Tr("MAP_CHARACTER_HINT"), TraitName(s)) + " (" + Tr("TRAITGROUP_" + SystemTraits.Group(SystemTraits.Of(g, s).Id).ToUpperInvariant()) + ")" : "")
               + (s.Gates.Any(Uzay.Sim.World.AncientGates.IsAncient) || g.Systems.Any(o => o.Visited && o.Gates.Any(x => x.ToSystem == s.Id && Uzay.Sim.World.AncientGates.IsAncient(x))) ? "\n" + Tr("MAP_ANCIENT_LINK") : "");
        }
        else
        {
            _infoTitle.Text = s.Name;
            var lines = new List<string>
            {
                $"{Tr("MAP_OWNER")}: {FactionName(Shown(s))}",
                $"{Tr("MAP_DANGER")}: {Tr("MAP_DANGER_" + s.Danger)}",
                $"{Tr("MAP_CHARACTER")}: {TraitName(s)} ({Tr("TRAITGROUP_" + SystemTraits.Group(SystemTraits.Of(g, s).Id).ToUpperInvariant())})",
                _mode == Mode.Character ? Tr("SYSTRAIT_" + SystemTraits.Of(g, s).Id.ToUpperInvariant() + "_TEXT") + "\n" + string.Format(Tr("MAP_CHARACTER_JOBS"), Tr("TRAITJOB_" + SystemTraits.Group(SystemTraits.Of(g, s).Id).ToUpperInvariant())) : "",
                s.HasNest ? $"{Tr("MAP_NEST")}: {Tr(s.NestDestroyed ? "MAP_NEST_DESTROYED" : "MAP_NEST_ALIVE")}" : "",
                g.Faction(Shown(s)).Kind == FactionKind.Republic
                    ? $"{Tr("MAP_REPUTATION")}: {Reputation.Get(_sim, s.Owner):0} ({Tr(Reputation.TierKey(Reputation.Get(_sim, s.Owner)))})" : "",
                _sim.Contracts.Any(c => c.ToSystem == s.Id) ? $"{Tr("MAP_CONTRACT_TARGET")}: {string.Join(", ", _sim.Contracts.Where(c => c.ToSystem == s.Id).Select(c => c.IsEscort ? Tr("MAP_ESCORT") : c.IsField ? string.Format(Tr("MAP_JOB_" + c.Kind.ToUpperInvariant()), c.Progress, c.Kills) : c.IsSurvey ? string.Format(Tr("MAP_SURVEY"), c.Progress, c.Kills) : c.IsBounty ? string.Format(Tr("MAP_BOUNTY"), c.Progress, c.Kills) : c.Amount + " " + Tr("GOOD_" + c.Good.ToUpperInvariant())))}" : "",
                $"{Tr("MAP_PLANETS")}: {s.Planets.Count}" + (Surveys.CountDone(_sim, s.Id) > 0 ? "  " + string.Format(Tr("MAP_SURVEYED"), Surveys.CountDone(_sim, s.Id),
                    string.Join(", ", Enumerable.Range(0, s.Planets.Count).Where(i => Surveys.Done(_sim, s.Id, i)).Select(i => Surveys.Deposit(_sim, s.Id, i)).Where(d => d.richness >= 2).Select(d => Tr("GOOD_" + d.good.ToUpperInvariant())))) : ""),
                string.Join("\n", _sim.Mech.TaskGroups.Where(t => t.System == s.Id).Select(t => string.Format(Tr("MAP_TASKGROUP"), t.Id, t.Ships.Count, Tr("MISSION_" + t.Mission.ToUpperInvariant())))),
                $"{Tr("MAP_FIELDS")}: {(s.Asteroids.Count > 0 ? Tr("MAP_YES") : Tr("MAP_NO"))}",
                string.Join("\n", _sim.Mech.Outposts.Where(o => o.System == s.Id).Select(o => string.Format(Tr("MAP_OUTPOST_LINE"), Tr("GOOD_" + o.Good.ToUpperInvariant()), o.Level))),
                _sim.Mech.Derelicts.Count(d => d.System == s.Id && !d.Done) is > 0 and var dn ? string.Format(Tr("MAP_DERELICT_LINE"), dn) : "",
                _sim.Mech.Castaways.Any(c => c.System == s.Id && !c.Done) ? Tr("MAP_CASTAWAY_LINE") : "",
                _sim.Mech.AncientCaches.Contains(s.Id) ? Tr("MAP_CACHE_TAKEN") : "",
                _sim.Mech.Beacons.Contains(s.Id) ? Tr("MAP_BEACON_LINE") : "",
                string.Join("\n", _sim.Mech.Bases.Where(b => b.System == s.Id).Select(b => string.Format(Tr("MAP_BASE_LINE"), b.Id, Tr("BASE_ROLE_" + b.Role.ToUpperInvariant()), b.Modules.Count))),
                string.Join("\n", _sim.Mech.Colonies.Where(c => c.System == s.Id).Select(c => string.Format(Tr("MAP_COLONY_LINE"), c.Planet + 1, c.Pop))),
                g.Faction(Shown(s)).Kind == FactionKind.Republic && _mode == Mode.Relations
                    ? string.Format(Tr("MAP_RELATION_LINE"), Tr("DIPLO_STANCE_" + EmpirePanel.Stance(Reputation.Get(_sim, s.Owner), _sim.Mech.Allies.Contains(s.Owner)))) : "",
                _sim.Mech.Armada is { } am && am.System == s.Id ? string.Format(Tr("MAP_ARMADA_LINE"), (int)(am.Timer / 60)) : "",
                string.Join("\n", _sim.Mech.Uniques.Where(u => u.Known && u.System == s.Id).Select(u => string.Format(Tr(u.Done ? "MAP_UNIQUE_DONE" : "MAP_UNIQUE"), Tr("UNIQUE_" + u.Id.ToUpperInvariant())))),
                s.Gates.Any(Uzay.Sim.World.AncientGates.IsAncient) ? Tr("MAP_ANCIENT_LINK") : "",
                "",
                Tr("MAP_STATIONS") + ":",
            };
            if (s.Stations.Count == 0) lines.Add("  —");
            lines.AddRange(s.Stations.Select(st => "  " + WorldDecor.StationName(st)));
            _infoBody.Text = string.Join("\n", lines);
        }

        _probe.Visible = !s.Visited;
        var bj = Round21.CanBeaconJump(_sim, s.Id);
        _beaconJump.Visible = _sim.Mech.Beacons.Contains(s.Id) && s.Id != _sim.CurrentSystem.Id;
        _beaconJump.Disabled = bj != TradeResult.Ok;
        _beaconJump.TooltipText = bj switch
        {
            TradeResult.Ok => string.Format(Tr("MAP_BEACON_JUMP_TIP"), Round21.BeaconJumpCost),
            TradeResult.NeedsYard => Tr("WHY_BEACON_JUMP_NO_BEACON"),
            TradeResult.NotEnoughCredits => string.Format(Tr("WHY_BEACON_CREDITS"), Round21.BeaconJumpCost),
            TradeResult.NoFuel => string.Format(Tr("WHY_NO_FUEL"), Fuel.BeaconCost),
            _ => _sim.Mech.BeaconJumpCd > 0 ? string.Format(Tr("WHY_COOLDOWN"), _sim.Mech.BeaconJumpCd) : Tr("WHY_BEACON_JUMP_BATTLE"),
        };
        _probe.Disabled = _sim.Mech.Probes <= 0 || !Probes.CanTarget(_sim, s.Id);
        _probe.Text = string.Format(Tr("MAP_PROBE_N"), _sim.Mech.Probes);
        if (s.Visited) _infoBody.Text += "\n" + string.Format(Tr("MAP_STARS"), Journal.Stars(_sim, s), 3);

        bool here = _selected == _sim.CurrentSystem.Id;
        var path = s.Visited && !here ? g.Path(_sim.CurrentSystem.Id, _selected, onlyVisited: true) : null;
        bool atGate = _sim.PlayerGate() is not null;
        _travel.Visible = !here;
        var plan = here ? null : Route.Plan(_sim, _selected);
        _route.Visible = !here;
        _route.Disabled = plan is null;
        _route.Text = _sim.RouteTarget == _selected ? Tr("MAP_ROUTE_CLEAR")
            : plan is null ? Tr("MAP_ROUTE_NONE") : string.Format(Tr("MAP_ROUTE_SET_N"), plan.Count);
        _travel.Disabled = path is null || !atGate;
        _travelNote.Text = here ? Tr("MAP_YOU_ARE_HERE")
            : !s.Visited ? Tr("MAP_TRAVEL_UNVISITED")
            : path is null ? Tr("MAP_TRAVEL_NO_PATH")
            : !atGate ? string.Format(Tr("MAP_TRAVEL_NEED_GATE"), path.Count)
            : string.Format(Tr("MAP_TRAVEL_COST"), path.Count, path.Count * g.Def.HopSeconds);
        _canvas.QueueRedraw();
    }

    // ------------------------------------------------------------------ çizim

    // ---- gökyüzü (kullanıcı 14.12: harita arkasında yıldızlar, uzay, bulutsu; düz ızgara yerine derin uzay) ----
    private struct SkyStar { public Vector2 P; public float R, Ph, Sp; public Color C; }
    private struct SkyCloud { public System.Numerics.Vector2 G; public float R, Ph; public Color C; }
    private List<SkyStar>? _skyStars;
    private List<SkyCloud>? _skyClouds;
    private int _skyFor = -1;

    private void BuildSky()
    {
        var g = _sim!.Galaxy;
        _skyFor = g.Systems.Count;
        var rng = new Random(g.Systems.Count * 7919 + (int)(g.Systems[0].MapPosition.X * 13f));
        _skyStars = new List<SkyStar>();
        Color[] tint = { new(0.75f, 0.85f, 1f), new(1f, 0.95f, 0.85f), new(1f, 0.8f, 0.6f), new(0.8f, 0.75f, 1f), new(0.7f, 1f, 0.95f) };
        // üç derinlik: toz (çok, sönük), orta, yakın (az, parlak, ışık haçlı). Konum 0..1 ekran oranı.
        for (int i = 0; i < 900; i++)
        {
            float depth = i < 620 ? 0 : i < 850 ? 1 : 2;
            // yıldızların üçte biri çapraz bir kuşakta toplanır (samanyolu bandı)
            float x = (float)rng.NextDouble(), y = (float)rng.NextDouble();
            if (i % 3 == 0) { float u = (float)rng.NextDouble(); float off = ((float)rng.NextDouble() + (float)rng.NextDouble() - 1f) * 0.16f; x = u; y = 0.78f - u * 0.56f + off; }
            _skyStars.Add(new SkyStar
            {
                P = new Vector2(x, y), R = depth == 0 ? 0.6f + (float)rng.NextDouble() * 0.5f : depth == 1 ? 1f + (float)rng.NextDouble() * 0.8f : 1.6f + (float)rng.NextDouble() * 1.2f,
                Ph = (float)rng.NextDouble() * 6.28f, Sp = 0.4f + (float)rng.NextDouble() * 1.6f,
                C = new Color(tint[rng.Next(tint.Length)], depth == 0 ? 0.28f + (float)rng.NextDouble() * 0.25f : depth == 1 ? 0.55f + (float)rng.NextDouble() * 0.3f : 0.95f),
            });
        }
        // bulutsular galaksi koordinatına bağlı: harita açıldıkça aynı yerde kalır
        float minX = g.Systems.Min(q => q.MapPosition.X), maxX = g.Systems.Max(q => q.MapPosition.X), minY = g.Systems.Min(q => q.MapPosition.Y), maxY = g.Systems.Max(q => q.MapPosition.Y);
        float span = Mathf.Max(maxX - minX, maxY - minY);
        Color[] neb = { new(0.16f, 0.55f, 0.7f), new(0.6f, 0.22f, 0.62f), new(0.85f, 0.45f, 0.2f), new(0.25f, 0.3f, 0.8f), new(0.15f, 0.65f, 0.5f), new(0.75f, 0.25f, 0.35f) };
        _skyClouds = new List<SkyCloud>();
        for (int i = 0; i < 26; i++)
        {
            // çekirdekler kümeler halinde: her 4 bulut bir merkezin çevresinde
            var core = new System.Numerics.Vector2(minX + (float)rng.NextDouble() * (maxX - minX), minY + (float)rng.NextDouble() * (maxY - minY));
            var col = neb[rng.Next(neb.Length)];
            for (int k = 0; k < 4; k++)
                _skyClouds.Add(new SkyCloud
                {
                    G = core + new System.Numerics.Vector2(((float)rng.NextDouble() - 0.5f) * span * 0.16f, ((float)rng.NextDouble() - 0.5f) * span * 0.12f),
                    R = span * (0.07f + (float)rng.NextDouble() * 0.1f), Ph = (float)rng.NextDouble() * 6.28f,
                    C = col.Lerp(neb[rng.Next(neb.Length)], (float)rng.NextDouble() * 0.35f),
                });
        }
    }

    private void DrawSky(Vector2 size, float t)
    {
        var g = _sim!.Galaxy;
        if (_skyStars is null || _skyFor != g.Systems.Count) BuildSky();
        // zemin: lacivertten mora düşey geçiş
        var top = new Color(0.015f, 0.022f, 0.05f); var bot = new Color(0.045f, 0.02f, 0.065f);
        _canvas.DrawPolygon(new[] { Vector2.Zero, new Vector2(size.X, 0), size, new Vector2(0, size.Y) }, new[] { top, top, bot, bot });
        // samanyolu bandı: çapraz geniş soluk ışık
        for (int i = 0; i < 9; i++)
        {
            float u = i / 8f;
            var c = new Vector2(size.X * u, size.Y * (0.78f - u * 0.56f));
            Glow.Disc(_canvas, c, size.Y * 0.34f, new Color(0.35f, 0.42f, 0.75f, 0.05f));
            Glow.Disc(_canvas, c, size.Y * 0.16f, new Color(0.8f, 0.7f, 0.9f, 0.035f));
        }
        float unit = (ToScreen(new System.Numerics.Vector2(1, 0)) - ToScreen(System.Numerics.Vector2.Zero)).X;
        foreach (var c in _skyClouds!)
        {
            var p = ToScreen(c.G) + new Vector2(Mathf.Sin(t * 0.05f + c.Ph), Mathf.Cos(t * 0.04f + c.Ph)) * 6f;
            float r = c.R * unit;
            if (p.X < -r || p.Y < -r || p.X > size.X + r || p.Y > size.Y + r) continue;
            float a = 0.085f + 0.02f * Mathf.Sin(t * 0.2f + c.Ph);
            Glow.Disc(_canvas, p, r, new Color(c.C, a));
            Glow.Disc(_canvas, p + new Vector2(r * 0.18f, -r * 0.1f), r * 0.45f, new Color(c.C.Lightened(0.35f), a * 0.8f));
        }
        // keşfedilmemiş sistemler: adsız, çizgisiz uzak ışıklar (galaksinin büyüklüğü sezilsin, bilgi vermesin)
        foreach (var s in g.Systems)
        {
            if (s.Known) continue;
            var p = ToScreen(s.MapPosition);
            if (p.X < 0 || p.Y < 0 || p.X > size.X || p.Y > size.Y) continue;
            float tw = 0.5f + 0.25f * Mathf.Sin(t * 0.9f + s.Id * 1.7f);
            Glow.Disc(_canvas, p, 7f, new Color(0.7f, 0.8f, 1f, 0.16f * tw));
            _canvas.DrawRect(new Rect2(p - new Vector2(1, 1), new Vector2(2, 2)), new Color(0.85f, 0.9f, 1f, 0.5f * tw));
        }
        foreach (var st in _skyStars!)
        {
            var p = st.P * size;
            float tw = 0.75f + 0.25f * Mathf.Sin(t * st.Sp + st.Ph);
            if (st.R < 1.6f) _canvas.DrawRect(new Rect2(p, new Vector2(st.R, st.R)), new Color(st.C, st.C.A * tw));
            else
            {
                Glow.Disc(_canvas, p, st.R * 4.5f, new Color(st.C, 0.22f * tw));
                _canvas.DrawRect(new Rect2(p - new Vector2(st.R, st.R) * 0.5f, new Vector2(st.R, st.R)), new Color(1, 1, 1, tw));
                if (st.R > 2.3f)
                {
                    _canvas.DrawLine(p - new Vector2(st.R * 3.2f, 0), p + new Vector2(st.R * 3.2f, 0), new Color(st.C, 0.3f * tw), 1f);
                    _canvas.DrawLine(p - new Vector2(0, st.R * 3.2f), p + new Vector2(0, st.R * 3.2f), new Color(st.C, 0.3f * tw), 1f);
                }
            }
        }
        // bulunduğun sistemden menzil halkaları (deniz haritası hissi)
        var here = ToScreen(_sim.CurrentSystem.MapPosition);
        for (int k = 1; k <= 4; k++) _canvas.DrawArc(here, k * size.Y * 0.16f, 0, Mathf.Tau, 96, new Color(0.7f, 0.85f, 1f, 0.05f), 1f, true);
        // kenar kararması
        var clear = new Color(0, 0, 0, 0); var dark = new Color(0, 0, 0, 0.55f); float vw = size.X * 0.14f, vh = size.Y * 0.16f;
        _canvas.DrawPolygon(new[] { Vector2.Zero, new Vector2(vw, 0), new Vector2(vw, size.Y), new Vector2(0, size.Y) }, new[] { dark, clear, clear, dark });
        _canvas.DrawPolygon(new[] { new Vector2(size.X - vw, 0), new Vector2(size.X, 0), size, new Vector2(size.X - vw, size.Y) }, new[] { clear, dark, dark, clear });
        _canvas.DrawPolygon(new[] { Vector2.Zero, new Vector2(size.X, 0), new Vector2(size.X, vh), new Vector2(0, vh) }, new[] { dark, dark, clear, clear });
        _canvas.DrawPolygon(new[] { new Vector2(0, size.Y - vh), new Vector2(size.X, size.Y - vh), size, new Vector2(0, size.Y) }, new[] { clear, clear, dark, dark });
    }

    private void DrawMap()
    {
        if (_sim is null) return;
        Layout();
        var g = _sim.Galaxy;
        var size = _canvas.Size;
        var font = ThemeDB.FallbackFont;
        float t = (float)Time.GetTicksMsec() / 1000f;
        var ink = new Color(0.05f, 0.05f, 0.08f);

        DrawSky(size, t);

        // 14.12 bölge atmosferi: her kipte, ziyaret edilen sistemlerin çevresinde sahibinin renginde çok soluk pus (bölgeler ayrı hissedilsin)
        if (_mode != Mode.Politics)
            foreach (var s in g.Systems.Where(s => s.Visited))
            {
                var f = g.Faction(Shown(s));
                if (f.Kind == FactionKind.None) continue;
                Glow.Disc(_canvas, ToScreen(s.MapPosition), 130f, new Color(Color.FromString(f.Color, Colors.Gray), 0.07f));
            }
        // sahip bölgeleri (karar 388: renk + yumuşak bölge)
        if (_mode == Mode.Politics)
            foreach (var s in g.Systems.Where(s => s.Visited))
            {
                var f = g.Faction(Shown(s));
                if (f.Kind == FactionKind.None) continue;
                var c = Color.FromString(f.Color, Colors.Gray);
                var p = ToScreen(s.MapPosition);
                Glow.Disc(_canvas, p, 95f, new Color(c, 0.2f));
            }

        if (_mode == Mode.Character)
            foreach (var s in g.Systems.Where(s => SystemTraits.Revealed(_sim, s)))
                Glow.Disc(_canvas, ToScreen(s.MapPosition), s.Visited ? 80f : 50f, new Color(TraitColor(SystemTraits.Group(SystemTraits.Of(g, s).Id)), s.Visited ? 0.22f : 0.1f));

        if (_mode == Mode.Danger)
            foreach (var s in g.Systems.Where(s => s.Visited))
            {
                var p = ToScreen(s.MapPosition);
                var c = DangerColor(s.Danger + (s.HasNest && !s.NestDestroyed ? 1 : 0));
                for (int k = 3; k >= 1; k--) _canvas.DrawCircle(p, 18 + k * 12, new Color(c, 0.07f));
            }

        if (_mode == Mode.Relations)
        {
            foreach (var s in g.Systems.Where(s => s.Visited || s.Known))
            {
                var f = g.Faction(Shown(s));
                if (f.Kind != FactionKind.Republic) continue;
                var c = RelationColor(Reputation.Get(_sim, s.Owner), _sim.Mech.Allies.Contains(s.Owner));
                var p = ToScreen(s.MapPosition);
                for (int k = 3; k >= 1; k--) _canvas.DrawCircle(p, 20 + k * 13, new Color(c, 0.07f));
            }
            // bağlı üsler arası ağ hattı (karar 469)
            var bases = _sim.Mech.Bases;
            for (int i = 0; i < bases.Count; i++)
                for (int j = i + 1; j < bases.Count; j++)
                {
                    if (bases[i].System == bases[j].System) continue;
                    if (g.Path(bases[i].System, bases[j].System) is not { } path || path.Count > Round25.LinkJumps) continue;
                    _canvas.DrawDashedLine(ToScreen(g[bases[i].System].MapPosition), ToScreen(g[bases[j].System].MapPosition), new Color(1f, 0.85f, 0.45f, 0.75f), 3f, 7f, true);
                }
        }

        // kapı hatları: ziyaret edilen sistemlerin kapıları bilinir
        foreach (var s in g.Systems.Where(s => s.Visited))
            foreach (var gate in s.Gates)
            {
                var o = g[gate.ToSystem];
                if (o.Visited && o.Id < s.Id) continue; // iki kez çizme
                var a = ToScreen(s.MapPosition);
                var b = ToScreen(o.MapPosition);
                if (Uzay.Sim.World.GateClosure.IsClosed(_sim, gate))
                {
                    // kapalı kapı (görev 40): kırmızı kesik çizgi + ortada çarpı
                    _canvas.DrawDashedLine(a, b, new Color(1f, 0.3f, 0.25f, 0.85f), 3f, 6f, true);
                    var m = (a + b) / 2;
                    _canvas.DrawLine(m + new Vector2(-6, -6), m + new Vector2(6, 6), new Color(1f, 0.3f, 0.25f), 3f, true);
                    _canvas.DrawLine(m + new Vector2(-6, 6), m + new Vector2(6, -6), new Color(1f, 0.3f, 0.25f), 3f, true);
                }
                else if (Uzay.Sim.World.AncientGates.IsAncient(gate)) // kadim kapı (görev 179): turkuaz, kalın, nabızlı
                {
                    float ap = 0.55f + 0.35f * Mathf.Sin(t * 3f);
                    _canvas.DrawLine(a, b, new Color(0.35f, 0.95f, 1f, 0.18f), 9f, true);
                    _canvas.DrawDashedLine(a, b, new Color(0.45f, 0.95f, 1f, ap), 3f, 10f, true);
                }
                else if (o.Visited && _mode == Mode.Danger) _canvas.DrawLine(a, b, new Color(DangerColor(Math.Max(s.Danger, o.Danger)), 0.8f), 4f, true);
                else if (o.Visited) { _canvas.DrawLine(a, b, new Color(0.45f, 0.7f, 1f, 0.12f), 9f, true); _canvas.DrawLine(a, b, new Color(0.8f, 0.9f, 1f, 0.6f), 2f, true); }
                else _canvas.DrawDashedLine(a, b, new Color(0.75f, 0.85f, 1f, 0.3f), 2f, 8f, true);
            }

        // rota (karar 403): altın kesikli olmayan kalın hat, sıradaki atlama nabız gibi
        if (_sim.RouteTarget is { } rt && Route.Plan(_sim, rt) is { Count: > 0 } rp)
        {
            var prev = ToScreen(_sim.CurrentSystem.MapPosition);
            float pulse = 0.6f + 0.4f * Mathf.Sin(t * 5f);
            for (int i = 0; i < rp.Count; i++)
            {
                var next = ToScreen(g[rp[i]].MapPosition);
                _canvas.DrawLine(prev, next, new Color(1f, 0.8f, 0.3f, i == 0 ? pulse : 0.85f), 6f, true);
                prev = next;
            }
            _canvas.DrawArc(prev, 27, 0, Mathf.Tau, 40, new Color(1f, 0.8f, 0.3f, 0.95f), 3f, true);
        }

        foreach (var s in g.Systems.Where(s => s.Known))
        {
            var p = ToScreen(s.MapPosition);
            bool hover = s.Id == _hover, sel = s.Id == _selected;
            if (_sim.Mech.Armada is { } arm && arm.System == s.Id) // korsan armadası hedefi (görev 395): kırmızı nabız
            {
                float ap = 0.55f + 0.45f * Mathf.Sin((float)Time.GetTicksMsec() / 220f);
                _canvas.DrawArc(p, 20, 0, Mathf.Tau, 32, new Color(1f, 0.25f, 0.2f, ap), 3f, true);
                DrawText(font, p + new Vector2(0, -24), Tr("MAP_ARMADA"), 13, new Color(1f, 0.4f, 0.35f));
            }
            if (SystemTraits.Revealed(_sim, s))
            {
                // sistem karakteri: her kipte küçük simge (yıldızın solunda); Karakter kipinde büyük simge + ad. Söylenti = soluk, yalnız çerçeve.
                string grp = SystemTraits.Group(SystemTraits.Of(g, s).Id);
                bool big = _mode == Mode.Character;
                DrawTrait(p + new Vector2(big ? -40 : -38, 0), grp, big ? 9f : 5.5f, s.Visited ? (big ? 1f : 0.8f) : 0.55f, !s.Visited);
                if (big) DrawText(font, p + new Vector2(0, s.Visited ? (s.Mega is null ? 68 : 84) : 30), TraitName(s) + (s.Visited ? "" : " ?"), 13, new Color(TraitColor(grp), s.Visited ? 0.95f : 0.6f));
            }
            int nBase = _sim.Mech.Bases.Count(b => b.System == s.Id), nc = _sim.Mech.Colonies.Count(c => c.System == s.Id);
            if (nBase > 0) // oyuncu üssü (görev 611): altın kare, saldırı altındaysa kırmızı
            {
                bool hit = _sim.Mech.SiteAlert is { } sa && sa.System == s.Id;
                var bc = hit ? new Color(1f, 0.3f, 0.25f) : new Color(1f, 0.82f, 0.4f);
                _canvas.DrawRect(new Rect2(p + new Vector2(10, -16), new Vector2(8, 8)), bc, true);
                _canvas.DrawRect(new Rect2(p + new Vector2(10, -16), new Vector2(8, 8)), ink, false, 1.5f);
                if (nBase > 1) _canvas.DrawRect(new Rect2(p + new Vector2(20, -16), new Vector2(8, 8)), bc, true);
            }
            if (nc > 0) // koloni: yeşil nokta
            {
                _canvas.DrawCircle(p + new Vector2(-14, -12), 4.5f, new Color(0.45f, 0.95f, 0.5f));
                _canvas.DrawArc(p + new Vector2(-14, -12), 4.5f, 0, Mathf.Tau, 16, ink, 1.5f, true);
            }
            if (_sim.Mech.Beacons.Contains(s.Id)) // derin uzay işaretçisi (görev 447): camgöbeği elmas
            {
                var bc = new Color(0.4f, 0.95f, 0.9f, 0.9f);
                _canvas.DrawPolyline(new[] { p + new Vector2(0, -15), p + new Vector2(6, -9), p + new Vector2(0, -3), p + new Vector2(-6, -9), p + new Vector2(0, -15) }, bc, 2f, true);
            }
            if (!s.Visited)
            {
                _canvas.DrawArc(p, 9, 0, Mathf.Tau, 24, new Color(0.7f, 0.7f, 0.75f, 0.6f), 2f, true);
                DrawText(font, p + new Vector2(0, 5), "?", 16, new Color(0.8f, 0.8f, 0.85f, 0.8f));
                if (_sim.Mech.Rumors.Contains(s.Id)) // söylenti (görev 109/190): altın halka
                    _canvas.DrawArc(p, 14, 0, Mathf.Tau, 24, new Color(1f, 0.85f, 0.4f, 0.8f), 2f, true);
                if (s.Mega == "silent_gate" && Uzay.Sim.World.Lore.Found(_sim) >= Uzay.Sim.World.Lore.RevealAt)
                {
                    // 5. parçadan sonra Sessiz Kapı'nın yeri bilinir (karar 350)
                    float sp = 0.6f + 0.4f * Mathf.Sin((float)Time.GetTicksMsec() / 300f);
                    _canvas.DrawArc(p, 16, 0, Mathf.Tau, 32, new Color(0.45f, 0.95f, 1f, sp), 3f, true);
                    DrawText(font, p + new Vector2(0, 68), Tr("MEGA_SILENT_GATE"), 13, new Color(0.45f, 0.95f, 1f));
                }
            }
            else
            {
                var st = g.Def.StarTypes.FirstOrDefault(x => x.Id == s.StarType);
                var sc = Color.FromString(st?.Color ?? "#ffd76a", Colors.Yellow);
                var f = g.Faction(Shown(s));
                var oc = Color.FromString(f.Color, Colors.Gray);
                _canvas.DrawArc(p, 15, 0, Mathf.Tau, 32, f.Kind == FactionKind.None ? new Color(1, 1, 1, 0.25f) : oc, 3f, true);
                if (s.Nebula is { } nb) // bulutsu (görev 46): sistemin ardında renkli sis
                    for (int k = 3; k >= 1; k--) _canvas.DrawCircle(p + new Vector2(8, -4), 14 + k * 6, new Color(nb.Kind == "ion" ? new Color(0.35f, 0.6f, 1f) : new Color(0.95f, 0.65f, 0.3f), 0.07f));
                float stw = 0.85f + 0.15f * Mathf.Sin(t * 1.3f + s.Id);
                Glow.Disc(_canvas, p, 34f, new Color(sc, 0.3f * stw));
                Glow.Disc(_canvas, p, 15f, new Color(sc.Lightened(0.4f), 0.45f), Glow.Hot);
                DrawStarShape(p, s.StarType, 9, sc, ink);
                if (_sim.Contracts.Any(c => c.ToSystem == s.Id))
                {
                    // sözleşme hedefi (karar 403: isteğe bağlı hedef işareti)
                    float pulse = 0.6f + 0.4f * Mathf.Sin((float)Time.GetTicksMsec() / 250f);
                    _canvas.DrawArc(p, 22, 0, Mathf.Tau, 40, new Color(1f, 0.85f, 0.3f, pulse), 3f, true);
                    bool hunt = _sim.Contracts.Any(c => c.ToSystem == s.Id && c.IsBounty);
                    if (ShipArt.Icon(hunt ? "ui_danger" : "ui_cargo") is { } ci) _canvas.DrawTextureRect(ci, new Rect2(p + new Vector2(-30, -30), new Vector2(20, 20)), false);
                }
                if (_sim.Mech.LostMarkers.Any(m => m.System == s.Id)) // kayıp filo gemisi (görev 105): kırmızı çarpı
                {
                    var lc = new Color(0.95f, 0.3f, 0.25f);
                    var lp = p + new Vector2(22, -22);
                    _canvas.DrawLine(lp + new Vector2(-6, -6), lp + new Vector2(6, 6), lc, 3f);
                    _canvas.DrawLine(lp + new Vector2(-6, 6), lp + new Vector2(6, -6), lc, 3f);
                }
                if (_sim.Mech.Rumors.Contains(s.Id) && !s.Visited) // söylenti (görev 109): soru işareti
                    _canvas.DrawString(ThemeDB.FallbackFont, p + new Vector2(16, 6), "?", HorizontalAlignment.Left, -1, 22, new Color(1f, 0.85f, 0.4f));
                if (_sim.Mech.Outposts.Where(o => o.System == s.Id).ToList() is { Count: > 0 } ops) // karakol (görev 181): yeşil kare + seviye
                {
                    var opc = ops.Any(o => o.DamagedUntil >= _sim.Day) ? new Color(1f, 0.55f, 0.3f) : new Color(0.5f, 0.95f, 0.55f);
                    var op = p + new Vector2(20, 14);
                    _canvas.DrawRect(new Rect2(op - new Vector2(5, 5), new Vector2(10, 10)), opc);
                    DrawText(font, op + new Vector2(13, 5), ops.Max(o => o.Level).ToString(), 12, opc);
                }
                if (_sim.Mech.Derelicts.Any(d => d.System == s.Id && !d.Done)) // terk edilmiş gemi (görev 171): soluk gemi okları
                {
                    var dp = p + new Vector2(-24, -14);
                    _canvas.DrawColoredPolygon(new[] { dp + new Vector2(7, 0), dp + new Vector2(-5, -5), dp + new Vector2(-3, 0), dp + new Vector2(-5, 5) }, new Color(0.7f, 0.75f, 0.85f, 0.8f));
                }
                if (_sim.Mech.TaskGroups.Any(tg => tg.System == s.Id)) // uzak görev grubu (görev 181): mor elmas
                {
                    var gp = p + new Vector2(0, -26);
                    _canvas.DrawColoredPolygon(new[] { gp + new Vector2(0, -6), gp + new Vector2(6, 0), gp + new Vector2(0, 6), gp + new Vector2(-6, 0) }, new Color(0.75f, 0.55f, 1f));
                }
                if (_sim.Mech.Scouts.Any(t => t.ToSystem == s.Id)) // keşifte gemi (görev 104)
                    _canvas.DrawArc(p, 26, 0, Mathf.Tau, 40, new Color(0.5f, 0.9f, 1f, 0.8f), 2f, true);
                if (s.Hazard is { } hz) // tehlike bölgesi (görev 61): küçük renkli üçgen
                {
                    var hc = hz.Kind == "radiation" ? new Color(0.78f, 0.95f, 0.25f) : new Color(0.7f, 0.45f, 1f);
                    var hp0 = p + new Vector2(-22, 14);
                    _canvas.DrawColoredPolygon(new[] { hp0 + new Vector2(0, -6), hp0 + new Vector2(6, 5), hp0 + new Vector2(-6, 5) }, hc);
                }
                if (s.Mega is { } mega) // megayapı (görev 60): sistemin altında küçük simge + ad
                {
                    var mc = mega == "silent_gate" ? new Color(0.45f, 0.95f, 1f) : new Color(1f, 0.74f, 0.32f);
                    if (mega == "silent_gate") { _canvas.DrawArc(p, 20, 0, Mathf.Tau, 32, mc, 2f, true); }
                    else if (mega == "broken_ring") for (int k = 0; k < 4; k++) _canvas.DrawArc(p, 19, k * Mathf.Tau / 4, k * Mathf.Tau / 4 + 1.0f, 8, mc, 2f, true);
                    else for (int k = 0; k < 8; k++) _canvas.DrawLine(p + Vector2.FromAngle(k * Mathf.Tau / 8) * 12, p + Vector2.FromAngle(k * Mathf.Tau / 8 + 0.3f) * 17, mc, 1.5f);
                    DrawText(font, p + new Vector2(0, 68), Tr("MEGA_" + mega.ToUpperInvariant()), 13, mc);   // v0.70: adın ve keşif yıldızlarının altında (eskiden üst üste biniyordu)
                }
                if (s.Visited && (s.Ruin is not null && !_sim.Lore.Contains("ruin:" + s.Id) || s.InscribedGate is { } ig && !_sim.Lore.Contains("gate:" + ig)))
                    DrawText(font, p + new Vector2(18, 20), "◈", 14, new Color(0.45f, 0.95f, 1f)); // okunmamış kadim yer
                if (_sim.Beacons.Any(b => b.System == s.Id))
                {
                    // kurtarma sinyali (görev 39): yeşil yanıp sönen halka
                    float bp = 0.5f + 0.5f * Mathf.Sin((float)Time.GetTicksMsec() / 180f);
                    _canvas.DrawArc(p, 26, 0, Mathf.Tau, 40, new Color(0.4f, 1f, 0.55f, bp), 3f, true);
                    DrawText(font, p + new Vector2(0, -32), "SOS", 14, new Color(0.5f, 1f, 0.6f));
                }
                if (s.HasNest && ShipArt.Icon("ui_danger") is { } nestIcon)
                    _canvas.DrawTextureRect(nestIcon, new Rect2(p + new Vector2(10, -30), new Vector2(20, 20)), false,
                        s.NestDestroyed ? new Color(1, 1, 1, 0.3f) : Colors.White);
                if (_sim.Mech.Uniques.Any(u => u.Known && !u.Done && u.System == s.Id))
                {
                    // benzersiz olay (kullanıcı 13.12): pembe dönen yıldız
                    float ut = (float)Time.GetTicksMsec() / 1000f;
                    var pts = new Vector2[10];
                    for (int q = 0; q < 10; q++) pts[q] = p + new Vector2(-24, -24) + Vector2.FromAngle(ut + q * Mathf.Pi / 5) * (q % 2 == 0 ? 9f : 4f);
                    _canvas.DrawColoredPolygon(pts, new Color(1f, 0.45f, 0.85f));
                }
                if (s.Visited)
                {
                    // keşif yıldızları (görev 238): gezildi, gezegenler tarandı, bekleyen keşif kalmadı
                    int stars = Journal.Stars(_sim, s);
                    for (int k = 0; k < 3; k++)
                    {
                        var c0 = p + new Vector2(-12 + k * 12, 50);
                        var pts = new Vector2[10];
                        for (int q = 0; q < 10; q++) pts[q] = c0 + Vector2.FromAngle(-Mathf.Pi / 2 + q * Mathf.Pi / 5) * (q % 2 == 0 ? 5f : 2.2f);
                        _canvas.DrawColoredPolygon(pts, k < stars ? new Color(1f, 0.85f, 0.35f) : new Color(1f, 1f, 1f, 0.15f));
                    }
                }
                DrawText(font, p + new Vector2(0, 34), s.Name, hover || sel ? 20 : 17, hover || sel ? UiTheme.TextStrong : new Color(0.88f, 0.92f, 1f, 0.88f));

                if (_mode == Mode.Economy)
                {
                    float x0 = p.X - s.Stations.Count * 7 + 1;
                    for (int i = 0; i < s.Stations.Count; i++)
                    {
                        var kc = KindColors.GetValueOrDefault(s.Stations[i].Def.Kind, KindColors[""]);
                        var r = new Rect2(x0 + i * 14, p.Y - 34, 11, 11);
                        _canvas.DrawRect(r, kc);
                        _canvas.DrawRect(r, ink, false, 2f);
                    }
                    if (s.Asteroids.Any(a => a.Amount > 0))
                        _canvas.DrawCircle(p + new Vector2(20, 12), 5, new Color("#a07850"));
                }
            }
            if (sel) _canvas.DrawArc(p, 21, 0, Mathf.Tau, 32, new Color(1f, 1f, 0.8f, 0.9f), 2f, true);
            if (s.Id == _sim.CurrentSystem.Id)
            {
                float pulse = 24 + Mathf.Sin(t * 4) * 3;
                _canvas.DrawArc(p, pulse, 0, Mathf.Tau, 40, new Color(0.5f, 1f, 0.6f, 0.95f), 3f, true);
                DrawText(font, p + new Vector2(0, -44), Tr("MAP_YOU"), 16, new Color(0.6f, 1f, 0.7f));
            }
        }

        // imleç altındaki sistemin karakter ipucu (her kipte): ad + tek satır açıklama
        if (_hover >= 0 && g[_hover] is { } hs && SystemTraits.Revealed(_sim, hs))
        {
            var td = SystemTraits.Of(g, hs);
            string grp = SystemTraits.Group(td.Id);
            string head = TraitName(hs) + "  ·  " + Tr("TRAITGROUP_" + grp.ToUpperInvariant());
            string body = hs.Visited ? Tr("SYSTRAIT_" + td.Id.ToUpperInvariant() + "_TEXT") + "\n" + string.Format(Tr("MAP_CHARACTER_JOBS"), Tr("TRAITJOB_" + grp.ToUpperInvariant()))
                : string.Format(Tr("MAP_CHARACTER_HINT"), TraitName(hs));
            const float tw = 300f;
            var bs = font.GetMultilineStringSize(body, HorizontalAlignment.Left, tw - 20, 14);
            var hp = ToScreen(hs.MapPosition) + new Vector2(30, -34 - bs.Y);
            var box = new Rect2(hp, new Vector2(tw, bs.Y + 40));
            if (box.End.X > size.X - 400) box.Position = new Vector2(ToScreen(hs.MapPosition).X - tw - 54, box.Position.Y);
            if (box.Position.Y < 64) box.Position = new Vector2(box.Position.X, 64);
            _canvas.DrawRect(box, new Color(0.06f, 0.07f, 0.1f, 0.93f));
            _canvas.DrawRect(box, new Color(TraitColor(grp), 0.85f), false, 1.5f);
            DrawTrait(box.Position + new Vector2(16, 17), grp, 6f, 1f);
            _canvas.DrawString(font, box.Position + new Vector2(30, 22), head, HorizontalAlignment.Left, tw - 36, 15, TraitColor(grp));
            _canvas.DrawMultilineString(font, box.Position + new Vector2(10, 44), body, HorizontalAlignment.Left, tw - 20, 14, -1, new Color(0.9f, 0.9f, 0.86f));
        }

        // lejant
        var ly = size.Y - 40f;
        if (_mode == Mode.Character)
        {
            float lx = 60;
            foreach (var grp in SystemTraits.Groups)
            {
                DrawTrait(new Vector2(lx + 6, ly - 5), grp, 6f, 1f);
                string text = Tr("TRAITGROUP_" + grp.ToUpperInvariant());
                _canvas.DrawString(font, new Vector2(lx + 20, ly), text, HorizontalAlignment.Left, -1, 16, new Color(0.9f, 0.88f, 0.8f));
                lx += 40 + font.GetStringSize(text, HorizontalAlignment.Left, -1, 16).X;
            }
        }
        else if (_mode == Mode.Economy)
        {
            float lx = 60;
            foreach (var kind in new[] { "mining", "forge", "farm", "trade", "frontier" })
            {
                _canvas.DrawRect(new Rect2(lx, ly - 11, 11, 11), KindColors[kind]);
                string text = Tr("MAP_KIND_" + kind.ToUpperInvariant());
                _canvas.DrawString(font, new Vector2(lx + 16, ly), text, HorizontalAlignment.Left, -1, 16, new Color(0.9f, 0.88f, 0.8f));
                lx += 30 + font.GetStringSize(text, HorizontalAlignment.Left, -1, 16).X;
            }
        }
        else
        {
            float lx = 60;
            foreach (var f in g.Def.Factions)
            {
                var c = Color.FromString(f.Color, Colors.Gray);
                _canvas.DrawArc(new Vector2(lx + 6, ly - 5), 6, 0, Mathf.Tau, 16, c, 3f, true);
                string text = Tr(f.NameKey);
                _canvas.DrawString(font, new Vector2(lx + 18, ly), text, HorizontalAlignment.Left, -1, 16, new Color(0.9f, 0.88f, 0.8f));
                lx += 36 + font.GetStringSize(text, HorizontalAlignment.Left, -1, 16).X;
            }
        }
        _canvas.DrawString(font, new Vector2(60, ly + 24), Tr("MAP_HELP"), HorizontalAlignment.Left, -1, 15, new Color(0.7f, 0.7f, 0.75f));
    }

    /// <summary>Yıldız türü şekille de okunur (renk körlüğü, karar 169/226).</summary>
    private void DrawStarShape(Vector2 p, string type, float r, Color fill, Color ink)
    {
        Vector2[] poly = type switch
        {
            "orange" => Regular(p, r * 1.15f, 4, 0),
            "red" => Regular(p, r * 1.2f, 3, -Mathf.Pi / 2),
            "white" => Regular(p, r * 1.1f, 4, Mathf.Pi / 4),
            "blue" => Regular(p, r * 1.1f, 6, 0),
            _ => Regular(p, r, 24, 0),
        };
        _canvas.DrawColoredPolygon(poly, fill);
        var closed = poly.Append(poly[0]).ToArray();
        _canvas.DrawPolyline(closed, ink, 2.5f, true);
    }

    private static Vector2[] Regular(Vector2 c, float r, int n, float rot) =>
        Enumerable.Range(0, n).Select(i => c + Vector2.FromAngle(rot + Mathf.Tau * i / n) * r).ToArray();

    private void DrawText(Font font, Vector2 center, string text, int size, Color col)
    {
        var ts = font.GetStringSize(text, HorizontalAlignment.Left, -1, size);
        var pos = center - new Vector2(ts.X / 2, 0);
        _canvas.DrawStringOutline(font, pos, text, HorizontalAlignment.Left, -1, size, 5, new Color(0, 0, 0, 0.9f));
        _canvas.DrawString(font, pos, text, HorizontalAlignment.Left, -1, size, col);
    }
}
