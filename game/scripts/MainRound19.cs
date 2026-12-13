using System.Linq;
using Godot;
using Uzay.Sim;
using Uzay.Sim.Flight;
using Uzay.Sim.World;

namespace Uzay.Game;

/// <summary>19-20. tur arayüzü (görev 427-476): derin uzay işaretçisi (9), ivme ve ikmal HUD'u, armağan bildirimi.</summary>
public partial class Main
{
    private string? BeaconWhy() => Round19.CanBeacon(_sim) switch
    {
        TradeResult.Ok => null,
        TradeResult.Busy => Tr("WHY_BEACON_HERE"),
        TradeResult.NoSpace => string.Format(Tr("WHY_BEACON_MAX"), Round19.BeaconMax),
        TradeResult.NeedsResearch => Tr("WHY_BEACON_SCAN"),
        _ => string.Format(Tr("WHY_BEACON_CREDITS"), Round19.BeaconCost),
    };

    private bool HandleRound19Key(InputEventKey key)
    {
        if (!Keybinds.Is(key, "beacon")) return false;
        var r = Round19.Beacon(_sim);
        if (r == TradeResult.Ok) { Toast(string.Format(Tr("TOAST_BEACON"), _sim.CurrentSystem.Name), true); AudioDirector.Ui("ui_confirm"); }
        else { Toast(BeaconWhy() ?? ""); AudioDirector.Ui("ui_error"); }
        return true;
    }

    private void Round19Toasts()
    {
        var m = _sim.Mech;
        if (m.LastGift is { } g) { Toast(string.Format(Tr("TOAST_GIFT"), Tr("PART_" + g.ToUpperInvariant())), true); AudioDirector.Ui("ui_confirm"); m.LastGift = null; }
    }

    private string Round19Hud(Ship player)
    {
        var sb = new System.Text.StringBuilder();
        if (_sim.Mech.Momentum > 0) sb.Append(string.Format(Tr("HUD_MOMENTUM"), _sim.Mech.Momentum, (Round19.MomentumFactor(_sim) - 1) * 100, _sim.Mech.MomentumTimer)).Append('\n');
        if (_sim.Mech.Beacons.Contains(_sim.CurrentSystem.Id)) sb.Append(Tr("HUD_BEACON_HERE")).Append('\n');
        if (Round19.HasAlive(player, "tractor")) sb.Append(Tr("HUD_TRACTOR")).Append('\n');
        return sb.ToString();
    }
}
