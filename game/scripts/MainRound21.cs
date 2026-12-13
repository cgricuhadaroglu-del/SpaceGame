using System.Linq;
using Godot;
using Uzay.Sim;
using Uzay.Sim.Flight;
using Uzay.Sim.World;

namespace Uzay.Game;

/// <summary>21-24. tur arayüzü (görev 477-576): yıldız etkisi, komuta menzili, savaş ağası, keşif grubu bildirimleri.</summary>
public partial class Main
{
    private void Round21Toasts()
    {
        var m = _sim.Mech;
        if (m.LastWarlord) { Toast(Tr("TOAST_WARLORD_DOWN"), true); AudioDirector.Ui("ui_confirm"); m.LastWarlord = false; }
        if (m.LastGroupScan is { } gs) { Toast(string.Format(Tr("TOAST_GROUP_SCAN"), gs)); m.LastGroupScan = null; }
    }

    private string Round21Hud(Ship player)
    {
        var sb = new System.Text.StringBuilder();
        if (Round21.StarEffectKey(_sim) is { } sk) sb.Append(Tr(sk)).Append('\n');
        int outCmd = Round21.OutOfCommand(_sim);
        if (outCmd > 0 && _sim.Battle is not null) sb.Append(string.Format(Tr("HUD_OUT_OF_COMMAND"), outCmd)).Append('\n');
        int warlords = _sim.Ships.Count(s => s.EliteTrait == 4 && !s.Destroyed && s.Faction == 1);
        if (warlords > 0) sb.Append(string.Format(Tr("HUD_WARLORDS"), warlords)).Append('\n');
        return sb.ToString();
    }
}
