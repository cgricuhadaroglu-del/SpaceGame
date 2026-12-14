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
/// 10. tur (görev 197-226) arayüz: Shift+sağ tık ara nokta + emir çizgileri, hedef paneli, gemi üstü ipucu,
/// savaş akışı, dev gemi ağır çekimi, ekran dışı tehdit okları, mini harita, tıklanabilir hız düğmeleri, yeni bildirimler.
/// </summary>
public partial class Main
{
    private OrderLines _orderLines = null!;
    private Hud10Layer _hud10 = null!;
    private PanelContainer _targetPanel = null!;
    private Label _targetLabel = null!;
    private Label _hoverTip = null!;
    private Label _feed = null!;
    private HBoxContainer _speedBar = null!;
    private readonly List<(string Text, double Time)> _feedLines = new();
    private readonly Dictionary<int, (string Name, int Faction)> _names = new();
    private double _nameTimer, _hudTimer10, _slowTimer;

    private void SetupRound10()
    {
        _orderLines = new OrderLines { Main = this, ZIndex = 5 };
        AddChild(_orderLines);
        var hud = GetNode("Hud");
        _hud10 = new Hud10Layer { Main = this, MouseFilter = Control.MouseFilterEnum.Ignore };
        _hud10.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        hud.AddChild(_hud10);

        _targetPanel = new PanelContainer
        {
            AnchorLeft = 0.5f, AnchorRight = 0.5f, OffsetLeft = -230, OffsetRight = 230, OffsetTop = 50, OffsetBottom = 100,
            Visible = false, MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        var st = new StyleBoxFlat { BgColor = new Color(0.08f, 0.05f, 0.05f, 0.8f), BorderColor = new Color(1f, 0.35f, 0.3f, 0.8f) };
        st.SetBorderWidthAll(1); st.SetCornerRadiusAll(4); st.SetContentMarginAll(6);
        _targetPanel.AddThemeStyleboxOverride("panel", st);
        _targetLabel = new Label { HorizontalAlignment = HorizontalAlignment.Center };
        _targetLabel.AddThemeFontSizeOverride("font_size", 13);
        _targetPanel.AddChild(_targetLabel);
        hud.AddChild(_targetPanel);

        _hoverTip = new Label { Visible = false, MouseFilter = Control.MouseFilterEnum.Ignore };
        _hoverTip.AddThemeFontSizeOverride("font_size", 13);
        _hoverTip.AddThemeColorOverride("font_outline_color", Colors.Black);
        _hoverTip.AddThemeConstantOverride("outline_size", 5);
        hud.AddChild(_hoverTip);

        _feed = new Label
        {
            AnchorLeft = 1, AnchorRight = 1, AnchorTop = 0.5f, AnchorBottom = 0.5f, OffsetLeft = -330, OffsetRight = -16, OffsetTop = 120, OffsetBottom = 260,
            HorizontalAlignment = HorizontalAlignment.Right, MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        _feed.AddThemeFontSizeOverride("font_size", 13);
        _feed.AddThemeColorOverride("font_outline_color", Colors.Black);
        _feed.AddThemeConstantOverride("outline_size", 4);
        hud.AddChild(_feed);

        // tıklanabilir hız düğmeleri (görev 223): duraklat + 0.5x 1x 2x 4x
        _speedBar = new HBoxContainer
        {
            AnchorLeft = 1, AnchorRight = 1, AnchorTop = 1, AnchorBottom = 1,
            OffsetLeft = -250, OffsetRight = -14, OffsetTop = -84, OffsetBottom = -54, Alignment = BoxContainer.AlignmentMode.End,
        };
        _speedBar.AddThemeConstantOverride("separation", 2);
        var pause = new Button { Text = "II", FocusMode = Control.FocusModeEnum.None, ToggleMode = true, TooltipText = string.Format(Tr("SPEED_PAUSE_TIP"), Keybinds.Label("pause")) };
        pause.Pressed += () => { _sim.Clock.Paused = !_sim.Clock.Paused; };
        _speedBar.AddChild(pause);
        for (int i = 0; i < SimClock.AllowedSpeeds.Length; i++)
        {
            double sp = SimClock.AllowedSpeeds[i];
            var b = new Button { Text = $"{sp:0.#}x", FocusMode = Control.FocusModeEnum.None, ToggleMode = true, TooltipText = string.Format(Tr("SPEED_TIP"), Keybinds.Label("speed" + (i + 1))) };
            b.Pressed += () => { _sim.Clock.Speed = sp; _sim.Clock.Paused = false; };
            _speedBar.AddChild(b);
        }
        hud.AddChild(_speedBar);
    }

    /// <summary>Shift + sağ tık: etkin grubun (yoksa filonun) sırasına ara nokta ekle (görev 197).</summary>
    private bool QueueWaypointUnderMouse()
    {
        if (Fleet.Count(_sim) == 0) return false;
        int n = Waypoints.Queue(_sim, Units.ToWorld(GetGlobalMousePosition()));
        if (n > 0) { Toast(string.Format(Tr("TOAST_WAYPOINT"), n)); AudioDirector.Ui("ui_click"); }
        return n > 0;
    }

    /// <summary>Dev gemi düşünce kısa ağır çekim (görev 211). Döner: simülasyon zaman çarpanı.</summary>
    private double SlowFactor(double delta)
    {
        if (_slowTimer <= 0) return 1;
        _slowTimer -= delta;
        return 0.35;
    }

    private void Update10(double delta)
    {
        // savaş akışı için ad önbelleği (yok olan gemi listeden çıkar)
        if ((_nameTimer -= delta) <= 0)
        {
            _nameTimer = 0.25;
            foreach (var s in _sim.Ships) if (s.Ai != AiKind.Drone) _names[s.Id] = (s.Design.Blueprint.NameKey, s.Faction);
            if (_names.Count > 2000) _names.Clear();
        }
        double now = Time.GetTicksMsec() / 1000.0;
        var vis = GetViewport().GetVisibleRect();
        var inv = GetViewport().GetCanvasTransform().AffineInverse();
        var view = new Rect2(inv * vis.Position, Vector2.Zero).Expand(inv * (vis.Position + vis.Size));
        foreach (var ev in _sim.Events)
        {
            if (ev.Kind != Uzay.Sim.Combat.CombatEventKind.ShipDestroyed) continue;
            if (_names.TryGetValue(ev.ShipId, out var nm))
            {
                string who = Tr(nm.Name is { Length: > 0 } k ? k : "SHIP_UNKNOWN");
                _feedLines.Add((string.Format(Tr(nm.Faction == 0 ? "FEED_LOST" : "FEED_KILL"), who), now));
            }
            if (ev.Radius > 0 && ev.SizeClass >= 3 && Settings.SlowMo && view.HasPoint(Units.ToPixels(ev.Position))) _slowTimer = 0.45;
        }
        _feedLines.RemoveAll(f => now - f.Time > 7);
        while (_feedLines.Count > 6) _feedLines.RemoveAt(0);
        _feed.Text = string.Join("\n", _feedLines.Select(f => f.Text));

        bool overlay = !_title.IsOpen && !_map.IsOpen && !_trade.IsOpen && !_menu.IsOpen && !_jump.Running && !_photo;
        _speedBar.Visible = overlay && Settings.ActionBar;
        if (_speedBar.Visible)
        {
            var kids = _speedBar.GetChildren().OfType<Button>().ToList();
            kids[0].SetPressedNoSignal(_sim.Clock.Paused);
            for (int i = 1; i < kids.Count; i++) kids[i].SetPressedNoSignal(!_sim.Clock.Paused && System.Math.Abs(_sim.Clock.Speed - SimClock.AllowedSpeeds[i - 1]) < 0.01);
        }
        _hud10.Visible = overlay;
        _hud10.QueueRedraw();
        _orderLines.QueueRedraw();

        if ((_hudTimer10 -= delta) > 0) return;
        _hudTimer10 = 0.1;
        // hedef paneli (görev 206)
        if (overlay && Player?.CurrentTargetId is int tid && _sim.FindShip(tid) is { Destroyed: false } t)
        {
            _targetPanel.Visible = true;
            _targetLabel.Text = ShipLine(t, true);
        }
        else _targetPanel.Visible = false;
        // fareyle gemi ipucu (görev 207)
        var mouse = Units.ToWorld(GetGlobalMousePosition());
        var hover = overlay && GetViewport().GuiGetHoveredControl() is null
            ? _sim.Ships.Where(s => !s.Destroyed && s.Ai != AiKind.Drone && NVec.Distance(s.Position, mouse) < s.Design.Radius + 2f).OrderBy(s => NVec.Distance(s.Position, mouse)).FirstOrDefault()
            : null;
        if (hover is not null)
        {
            _hoverTip.Visible = true;
            _hoverTip.Text = ShipLine(hover, false);
            _hoverTip.AddThemeColorOverride("font_color", hover.Faction == 0 ? new Color(0.6f, 1f, 0.7f) : hover.Ai == AiKind.Trader ? new Color(0.9f, 0.9f, 0.8f) : new Color(1f, 0.6f, 0.55f));
            _hoverTip.Position = GetViewport().GetMousePosition() + new Vector2(18, 14);
        }
        else _hoverTip.Visible = false;
    }

    private string ShipLine(Ship s, bool full)
    {
        string name = Tr(s.Design.Blueprint.NameKey is { Length: > 0 } k ? k : "SHIP_UNKNOWN");
        string side = Tr(s.Faction == 0 ? "SIDE_FRIEND" : s.Ai == AiKind.Trader ? "SIDE_TRADER" : "SIDE_ENEMY");
        int fixedGuns = s.Design.Parts.Count(p => p.Def.Category == Uzay.Sim.Data.PartCategory.Weapon);
        int turrets = s.Design.Parts.Count(p => p.Def.Category == Uzay.Sim.Data.PartCategory.Turret);
        string cls = Tr(ShipScale.ClassKeys[s.Design.Hull.SizeClass]);
        string head = $"{name} ({cls}, {side})";
        string hp = string.Format(Tr("SHIPLINE_HP"), s.HullHp, s.HullMax, s.Shield, s.ShieldMax);
        // seçkin ve çağ gücü (görev 345, 365)
        if (s.Elite) head += "\n" + (s.EliteTrait > 0 ? string.Format(Tr("TARGET_ELITE"), Tr("ELITE_TRAIT_" + s.EliteTrait)) : Tr("ELITE_TAG"));
        if (full && s.Faction == 1 && (s.Threat > 1.01f || s.Toughness > 1.01f)) hp += "\n" + string.Format(Tr("TARGET_THREAT"), (s.Threat - 1) * 100, (s.Toughness - 1) * 100);
        if (!full) return $"{head}\n{hp}";
        return $"{head}\n{hp}  ·  {string.Format(Tr("SHIPLINE_GUNS"), fixedGuns, turrets)}  ·  {string.Format(Tr("SHIPLINE_SPEED"), s.Performance.TopSpeed)}"
            + (s.Disabled ? "  ·  " + Tr("SHIPLINE_DISABLED") : "");
    }

    private void Round10Toasts()
    {
        var m = _sim.Mech;
        if (m.LastYard is { } y) { Toast(string.Format(Tr("TOAST_YARD_READY"), Tr(y)), true); AudioDirector.Ui("ui_confirm"); m.LastYard = null; }
        if (m.LastTreasure is { } tr)
        {
            var f = tr.Split('|');
            string part = f.Length > 2 && f[2].Length > 0 ? PartNames.Name(f[2]) : "";
            Toast(string.Format(Tr("TOAST_TREASURE_" + f[0].ToUpperInvariant()), f[1], part), true);
            AudioDirector.Ui("ui_confirm");
            m.LastTreasure = null;
        }
        if (m.LastCarto is { } ca)
        {
            var f = ca.Split('|');
            Toast(string.Format(Tr("TOAST_CARTO"), Tr("CARTO_RANK_" + f[0]), f[1]), true);
            AudioDirector.Ui("ui_confirm");
            m.LastCarto = null;
        }
        if (m.LastCritical is { } cr) { Toast(string.Format(Tr("TOAST_FLEET_CRITICAL"), Tr(cr)), true); AudioDirector.Ui("alert"); m.LastCritical = null; }
    }

    private string Round10Hud(Ship player)
    {
        var m = _sim.Mech;
        var sb = new System.Text.StringBuilder();
        if (m.RescueProgress > 0) sb.Append(string.Format(Tr("HUD_RESCUE_SCAN"), m.RescueProgress / Exploration10.CastawayTime * 100)).Append('\n');
        else if (Exploration10.NearCastaway(_sim, player) is not null) sb.Append(string.Format(Tr("HUD_RESCUE_HINT"), Keybinds.Label("scan"))).Append('\n');
        foreach (var o in m.YardOrders)
            sb.Append(string.Format(Tr(o.Left > 0 ? "HUD_YARD_ORDER" : "HUD_YARD_WAITING"), Tr(Fleet.FindDesign(_sim, o.Design)?.Blueprint.NameKey ?? o.Design), o.Left, _sim.Galaxy[o.System].Name)).Append('\n');
        if (m.DronesRecalled && GroupTools.DronesOut(_sim) >= 0 && Fleet.Members(_sim).Any(s => s.Design.Parts.Any(p => p.Def.Category == Uzay.Sim.Data.PartCategory.Hangar)))
            sb.Append(Tr("HUD_DRONES_RECALLED")).Append('\n');
        if (m.CartoRank > 0) sb.Append(string.Format(Tr("HUD_CARTO"), Tr("CARTO_RANK_" + m.CartoRank))).Append('\n');
        return sb.ToString();
    }

    internal Simulation SimRef => _sim;
    internal CameraRig Cam => _camera;

    /// <summary>Emir çizgileri (görev 198): etkin grup ya da duraklatmada filo gemilerinin hedef ve ara noktaları.</summary>
    private partial class OrderLines : Node2D
    {
        public Main Main = null!;

        public override void _Draw()
        {
            var sim = Main.SimRef;
            if (sim is null) return;
            bool show = sim.Clock.Paused || sim.Mech.ActiveGroup != 0 || sim.Mech.Waypoints.Count > 0;
            if (!show) return;
            foreach (var s in Fleet.Members(sim))
            {
                if (sim.Mech.ActiveGroup != 0 && s.Group != sim.Mech.ActiveGroup && !sim.Clock.Paused) continue;
                var a = Units.ToPixels(s.Position);
                if (s.Order == FleetOrder.Move)
                {
                    var col = new Color(0.5f, 0.95f, 0.6f, 0.7f);
                    var b = Units.ToPixels(s.MoveTarget);
                    DrawDashedLine(a, b, col, 1.5f, 6f);
                    DrawArc(b, 5f, 0, Mathf.Tau, 16, col, 1.5f);
                    var prev = b;
                    foreach (var w in Waypoints.Of(sim, s.Id))
                    {
                        var c = Units.ToPixels(w);
                        DrawDashedLine(prev, c, new Color(col, 0.45f), 1.2f, 6f);
                        DrawRect(new Rect2(c - new Vector2(3, 3), new Vector2(6, 6)), col, false, 1.2f);
                        prev = c;
                    }
                }
                else if (sim.Clock.Paused && s.Order == FleetOrder.Attack && s.OrderTarget != 0 && sim.FindShip(s.OrderTarget) is { } t)
                    DrawDashedLine(a, Units.ToPixels(t.Position), new Color(1f, 0.4f, 0.35f, 0.32f), 1.2f, 5f);
            }
        }
    }

    /// <summary>Ekran dışı tehdit okları (görev 225) ve mini harita (görev 208).</summary>
    private partial class Hud10Layer : Control
    {
        public Main Main = null!;
        private const float Map = 170f;

        /// <summary>Mini harita ekran noktası → dünya konumu (görev 250); harita dışındaysa null.</summary>
        public NVec? MinimapToWorld(Vector2 screen)
        {
            var sim = Main.SimRef;
            if (sim is null || !Visible) return null;
            var vp = GetViewportRect();
            var o = new Vector2(vp.Size.X - Map / 2 - 16, vp.Size.Y - Map / 2 - 96);
            if (screen.DistanceTo(o) > Map / 2) return null;
            float extent = Extent(sim);
            float sc = Map / 2 / extent;
            var d = (screen - o) / sc;
            return new NVec(sim.CurrentSystem.StarPosition.X + d.X, sim.CurrentSystem.StarPosition.Y + d.Y);
        }

        private static float Extent(Simulation sim)
        {
            var sys = sim.CurrentSystem;
            float extent = 300f;
            foreach (var g in sys.Gates) extent = Mathf.Max(extent, NVec.Distance(g.Position, sys.StarPosition));
            foreach (var st in sim.Stations) extent = Mathf.Max(extent, NVec.Distance(st.Position, sys.StarPosition));
            return extent * 1.1f;
        }

        public override void _Draw()
        {
            var sim = Main.SimRef;
            if (sim?.PlayerShip is not { } p) return;
            var vp = GetViewportRect();
            var xf = GetViewport().GetCanvasTransform();
            // --- oklar
            var center = vp.Size / 2;
            int n = 0;
            foreach (var s in sim.Ships)
            {
                if (s.Destroyed || s.Faction == 0 || s.Ai is AiKind.Trader or AiKind.Drone || s.Disabled) continue;
                if (NVec.Distance(s.Position, p.Position) > 420f) continue;
                var sp = xf * Units.ToPixels(s.Position);
                if (vp.Grow(-10).HasPoint(sp)) continue;
                var dir = (sp - center).Normalized();
                float k = Mathf.Min((center.X - 34) / Mathf.Max(0.001f, Mathf.Abs(dir.X)), (center.Y - 34) / Mathf.Max(0.001f, Mathf.Abs(dir.Y)));
                var tip = center + dir * k;
                var side = dir.Orthogonal();
                float big = 8f + 3f * s.Design.Hull.SizeClass;
                DrawColoredPolygon(new[] { tip + dir * big, tip - dir * big * 0.6f + side * big * 0.7f, tip - dir * big * 0.6f - side * big * 0.7f }, new Color(1f, 0.3f, 0.25f, 0.85f));
                if (++n >= 16) break;
            }
            // --- mini harita
            if (!Settings.Minimap) return;
            var sys = sim.CurrentSystem;
            float extent = Extent(sim);
            var o = new Vector2(vp.Size.X - Map / 2 - 16, vp.Size.Y - Map / 2 - 96);
            float sc = Map / 2 / extent;
            Vector2 M(NVec w) => o + new Vector2(w.X - sys.StarPosition.X, w.Y - sys.StarPosition.Y) * sc;
            DrawCircle(o, Map / 2 + 3, new Color(0.03f, 0.04f, 0.06f, 0.78f));
            DrawArc(o, Map / 2 + 3, 0, Mathf.Tau, 48, new Color(0.6f, 0.7f, 0.8f, 0.5f), 1.5f, true);
            DrawCircle(M(sys.StarPosition), 4f, new Color(1f, 0.85f, 0.45f));
            foreach (var g in sys.Gates) DrawArc(M(g.Position), 4f, 0, Mathf.Tau, 12, AncientGates.IsAncient(g) ? new Color(0.35f, 0.95f, 1f) : new Color(0.7f, 0.8f, 1f), 1.5f);
            foreach (var st in sim.Stations) DrawRect(new Rect2(M(st.Position) - new Vector2(3, 3), new Vector2(6, 6)), new Color(1f, 0.8f, 0.4f));
            foreach (var s in sim.Ships)
            {
                if (s.Destroyed || s.Ai == AiKind.Drone) continue;
                var c = s.Id == p.Id ? Colors.White : s.Faction == 0 ? new Color(0.5f, 1f, 0.6f) : s.Ai == AiKind.Trader ? new Color(0.7f, 0.7f, 0.7f) : new Color(1f, 0.35f, 0.3f);
                var mp = M(s.Position);
                if (mp.DistanceTo(o) > Map / 2) continue;
                DrawCircle(mp, s.Id == p.Id ? 3f : 1.5f + 0.5f * s.Design.Hull.SizeClass, c);
            }
            foreach (var d in Derelicts.Here(sim).Where(d => !d.Done)) DrawCircle(M(new NVec(d.X, d.Y)), 2f, new Color(0.7f, 0.75f, 0.9f));
            foreach (var un in Uniques.Here(sim)) DrawCircle(M(new NVec(un.X, un.Y)), 3f, new Color(1f, 0.45f, 0.85f));
            if (sim.Mech.Merchant is { } mc && mc.System == sys.Id && mc.Sold < 2) DrawCircle(M(new NVec(mc.X, mc.Y)), 2.5f, new Color(1f, 0.82f, 0.35f));
            // kamera görüş alanı
            var inv = xf.AffineInverse();
            var a = Units.ToWorld(inv * Vector2.Zero);
            var b = Units.ToWorld(inv * vp.Size);
            var r = new Rect2(M(a), Vector2.Zero).Expand(M(b));
            DrawRect(r.Intersection(new Rect2(o - Vector2.One * Map / 2, Vector2.One * Map)), new Color(1, 1, 1, 0.35f), false, 1f);
        }
    }
}
