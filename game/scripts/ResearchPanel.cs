using System;
using System.Linq;
using Godot;
using Uzay.Sim;
using Uzay.Sim.Data;
using Uzay.Sim.World;

namespace Uzay.Game;

/// <summary>
/// F2: teknoloji ağacı (kullanıcı 13.12: her şey teknolojiyle açılır, silahlar kademeli). Beş sütun = beş çağ = T1-T5.
/// Her kart: ad, etki, açtığı parça/gövdeler (kademe rozetiyle), bedel ve "Araştır" düğmesi. Kapalı çağ soluk,
/// neden kapalı olduğu yazar. Üstte puan, laboratuvar ve (istasyondayken) kredi yatırımı. Oyun duraklamaz.
/// </summary>
public partial class ResearchPanel : CanvasLayer
{
    public static readonly Color[] TierColors =
    {
        new(0.75f, 0.75f, 0.72f), new(0.45f, 0.8f, 0.45f), new(0.35f, 0.65f, 1f), new(0.75f, 0.45f, 1f), new(1f, 0.7f, 0.25f),
    };

    private PanelContainer _panel = null!;
    private HBoxContainer _cols = null!;
    private Label _head = null!, _status = null!;
    private Button _invest = null!;
    private LineEdit _search = null!; // arama (görev 373)
    private Simulation? _sim;
    private GameCatalog? _cat;
    private double _t;
    private bool _web;
    private Button _tabTech = null!, _tabWeb = null!;

    public bool IsOpen => _panel.Visible;

    public static string TierBadge(int tier) => "T" + Math.Clamp(tier, 1, 5);
    public static Color TierColor(int tier) => TierColors[Math.Clamp(tier, 1, 5) - 1];
    /// <summary>Kademe rengi yazı olarak: koyu zeminde açık, kâğıtta koyu ton.</summary>
    public static Color TierText(int tier) => UiTheme.PaperLook ? TierColor(tier).Darkened(0.35f) : TierColor(tier).Lightened(0.25f);

    public override void _Ready()
    {
        Layer = 25;
        _panel = new PanelContainer { AnchorLeft = 0.5f, AnchorRight = 0.5f, AnchorTop = 0.5f, AnchorBottom = 0.5f,
            OffsetLeft = -760, OffsetRight = 760, OffsetTop = -400, OffsetBottom = 400, Visible = false };
        Paper.Apply(_panel);
        Paper.Modal(_panel, 1640, 880, dim: true); // 14.12: ekrana sığar, ortada, arkası kararır
        AddChild(_panel);
        var v = new VBoxContainer();
        _panel.AddChild(v);
        var top = new HBoxContainer();
        v.AddChild(top);
        top.AddChild(Paper.Title(Tr("RESEARCH_TITLE"), 22));
        // sekmeler: mühendislik (parça/gövde) ve doktrin ağı (rol uzmanlığı)
        var tabTech = _tabTech = Paper.Button(Tr("TW_TAB_ENGINEERING"), () => { _web = false; Refresh(); }, false);
        var tabWeb = _tabWeb = Paper.Button(Tr("TW_TAB_DOCTRINE"), () => { _web = true; Refresh(); }, false);
        tabWeb.TooltipText = Tr("TW_INTRO");
        top.AddChild(tabTech);
        top.AddChild(tabWeb);
        top.AddChild(new Control { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill });
        _search = new LineEdit { PlaceholderText = Tr("RESEARCH_SEARCH"), ClearButtonEnabled = true, CustomMinimumSize = new Vector2(260, 0) };
        _search.TextChanged += _ => Refresh();
        top.AddChild(_search);
        _invest = Paper.Button("", Invest, expand: false);
        _invest.TooltipText = Tr("RESEARCH_INVEST_TIP");
        top.AddChild(_invest);
        top.AddChild(Paper.CloseButton(Close, Keybinds.Label("research")));
        _head = new Label { AutowrapMode = TextServer.AutowrapMode.WordSmart };
        v.AddChild(_head);
        _status = new Label(); _status.AddThemeColorOverride("font_color", UiTheme.Bad);
        v.AddChild(_status);
        var scroll = new ScrollContainer { SizeFlagsVertical = Control.SizeFlags.ExpandFill };
        v.AddChild(scroll);
        _cols = new HBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        _cols.AddThemeConstantOverride("separation", 8);
        scroll.AddChild(_cols);
    }

    public void Toggle(Simulation sim, GameCatalog cat)
    {
        if (IsOpen) { Close(); return; }
        _sim = sim; _cat = cat;
        _status.Text = "";
        _panel.Visible = true;
        UiFx.In(_panel);
        Refresh();
    }

    public void Close() => _panel.Visible = false;

    private void Invest()
    {
        if (_sim?.PlayerShip is not { } p) return;
        var r = Research.Invest(_sim, p);
        _status.Text = r == TradeResult.Ok ? "" : r == TradeResult.Busy ? string.Format(Tr("RESEARCH_INVEST_CAP"), Research.InvestPerDay) : Tr("TRADE_ERR_" + r.ToString().ToUpperInvariant());
        AudioDirector.Ui(r == TradeResult.Ok ? "ui_confirm" : "ui_error");
        Refresh();
    }

    private void Refresh()
    {
        ButtonStyle.Selected(_tabTech, !_web); ButtonStyle.Selected(_tabWeb, _web);
        if (_sim is not { } sim || _cat is null) return;
        foreach (var c in _cols.GetChildren()) c.QueueFree();
        int era = Research.Era(sim);
        int labs = sim.PlayerShip?.Design.Parts.Count(x => x.Def.HasTag("lab")) ?? 0;
        _head.Text = string.Format(Tr("RESEARCH_TREE_HEAD"), Research.Points(sim), era, labs) + "\n" + Tr("RESEARCH_HELP");
        bool docked = sim.PlayerShip is { } pl && sim.DockedStation(pl) is not null;
        _invest.Text = string.Format(Tr("RESEARCH_INVEST"), Research.InvestPoints, Research.InvestPrice(sim));
        _invest.Disabled = !docked || sim.Credits < Research.InvestPrice(sim);
        // sıra, ilham, tersine mühendislik, teknoloji ticareti (görev 284-290)
        if (sim.Mech.ResearchQueue.Count > 0)
            _head.Text += "\n" + string.Format(Tr("RESEARCH_QUEUE_LINE"), string.Join(" > ", sim.Mech.ResearchQueue.Select(q => Tr("TECH_" + q.ToUpperInvariant()))));
        if (ResearchQueue.Seller(sim) is { } seller) _head.Text += "\n" + string.Format(Tr("RESEARCH_SELLER"), Tr("FACTION_" + seller.ToUpperInvariant()));
        var rev = ResearchQueue.Reversible(sim).ToList();
        if (rev.Count > 0)
        {
            var row = new VBoxContainer { CustomMinimumSize = new Vector2(220, 0) };
            var rt = new Label { Text = Tr("RESEARCH_REVERSE_TITLE"), AutowrapMode = TextServer.AutowrapMode.WordSmart };
            rt.TooltipText = Tr("RESEARCH_REVERSE_TIP");
            rt.MouseFilter = Control.MouseFilterEnum.Pass;
            row.AddChild(rt);
            foreach (var part in rev)
            {
                string pid = part;
                var b = new Button { Text = string.Format(Tr("RESEARCH_REVERSE"), PartNames.Name(pid)), TooltipText = Tr("RESEARCH_REVERSE_TIP") };
                b.Pressed += () => { var r = ResearchQueue.Reverse(sim, pid); AudioDirector.Ui(r == TradeResult.Ok ? "ui_confirm" : "ui_error"); Refresh(); };
                row.AddChild(b);
            }
            _cols.AddChild(row);
        }

        if (_web) { BuildWeb(sim); return; }
        for (int e = 1; e <= Research.MaxEra; e++)
        {
            var col = new VBoxContainer { CustomMinimumSize = new Vector2(290, 0), SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
            col.AddThemeConstantOverride("separation", 6);
            var title = new Label { Text = string.Format(Tr("RESEARCH_ERA_COL"), e, TierBadge(e)), HorizontalAlignment = HorizontalAlignment.Center };
            title.AddThemeFontSizeOverride("font_size", 18);
            title.AddThemeColorOverride("font_color", TierText(e));
            col.AddChild(title);
            int learned = sim.Mech.Techs.Count(t => Research.Techs.FirstOrDefault(x => x.Id == t)?.Era == e);
            string state = e > era ? string.Format(Tr("RESEARCH_ERA_LOCKED"), Research.Needs(e - 1), e - 1)
                : e < Research.MaxEra ? string.Format(Tr("RESEARCH_ERA_PROGRESS"), Math.Min(learned, Research.Needs(e)), Research.Needs(e), e + 1) : "";
            // takvim kilidi (uzun eğri): çağ belli bir günden önce açılmaz
            if (Research.TimeLocked(sim, e))
                state += (state.Length > 0 ? "\n" : "") + string.Format(Tr("RESEARCH_ERA_DAY"), Research.EraMinDay[e], Research.EraMinDay[e] - sim.Day, (Research.EraMinDay[e] - sim.Day) * 5f / 60f);
            else if (Research.EraCost[e] > 1) state += (state.Length > 0 ? "\n" : "") + string.Format(Tr("RESEARCH_ERA_COST"), Research.EraCost[e]);
            if (state.Length > 0) col.AddChild(new Label { Text = state, AutowrapMode = TextServer.AutowrapMode.WordSmart, HorizontalAlignment = HorizontalAlignment.Center, Modulate = new Color(1, 1, 1, 0.65f) });
            foreach (var t in Research.Techs.Where(t => t.Era == e)) col.AddChild(Card(sim, t, e <= era && !Research.TimeLocked(sim, e)));
            _cols.AddChild(col);
        }
    }

    private Control Card(Simulation sim, TechDef t, bool eraOpen)
    {
        bool has = Research.Has(sim, t.Id);
        var panel = new PanelContainer();
        if (_search.Text.Length > 0)
        {
            string q = _search.Text;
            bool hit = Tr("TECH_" + t.Id.ToUpperInvariant()).Contains(q, StringComparison.CurrentCultureIgnoreCase)
                || t.Parts.Any(p => PartNames.Name(p).Contains(q, StringComparison.CurrentCultureIgnoreCase))
                || t.HullIds.Any(h => Tr("HULL_" + h.ToUpperInvariant()).Contains(q, StringComparison.CurrentCultureIgnoreCase));
            panel.Modulate = hit ? Colors.White : new Color(1, 1, 1, 0.25f);
        }
        var sb = new StyleBoxFlat
        {
            BgColor = has ? UiTheme.Good.Lerp(UiTheme.Surface, UiTheme.PaperLook ? 0.75f : 0.82f) : eraOpen ? UiTheme.Surface : new Color(UiTheme.Surface, 0.55f), // 14.12: tema yüzeyi
            BorderColor = TierColor(t.Era).Darkened(0.2f),
        };
        sb.SetBorderWidthAll(2); sb.SetCornerRadiusAll(6); sb.SetContentMarginAll(6);
        panel.AddThemeStyleboxOverride("panel", sb);
        var v = new VBoxContainer();
        panel.AddChild(v);
        var name = new Label { Text = Tr("TECH_" + t.Id.ToUpperInvariant()) };
        name.AddThemeFontSizeOverride("font_size", 15);
        name.AddThemeColorOverride("font_color", Paper.Ink);
        v.AddChild(name);
        var desc = new Label { Text = Tr("TECH_" + t.Id.ToUpperInvariant() + "_DESC"), AutowrapMode = TextServer.AutowrapMode.WordSmart };
        desc.AddThemeFontSizeOverride("font_size", 12);
        desc.AddThemeColorOverride("font_color", UiTheme.TextDim);
        v.AddChild(desc);
        // açtığı şeyler: kademe rozeti + ad
        foreach (var id in t.Parts.Concat(t.HullIds))
        {
            int tier = _cat!.Parts.TryGetValue(id, out var pd) ? pd.Tier : _cat.Hulls.TryGetValue(id, out var hd) ? hd.Tier : t.Era;
            var row = new HBoxContainer();
            var badge = new Label { Text = TierBadge(tier) };
            badge.AddThemeFontSizeOverride("font_size", 12);
            badge.AddThemeColorOverride("font_color", TierText(tier));
            row.AddChild(badge);
            var n = new Label { Text = id.StartsWith("hull_") ? Tr("HULL_" + id.ToUpperInvariant()) : PartNames.Name(id) };
            n.AddThemeFontSizeOverride("font_size", 12);
            n.AddThemeColorOverride("font_color", Paper.Ink);
            if (pd is not null) n.TooltipText = Tr("PART_DESC_" + id.ToUpperInvariant());
            n.MouseFilter = Control.MouseFilterEnum.Pass;
            row.AddChild(n);
            v.AddChild(row);
        }
        foreach (var ab in Abilities.Defs.Where(a => a.Tech == t.Id))
        {
            var al = new Label { Text = string.Format(Tr("RESEARCH_ABILITY"), Tr("ABILITY_" + ab.Id.ToUpperInvariant()), Keybinds.Label("ability_" + ab.Id)), TooltipText = Tr("KEY_ABILITY_" + ab.Id.ToUpperInvariant()), MouseFilter = Control.MouseFilterEnum.Pass };
            al.AddThemeFontSizeOverride("font_size", 12);
            al.AddThemeColorOverride("font_color", UiTheme.Warn);
            v.AddChild(al);
        }
        if (has) v.AddChild(new Label { Text = Tr("RESEARCH_DONE"), Modulate = UiTheme.Good });
        else
        {
            float cost = ResearchQueue.Cost(sim, t);
            if (sim.Mech.Eureka.Contains(t.Id)) v.AddChild(new Label { Text = Tr("RESEARCH_EUREKA"), Modulate = UiTheme.Info });
            if (sim.Mech.Reversed.Contains(t.Id)) v.AddChild(new Label { Text = Tr("RESEARCH_REVERSED"), Modulate = UiTheme.Info });
            string miss = Research.Missing(sim, t);
            if (t.Gear != "")
            {
                var gl = new Label { Text = string.Format(Tr("RESEARCH_ROLE_LOCK"), StoryText.GearName(t.Gear)) + (miss == "" ? " ✓" : ""), AutowrapMode = TextServer.AutowrapMode.WordSmart };
                gl.AddThemeFontSizeOverride("font_size", 12);
                gl.AddThemeColorOverride("font_color", miss == "" ? UiTheme.Good : UiTheme.Warn);
                v.AddChild(gl);
            }
            var b = new Button { Text = string.Format(Tr("RESEARCH_LEARN"), cost), Disabled = !eraOpen || miss != "" || Research.Points(sim) < cost };
            b.TooltipText = !eraOpen ? Tr("RESEARCH_WHY_ERA") : miss.StartsWith("gear:") ? string.Format(Tr("RESEARCH_WHY_GEAR"), StoryText.GearName(t.Gear))
                : miss.StartsWith("rep:") ? string.Format(Tr("RESEARCH_WHY_REP"), Tr("FACTION_" + t.Rep.Split(':')[0].ToUpperInvariant()), t.Rep.Split(':')[^1])
                : Research.Points(sim) < cost ? string.Format(Tr("RESEARCH_WHY_POINTS"), cost - Research.Points(sim)) : "";
            string id = t.Id;
            var btns = new HBoxContainer();
            int qi = sim.Mech.ResearchQueue.IndexOf(id);
            var q = new Button { Text = qi >= 0 ? string.Format(Tr("RESEARCH_QUEUED"), qi + 1) : Tr("RESEARCH_QUEUE"), TooltipText = Tr("RESEARCH_QUEUE_TIP") };
            q.Pressed += () => { ResearchQueue.Toggle(sim, id); AudioDirector.Ui("ui_click"); Refresh(); };
            btns.AddChild(q);
            if (ResearchQueue.Seller(sim) is not null && eraOpen)
            {
                float price = ResearchQueue.TradePrice(sim, t);
                var buy = new Button { Text = string.Format(Tr("RESEARCH_BUY"), price), Disabled = sim.Credits < price, TooltipText = Tr("RESEARCH_BUY_TIP") };
                buy.Pressed += () =>
                {
                    var r = ResearchQueue.Buy(sim, id);
                    _status.Text = r == TradeResult.Ok ? "" : Tr("TRADE_ERR_" + r.ToString().ToUpperInvariant());
                    AudioDirector.Ui(r == TradeResult.Ok ? "ui_confirm" : "ui_error");
                    Refresh();
                };
                btns.AddChild(buy);
            }
            b.Pressed += () =>
            {
                var r = Research.Learn(sim, id);
                _status.Text = r == TradeResult.Ok ? "" : Tr("TRADE_ERR_" + r.ToString().ToUpperInvariant());
                AudioDirector.Ui(r == TradeResult.Ok ? "ui_confirm" : "ui_error");
                Refresh();
            };
            v.AddChild(b);
            v.AddChild(btns);
        }
        return panel;
    }

    /// <summary>Doktrin ağı: satır = dal (rol), sütun = kademe; düğüm kartı etki, bedel ve kapalılık nedeniyle.</summary>
    private void BuildWeb(Simulation sim)
    {
        _head.Text = string.Format(Tr("RESEARCH_TREE_HEAD"), Research.Points(sim), Research.Era(sim), 0) + "\n" + Tr("TW_INTRO");
        var roles = Fleet.Members(sim).Select(m => TechWeb.RoleOf(m.Design)).Append(sim.PlayerShip is { } pp ? TechWeb.RoleOf(pp.Design) : "")
            .Where(r => r != "").GroupBy(r => r).Select(g => $"{Tr("TW_ROLE_" + g.Key.ToUpperInvariant())} ×{g.Count()}");
        _head.Text += "\n" + string.Format(Tr("TW_YOUR_FLEET"), string.Join(", ", roles));
        var grid = new GridContainer { Columns = 6 };
        grid.AddThemeConstantOverride("h_separation", 6);
        grid.AddThemeConstantOverride("v_separation", 6);
        _cols.AddChild(grid);
        foreach (var br in TechWeb.Branches)
        {
            var bl = new Label { Text = Tr("TW_BRANCH_" + br.ToUpperInvariant()), TooltipText = Tr("TW_BRANCH_" + br.ToUpperInvariant() + "_TEXT"),
                CustomMinimumSize = new Vector2(150, 0), AutowrapMode = TextServer.AutowrapMode.WordSmart, MouseFilter = Control.MouseFilterEnum.Pass };
            bl.AddThemeFontSizeOverride("font_size", 15);
            bl.AddThemeColorOverride("font_color", Paper.Ink);
            grid.AddChild(bl);
            for (int tier = 1; tier <= 5; tier++)
            {
                var cell = new VBoxContainer { CustomMinimumSize = new Vector2(230, 0) };
                foreach (var n in TechWeb.Nodes.Where(x => x.Branch == br && x.Tier == tier)) cell.AddChild(WebCard(sim, n));
                grid.AddChild(cell);
            }
        }
    }

    private Control WebCard(Simulation sim, WebNode n)
    {
        string block = TechWeb.Block(sim, n);
        bool has = block == "owned";
        var panel = new PanelContainer();
        var sb = new StyleBoxFlat
        {
            BgColor = has ? UiTheme.Good.Lerp(UiTheme.Surface, UiTheme.PaperLook ? 0.75f : 0.82f) : block == "" ? UiTheme.Surface : new Color(UiTheme.Surface, 0.55f),
            BorderColor = TierColor(n.Tier).Darkened(0.2f),
        };
        sb.SetBorderWidthAll(2); sb.SetCornerRadiusAll(6); sb.SetContentMarginAll(5);
        panel.AddThemeStyleboxOverride("panel", sb);
        var v = new VBoxContainer();
        panel.AddChild(v);
        var name = new Label { Text = TierBadge(n.Tier) + "  " + Tr("TW_" + n.Id.ToUpperInvariant()) };
        name.AddThemeFontSizeOverride("font_size", 14);
        name.AddThemeColorOverride("font_color", Paper.Ink);
        v.AddChild(name);
        foreach (var (k, val) in n.Effects)
        {
            var el = new Label { Text = string.Format(Tr("TW_EFF_" + k.ToUpperInvariant()), val) };
            el.AddThemeFontSizeOverride("font_size", 12);
            el.AddThemeColorOverride("font_color", UiTheme.TextDim);
            v.AddChild(el);
        }
        if (has) { v.AddChild(new Label { Text = Tr("TW_OWNED"), Modulate = UiTheme.Good }); return panel; }
        string why = block switch
        {
            "excl" => Tr("TW_BLOCK_EXCL"),
            "prev" => Tr("TW_BLOCK_PREV"),
            "cross" => string.Format(Tr("TW_BLOCK_CROSS"), Tr("TECH_" + n.Cross.ToUpperInvariant())),
            "gear" => string.Format(Tr("TW_BLOCK_GEAR"), StoryText.GearName(n.Gear)),
            "story" => Tr("TW_BLOCK_STORY"),
            "era" => string.Format(Tr("TW_BLOCK_ERA"), n.Era),
            _ => "",
        };
        if (why != "")
        {
            var wl = new Label { Text = why, AutowrapMode = TextServer.AutowrapMode.WordSmart };
            wl.AddThemeFontSizeOverride("font_size", 12);
            wl.AddThemeColorOverride("font_color", UiTheme.Warn);
            v.AddChild(wl);
        }
        float cost = TechWeb.Cost(n);
        var b = new Button { Text = string.Format(Tr("TW_LEARN"), cost), Disabled = block != "" || Research.Points(sim) < cost };
        string id = n.Id;
        b.Pressed += () =>
        {
            var r = TechWeb.Learn(sim, id);
            _status.Text = r == TradeResult.Ok ? "" : Tr("TRADE_ERR_" + r.ToString().ToUpperInvariant());
            AudioDirector.Ui(r == TradeResult.Ok ? "ui_confirm" : "ui_error");
            Refresh();
        };
        v.AddChild(b);
        return panel;
    }

    public override void _Process(double delta)
    {
        if (!IsOpen) return;
        _t += delta;
        if (_t > 1) { _t = 0; Refresh(); }
    }
}
