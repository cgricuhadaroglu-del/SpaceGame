using System.Linq;
using Godot;
using Uzay.Sim;
using Uzay.Sim.AI;
using Uzay.Sim.Flight;
using Uzay.Sim.World;
using NVec = System.Numerics.Vector2;

namespace Uzay.Game;

/// <summary>
/// 11. tur (görev 227-251) arayüz: kamera kaydırma (orta tuş), grup/gemi odak, mini harita tıklama,
/// gezgin tüccar (T), yeni bildirimler ve HUD satırları.
/// </summary>
public partial class Main
{
    private Vector2 _camOffset;      // oyuncudan sapma (dünya pikseli)
    private double _camHold;         // bu kadar saniye sonra kamera oyuncuya döner
    private bool _panning;
    private int _lastGroupKey;
    private double _lastGroupTime;

    private ResearchPanel _research = null!;

    private void SetupRound11()
    {
        _research = new ResearchPanel();
        AddChild(_research);
        _captain.OpenTree = () => { _captain.Close(); _research.Toggle(_sim, _data.Catalog); };
        FleetUi.FocusShip = s => PeekAt(Units.ToPixels(s.Position), 5);
        FleetUi.FocusGroup = g => FocusGroup(g);
    }

    /// <summary>Kamerayı bir noktaya kısa süre kaydır (görev 248, 250, 269).</summary>
    private void PeekAt(Vector2 worldPixels, double seconds)
    {
        if (_playerView is null) return;
        _camOffset = worldPixels - _playerView.Position;
        _camHold = seconds;
    }

    private void FocusGroup(int g)
    {
        var ships = Fleet.Members(_sim).Where(s => s.Group == g).ToList();
        if (ships.Count == 0) return;
        var c = new NVec(ships.Average(s => s.Position.X), ships.Average(s => s.Position.Y));
        PeekAt(Units.ToPixels(c), 5);
        Toast(string.Format(Tr("TOAST_FOCUS_GROUP"), g, ships.Count));
    }

    /// <summary>Kamera hedefi: oyuncu + kaydırma; süre bitince yumuşakça geri döner.</summary>
    private Vector2 CamTarget(double delta)
    {
        if (_playerView is null) return Vector2.Zero;
        if (!_panning)
        {
            if (_camHold > 0) _camHold -= delta;
            else _camOffset = _camOffset.Lerp(Vector2.Zero, 1f - Mathf.Exp(-4f * (float)delta));
        }
        return _playerView.Position + _camOffset;
    }

    /// <summary>Fare: orta tuşla kaydırma, mini haritaya sol/sağ tık. İşlendiyse true.</summary>
    private bool HandleRound11Mouse(InputEvent e)
    {
        if (e is InputEventMouseButton { ButtonIndex: MouseButton.Middle } mm)
        {
            _panning = mm.Pressed;
            if (!mm.Pressed) _camHold = 4;
            return true;
        }
        if (e is InputEventMouseMotion mo && _panning)
        {
            _camOffset -= mo.Relative / _camera.Zoom.X;
            if (_camOffset.Length() > 4000) _camOffset = _camOffset.Normalized() * 4000;
            return true;
        }
        if (e is InputEventMouseButton { Pressed: true } mb && mb.ButtonIndex is MouseButton.Left or MouseButton.Right
            && Settings.Minimap && _hud10.MinimapToWorld(mb.Position) is NVec w)
        {
            if (mb.ButtonIndex == MouseButton.Left) PeekAt(Units.ToPixels(w), 4);
            else if (Fleet.Count(_sim) > 0)
            {
                int n = Groups.MoveTo(_sim, w);
                if (n > 0) { Toast(string.Format(Tr("TOAST_MINIMAP_MOVE"), n)); AudioDirector.Ui("ui_click"); }
            }
            return true;
        }
        return false;
    }

    private bool HandleRound11Key(InputEventKey key)
    {
        // Ctrl+1-5 iki kez: grubu seç ve kamerayı ona götür
        if (key.CtrlPressed && !key.ShiftPressed && key.Keycode is >= Key.Key1 and <= Key.Key5)
        {
            int g = (int)(key.Keycode - Key.Key1) + 1;
            double now = Time.GetTicksMsec() / 1000.0;
            bool twice = g == _lastGroupKey && now - _lastGroupTime < 0.4;
            _lastGroupKey = g; _lastGroupTime = now;
            if (twice)
            {
                _sim.Mech.ActiveGroup = g;
                FocusGroup(g);
                return true;
            }
            return false; // tek basış: 7. tur seçimi
        }
        if (Keybinds.Is(key, "research")) { _research.Toggle(_sim, _data.Catalog); return true; }
        if (Keybinds.Is(key, "camera_reset")) { _camOffset = Vector2.Zero; _camHold = 0; return true; }
        // gezgin tüccar: yanındayken T
        if (Keybinds.Is(key, "trade") && Player is { } p && _sim.DockedStation(p) is null && Merchants.Near(_sim, p) is { } m)
        {
            float basePrice = _data.Catalog.Parts.TryGetValue(m.Part, out var def) ? def.Price : 1000;
            var r = Merchants.Buy(_sim, p, basePrice);
            Toast(r == TradeResult.Ok ? string.Format(Tr("TOAST_MERCHANT_BOUGHT"), Tr("PART_" + m.Part.ToUpperInvariant()))
                : string.Format(Tr("TOAST_MERCHANT_COST"), Merchants.PriceOf(_sim, m.Part, basePrice)));
            AudioDirector.Ui(r == TradeResult.Ok ? "ui_confirm" : "ui_error");
            return true;
        }
        return false;
    }

    private void Round11Toasts()
    {
        var m = _sim.Mech;
        if ((Session.Sandbox || _testFight) && !m.ResearchAll) m.ResearchAll = true; // kum havuzu: her şey açık
        if (m.LastProbe is { } pr) { Toast(string.Format(Tr("TOAST_PROBE"), pr), true); m.LastProbe = null; }
        if (m.LastWormhole is { } wh) { Toast(string.Format(Tr("TOAST_WORMHOLE"), wh), true); AudioDirector.Ui("alert"); m.LastWormhole = null; SyncViews(); }
        if (m.LastAutoRetreat) { Toast(Tr("TOAST_AUTO_RETREAT"), true); AudioDirector.Ui("alert"); m.LastAutoRetreat = false; }
        if (m.LastReinforce > 0) { Toast(string.Format(Tr("TOAST_REINFORCE"), m.LastReinforce), true); AudioDirector.Ui("alert"); m.LastReinforce = 0; }
    }

    private string Round11Hud(Ship player)
    {
        var sb = new System.Text.StringBuilder();
        if (Merchants.Near(_sim, player) is { } m && _sim.DockedStation(player) is null)
        {
            float basePrice = _data.Catalog.Parts.TryGetValue(m.Part, out var def) ? def.Price : 1000;
            sb.Append(string.Format(Tr("HUD_MERCHANT"), Tr("PART_" + m.Part.ToUpperInvariant()), Merchants.PriceOf(_sim, m.Part, basePrice), Keybinds.Label("trade"))).Append('\n');
        }
        else if (_sim.Mech.Merchant is { } mm && mm.System == _sim.CurrentSystem.Id && mm.Sold < 2)
            sb.Append(Tr("HUD_MERCHANT_HERE")).Append('\n');
        if (Anomalies.Near(_sim, player) is { Kind: "wormhole" }) sb.Append(string.Format(Tr("HUD_WORMHOLE"), Keybinds.Label("scan"))).Append('\n');
        if (_camOffset.Length() > 40) sb.Append(string.Format(Tr("HUD_CAMERA_OFF"), Keybinds.Label("camera_reset"))).Append('\n');
        return sb.ToString();
    }
}
