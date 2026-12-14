using System.Linq;
using Godot;
using Uzay.Sim;
using Uzay.Sim.World;

namespace Uzay.Game;

/// <summary>
/// Görev izleyicisi (oynama notu 13.12: "alınan görevler gözüksün"). Sol kenarda küçük panel: alınan sözleşmeler,
/// benzersiz olayların sıradaki adımı, üs saldırısı. Satıra tıklayınca rota çizilir. N tuşu daraltır/açar.
/// </summary>
public partial class QuestTracker : CanvasLayer
{
    private PanelContainer _panel = null!;
    private VBoxContainer _box = null!;
    private Button _head = null!;
    private Simulation? _sim;
    private bool _collapsed;
    private float _timer;
    private string _last = "";

    private MainStoryUi _storyUi = null!;

    public override void _Ready()
    {
        Layer = 6;
        _storyUi = new MainStoryUi(); // ana hikâye diyalog/seçim kartı (aynı katmanda, Bind ile bağlanır)
        AddChild(_storyUi);
        _panel = new PanelContainer { OffsetLeft = 16, OffsetTop = 172, CustomMinimumSize = new Vector2(400, 0), MouseFilter = Control.MouseFilterEnum.Pass };
        var style = UiTheme.HudBox(8); // 14.12: HUD kutuları tek stil
        _panel.AddThemeStyleboxOverride("panel", style);
        AddChild(_panel);
        var v = new VBoxContainer();
        v.AddThemeConstantOverride("separation", 0);
        _panel.AddChild(v);
        _head = new Button { Flat = true, Alignment = HorizontalAlignment.Left, TooltipText = Tr("QUESTS_HEAD_TIP") };
        _head.AddThemeColorOverride("font_color", UiTheme.Accent);
        _head.AddThemeFontOverride("font", UiTheme.Strong);
        _head.Pressed += Toggle;
        v.AddChild(_head);
        _box = new VBoxContainer();
        _box.AddThemeConstantOverride("separation", 0);
        v.AddChild(_box);
    }

    public void Bind(Simulation sim) { if (_sim != sim) { _sim = sim; _last = ""; } _storyUi.Bind(sim); }

    public void Toggle() { _collapsed = !_collapsed; _last = ""; }

    public override void _Process(double delta)
    {
        _timer -= (float)delta;
        if (_timer > 0 || _sim is null) return;
        _timer = 0.5f;
        var entries = QuestLog.Entries(_sim);
        _panel.Visible = entries.Count > 0;
        var lines = entries.Select(Line).ToList();
        string sig = _collapsed + "|" + string.Join("\n", lines);
        if (sig == _last) return;
        _last = sig;
        _head.Text = string.Format(Tr(_collapsed ? "QUESTS_HEAD_CLOSED" : "QUESTS_HEAD"), entries.Count, Keybinds.Label("quests"));
        foreach (var c in _box.GetChildren()) c.QueueFree();
        if (_collapsed) return;
        for (int i = 0; i < entries.Count && i < 8; i++)
        {
            var e = entries[i];
            var b = new Button { Text = lines[i], Flat = true, Alignment = HorizontalAlignment.Left, TooltipText = Tr("QUESTS_ROUTE_TIP"),
                FocusMode = Control.FocusModeEnum.None };
            b.AddThemeFontSizeOverride("font_size", 15);
            b.AddThemeColorOverride("font_color", e.Kind == "main" ? new Color(1f, 0.85f, 0.4f) : e.Kind == "ancient" ? new Color(0.95f, 0.8f, 0.45f)
                : e.Kind == "side" ? new Color(0.6f, 0.9f, 1f) : e.Kind == "rumor" ? new Color(0.7f, 0.7f, 0.75f) : e.Kind == "alert" ? new Color(1f, 0.45f, 0.35f) : e.Kind == "unique" ? new Color(1f, 0.6f, 0.95f)
                : e.Kind.EndsWith("_return") ? new Color(0.55f, 1f, 0.6f) : new Color(0.88f, 0.9f, 0.95f));
            int sys = e.System;
            b.Pressed += () =>
            {
                if (_sim is null || sys < 0) return;
                bool ok = sys == _sim.CurrentSystem.Id || Route.Set(_sim, sys);
                AudioDirector.Ui(ok ? "ui_confirm" : "ui_error");
            };
            if (e.Suggested) b.AddThemeFontOverride("font", UiTheme.Strong);
            if (e.Kind.StartsWith("goal_")) { b.AddThemeColorOverride("font_color", new Color(0.95f, 0.8f, 0.45f)); b.TooltipText = Tr(e.Kind == "goal_tide" ? "QUESTS_GOAL_TIDE_TIP" : "QUESTS_GOAL_TIP"); }
            if (e.Kind is "main" or "side" or "ancient") b.TooltipText = StoryText.StepTip(_sim!, e.Id) + "\n\n" + Tr("QUESTS_ROUTE_TIP");
            _box.AddChild(b);
        }
        if (entries.Count > 8) _box.AddChild(new Label { Text = string.Format(Tr("QUESTS_MORE"), entries.Count - 8) });
    }

    private string Line(QuestEntry e)
    {
        string where = e.System < 0 ? "" : e.Jumps == 0 ? Tr("QUESTS_HERE") : string.Format(Tr("QUESTS_AWAY"), _sim!.Galaxy[e.System].Name, e.Jumps < 0 ? "?" : e.Jumps.ToString());
        string text = Base(e, where);
        // 14.12: önerilen hedef, tehlike ve tahmini ödül (ölçüm: 38 açık kalem önceliksiz yığındı)
        if (e.Danger >= 1) text += "  " + Tr("QUESTS_DANGER_" + e.Danger);
        if (e.Reward > 0 && e.Kind is "main" or "side" or "ancient" or "unique" or "rumor") text += "  " + string.Format(Tr("QUESTS_EST"), e.Reward);
        return e.Suggested ? string.Format(Tr("QUESTS_SUGGESTED"), text) : text;
    }

    private string Base(QuestEntry e, string where)
    {
        return e.Kind switch
        {
            "goal_chains" => string.Format(Tr("QUESTS_GOAL_CHAINS"), e.Done, e.Need, Tr("ARC_" + e.Id.ToUpperInvariant() + "_TITLE"), where),
            "goal_region" => string.Format(Tr("QUESTS_GOAL_REGION"), Tr("CODEX_LORE_HOUSE_" + e.Id.ToUpperInvariant()), e.Done, e.Need, e.Reward),
            "goal_region_calm" => string.Format(Tr("QUESTS_GOAL_CALM"), Tr("CODEX_LORE_HOUSE_" + e.Id.ToUpperInvariant()), e.Done),
            "alert" => string.Format(Tr("QUESTS_ALERT"), where),
            "delivery" => string.Format(Tr("QUESTS_DELIVERY"), e.Need, Tr("GOOD_" + e.Good.ToUpperInvariant()), where, e.Reward),
            "escort" => string.Format(Tr("QUESTS_ESCORT"), where, e.Reward),
            "bounty" => string.Format(Tr("QUESTS_BOUNTY"), e.Done, e.Need, where, e.Reward),
            "survey" => string.Format(Tr("QUESTS_SURVEY"), e.Done, e.Need, where, e.Reward),
            "raid" or "signal" or "chart" or "salvage" => string.Format(Tr("QUESTS_" + e.Kind.ToUpperInvariant()), e.Done, e.Need, where, e.Reward),
            "supply" => string.Format(Tr("QUESTS_SUPPLY"), e.Need, Tr("GOOD_" + e.Good.ToUpperInvariant()), where, e.Reward),
            "goal_tide" => string.Format(Tr("QUESTS_GOAL_TIDE"), e.Id, e.Need - e.Done),
            var k when k.EndsWith("_return") => string.Format(Tr("QUESTS_RETURN"), where, e.Reward),
            "main" => string.Format(Tr("QUESTS_MAIN"), StoryText.StepTitle(e.Id), where),
            "side" => string.Format(Tr("QUESTS_SIDE"), Tr("ARC_" + e.Id.Split('|')[0].ToUpperInvariant() + "_TITLE"), StoryText.StepTitle(e.Id), where),
            "ancient" => string.Format(Tr("QUESTS_ANCIENT"), Tr("ARC_" + e.Id.Split('|')[0].ToUpperInvariant() + "_TITLE"), StoryText.StepTitle(e.Id), where),
            "rumor" => string.Format(Tr("QUESTS_RUMOR"), Tr("ARC_" + e.Id.ToUpperInvariant() + "_RUMOR"), where),
            "unique" => string.Format(Tr("QUESTS_UNIQUE"), Tr("UNIQUE_" + e.Id.ToUpperInvariant()), e.Done + 1, e.Need, Tr("QUESTS_STEP_" + e.Good.ToUpperInvariant()), where),
            _ => e.Kind,
        };
    }
}
