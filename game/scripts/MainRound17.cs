using Godot;
using System.Linq;
using Uzay.Sim;
using Uzay.Sim.Flight;
using Uzay.Sim.World;

namespace Uzay.Game;

/// <summary>17-18. tur arayüzü (görev 377-426): armada uyarıları, haritalama ödülleri, doktrin ve dron kipi HUD'u.</summary>
public partial class Main
{
    private void Round17Toasts()
    {
        var m = _sim.Mech;
        if (m.LastArmada is { } la)
        {
            var f = la.Split('|');
            switch (f[0])
            {
                case "warn": Toast(string.Format(Tr("TOAST_ARMADA_WARN"), f[1]), true); AudioDirector.Ui("alert"); break;
                case "engaged": Toast(string.Format(Tr("TOAST_ARMADA_ENGAGED"), f[1]), true); AudioDirector.Ui("alert"); break;
                case "won": Toast(string.Format(Tr("TOAST_ARMADA_WON"), float.Parse(f[1], System.Globalization.CultureInfo.InvariantCulture)), true); AudioDirector.Ui("ui_confirm"); break;
                case "wave2": Toast(string.Format(Tr("TOAST_ARMADA_WAVE2"), f[1]), true); AudioDirector.Ui("alert"); break;
                case "raided": Toast(string.Format(Tr("TOAST_ARMADA_RAIDED"), f[1]), true); break;
            }
            m.LastArmada = null;
        }
        if (m.LastMapMilestone > 0)
        {
            int i = m.LastMapMilestone - 1;
            Toast(string.Format(Tr("TOAST_MAP_MILESTONE"), (int)(Round17.MapMilestones[i] * 100), Round17.MapRewards[i]), true);
            AudioDirector.Ui("ui_confirm");
            m.LastMapMilestone = 0;
        }
        if (m.LastStarType is { } st) { Toast(string.Format(Tr("TOAST_STAR_TYPE"), Tr("CODEX_STAR_" + st.ToUpperInvariant()), Round17.StarTypeResearch)); m.LastStarType = null; }
        if (m.LastEliteCall > 0) { Toast(string.Format(Tr("TOAST_ELITE_CALL"), m.LastEliteCall), true); AudioDirector.Ui("alert"); m.LastEliteCall = 0; }
    }

    private string Round17Hud(Ship player)
    {
        var sb = new System.Text.StringBuilder();
        if (_sim.Mech.Doctrine > 0) sb.Append(string.Format(Tr("HUD_DOCTRINE"), Tr(Round17.DoctrineKeys[_sim.Mech.Doctrine]))).Append('\n');
        if (_sim.Mech.Armada is { } a)
        {
            var sys = _sim.Galaxy[a.System];
            if (a.Engaged)
            {
                int left = a.Ships?.Count(id => _sim.FindShip(id) is { Destroyed: false, Disabled: false }) ?? 0;
                sb.Append(string.Format(Tr("HUD_ARMADA_FIGHT"), left)).Append('\n');
            }
            else sb.Append(string.Format(Tr("HUD_ARMADA"), sys.Name, (int)(a.Timer / 60), (int)(a.Timer % 60))).Append('\n');
        }
        return sb.ToString();
    }
}
