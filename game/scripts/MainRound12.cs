using System.Linq;
using Godot;
using Uzay.Sim;
using Uzay.Sim.Flight;
using Uzay.Sim.World;
using NVec = System.Numerics.Vector2;

namespace Uzay.Game;

/// <summary>12. tur arayüz: benzersiz olay bildirimleri ve HUD satırları (kullanıcı 13.12 11:42Z).</summary>
public partial class Main
{
    private void Round12Toasts()
    {
        var m = _sim.Mech;
        if (m.LastAce is { } ace) { Toast(string.Format(Tr("TOAST_ACE"), ace.Length == 0 ? Tr("ACE_YOU") : Tr(ace)), true); AudioDirector.Ui("ui_confirm"); m.LastAce = null; }
        if (m.LastWreckSalvage is { } ws)
        {
            var f = ws.Split('|');
            Toast(string.Format(Tr("TOAST_WRECK_SALVAGE"), Tr(f[0]), f[1], f.Length > 2 && f[2].Length > 0 ? "+ " + Tr("PART_" + f[2].ToUpperInvariant()) : ""), true);
            AudioDirector.Ui("ui_confirm");
            m.LastWreckSalvage = null;
        }
        if (m.LastRanked > 0) { Toast(string.Format(Tr("TOAST_RANKED"), m.LastRanked)); m.LastRanked = 0; }
        if (m.LastUnique is { } lu)
        {
            var f = lu.Split('|');
            string name = f.Length > 1 ? Tr("UNIQUE_" + f[1].ToUpperInvariant()) : "";
            switch (f[0])
            {
                case "found": Toast(string.Format(Tr("TOAST_UNIQUE_FOUND"), name), true); AudioDirector.Ui("alert"); break;
                case "step": Toast(string.Format(Tr("TOAST_UNIQUE_STEP"), name), true); AudioDirector.Ui("ui_confirm"); break;
                case "trail": Toast(string.Format(Tr("TOAST_UNIQUE_TRAIL"), name, f.Length > 2 ? f[2] : ""), true); AudioDirector.Ui("ui_confirm"); break;
                case "guards": Toast(string.Format(Tr("TOAST_UNIQUE_GUARDS"), name), true); AudioDirector.Ui("alert"); break;
                case "done":
                {
                    var def = Uniques.Def(f[1]);
                    string reward = string.Join(", ", new[]
                    {
                        def.Part is { } p ? Tr("PART_" + p.ToUpperInvariant()) : null,
                        def.Title is { } t ? Tr("TITLE_" + t.ToUpperInvariant()) : null,
                        def.Credits > 0 ? $"{def.Credits:0}¢" : null,
                        def.Research > 0 ? string.Format(Tr("REWARD_RESEARCH"), def.Research) : null,
                    }.Where(x => x is not null));
                    Toast(string.Format(Tr("TOAST_UNIQUE_DONE"), name, reward), true);
                    AudioDirector.Ui("ui_confirm");
                    break;
                }
            }
            m.LastUnique = null;
        }
    }

    private string Round12Hud(Ship player)
    {
        var sb = new System.Text.StringBuilder();
        foreach (var u in Uniques.Here(_sim))
        {
            var step = Uniques.StepOf(u);
            if (step is null) continue;
            string name = Tr("UNIQUE_" + u.Id.ToUpperInvariant());
            float d = NVec.Distance(new NVec(u.X, u.Y), player.Position);
            string hint = step.Kind switch
            {
                "scan" when _sim.Mech.UniqueProgress > 0 && d < Uniques.Reach + player.Design.Radius => string.Format(Tr("HUD_UNIQUE_SCANNING"), _sim.Mech.UniqueProgress / step.Time * 100),
                "scan" => string.Format(Tr("HUD_UNIQUE_SCAN"), Keybinds.Label("scan")),
                "deliver" => string.Format(Tr("HUD_UNIQUE_DELIVER"), step.Amount, Tr("GOOD_" + step.Good.ToUpperInvariant()), player.CargoOf(step.Good)),
                "fight" => _sim.Mech.UniqueGuards.Count > 0 ? string.Format(Tr("HUD_UNIQUE_FIGHT_ON"), _sim.Mech.UniqueGuards.Count(id => _sim.FindShip(id) is { Destroyed: false, Disabled: false })) : Tr("HUD_UNIQUE_FIGHT"),
                _ => "",
            };
            sb.Append(string.Format(Tr("HUD_UNIQUE"), name, u.Step + 1, Uniques.Def(u.Id).Steps.Length, hint, d)).Append('\n');
        }
        // başka sistemdeki iz (bilinen, bitmemiş, travel sonrası)
        foreach (var u in _sim.Mech.Uniques.Where(x => x.Known && !x.Done && x.System != _sim.CurrentSystem.Id).Take(2))
            sb.Append(string.Format(Tr("HUD_UNIQUE_ELSEWHERE"), Tr("UNIQUE_" + u.Id.ToUpperInvariant()), _sim.Galaxy[u.System].Name)).Append('\n');
        return sb.ToString();
    }
}
