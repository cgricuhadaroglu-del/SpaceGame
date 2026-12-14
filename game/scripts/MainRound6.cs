using System.Linq;
using Godot;
using Uzay.Sim.AI;
using Uzay.Sim.Flight;
using Uzay.Sim.World;
using NVec = System.Numerics.Vector2;

namespace Uzay.Game;

/// <summary>6. tur (görev 93-116) arayüz bağları: tuşlar, HUD satırları, bildirimler.</summary>
public partial class Main
{
    private CaptainPanel _captain = null!;
    private BattleOverlay _overlay = null!;

    private void SetupRound6()
    {
        _captain = new CaptainPanel();
        AddChild(_captain);
        _overlay = new BattleOverlay();
        AddChild(_overlay);
    }

    /// <summary>Oyun tuşları; işlendiyse true.</summary>
    private bool HandleRound6Key(InputEventKey key)
    {
        if (Keybinds.Is(key, "power"))
        {
            Power.Cycle(_sim);
            Toast(string.Format(Tr("TOAST_POWER"), Tr(Power.Keys[_sim.Mech.PowerMode])));
            AudioDirector.Ui("ui_click");
            return true;
        }
        if (Keybinds.Is(key, "repair_kit"))
        {
            var r = FieldRepair.Use(_sim);
            Toast(r == TradeResult.Ok ? Tr("TOAST_KIT_USED") : r == TradeResult.NotEnoughCargo ? Tr("TOAST_KIT_NONE") : Tr("TOAST_KIT_NOT_NEEDED"));
            AudioDirector.Ui(r == TradeResult.Ok ? "ui_confirm" : "ui_error");
            return true;
        }
        if (Keybinds.Is(key, "ping"))
        {
            int n = Signals.Ping(_sim);
            Toast(n < 0 ? string.Format(Tr("TOAST_PING_WAIT"), _sim.Mech.PingCooldown) : n == 0 ? Tr("TOAST_PING_NONE") : string.Format(Tr("TOAST_PING_FOUND"), n));
            AudioDirector.Ui(n > 0 ? "ui_confirm" : "ui_click");
            return true;
        }
        if (Keybinds.Is(key, "fleet_focus"))
        {
            _sim.Mech.FocusFire = !_sim.Mech.FocusFire;
            Toast(Tr(_sim.Mech.FocusFire ? "TOAST_FOCUS_ON" : "TOAST_FOCUS_OFF"));
            return true;
        }
        if (Keybinds.Is(key, "ransom"))
        {
            if (Player is { } p && Prize.Nearby(_sim, p) is { Surrendered: true } prize)
            {
                float v = Prize.RansomValue(prize) * _sim.Difficulty.Income;
                if (Prize.TakeRansom(_sim, p, prize) == TradeResult.Ok) { Toast(string.Format(Tr("TOAST_RANSOM"), v)); AudioDirector.Ui("ui_confirm"); }
            }
            return true;
        }
        if (Keybinds.Is(key, "captain")) { _captain.Toggle(_sim); return true; }
        return false;
    }

    /// <summary>Kural tarafının bildirimleri (her kare).</summary>
    private void Round6Toasts()
    {
        var m = _sim.Mech;
        if (m.NewCaptainLevel is int lvl)
        {
            Toast(string.Format(Tr("TOAST_CAPTAIN_LEVEL"), lvl), true);
            AudioDirector.Ui("ui_confirm");
            m.NewCaptainLevel = null;
        }
        if (m.LastPromotion is { } who)
        {
            var o = _sim.Officers.FirstOrDefault(x => x.Name == who);
            if (o is not null) Toast(string.Format(Tr("TOAST_PROMOTION"), who, Tr(Officers.RoleKey(o.Role)), o.Level), true);
            m.LastPromotion = null;
        }
        if (m.LastScoutReport is { } rep)
        {
            var f = rep.Split('|');
            Toast(f[0] == "lost" ? string.Format(Tr("TOAST_SCOUT_LOST"), f[1])
                : string.Format(Tr("TOAST_SCOUT_REPORT"), f[1], Tr("MAP_DANGER_" + f[2]), f[3], f[4] == "1" ? Tr("SCOUT_NEST") : "", f[5] == "1" ? Tr("SCOUT_ANCIENT") : ""), true);
            AudioDirector.Ui(f[0] == "lost" ? "alert" : "ui_confirm");
            m.LastScoutReport = null;
        }
        if (m.LastSignal is { } sig)
        {
            var f = sig.Split('|');
            string detail = f[0] == "cache" ? Tr("GOOD_" + f[1].ToUpperInvariant())
                : f[0] == "derelict" ? (f[1] == "scrap" ? Tr("SIGNAL_SCRAP") : Tr(f[1]))
                : f[0] == "survivors" ? Tr("FACTION_" + f[1].ToUpperInvariant()) : f[1];
            Toast(string.Format(Tr("TOAST_SIGNAL_" + f[0].ToUpperInvariant()), detail), true);
            AudioDirector.Ui(f[0] == "ambush" ? "alert" : "ui_confirm");
            m.LastSignal = null;
        }
        if (m.LastWarband is { } wb)
        {
            var f = wb.Split('|');
            Toast(string.Format(Tr(f[1] == "1" ? "TOAST_WARBAND_PATROL" : "TOAST_WARBAND"), f[0]), true);
            AudioDirector.Ui("alert");
            m.LastWarband = null;
        }
        if (_sim.LastEscortResult is { } er)
        {
            Toast(er.Ok ? string.Format(Tr("TOAST_ESCORT_OK"), er.Reward) : Tr("TOAST_ESCORT_FAILED"), true);
            AudioDirector.Ui(er.Ok ? "ui_confirm" : "ui_error");
            _sim.LastEscortResult = null;
        }
    }

    /// <summary>HUD'a eklenen satırlar.</summary>
    private string Round6Hud(Ship player)
    {
        var m = _sim.Mech;
        var sb = new System.Text.StringBuilder();
        sb.Append(string.Format(Tr("HUD_POWER"), Tr(Power.Keys[m.PowerMode]), Keybinds.Label("power"))).Append('\n');
        sb.Append(string.Format(Tr("HUD_CAPTAIN"), Captain.Level(_sim), Keybinds.Label("captain")));
        float kits = player.CargoOf(FieldRepair.Good);
        if (kits > 0 || m.RepairKitTimer > 0) sb.Append("   ").Append(m.RepairKitTimer > 0 ? Tr("HUD_KIT_ACTIVE") : string.Format(Tr("HUD_KITS"), kits, Keybinds.Label("repair_kit")));
        sb.Append('\n');
        if (m.Prisoners > 0) sb.Append(string.Format(Tr("HUD_PRISONERS"), m.Prisoners)).Append('\n');
        if (Fleet.Count(_sim) > 0 || m.Scouts.Count > 0)
            sb.Append(string.Format(Tr("HUD_FLEET_LINE"), Fleet.Used(_sim), Fleet.Cap(_sim), Tr(m.FocusFire ? "HUD_FOCUS_ON" : "HUD_FOCUS_OFF"), Keybinds.Label("fleet_focus"), Tr(FormationKeys[m.Formation])))
              .Append(m.Scouts.Count > 0 ? "  " + string.Format(Tr("HUD_SCOUTS"), m.Scouts.Count, m.Scouts.Min(s => s.Timer)) : "").Append('\n');
        int sigs = Signals.Visible(_sim).Count();
        if (m.Resolving is not null) sb.Append(string.Format(Tr("HUD_SIGNAL_RESOLVING"), m.SignalProgress * 100)).Append('\n');
        else if (sigs > 0) sb.Append(string.Format(Tr("HUD_SIGNALS"), sigs)).Append('\n');
        if (m.PingCooldown > 0) sb.Append(string.Format(Tr("HUD_PING_WAIT"), m.PingCooldown)).Append('\n');
        if (Prize.Nearby(_sim, player) is { Surrendered: true } sp)
            sb.Append(string.Format(Tr("HUD_SURRENDER"), Keybinds.Label("ransom"), Prize.RansomValue(sp) * _sim.Difficulty.Income)).Append('\n');
        if (_sim.Battle is not null)
        {
            int allies = _sim.Ships.Count(s => s.Faction == 0 && !s.Destroyed && s.Ai is AiKind.None or AiKind.Wingman or AiKind.Patrol);
            int foes = _sim.Ships.Count(s => s.Faction != 0 && !s.Destroyed && !s.Disabled && s.Ai is AiKind.Pirate);
            sb.Append(string.Format(Tr("HUD_BATTLE_FORCES"), allies, foes)).Append('\n');
        }
        int patrols = _sim.Ships.Count(s => s.Ai == AiKind.Patrol);
        if (patrols > 0) sb.Append(string.Format(Tr("HUD_PATROL"), patrols)).Append('\n');
        foreach (var c in _sim.Contracts.Where(c => c.IsEscort))
            if (_sim.FindShip(c.EscortShip) is { } cv) sb.Append(string.Format(Tr("HUD_ESCORT"), cv.HullHp / cv.HullMax * 100)).Append('\n');
        return sb.ToString();
    }

    public static readonly string[] FormationKeys = { "FORMATION_WEDGE", "FORMATION_LINE", "FORMATION_RING", "FORMATION_COLUMN", "FORMATION_SPREAD", "FORMATION_VANGUARD" };
}
