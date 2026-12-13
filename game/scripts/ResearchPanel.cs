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
    private Simulation? _sim;
    private GameCatalog? _cat;
    private double _t;

    public bool IsOpen => _panel.Visible;

    public static string TierBadge(int tier) => "T" + Math.Clamp(tier, 1, 5);
    public static Color TierColor(int tier) => TierColors[Math.Clamp(tier, 1, 5) - 1];

    public override void _Ready()
    {
        Layer = 25;
        _panel = new PanelContainer { AnchorLeft = 0.5f, AnchorRight = 0.5f, AnchorTop = 0.5f, AnchorBottom = 0.5f,
            OffsetLeft = -760, OffsetRight = 760, OffsetTop = -400, OffsetBottom = 400, Visible = false };
        Paper.Apply(_panel);
        AddChild(_panel);
        var v = new VBoxContainer();
        _panel.AddChild(v);
        var top = new HBoxContainer();
        v.AddChild(top);
        top.AddChild(Paper.Title(Tr("RESEARCH_TITLE"), 22));
        top.AddChild(new Control { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill });
        _invest = Paper.Button("", Invest, expand: false);
        _invest.TooltipText = Tr("RESEARCH_INVEST_TIP");
        top.AddChild(_invest);
        top.AddChild(Paper.Button(Tr("RESEARCH_CLOSE"), Close, expand: false));
        _head = new Label { AutowrapMode = TextServer.AutowrapMode.WordSmart };
        v.AddChild(_head);
        _status = new Label { Modulate = new Color(0.8f, 0.3f, 0.2f) };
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
        _status.Text = r == TradeResult.Ok ? "" : Tr("TRADE_ERR_" + r.ToString().ToUpperInvariant());
        AudioDirector.Ui(r == TradeResult.Ok ? "ui_confirm" : "ui_error");
        Refresh();
    }

    private void Refresh()
    {
        if (_sim is not { } sim || _cat is null) return;
        foreach (var c in _cols.GetChildren()) c.QueueFree();
        int era = Research.Era(sim);
        int labs = sim.PlayerShip?.Design.Parts.Count(x => x.Def.HasTag("lab")) ?? 0;
        _head.Text = string.Format(Tr("RESEARCH_TREE_HEAD"), Research.Points(sim), era, labs) + "\n" + Tr("RESEARCH_HELP");
        bool docked = sim.PlayerShip is { } pl && sim.DockedStation(pl) is not null;
        _invest.Text = string.Format(Tr("RESEARCH_INVEST"), Research.InvestPoints, Research.InvestPrice(sim));
        _invest.Disabled = !docked || sim.Credits < Research.InvestPrice(sim);

        for (int e = 1; e <= Research.MaxEra; e++)
        {
            var col = new VBoxContainer { CustomMinimumSize = new Vector2(290, 0), SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
            col.AddThemeConstantOverride("separation", 6);
            var title = new Label { Text = string.Format(Tr("RESEARCH_ERA_COL"), e, TierBadge(e)), HorizontalAlignment = HorizontalAlignment.Center };
            title.AddThemeFontSizeOverride("font_size", 18);
            title.AddThemeColorOverride("font_color", TierColor(e).Darkened(0.35f));
            col.AddChild(title);
            int learned = sim.Mech.Techs.Count(t => Research.Techs.FirstOrDefault(x => x.Id == t)?.Era == e);
            string state = e > era ? string.Format(Tr("RESEARCH_ERA_LOCKED"), Research.EraNeeds, e - 1)
                : e < Research.MaxEra ? string.Format(Tr("RESEARCH_ERA_PROGRESS"), Math.Min(learned, Research.EraNeeds), Research.EraNeeds, e + 1) : "";
            if (state.Length > 0) col.AddChild(new Label { Text = state, AutowrapMode = TextServer.AutowrapMode.WordSmart, HorizontalAlignment = HorizontalAlignment.Center, Modulate = new Color(1, 1, 1, 0.65f) });
            foreach (var t in Research.Techs.Where(t => t.Era == e)) col.AddChild(Card(sim, t, e <= era));
            _cols.AddChild(col);
        }
    }

    private Control Card(Simulation sim, TechDef t, bool eraOpen)
    {
        bool has = Research.Has(sim, t.Id);
        var panel = new PanelContainer();
        var sb = new StyleBoxFlat
        {
            BgColor = has ? new Color(0.85f, 0.95f, 0.8f, 0.9f) : eraOpen ? new Color(1f, 0.98f, 0.92f, 0.9f) : new Color(0.8f, 0.78f, 0.74f, 0.6f),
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
        desc.AddThemeColorOverride("font_color", new Color(0.25f, 0.22f, 0.2f));
        v.AddChild(desc);
        // açtığı şeyler: kademe rozeti + ad
        foreach (var id in t.Parts.Concat(t.HullIds))
        {
            int tier = _cat!.Parts.TryGetValue(id, out var pd) ? pd.Tier : _cat.Hulls.TryGetValue(id, out var hd) ? hd.Tier : t.Era;
            var row = new HBoxContainer();
            var badge = new Label { Text = TierBadge(tier) };
            badge.AddThemeFontSizeOverride("font_size", 12);
            badge.AddThemeColorOverride("font_color", TierColor(tier).Darkened(0.3f));
            row.AddChild(badge);
            var n = new Label { Text = id.StartsWith("hull_") ? Tr("HULL_" + id.ToUpperInvariant()) : Tr("PART_" + id.ToUpperInvariant()) };
            n.AddThemeFontSizeOverride("font_size", 12);
            n.AddThemeColorOverride("font_color", Paper.Ink);
            if (pd is not null) n.TooltipText = Tr("PART_DESC_" + id.ToUpperInvariant());
            n.MouseFilter = Control.MouseFilterEnum.Pass;
            row.AddChild(n);
            v.AddChild(row);
        }
        if (has) v.AddChild(new Label { Text = Tr("RESEARCH_DONE"), Modulate = new Color(0.2f, 0.5f, 0.2f) });
        else
        {
            var b = new Button { Text = string.Format(Tr("RESEARCH_LEARN"), t.Cost), Disabled = !eraOpen || Research.Points(sim) < t.Cost };
            b.TooltipText = !eraOpen ? Tr("RESEARCH_WHY_ERA") : Research.Points(sim) < t.Cost ? string.Format(Tr("RESEARCH_WHY_POINTS"), t.Cost - Research.Points(sim)) : "";
            string id = t.Id;
            b.Pressed += () =>
            {
                var r = Research.Learn(sim, id);
                _status.Text = r == TradeResult.Ok ? "" : Tr("TRADE_ERR_" + r.ToString().ToUpperInvariant());
                AudioDirector.Ui(r == TradeResult.Ok ? "ui_confirm" : "ui_error");
                Refresh();
            };
            v.AddChild(b);
        }
        return panel;
    }

    public override void _Process(double delta)
    {
        if (!IsOpen) return;
        _t += delta;
        if (_t > 1) { _t = 0; Refresh(); }
    }
}
