using System.Collections.Generic;
using System.Linq;
using Godot;
using Uzay.Sim.Flight;
using Uzay.Sim.World;

namespace Uzay.Game;

/// <summary>
/// 8. tur (görev 137-166) arayüz bağları: alt sistem nişanı, karakol, ezeli düşman / anomali / keşif bildirimleri,
/// tıklanabilir eylem çubuğu (tuş etiketli, ipuçlu, kapalıysa nedeni yazar) ve F1 yardım ekranı.
/// </summary>
public partial class Main
{
    private HFlowContainer _actionBar = null!;
    private readonly List<(Button Button, string Action, System.Func<string?> Why)> _actions = new();
    private PanelContainer _help = null!;
    private double _actionRefresh;
    private string? _heldAction;

    private void SetupRound8()
    {
        var hud = GetNode("Hud");
        // dar ekranda iki satıra sarar (oynama notu 13.12: paneller ekrana sığsın); sağdaki mini harita ve hız düğmelerine değmez
        float half = Mathf.Min(620f, (GetViewport().GetVisibleRect().Size.X - 400f) / 2f);
        _actionBar = new HFlowContainer
        {
            AnchorLeft = 0.5f, AnchorRight = 0.5f, AnchorTop = 1, AnchorBottom = 1,
            OffsetLeft = -half - 60, OffsetRight = half - 60, OffsetTop = -46, OffsetBottom = -10,
            Alignment = FlowContainer.AlignmentMode.Center, GrowVertical = Control.GrowDirection.Begin,
        };
        _actionBar.AddThemeConstantOverride("h_separation", 4);
        _actionBar.AddThemeConstantOverride("v_separation", 3);
        hud.AddChild(_actionBar);

        // (eylem, metin anahtarı, kapalıysa nedeni)
        AddAction("map", "ACT_MAP", () => null);
        AddAction("trade", "ACT_STATION", () => Player is { } p && _sim.DockedStation(p) is null ? Tr("WHY_NOT_DOCKED") : null);
        AddAction("workshop", "ACT_WORKSHOP", () => Player is { } p && !Session.Sandbox && !_testFight && _sim.DockedStation(p) is null ? Tr("WHY_NOT_DOCKED") : null);
        AddAction("fleet", "ACT_FLEET", () => null);
        AddAction("jump", "ACT_JUMP", () => _sim.PlayerGate() is null && _sim.Mech.Alert is null ? Tr("WHY_NO_GATE") : null);
        AddAction("scan", "ACT_SCAN", () => null, hold: true);
        AddAction("power", "ACT_POWER", () => null);
        AddAction("subsystem", "ACT_SUBSYSTEM", () => null);
        AddAction("overdrive", "ACT_OVERDRIVE", () => Overdrive.Ready(_sim) ? null : string.Format(Tr("WHY_COOLDOWN"), _sim.Mech.OverdriveCooldown));
        foreach (var ab in Abilities.Defs) { string id = ab.Id; AddAction("ability_" + id, "ACT_ABILITY_" + id.ToUpperInvariant(), () => AbilityWhy(id)); }
        AddAction("repair_kit", "ACT_REPAIR", () => null);
        AddAction("ping", "ACT_PING", () => _sim.Mech.PingCooldown > 0 ? string.Format(Tr("WHY_COOLDOWN"), _sim.Mech.PingCooldown) : null);
        AddAction("outpost", "ACT_OUTPOST", () => Player is { } p && Outposts.Buildable(_sim, p) < 0 && Outposts.NearOwn(_sim, p) < 0 ? Tr("WHY_NO_OUTPOST_SITE") : null);
        AddAction("beacon", "ACT_BEACON", () => BeaconWhy());
        AddAction("captain", "ACT_CAPTAIN", () => null);
        AddAction("empire", "ACT_EMPIRE", () => null);
        AddAction("research", "ACT_RESEARCH", () => null);
        AddAction("codex", "ACT_CODEX", () => null);
        AddAction("help", "ACT_HELP", () => null);

        _help = BuildHelp();
        var helpLayer = new CanvasLayer { Layer = 27 }; // 14.12: dünya etiketlerinin üstünde (önceden gemi adları yardımın üstüne çiziliyordu)
        AddChild(helpLayer);
        helpLayer.AddChild(_help);
    }

    private void AddAction(string action, string key, System.Func<string?> why, bool hold = false)
    {
        var b = new Button { FocusMode = Control.FocusModeEnum.None, ClipText = false };
        // 14.12 arayüz yenilemesi: çip = eylem adı + ayrı tuş kapağı; zemin ortak temadan, yalnız biraz daha saydam
        StyleBoxFlat Chip(Color bg, Color line, int bottom)
        {
            var sb = UiTheme.Box(bg, 6, new Color(1, 1, 1, 0.06f), 1, 8, 4);
            sb.BorderWidthBottom = bottom; sb.BorderColor = line;
            return sb;
        }
        var amberLine = UiTheme.Accent;
        b.AddThemeStyleboxOverride("normal", Chip(new Color(0.07f, 0.08f, 0.11f, 0.86f), UiTheme.LineStrong, 2));
        b.AddThemeStyleboxOverride("hover", Chip(new Color(0.15f, 0.16f, 0.21f, 0.95f), amberLine, 2));
        b.AddThemeStyleboxOverride("pressed", Chip(new Color(UiTheme.Surface2.Lerp(amberLine, 0.3f), 0.95f), amberLine.Lightened(0.3f), 1));
        b.AddThemeStyleboxOverride("disabled", Chip(new Color(0.06f, 0.065f, 0.09f, 0.55f), new Color(1, 1, 1, 0.08f), 2));
        var inner = new HBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore, Alignment = BoxContainer.AlignmentMode.Center };
        inner.AddThemeConstantOverride("separation", 6);
        inner.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        inner.OffsetLeft = 9; inner.OffsetRight = -7; inner.OffsetTop = 3; inner.OffsetBottom = -4;
        var name = new Label { MouseFilter = Control.MouseFilterEnum.Ignore, VerticalAlignment = VerticalAlignment.Center };
        name.AddThemeFontSizeOverride("font_size", 14);
        name.AddThemeFontOverride("font", UiTheme.Strong);
        name.AddThemeColorOverride("font_color", new Color(0.93f, 0.9f, 0.83f));
        inner.AddChild(name);
        var keyChip = Paper.Key("");
        inner.AddChild(keyChip);
        b.AddChild(inner);
        b.SetMeta("group", ActionGroup(action));
        if (hold)
        {
            // basılı tutulan eylem: düğme basılıyken tuş da basılı sayılır
            b.ButtonDown += () => _heldAction = action;
            b.ButtonUp += () => _heldAction = null;
        }
        else b.Pressed += () => PressAction(action);
        _actionBar.AddChild(b);
        _actions.Add((b, action, why));
        b.SetMeta("key", key);
    }

    /// <summary>Düğme = tuşa basmak: aynı yol (tek kural kaynağı).</summary>
    private void PressAction(string action)
    {
        var ev = new InputEventKey { Keycode = Keybinds.Get(action), Pressed = true };
        _UnhandledInput(ev);
    }

    private void UpdateActionBar(double delta)
    {
        _actionRefresh -= delta;
        if (_actionRefresh > 0) return;
        _actionRefresh = 0.25;
        bool visible = Settings.ActionBar && !_title.IsOpen && !_photo && !_menu.IsOpen && !_map.IsOpen && !_trade.IsOpen && !_codex.IsOpen && !_jump.Running;
        _actionBar.Visible = visible;
        if (!visible) return;
        if (!_actionsGrouped) GroupActions();
        _ctxPrompt = null;
        foreach (var (b, action, why) in _actions)
        {
            string label = Tr((string)b.GetMeta("key"));
            var inner = b.GetChild<HBoxContainer>(0);
            inner.GetChild<Label>(0).Text = label;
            inner.GetChild(1).GetChild<Label>(0).Text = Keybinds.Label(action);
            b.CustomMinimumSize = inner.GetCombinedMinimumSize() + new Vector2(16, 7);
            string? reason = why();
            b.Disabled = reason is not null;
            b.Visible = ActionShown(action, reason is null);
            if (reason is null && PromptActions.Contains(action)) _ctxPrompt = (label, Keybinds.Label(action)); // v0.49: o an yapılabilecek eylem gösterge üstünde de yazar
            inner.Modulate = new Color(1, 1, 1, b.Disabled ? 0.4f : 1f);
            string tip = Tr("TIP_" + action.ToUpperInvariant());
            if (action.StartsWith("ability_")) // filo emri ipucu: etkisi, süresi ve bekleme (görev 406)
            {
                string id = action["ability_".Length..];
                tip = Tr("KEY_" + action.ToUpperInvariant());
                float cd = Abilities.CooldownOf(_sim, id);
                if (cd > 0) tip += "\n" + string.Format(Tr("TIP_ABILITY_COOLDOWN"), cd);
                if (Abilities.Defs.FirstOrDefault(d => d.Id == id) is { } ad) tip += "\n" + string.Format(Tr("TIP_ABILITY_TECH"), Tr("TECH_" + ad.Tech.ToUpperInvariant()));
            }
            b.TooltipText = tip + (reason is not null ? "\n⚠ " + reason : "");
        }
        TidyActionBar();
    }

    /// <summary>Eylem çubuğu grupları (14.12): 0 gezinti, 1 gemi, 2 filo/savaş, 3 paneller.</summary>
    private static int ActionGroup(string action) => action switch
    {
        "map" or "jump" or "scan" or "ping" or "beacon" or "outpost" => 0,
        "power" or "subsystem" or "fire_mode" or "missile_type" or "repair_kit" or "overdrive" => 1,
        "rally" => 2,
        _ when action.StartsWith("ability_") => 2,
        _ => 3,
    };

    private bool _actionsGrouped;

    /// <summary>Düğmeleri gruba göre sıralar, gruplar arasına boşluk koyar (eski düzen ekleniş sırasıydı).</summary>
    private void GroupActions()
    {
        _actionsGrouped = true;
        var ordered = _actions.Select((a, i) => (a.Button, i)).OrderBy(t => (int)t.Button.GetMeta("group")).ThenBy(t => t.i).ToList();
        int last = -1, idx = 0;
        foreach (var (b, _) in ordered)
        {
            int g = (int)b.GetMeta("group");
            if (last >= 0 && g != last)
            {
                var gap = new Control { CustomMinimumSize = new Vector2(14, 0), MouseFilter = Control.MouseFilterEnum.Ignore };
                _actionBar.AddChild(gap);
                _actionBar.MoveChild(gap, idx++);
            }
            last = g;
            _actionBar.MoveChild(b, idx++);
        }
    }

    // ------------------------------------------------------------------ F1 yardım (görev 165)

    private PanelContainer BuildHelp()
    {
        var p = new PanelContainer
        {
            AnchorLeft = 0.5f, AnchorRight = 0.5f, AnchorTop = 0.5f, AnchorBottom = 0.5f,
            OffsetLeft = -430, OffsetRight = 430, OffsetTop = -330, OffsetBottom = 330, Visible = false,
        };
        Paper.Apply(p); // 14.12: ortak panel dili, ekrana sığar
        Paper.Modal(p, 1000, 800);
        var outer = new VBoxContainer();
        p.AddChild(outer);
        outer.AddChild(Paper.Header(Tr("HELP_TITLE"), () => p.Visible = false, Keybinds.Label("help"), out _, out _));
        var scroll = new ScrollContainer { HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled, SizeFlagsVertical = Control.SizeFlags.ExpandFill };
        outer.AddChild(scroll);
        var box = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        scroll.AddChild(box);
        box.AddChild(Paper.Note(Tr("HELP_INTRO"), UiTheme.FontBody));
        var grid = new GridContainer { Columns = 4 };
        grid.AddThemeConstantOverride("h_separation", 18);
        box.AddChild(grid);
        p.VisibilityChanged += () =>
        {
            if (!p.Visible) return;
            foreach (var c in grid.GetChildren()) c.QueueFree();
            foreach (var (a, _) in Keybinds.Actions)
            {
                var kc = new HBoxContainer { CustomMinimumSize = new Vector2(70, 0) };
                kc.AddChild(Paper.Key(Keybinds.Label(a)));
                grid.AddChild(kc);
                grid.AddChild(new Label { Text = Tr("KEY_" + a.ToUpperInvariant()), CustomMinimumSize = new Vector2(330, 0) });
            }
        };
        box.AddChild(new HSeparator());
        box.AddChild(Paper.Note(Tr("HELP_EXTRA"), UiTheme.FontBody));
        return p;
    }

    // ------------------------------------------------------------------ tuşlar

    private bool HandleRound8Key(InputEventKey key)
    {
        if (Keybinds.Is(key, "help")) { _help.Visible = !_help.Visible; return true; }
        if (Keybinds.Is(key, "subsystem"))
        {
            _sim.Mech.Subsystem = (_sim.Mech.Subsystem + 1) % Gunnery.SubsystemKeys.Length;
            Toast(string.Format(Tr("TOAST_SUBSYSTEM"), Tr(Gunnery.SubsystemKeys[_sim.Mech.Subsystem])));
            AudioDirector.Ui("ui_click");
            return true;
        }
        if (Keybinds.Is(key, "outpost"))
        {
            if (Player is not { } p) return true;
            int idx = Outposts.Buildable(_sim, p);
            if (idx < 0 && UpgradeOutpost(p)) return true;
            if (idx < 0) { Toast(Tr("TOAST_OUTPOST_NO_SITE")); AudioDirector.Ui("ui_error"); return true; }
            var dep = Surveys.Deposit(_sim, _sim.CurrentSystem.Id, idx);
            var r = Outposts.Build(_sim, p);
            if (r == TradeResult.Ok)
            {
                Toast(string.Format(Tr("TOAST_OUTPOST_BUILT"), Tr("GOOD_" + dep.good.ToUpperInvariant()), Outposts.Income(dep.richness) * _sim.Difficulty.Income), true);
                AudioDirector.Ui("ui_confirm");
            }
            else
            {
                Toast(string.Format(Tr("TOAST_OUTPOST_COST"), Outposts.Cost(dep.richness)));
                AudioDirector.Ui("ui_error");
            }
            return true;
        }
        // net hata mesajları (görev 164): önceden sessizce hiçbir şey olmuyordu
        if (Player is { } pl)
        {
            if (Keybinds.Is(key, "trade") && _sim.DockedStation(pl) is null) { Toast(Tr("TOAST_NEED_DOCK_TRADE")); AudioDirector.Ui("ui_error"); return true; }
            if (Keybinds.Is(key, "workshop") && !Session.Sandbox && !_testFight && _sim.DockedStation(pl) is null) { Toast(Tr("TOAST_NEED_DOCK_WORKSHOP")); AudioDirector.Ui("ui_error"); return true; }
            if (Keybinds.Is(key, "jump") && _sim.PlayerGate() is null && _sim.Mech.Alert is null) { Toast(Tr("TOAST_NEED_GATE")); AudioDirector.Ui("ui_error"); return true; }
            if ((Keybinds.Is(key, "capture") || Keybinds.Is(key, "scrap")) && Prize.Nearby(_sim, pl) is null) { Toast(Tr("TOAST_NEED_PRIZE")); return true; }
        }
        return false;
    }

    // ------------------------------------------------------------------ bildirimler

    private void Round8Toasts()
    {
        var m = _sim.Mech;
        if (m.LastNemesis is { } nm)
        {
            var f = nm.Split('|');
            Toast(string.Format(Tr("TOAST_NEMESIS_" + f[0].ToUpperInvariant()), f[1], f[2]), true);
            AudioDirector.Ui(f[0] == "dead" ? "ui_confirm" : "alert");
            m.LastNemesis = null;
        }
        if (m.LastAnomaly is { } an)
        {
            var f = an.Split('|');
            Toast(string.Format(Tr("TOAST_ANOMALY_" + f[0].ToUpperInvariant()), f.Length > 1 ? f[1] : ""), true);
            AudioDirector.Ui("ui_confirm");
            m.LastAnomaly = null;
        }
        if (m.LastDiscovery is { } dc)
        {
            var f = dc.Split('|');
            Toast(string.Format(Tr("TOAST_DISCOVERY"), f[0], f[1], f[2]));
            m.LastDiscovery = null;
        }
        if (m.LastOutpost is { } op)
        {
            var f = op.Split('|');
            Toast(string.Format(Tr("TOAST_OUTPOST_RAID"), f[1]), true);
            AudioDirector.Ui("alert");
            m.LastOutpost = null;
        }
    }

    private string Round8Hud(Ship player)
    {
        var m = _sim.Mech;
        var sb = new System.Text.StringBuilder();
        if (m.Subsystem > 0) sb.Append(string.Format(Tr("HUD_SUBSYSTEM"), Tr(Gunnery.SubsystemKeys[m.Subsystem]), Keybinds.Label("subsystem"))).Append('\n');
        if (_sim.Battle is not null)
        {
            float share = BattlePower.Share(_sim);
            sb.Append(string.Format(Tr("HUD_BATTLE_POWER"), share * 100, Tr(share >= 0.6f ? "HUD_ODDS_GOOD" : share >= 0.4f ? "HUD_ODDS_EVEN" : "HUD_ODDS_BAD"))).Append('\n');
        }
        if (m.Nemesis is { Dead: false, Met: true } n) sb.Append(string.Format(Tr("HUD_NEMESIS"), n.Name, n.Level + 1)).Append('\n');
        if (m.AnomalyProgress > 0) sb.Append(string.Format(Tr("HUD_ANOMALY_SCAN"), m.AnomalyProgress / Anomalies.ScanTime * 100)).Append('\n');
        else if (Anomalies.Near(_sim, player) is { } a)
            sb.Append(string.Format(Tr("HUD_ANOMALY_HINT"), Tr("ANOMALY_" + a.Kind.ToUpperInvariant()), Keybinds.Label("scan"))).Append('\n');
        int site = Outposts.Buildable(_sim, player);
        if (site >= 0)
        {
            var dep = Surveys.Deposit(_sim, _sim.CurrentSystem.Id, site);
            sb.Append(string.Format(Tr("HUD_OUTPOST_HINT"), Keybinds.Label("outpost"), Outposts.Cost(dep.richness))).Append('\n');
        }
        if (m.Outposts.Count > 0) sb.Append(string.Format(Tr("HUD_OUTPOSTS"), m.Outposts.Count, Outposts.Daily(_sim) * _sim.Difficulty.Income)).Append('\n');
        sb.Append(string.Format(Tr("HUD_DISCOVERED"), Discovery.Percent(_sim))).Append('\n');
        return sb.ToString();
    }
}
