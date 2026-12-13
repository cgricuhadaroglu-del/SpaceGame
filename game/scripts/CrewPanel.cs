using System.Linq;
using Godot;
using Uzay.Sim;
using Uzay.Sim.World;

namespace Uzay.Game;

/// <summary>
/// Tayfa paneli (tur 33): amiral gemisinin adlı tayfası. İsim, rol (tıklayınca değişir), seviye, deneyim çubuğu ve
/// yaptığı iş (taşıma, onarım, yangın, atış). Altta kaybedilenler.
/// </summary>
public partial class CrewPanel : CanvasLayer
{
    private PanelContainer _panel = null!;
    private VBoxContainer _rows = null!;
    private Label _summary = null!;
    private double _timer;
    private int _shownCount = -1;
    private Simulation? _sim;

    public new bool Visible { get => _panel.Visible; set => _panel.Visible = value; }

    public override void _Ready()
    {
        Layer = 6;
        _panel = new PanelContainer
        {
            AnchorLeft = 0.5f, AnchorRight = 0.5f, AnchorTop = 0.5f, AnchorBottom = 0.5f,
            OffsetLeft = -430, OffsetRight = 430, OffsetTop = -300, OffsetBottom = 300, Visible = false,
        };
        var st = new StyleBoxFlat { BgColor = new Color(0.07f, 0.08f, 0.1f, 0.95f), BorderColor = new Color(0.9f, 0.75f, 0.4f) };
        st.SetBorderWidthAll(2); st.SetCornerRadiusAll(6); st.SetContentMarginAll(14);
        _panel.AddThemeStyleboxOverride("panel", st);
        var box = new VBoxContainer();
        box.AddThemeConstantOverride("separation", 6);
        _panel.AddChild(box);
        var head = new HBoxContainer();
        var title = new Label { Text = Tr("CREW_TITLE"), SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        title.AddThemeFontSizeOverride("font_size", 24);
        head.AddChild(title);
        var close = new Button { Text = Tr("HELP_CLOSE"), FocusMode = Control.FocusModeEnum.None };
        close.Pressed += () => Visible = false;
        head.AddChild(close);
        box.AddChild(head);
        _summary = new Label { AutowrapMode = TextServer.AutowrapMode.WordSmart, Modulate = new Color(0.82f, 0.82f, 0.82f) };
        box.AddChild(_summary);
        var scroll = new ScrollContainer { SizeFlagsVertical = Control.SizeFlags.ExpandFill, HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
        _rows = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        _rows.AddThemeConstantOverride("separation", 4);
        scroll.AddChild(_rows);
        box.AddChild(scroll);
        AddChild(_panel);
    }

    public void Toggle(Simulation sim)
    {
        _sim = sim;
        Visible = !Visible;
        if (Visible) { Roster.Sync(sim); _shownCount = -1; Refresh(sim); }
    }

    public void Refresh(Simulation sim)
    {
        _sim = sim;
        _timer -= GetProcessDeltaTime();
        if (_timer > 0 && _shownCount == sim.Mech.Roster.Count) return;
        _timer = 0.5;
        _shownCount = sim.Mech.Roster.Count;
        var roster = sim.Mech.Roster;
        _summary.Text = string.Format(Tr("CREW_SUMMARY"), roster.Count,
            roster.Count(c => c.Role == CrewRole.Hauler), roster.Count(c => c.Role == CrewRole.Engineer), roster.Count(c => c.Role == CrewRole.Gunner));
        foreach (var c in _rows.GetChildren()) c.QueueFree();
        foreach (var m in roster)
        {
            var row = new HBoxContainer();
            row.AddThemeConstantOverride("separation", 10);
            var badge = new CrewBadge { Role = m.Role, Level = m.Level, CustomMinimumSize = new Vector2(44, 44) };
            row.AddChild(badge);
            var name = new VBoxContainer { CustomMinimumSize = new Vector2(190, 0) };
            var nl = new Label { Text = m.Name };
            nl.AddThemeFontSizeOverride("font_size", 16);
            name.AddChild(nl);
            var xp = new ProgressBar { MinValue = 0, MaxValue = 1, ShowPercentage = false, CustomMinimumSize = new Vector2(170, 8) };
            float lo = Roster.XpFor(m.Level), hi = Roster.XpFor(m.Level + 1);
            xp.Value = m.Level >= Roster.MaxLevel ? 1 : (m.Xp - lo) / Mathf.Max(1f, hi - lo);
            xp.TooltipText = string.Format(Tr("CREW_XP_TIP"), m.Xp, m.Level >= Roster.MaxLevel ? m.Xp : hi);
            name.AddChild(xp);
            row.AddChild(name);
            int id = m.Id;
            var role = new Button { Text = Tr(Roster.RoleKeys[(int)m.Role]), FocusMode = Control.FocusModeEnum.None, CustomMinimumSize = new Vector2(130, 0), TooltipText = Tr("CREW_ROLE_TIP_" + m.Role.ToString().ToUpperInvariant()) + "\n" + Tr("CREW_ROLE_CLICK") };
            role.AddThemeColorOverride("font_color", ShipView.RoleColors[(int)m.Role]);
            role.Pressed += () => { if (_sim is not null) { Roster.CycleRole(_sim, id); _shownCount = -1; AudioDirector.Ui("ui_click"); } };
            row.AddChild(role);
            var stats = new Label { Text = string.Format(Tr("CREW_STATS"), m.Hauls, m.Repairs, m.Fires, m.Shots, m.JoinDay + 1), SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, Modulate = new Color(0.8f, 0.8f, 0.8f) };
            stats.AddThemeFontSizeOverride("font_size", 13);
            row.AddChild(stats);
            _rows.AddChild(row);
        }
        if (sim.Mech.CrewFallen.Count > 0)
        {
            var f = new Label { Text = Tr("CREW_FALLEN") + "  " + string.Join(", ", sim.Mech.CrewFallen.TakeLast(8).Select(x => x.Split('|')[0])), AutowrapMode = TextServer.AutowrapMode.WordSmart, Modulate = new Color(0.75f, 0.55f, 0.5f) };
            _rows.AddChild(f);
        }
    }
}

/// <summary>Tayfa rozeti: rol renginde altıgen, içinde rol simgesi, altında seviye çentikleri.</summary>
public partial class CrewBadge : Control
{
    public CrewRole Role;
    public int Level = 1;

    public override void _Draw()
    {
        var c = Size / 2;
        float r = Mathf.Min(Size.X, Size.Y) / 2 - 2;
        var col = ShipView.RoleColors[(int)Role];
        var pts = new Vector2[6];
        for (int i = 0; i < 6; i++) pts[i] = c + Vector2.FromAngle(Mathf.Pi / 6 + i * Mathf.Pi / 3) * r;
        DrawColoredPolygon(pts, new Color(0.1f, 0.11f, 0.14f));
        DrawPolyline(pts.Append(pts[0]).ToArray(), col, 2.5f, true);
        var ink = col.Lightened(0.15f);
        switch (Role)
        {
            case CrewRole.Hauler: // sandık
                DrawRect(new Rect2(c - new Vector2(r * 0.42f, r * 0.34f), new Vector2(r * 0.84f, r * 0.6f)), ink, false, 2.5f);
                DrawLine(c + new Vector2(-r * 0.42f, -r * 0.06f), c + new Vector2(r * 0.42f, -r * 0.06f), ink, 2f);
                DrawLine(c + new Vector2(0, -r * 0.34f), c + new Vector2(0, r * 0.26f), ink, 2f);
                break;
            case CrewRole.Engineer: // anahtar
                DrawLine(c + new Vector2(-r * 0.35f, r * 0.3f), c + new Vector2(r * 0.2f, -r * 0.25f), ink, 4f, true);
                DrawArc(c + new Vector2(r * 0.28f, -r * 0.33f), r * 0.2f, -0.4f, Mathf.Pi * 1.4f, 12, ink, 3f, true);
                break;
            default: // nişangâh
                DrawArc(c - new Vector2(0, r * 0.05f), r * 0.36f, 0, Mathf.Tau, 20, ink, 2.5f, true);
                DrawLine(c + new Vector2(-r * 0.55f, -r * 0.05f), c + new Vector2(r * 0.55f, -r * 0.05f), ink, 2f);
                DrawLine(c + new Vector2(0, -r * 0.6f), c + new Vector2(0, r * 0.5f), ink, 2f);
                break;
        }
        for (int i = 0; i < Level; i++)
            DrawRect(new Rect2(c.X - Level * 3.5f + i * 7f + 1, Size.Y - 7, 5, 4), new Color(1f, 0.85f, 0.4f));
    }
}
