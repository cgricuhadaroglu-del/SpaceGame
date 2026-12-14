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
        if (m.LastFuel is { } lf) { Toast(string.Format(Tr("TOAST_NO_FUEL"), lf.Split('|')[1]), true); AudioDirector.Ui("ui_error"); m.LastFuel = null; }
        if (m.LastBattleEvent is { } be) { var bf = be.Split('|'); Toast(string.Format(Tr(bf[0] == "allies" ? "TOAST_BATTLE_ALLIES" : "TOAST_BATTLE_ENEMIES"), bf[1]), true); AudioDirector.Ui("alert"); m.LastBattleEvent = null; }
        if (m.LastAutoRule is { } ar)
        {
            var af = ar.Split('|');
            Toast(af[0] switch
            {
                "sell" => string.Format(Tr("TOAST_RULE_SELL"), Tr("GOOD_" + af[1].ToUpperInvariant())),
                "repair" => string.Format(Tr("TOAST_RULE_REPAIR"), af[1]),
                _ => string.Format(Tr("TOAST_RULE_FUEL"), af[1]),
            });
            m.LastAutoRule = null;
        }
        if (m.LastCommand is { } lc) { Toast(string.Format(Tr("TOAST_COMMAND_TAKEOVER"), lc), true); AudioDirector.Ui("alert"); m.LastCommand = null; }
        if (m.LastEliteCall > 0) { Toast(string.Format(Tr("TOAST_ELITE_CALL"), m.LastEliteCall), true); AudioDirector.Ui("alert"); m.LastEliteCall = 0; }
    }

    private string Round17Hud(Ship player)
    {
        var sb = new System.Text.StringBuilder();
        if (_sim.Mech.Doctrine > 0) sb.Append(string.Format(Tr("HUD_DOCTRINE"), Tr(Round17.DoctrineKeys[_sim.Mech.Doctrine]))).Append('\n');
        if (_sim.Mech.PendingReports.Count > 0) sb.Append(string.Format(Tr("HUD_REPORTS_PENDING"), _sim.Mech.PendingReports.Count)).Append('\n');
        if (_sim.Mech.Skimming) sb.Append(string.Format(Tr("HUD_FUEL_SKIM"), Fuel.Have(_sim))).Append('\n');
        if (_sim.Mech.Armada is { } a)
        {
            var sys = _sim.Galaxy[a.System];
            if (a.Engaged)
            {
                int left = a.Ships?.Count(id => _sim.FindShip(id) is { Destroyed: false, Disabled: false }) ?? 0;
                if (_sim.Mech.Big is { } big)
                {
                    // büyük savaş okunurluğu: iki tarafın sahadaki gemi sayısı ve dalga
                    var (fr, fo) = Uzay.Sim.World.BigBattle.Sides(_sim);
                    sb.Append(string.Format(Tr("HUD_BIGBATTLE"), fr, fo, System.Math.Min(big.Wave, Uzay.Sim.World.BigBattle.Waves(big.Era).Length), Uzay.Sim.World.BigBattle.Waves(big.Era).Length)).Append('\n');
                }
                else sb.Append(string.Format(Tr("HUD_ARMADA_FIGHT"), left)).Append('\n');
            }
            else sb.Append(string.Format(Tr("HUD_ARMADA"), sys.Name, (int)(a.Timer / 60), (int)(a.Timer % 60))).Append('\n');
        }
        // F3 (hata ayıklama çizgileri) açıkken başarım satırı: FPS, gemi, görünen, simülasyon ms
        if (ShipView.ShowDebug)
            sb.Append(string.Format(Tr("HUD_PERF"), Engine.GetFramesPerSecond(), _sim.Ships.Count, _views.Values.Count(v => v.Visible), _lastSimMs)).Append('\n');
        return sb.ToString();
    }
}
