using System.Linq;
using Godot;
using Uzay.Sim.AI;
using Uzay.Sim.Flight;
using Uzay.Sim.World;
using NVec = System.Numerics.Vector2;

namespace Uzay.Game;

/// <summary>7. tur (görev 117-136) arayüz bağları: kontrol grupları, grup emirleri, acil güç, uzak savaşa atlama, HUD, bildirimler.</summary>
public partial class Main
{
    /// <summary>Oyun tuşları; işlendiyse true. Ctrl+1-3 grup seç, Ctrl+Shift+1-3 imlecin yanındaki gemileri gruba ata.</summary>
    private bool HandleRound7Key(InputEventKey key)
    {
        if (key.CtrlPressed && key.Keycode is >= Key.Key1 and <= Key.Key5)
        {
            int g = (int)(key.Keycode - Key.Key1) + 1;
            if (key.ShiftPressed)
            {
                int n = Groups.AssignNear(_sim, g, Units.ToWorld(GetGlobalMousePosition()), 40f);
                Toast(string.Format(Tr("TOAST_GROUP_ASSIGNED"), n, g));
            }
            else
            {
                Groups.Select(_sim, g);
                Toast(_sim.Mech.ActiveGroup == 0 ? Tr("TOAST_GROUP_NONE") : string.Format(Tr("TOAST_GROUP_SELECTED"), g, Groups.Count(_sim, g)));
            }
            AudioDirector.Ui("ui_click");
            return true;
        }
        if (Keybinds.Is(key, "overdrive"))
        {
            bool ok = Overdrive.Fire(_sim);
            Toast(ok ? Tr("TOAST_OVERDRIVE") : string.Format(Tr("TOAST_OVERDRIVE_WAIT"), _sim.Mech.OverdriveCooldown));
            AudioDirector.Ui(ok ? "ui_confirm" : "ui_error");
            return true;
        }
        if (key.ShiftPressed && Keybinds.Is(key, "fleet_retreat"))
        {
            int n = Groups.GateRetreat(_sim);
            if (n > 0) Toast(string.Format(Tr("TOAST_GATE_RETREAT"), n));
            return true;
        }
        // uzak savaş uyarısı varken kapıda değilsen J oraya atlatır
        if (Keybinds.Is(key, "jump") && _sim.Mech.Alert is not null && _sim.PlayerGate() is null)
        {
            if (TaskGroups.JumpIn(_sim)) { Toast(Tr("TOAST_REMOTE_JUMPED"), true); AudioDirector.Ui("alert"); SyncViews(); }
            else Toast(Tr("TOAST_REMOTE_CANT"));
            return true;
        }
        return false;
    }

    /// <summary>Sağ tık: etkin grup varsa grup emri (düşman üstünde saldır, boşlukta git). Döner: emir verildiyse true.</summary>
    private bool GroupOrderUnderMouse()
    {
        if (_sim.Mech.ActiveGroup == 0 || Player is not { } player) return false;
        var mouse = Units.ToWorld(GetGlobalMousePosition());
        var hit = _sim.Ships.Where(s => s.Faction != player.Faction && !s.Destroyed)
            .Select(s => (s, d: NVec.Distance(s.Position, mouse))).Where(t => t.d <= t.s.Design.Radius + 2f)
            .OrderBy(t => t.d).Select(t => t.s).FirstOrDefault();
        int n = hit is not null ? Groups.Attack(_sim, hit) : Groups.MoveTo(_sim, mouse);
        if (n > 0) Toast(string.Format(Tr(hit is not null ? "TOAST_GROUP_ATTACK" : "TOAST_GROUP_MOVE"), _sim.Mech.ActiveGroup, n));
        return true;
    }

    private void Round7Toasts()
    {
        var m = _sim.Mech;
        if (m.LastSurvey is { } sv)
        {
            var f = sv.Split('|');
            Toast(string.Format(Tr("TOAST_PLANET_SURVEY"), Tr("GOOD_" + f[0].ToUpperInvariant()), Tr("RICHNESS_" + f[1])), true);
            AudioDirector.Ui("ui_confirm");
            m.LastSurvey = null;
        }
        if (m.LastRemote is { } rm)
        {
            var f = rm.Split('|');
            string text = f[0] switch
            {
                "alert" => string.Format(Tr("TOAST_REMOTE_ALERT"), f[1], f[2], Keybinds.Label("jump")),
                "won" => string.Format(Tr("TOAST_REMOTE_WON"), f[1], f[2], f[3]),
                "lost" => string.Format(Tr("TOAST_REMOTE_LOST"), f[1], f[2], f[3]),
                _ => string.Format(Tr("TOAST_GROUP_BACK"), f[1]),
            };
            Toast(text, true);
            AudioDirector.Ui(f[0] is "alert" or "lost" ? "alert" : "ui_confirm");
            m.LastRemote = null;
        }
        if (m.LastMorale is { } mo)
        {
            var f = mo.Split('|');
            Toast(string.Format(Tr(f[0] == "1" ? "TOAST_MORALE_LEADER" : "TOAST_MORALE_BREAK"), f[1], f[2]), true);
            AudioDirector.Ui("ui_confirm");
            m.LastMorale = null;
        }
        if (m.LastVeteran is { } vt)
        {
            var f = vt.Split('|');
            Toast(string.Format(Tr("TOAST_VETERAN"), Tr(f[0]), Tr(Veterans.RankKeys[int.Parse(f[1])])), true);
            m.LastVeteran = null;
        }
    }

    private string Round7Hud(Ship player)
    {
        var m = _sim.Mech;
        var sb = new System.Text.StringBuilder();
        sb.Append(Overdrive.On(_sim) ? string.Format(Tr("HUD_OVERDRIVE_ON"), m.OverdriveTimer)
            : Overdrive.Hot(_sim) ? Tr("HUD_OVERDRIVE_HOT")
            : Overdrive.Ready(_sim) ? string.Format(Tr("HUD_OVERDRIVE_READY"), Keybinds.Label("overdrive"))
            : string.Format(Tr("HUD_OVERDRIVE_WAIT"), m.OverdriveCooldown)).Append('\n');
        if (m.ActiveGroup > 0) sb.Append(string.Format(Tr("HUD_GROUP_ACTIVE"), m.ActiveGroup, Groups.Count(_sim, m.ActiveGroup))).Append('\n');
        if (m.InFormation > 0) sb.Append(string.Format(Tr("HUD_IN_FORMATION"), m.InFormation, Tr(FormationBonusKeys[m.Formation]))).Append('\n');
        foreach (var g in m.TaskGroups)
            sb.Append(string.Format(Tr(g.Returning ? "HUD_TASKGROUP_BACK" : g.Travel > 0 ? "HUD_TASKGROUP_TRAVEL" : "HUD_TASKGROUP"),
                g.Id, _sim.Galaxy[g.System].Name, g.Ships.Count, Tr("MISSION_" + g.Mission.ToUpperInvariant()), g.Travel)).Append('\n');
        if (m.Alert is { } a)
            sb.Append(string.Format(Tr("HUD_REMOTE_ALERT"), _sim.Galaxy[a.System].Name, a.Enemies, a.Timer, Keybinds.Label("jump"))).Append('\n');
        if (m.SurveyProgress > 0)
            sb.Append(string.Format(Tr("HUD_SURVEYING"), m.SurveyProgress / (Scanning.HasScanner(player) ? Surveys.Time : Surveys.Time * Scanning.NoScannerFactor) * 100)).Append('\n');
        else if (Surveys.NearPlanet(_sim, player) >= 0) sb.Append(string.Format(Tr("HUD_SURVEY_HINT"), Keybinds.Label("scan"))).Append('\n');
        if (m.PlanetData.Count > 0) sb.Append(string.Format(Tr("HUD_PLANET_DATA"), m.PlanetData.Count)).Append('\n');
        return sb.ToString();
    }

    public static readonly string[] FormationBonusKeys = { "FORMATION_BONUS_WEDGE", "FORMATION_BONUS_LINE", "FORMATION_BONUS_RING", "FORMATION_BONUS_COLUMN", "FORMATION_BONUS_SPREAD", "FORMATION_BONUS_VANGUARD" };

    /// <summary>Kamera: oyuncu gemisinin boyutuna göre ölçek (görev 119).</summary>
    private void Round7Camera()
    {
        if (Player is { } p) _camera.SizeScale = ShipScale.CameraScale(p.Design.Radius);
    }
}
