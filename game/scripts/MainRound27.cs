using System.Linq;
using Godot;
using Uzay.Sim;
using Uzay.Sim.Flight;
using Uzay.Sim.World;

namespace Uzay.Game;

/// <summary>27-30. tur arayüzü (görev 627-726): mürettebat lojistiği, yangın/yırtılma bildirimleri ve HUD satırları.</summary>
public partial class Main
{
    private float _crewToastCd;
    private QuestTracker _quests = null!;

    private void SetupRound27()
    {
        _quests = new QuestTracker();
        AddChild(_quests);
        SetupCheats();
    }

    private bool HandleRound27Key(InputEventKey key)
    {
        if (_cheats.Visible) return HandleCheatKey(key);
        if (Keybinds.Is(key, "quests")) { _quests.Toggle(); return true; }
        if (Keybinds.Is(key, "cheats")) { OpenCheats(); return true; }
        return false;
    }

    private void Round27Toasts()
    {
        _crewToastCd -= (float)GetProcessDeltaTime();
        _quests.Bind(_sim);
        if (_sim.Mech.LastRelic is { } relic)
        {
            _sim.Mech.LastRelic = null;
            Toast(string.Format(Tr("TOAST_RELIC"), PartNames.Name(relic)), true);
            AudioDirector.Ui("fanfare");
        }
        if (_sim.PlayerShip is not { } p) return;
        if (p.FireStarted)
        {
            p.FireStarted = false;
            if (_crewToastCd <= 0) { Toast(Tr("TOAST_FIRE"), false); AudioDirector.Ui("ui_error"); _crewToastCd = 4f; }
        }
        if (p.BreachOpened)
        {
            p.BreachOpened = false;
            if (_crewToastCd <= 0) { Toast(Tr("TOAST_BREACH"), false); _crewToastCd = 4f; }
        }
        // filodaki diğer gemilerin bayraklarını sessizce temizle
        foreach (var s in _sim.Ships)
            if (s != p) { s.FireStarted = false; s.BreachOpened = false; }
    }

    private string Round27Hud(Ship player)
    {
        var sb = new System.Text.StringBuilder();
        if (_sim.Mech.Cheated) sb.Append(Tr("HUD_CHEATED")).Append(_sim.Mech.God ? "  " + Tr("CHEAT_Q_GOD") : "").Append('\n');
        int fires = DamageControl.Fires(player), breaches = DamageControl.Breaches(player);
        if (fires + breaches > 0) sb.Append(string.Format(Tr("HUD_DAMAGE_CONTROL"), fires, breaches)).Append('\n');
        if (player.CrewLog is { } c)
        {
            int starved = 0;
            for (int i = 0; i < c.Buffer.Length; i++)
                if (Logistics.IsSupplied(player.Design.Parts[i].Def) && player.IsPartAlive(i) && c.Buffer[i] < 1f) starved++;
            if (starved > 0) sb.Append(string.Format(Tr("HUD_CREW_STARVED"), starved)).Append('\n');
        }
        return sb.ToString();
    }
}
