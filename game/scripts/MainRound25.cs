using System.Linq;
using Godot;
using Uzay.Sim;
using Uzay.Sim.Flight;
using Uzay.Sim.World;

namespace Uzay.Game;

/// <summary>25-26. tur arayüzü (görev 577-626): imparatorluk paneli (0), üs/koloni bildirimleri, cumhuriyet töreni.</summary>
public partial class Main
{
    private EmpirePanel _empire = null!;

    private void SetupRound25()
    {
        _empire = new EmpirePanel();
        AddChild(_empire);
    }

    private bool HandleRound25Key(InputEventKey key)
    {
        if (_empire.IsOpen && (key.Keycode == Key.Escape || Keybinds.Is(key, "empire"))) { _empire.Close(); return true; }
        if (_empire.Typing) return true;
        // aşırı yük (Cosmoteer C4): Ctrl+Y oyuncu ve filo
        if (key.CtrlPressed && Keybinds.Is(key, "overdrive"))
        {
            bool on = Heat.ToggleOverload(_sim);
            Toast(Tr(on ? "TOAST_OVERLOAD_ON" : "TOAST_OVERLOAD_OFF"), on);
            AudioDirector.Ui(on ? "ui_confirm" : "ui_click");
            return true;
        }
        if (!Keybinds.Is(key, "empire")) return false;
        _empire.Toggle(_sim);
        return true;
    }

    private void Round25Toasts()
    {
        var m = _sim.Mech;
        if (m.LastCeremony)
        {
            m.LastCeremony = false;
            Toast(string.Format(Tr("TOAST_REPUBLIC_FOUNDED"), m.OwnRepublic), true);
            AudioDirector.Ui("fanfare");
            _empire.Toggle(_sim, "republic");
        }
        if (m.LastSite is { } s)
        {
            m.LastSite = null;
            var a = s.Split('|', 2);
            string arg = a.Length > 1 ? a[1] : "";
            if (a[0] == "ally_broken") arg = Tr("FACTION_" + arg.ToUpperInvariant());
            bool good = a[0] is "saved" or "held";
            Toast(string.Format(Tr("TOAST_SITE_" + a[0].ToUpperInvariant()), arg), good || a[0] == "alert");
            AudioDirector.Ui(good ? "ui_confirm" : "ui_error");
            if (a[0] == "alert" && Round27.AutoRoute(_sim) && _sim.Mech.SiteAlert is { } al)
                Toast(string.Format(Tr("TOAST_ROUTE_TO_ALERT"), _sim.Galaxy[al.System].Name), false);
        }
    }

    private string Round25Hud(Ship player)
    {
        var sb = new System.Text.StringBuilder();
        var m = _sim.Mech;
        if (m.SiteAlert is { } a) sb.Append(string.Format(Tr("HUD_SITE_ALERT"), _sim.Galaxy[a.System].Name, a.Timer)).Append('\n');
        if (m.Choice is not null) sb.Append(string.Format(Tr("HUD_CHOICE"), Keybinds.Label("empire"))).Append('\n');
        if (m.Bases.Count + m.Colonies.Count > 0) sb.Append(string.Format(Tr("HUD_NETWORK"), m.Bases.Count, m.Colonies.Count, m.LastNetwork, Keybinds.Label("empire"))).Append('\n');
        if (player.Heat > 0.5f || player.Overload)
            sb.Append(string.Format(Tr(player.Overheated ? "HUD_HEAT_OVER" : "HUD_HEAT"), Heat.Fraction(player) * 100, player.Overload ? Tr("HUD_OVERLOAD") : "")).Append('\n');
        if (_sim.Mech.Licenses.Count > 0) sb.Append(string.Format(Tr("HUD_ROYALTY"), DesignOrders.DailyRoyalty(_sim))).Append('\n');
        if (Round25.Near(_sim, player) is { } b && (b.Modules.Contains("shipyard") || b.Modules.Contains("depot"))) sb.Append(Tr("HUD_BASE_SERVICE")).Append('\n');
        return sb.ToString();
    }
}
