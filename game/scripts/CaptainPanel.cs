using System;
using System.Linq;
using Godot;
using Uzay.Sim;
using Uzay.Sim.World;

namespace Uzay.Game;

/// <summary>
/// I: kaptan paneli (6. tur). Kaptan seviyesi, subay deneyimi, araştırma (2 çağ), esirler ve (istasyondayken)
/// yıldız haritası / söylenti. Oyun duraklamaz; saniyede bir tazelenir.
/// </summary>
public partial class CaptainPanel : CanvasLayer
{
    private PanelContainer _panel = null!;
    private VBoxContainer _box = null!;
    private Label _status = null!;
    private Simulation? _sim;
    private double _t;

    public bool IsOpen => _panel.Visible;
    public Action? OpenTree;

    public override void _Ready()
    {
        Layer = 24;
        _panel = new PanelContainer { AnchorLeft = 0.5f, AnchorRight = 0.5f, AnchorTop = 0.5f, AnchorBottom = 0.5f,
            OffsetLeft = -520, OffsetRight = 520, OffsetTop = -330, OffsetBottom = 330, Visible = false };
        Paper.Apply(_panel);
        AddChild(_panel);
        var v = new VBoxContainer();
        _panel.AddChild(v);
        var head = new HBoxContainer();
        v.AddChild(head);
        head.AddChild(Paper.Title(Tr("CAPTAIN_TITLE"), 22));
        head.AddChild(new Control { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill });
        head.AddChild(Paper.Button(Tr("CAPTAIN_CLOSE"), Close, expand: false));
        _status = new Label { Modulate = new Color(0.8f, 0.3f, 0.2f) };
        v.AddChild(_status);
        var scroll = new ScrollContainer { SizeFlagsVertical = Control.SizeFlags.ExpandFill, HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
        v.AddChild(scroll);
        _box = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        _box.AddThemeConstantOverride("separation", 6);
        scroll.AddChild(_box);
    }

    public void Toggle(Simulation sim)
    {
        if (IsOpen) { Close(); return; }
        _sim = sim;
        _status.Text = "";
        _panel.Visible = true;
        UiFx.In(_panel);
        Refresh();
    }

    public void Close() => _panel.Visible = false;

    private void Do(Func<TradeResult> act)
    {
        var r = act();
        _status.Text = r == TradeResult.Ok ? "" : Tr("TRADE_ERR_" + r.ToString().ToUpperInvariant());
        AudioDirector.Ui(r == TradeResult.Ok ? "ui_confirm" : "ui_error");
        Refresh();
    }

    private void Refresh()
    {
        if (_sim is not { } sim) return;
        foreach (var c in _box.GetChildren()) c.QueueFree();
        var p = sim.PlayerShip;
        bool docked = p is not null && sim.DockedStation(p) is not null;

        // kaptan
        int lvl = Captain.Level(sim);
        float xp = Captain.Xp(sim);
        _box.AddChild(Head(string.Format(Tr("CAPTAIN_LEVEL"), lvl, Captain.MaxLevel)));
        _box.AddChild(Bar(lvl >= Captain.MaxLevel ? 1 : (xp - Captain.Needed(lvl)) / (Captain.Needed(lvl + 1) - Captain.Needed(lvl)),
            lvl >= Captain.MaxLevel ? $"{xp:0}" : $"{xp:0} / {Captain.Needed(lvl + 1):0}"));
        _box.AddChild(Text(string.Format(Tr("CAPTAIN_BONUS"), (Captain.SellFactor(sim) - 1) * 100, (1 - Captain.RepairFactor(sim)) * 100, Captain.FleetBonus(sim) * Fleet.LevelPoints, Fleet.Cap(sim))));

        // subaylar
        if (sim.Officers.Count > 0)
        {
            _box.AddChild(Head(Tr("CAPTAIN_OFFICERS")));
            foreach (var o in sim.Officers)
                _box.AddChild(Bar(OfficerXp.Progress(sim, o), $"{o.Name}  ·  {Tr(Officers.RoleKey(o.Role))}  ·  {Tr("OFFICER_LEVEL")} {o.Level}"));
        }

        // araştırma
        _box.AddChild(Head(string.Format(Tr("RESEARCH_HEADER"), Research.Points(sim), Research.Era(sim))));
        _box.AddChild(Text(string.Format(Tr("RESEARCH_SUMMARY"), sim.Mech.Techs.Count, Research.Techs.Length, Keybinds.Label("research"))));
        var open = new Button { Text = string.Format(Tr("RESEARCH_OPEN_TREE"), Keybinds.Label("research")) };
        open.Pressed += () => OpenTree?.Invoke();
        _box.AddChild(open);

        // esirler
        _box.AddChild(Head(string.Format(Tr("PRISONERS_HEADER"), sim.Mech.Prisoners)));
        if (sim.Mech.Prisoners > 0 && p is not null)
        {
            var row = new HBoxContainer();
            row.AddChild(Btn(string.Format(Tr("PRISONERS_TURN_IN"), sim.Mech.Prisoners * Prize.PrisonerBounty * sim.Difficulty.Income), () => Do(() => Prize.TurnInPrisoners(sim, p)), docked));
            row.AddChild(Btn(string.Format(Tr("PRISONERS_RECRUIT"), sim.Mech.Prisoners * 3), () => Do(() => Prize.RecruitPrisoners(sim, p)), docked));
            row.AddChild(Btn(Tr("PRISONERS_RELEASE"), () => Do(() => Prize.ReleasePrisoners(sim, p)), docked));
            _box.AddChild(row);
            if (!docked) _box.AddChild(Text(Tr("PRISONERS_DOCK")));
        }

        // keşif bilgisi (istasyonda)
        _box.AddChild(Head(Tr("CHARTS_HEADER")));
        if (docked && p is not null && sim.DockedStation(p) is { } st)
        {
            var row = new HBoxContainer();
            row.AddChild(Btn(string.Format(Tr("CHARTS_BUY"), Charts.ChartPrice), () => Do(() => Charts.BuyChart(sim, p)), Charts.ChartAvailable(sim, st)));
            row.AddChild(Btn(string.Format(Tr("CHARTS_RUMOR"), Charts.RumorPrice), () =>
            {
                var (r, id) = Charts.BuyRumor(sim, p);
                _status.Text = r == TradeResult.Ok && id is int sid
                    ? string.Format(Tr("RUMOR_TEXT"), sim.Galaxy[sid].Name, Tr("RUMOR_" + Charts.RumorKind(sim.Galaxy[sid]).ToUpperInvariant()))
                    : r == TradeResult.NotSold ? Tr("RUMOR_NONE") : Tr("TRADE_ERR_" + r.ToString().ToUpperInvariant());
                AudioDirector.Ui(r == TradeResult.Ok ? "ui_confirm" : "ui_error");
                Refresh();
            }, Charts.RumorAvailable(sim, st)));
            // tarama verisi sat (görev 552)
            var sell = Btn(string.Format(Tr("SCANDATA_SELL"), Round21.UnsoldScans(sim), Round21.ScanDataValue(sim)), () => Do(() => Round21.SellScanData(sim, p)),
                Round21.UnsoldScans(sim) > 0 && Reputation.RepublicOf(sim, sim.CurrentSystem) is not null);
            sell.TooltipText = Tr("SCANDATA_SELL_TIP");
            row.AddChild(sell);
            _box.AddChild(row);
        }
        else _box.AddChild(Text(Tr("CHARTS_DOCK")));
        // unvanlar (benzersiz olaylardan)
        if (sim.Mech.Titles.Count > 0)
        {
            _box.AddChild(Head(Tr("TITLES_HEADER")));
            _box.AddChild(Text(string.Join("  ·  ", sim.Mech.Titles.Select(t => Tr("TITLE_" + t.ToUpperInvariant())))));
        }
        int uk = sim.Mech.Uniques.Count(u => u.Known), ud = sim.Mech.Uniques.Count(u => u.Done);
        _box.AddChild(Text(string.Format(Tr("UNIQUES_LINE"), ud, uk, Uniques.Defs.Length)));
        // keşif günlüğü (görev 237): en yeni 14 kayıt
        _box.AddChild(Head(string.Format(Tr("JOURNAL_HEADER"), sim.Mech.Journal.Count)));
        if (sim.Mech.Journal.Count == 0) _box.AddChild(Text(Tr("JOURNAL_EMPTY")));
        foreach (var line in Enumerable.Reverse(sim.Mech.Journal).Take(14)) _box.AddChild(Text(JournalLine(line)));
        _box.AddChild(Text(string.Format(Tr("CAPTAIN_KEYS"), Keybinds.Label("power"), Keybinds.Label("ping"), Keybinds.Label("repair_kit"), Keybinds.Label("fleet_focus"), Keybinds.Label("ransom"))));
    }

    /// <summary>"gün|tür|ayrıntı" kaydını okunur satıra çevirir.</summary>
    public static string JournalLine(string line)
    {
        static string Tr(string k) => TranslationServer.Translate(k);
        var a = line.Split('|', 3);
        if (a.Length < 3) return line;
        string kind = a[1], day = a[0];
        var f = a[2].Split('|');
        string P(int i) => i < f.Length && f[i].Length > 0 ? f[i] : "";
        string PartName(string id) => id.Length == 0 ? "" : id.Contains('_') && id.ToUpperInvariant() == id ? Tr(id) : Tr("PART_" + id.ToUpperInvariant());
        string text = kind switch
        {
            "derelict" => P(0) == "ship" ? string.Format(Tr("JOURNAL_DERELICT_SHIP"), Tr(P(2)), P(1)) : string.Format(Tr("JOURNAL_DERELICT_SCRAP"), P(1)),
            "treasure" => string.Format(Tr("JOURNAL_TREASURE_" + P(0).ToUpperInvariant()), P(1), PartName(P(2))),
            "carto" => string.Format(Tr("JOURNAL_CARTO"), Tr("CARTO_RANK_" + P(0)), P(1)),
            "front" => string.Format(Tr("JOURNAL_FRONT"), P(1)),
            "unique_found" or "unique_done" => string.Format(Tr("JOURNAL_" + kind.ToUpperInvariant()), Tr("UNIQUE_" + P(0).ToUpperInvariant())),
            _ => string.Format(Tr("JOURNAL_" + kind.ToUpperInvariant()), P(0)),
        };
        return string.Format(Tr("JOURNAL_LINE"), day, text);
    }

    private static Label Head(string t)
    {
        var l = new Label { Text = t };
        l.AddThemeFontSizeOverride("font_size", 17);
        return l;
    }

    private static Label Text(string t) => new() { Text = t, AutowrapMode = TextServer.AutowrapMode.WordSmart, Modulate = new Color(1, 1, 1, 0.7f) };

    private static Control Bar(float frac, string label)
    {
        var bar = new ProgressBar { MinValue = 0, MaxValue = 1, Value = Mathf.Clamp(frac, 0, 1), ShowPercentage = false, CustomMinimumSize = new Vector2(0, 20) };
        bar.AddChild(new Label { Text = label, AnchorRight = 1, AnchorBottom = 1, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center });
        return bar;
    }

    private static Button Btn(string text, Action press, bool enabled)
    {
        var b = new Button { Text = text, Disabled = !enabled };
        b.Pressed += press;
        return b;
    }

    public override void _Process(double delta)
    {
        if (!IsOpen) return;
        _t += delta;
        if (_t > 1) { _t = 0; Refresh(); }
    }
}
