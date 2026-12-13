using System.Linq;
using Godot;
using Uzay.Sim.Flight;
using Uzay.Sim.World;

namespace Uzay.Game;

/// <summary>
/// 9. tur (görev 167-196) arayüz bağları: Alt+sürükle kutu seçimi (gruba ata), Alt+1-5 grup duruşu,
/// karakol yükseltme, terk edilmiş gemi / cephe / uzun tarama / kadim kapı / güç kesintisi bildirimleri ve ilk kez ipuçları.
/// </summary>
public partial class Main
{
    private Panel _box = null!;
    private Vector2? _boxScreen;
    private Vector2 _boxWorld;

    private bool _testFight;

    /// <summary>
    /// Editörde test savaşı (görev 185): küçük geçici bir galakside tasarımla iki korsana karşı uç.
    /// Gerçek oyun (Session.Sim) hiç değişmez; kayıt yazılmaz; B ile atölyeye dönülür.
    /// </summary>
    private void StartTestFight(Uzay.Sim.Data.Blueprint bp)
    {
        Session.TestFight = null;
        _testFight = true;
        var sim = CreateWorld(4242, 6, 0);
        var st = sim.Stations.FirstOrDefault();
        if (sim.BasicDesign is null || st is null) { _testFight = false; Session.TestFight = null; NewWorld(); return; }
        sim.PlayerShipId = sim.Spawn(sim.BasicDesign, st.Position + new System.Numerics.Vector2(0, 160)).Id;
        sim.Credits = 0;
        var r = Uzay.Sim.Ships.ShipBuilder.Build(bp, _data.Catalog, _data.Build);
        if (r.Design is not null) sim.ReplacePlayerShip(r.Design);
        _sim = sim;
        var p = sim.PlayerShip!;
        var foes = new[] { sim.PirateDesign }.Concat(sim.PirateVariants).Where(d => d is not null).Take(2).ToList();
        for (int i = 0; i < 2 && foes.Count > 0; i++)
        {
            float ang = -0.4f + 0.8f * i;
            var pos = p.Position + new System.Numerics.Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * (90f + p.Design.Radius);
            var e = sim.Spawn(foes[i % foes.Count]!, pos, ang + Mathf.Pi, PirateFaction, Uzay.Sim.AI.AiKind.Pirate);
            e.Style = "korsan";
        }
        sim.Clock.Paused = false;
        ResetViews();
        Toast(string.Format(Tr("TEST_FIGHT_START"), Keybinds.Label("workshop")), true);
    }

    private void SetupRound9()
    {
        _box = new Panel { Visible = false, MouseFilter = Control.MouseFilterEnum.Ignore };
        var st = new StyleBoxFlat { BgColor = new Color(0.45f, 0.85f, 1f, 0.08f), BorderColor = new Color(0.45f, 0.85f, 1f, 0.9f) };
        st.SetBorderWidthAll(2);
        _box.AddThemeStyleboxOverride("panel", st);
        GetNode("Hud").AddChild(_box);
    }

    /// <summary>Alt + sol sürükle: kutudaki filo gemilerini etkin gruba (yoksa 5. gruba) ata (görev 168).</summary>
    private bool HandleBoxSelect(InputEvent e)
    {
        if (e is InputEventMouseButton { ButtonIndex: MouseButton.Left } mb)
        {
            if (mb.Pressed && mb.AltPressed && _boxScreen is null)
            {
                if (_trade.IsOpen || _menu.IsOpen || _map.IsOpen || _codex.IsOpen || _jump.Running || _title.IsOpen) return false;
                _boxScreen = GetViewport().GetMousePosition();
                _boxWorld = GetGlobalMousePosition();
                return true;
            }
            if (!mb.Pressed && _boxScreen is not null)
            {
                _boxScreen = null;
                _box.Visible = false;
                var end = GetGlobalMousePosition();
                var a = Units.ToWorld(_boxWorld);
                var b = Units.ToWorld(end);
                float x0 = System.MathF.Min(a.X, b.X), x1 = System.MathF.Max(a.X, b.X), y0 = System.MathF.Min(a.Y, b.Y), y1 = System.MathF.Max(a.Y, b.Y);
                int g = _sim.Mech.ActiveGroup > 0 ? _sim.Mech.ActiveGroup : Groups.Max;
                int n = 0;
                foreach (var s in Fleet.Members(_sim))
                    if (s.Position.X + s.Design.Radius >= x0 && s.Position.X - s.Design.Radius <= x1
                        && s.Position.Y + s.Design.Radius >= y0 && s.Position.Y - s.Design.Radius <= y1)
                    { s.Group = g; n++; }
                if (n > 0) { _sim.Mech.ActiveGroup = g; Toast(string.Format(Tr("TOAST_BOX_ASSIGNED"), n, g)); AudioDirector.Ui("ui_click"); }
                else Toast(Tr("TOAST_BOX_EMPTY"));
                return true;
            }
        }
        return false;
    }

    private void UpdateBox()
    {
        if (_boxScreen is not { } s0) { if (_box.Visible) _box.Visible = false; return; }
        var s1 = GetViewport().GetMousePosition();
        _box.Visible = true;
        _box.Position = new Vector2(Mathf.Min(s0.X, s1.X), Mathf.Min(s0.Y, s1.Y));
        _box.Size = (s1 - s0).Abs();
    }

    private bool HandleRound9Key(InputEventKey key)
    {
        if (key.AltPressed && key.Keycode is >= Key.Key1 and <= Key.Key5)
        {
            int g = (int)(key.Keycode - Key.Key1) + 1;
            Stances.Cycle(_sim, g);
            Toast(string.Format(Tr("TOAST_STANCE"), g, Tr(Stances.Keys[Stances.Of(_sim, g)])));
            AudioDirector.Ui("ui_click");
            return true;
        }
        return false;
    }

    /// <summary>Kendi karakolunun yanında 5: seviye yükselt (görev 176). Yakında karakol yoksa false.</summary>
    private bool UpgradeOutpost(Ship p)
    {
        int i = Outposts.NearOwn(_sim, p);
        if (i < 0) return false;
        var o = _sim.Mech.Outposts[i];
        float cost = Outposts.UpgradeCost(o);
        var r = Outposts.Upgrade(_sim, p);
        if (r == TradeResult.Ok) { Toast(string.Format(Tr("TOAST_OUTPOST_UPGRADED"), o.Level + 1), true); AudioDirector.Ui("ui_confirm"); }
        else { Toast(r == TradeResult.NoSpace ? Tr("TOAST_OUTPOST_MAX") : string.Format(Tr("TOAST_OUTPOST_COST"), cost)); AudioDirector.Ui("ui_error"); }
        return true;
    }

    private void Round9Toasts()
    {
        var m = _sim.Mech;
        if (m.LastDerelict is { } dr)
        {
            var f = dr.Split('|');
            if (f[0] == "ship") Toast(string.Format(Tr("TOAST_DERELICT_SHIP"), Tr(f[2]), f[1]), true);
            else Toast(string.Format(Tr("TOAST_DERELICT_SCRAP"), f[1], f[2].Length > 0 ? Tr("PART_" + f[2].ToUpperInvariant()) : "—"), true);
            AudioDirector.Ui("ui_confirm");
            m.LastDerelict = null;
        }
        if (m.LastFront is { } fr)
        {
            var f = fr.Split('|');
            Toast(string.Format(Tr(f[0] == "won" ? "TOAST_FRONT_WON" : "TOAST_FRONT_START"), f[1]), true);
            AudioDirector.Ui(f[0] == "won" ? "ui_confirm" : "alert");
            m.LastFront = null;
        }
        if (m.LastLongScan > 0) { Toast(string.Format(Tr("TOAST_LONGSCAN"), m.LastLongScan)); m.LastLongScan = 0; }
        if (m.LastAncient is { } an) { Toast(string.Format(Tr("TOAST_ANCIENT_GATE"), an), true); AudioDirector.Ui("ui_confirm"); m.LastAncient = null; }
        if (m.LastBrownout is { } bo) { Toast(string.Format(Tr("TOAST_BROWNOUT"), bo * 100), true); AudioDirector.Ui("ui_error"); m.LastBrownout = null; }
        if (m.LastTip is { } tip)
        {
            if (Settings.Tips) Toast("💡 " + string.Format(Tr("R9_TIP_" + tip.ToUpperInvariant()), Keybinds.Label("scan"), Keybinds.Label("outpost")));
            m.LastTip = null;
        }
    }

    private string Round9Hud(Ship player)
    {
        var m = _sim.Mech;
        var sb = new System.Text.StringBuilder();
        if (_testFight)
        {
            int foes = _sim.Ships.Count(s => s.Faction == PirateFaction && !s.Destroyed);
            sb.Append(string.Format(Tr(foes == 0 ? "HUD_TEST_FIGHT_WON" : "HUD_TEST_FIGHT"), foes, Keybinds.Label("workshop"))).Append('\n');
        }
        if (m.DerelictProgress > 0) sb.Append(string.Format(Tr("HUD_DERELICT_SCAN"), m.DerelictProgress / Derelicts.ScanTime * 100)).Append('\n');
        else if (Derelicts.Near(_sim, player) is { } d && Fleet.FindDesign(_sim, d.Design) is { } dd)
            sb.Append(string.Format(Tr(Fleet.HasRoom(_sim, dd) ? "HUD_DERELICT_HINT" : "HUD_DERELICT_HINT_SCRAP"), Tr(dd.Blueprint.NameKey), Keybinds.Label("scan"), Derelicts.ClaimCost(dd))).Append('\n');
        if (Outposts.Buildable(_sim, player) < 0 && Outposts.NearOwn(_sim, player) is int oi and >= 0)
        {
            var o = m.Outposts[oi];
            sb.Append(o.Level >= Outposts.MaxLevel ? string.Format(Tr("HUD_OUTPOST_MAXED"), o.Level)
                : string.Format(Tr("HUD_OUTPOST_UPGRADE"), Keybinds.Label("outpost"), o.Level + 1, Outposts.UpgradeCost(o))).Append('\n');
        }
        if (m.FrontBand != 0) sb.Append(Tr("HUD_FRONT")).Append('\n');
        if (m.Brownout) sb.Append(string.Format(Tr("HUD_BROWNOUT"), player.PowerRatio * 100)).Append('\n');
        var stances = Enumerable.Range(1, Groups.Max).Where(g => Stances.Of(_sim, g) != 0 && Groups.Count(_sim, g) > 0)
            .Select(g => $"{g}:{Tr(Stances.Keys[Stances.Of(_sim, g)])}").ToList();
        if (stances.Count > 0) sb.Append(string.Format(Tr("HUD_STANCES"), string.Join("  ", stances))).Append('\n');
        return sb.ToString();
    }
}
