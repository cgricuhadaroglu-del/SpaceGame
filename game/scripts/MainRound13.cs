using System.Linq;
using Godot;
using Uzay.Sim;
using Uzay.Sim.Flight;
using Uzay.Sim.World;

namespace Uzay.Game;

/// <summary>13-14. tur arayüz: komutan yetenekleri (6/7/8), araştırma sırası ve ilham bildirimleri, seçkin ganimeti.</summary>
public partial class Main
{
    private bool HandleRound13Key(InputEventKey key)
    {
        foreach (var d in Abilities.Defs)
        {
            if (!Keybinds.Is(key, "ability_" + d.Id)) continue;
            var r = Abilities.Use(_sim, d.Id);
            if (r == TradeResult.Ok) { Toast(string.Format(Tr("TOAST_ABILITY"), Tr("ABILITY_" + d.Id.ToUpperInvariant())), true); AudioDirector.Ui("alert"); }
            else
            {
                Toast(r == TradeResult.NeedsResearch ? string.Format(Tr("WHY_ABILITY_TECH"), Tr("TECH_" + d.Tech.ToUpperInvariant()))
                    : string.Format(Tr("WHY_COOLDOWN"), System.MathF.Max(Abilities.CooldownOf(_sim, d.Id), _sim.Mech.AbilityLeft)));
                AudioDirector.Ui("ui_error");
            }
            return true;
        }
        return false;
    }

    /// <summary>Eylem çubuğu nedeni: kilitli ya da beklemede.</summary>
    private string? AbilityWhy(string id)
    {
        var d = Abilities.Defs.First(x => x.Id == id);
        if (!Abilities.Unlocked(_sim, d)) return string.Format(Tr("WHY_ABILITY_TECH"), Tr("TECH_" + d.Tech.ToUpperInvariant()));
        float cd = Abilities.CooldownOf(_sim, id);
        return cd > 0 ? string.Format(Tr("WHY_COOLDOWN"), cd) : null;
    }

    private void Round13Toasts()
    {
        var m = _sim.Mech;
        if (m.LastTech is { } lt)
        {
            var t = Research.Techs.FirstOrDefault(x => x.Id == lt);
            string unlocks = t is null ? "" : string.Join(", ", t.Parts.Select(p => Tr("PART_" + p.ToUpperInvariant())).Concat(t.HullIds.Select(h => Tr("HULL_" + h.ToUpperInvariant()))));
            Toast(string.Format(Tr("TOAST_TECH_LEARNED"), Tr("TECH_" + lt.ToUpperInvariant()), unlocks.Length > 0 ? unlocks : Tr("TECH_" + lt.ToUpperInvariant() + "_DESC")), true);
            AudioDirector.Ui("ui_confirm");
            m.LastTech = null;
        }
        if (m.LastAffordable is { } la) { Toast(string.Format(Tr("TOAST_TECH_READY"), Tr("TECH_" + la.ToUpperInvariant()), Keybinds.Label("research"))); m.LastAffordable = null; }
        if (m.LastEureka is { } le) { Toast(string.Format(Tr("TOAST_EUREKA"), Tr("TECH_" + le.ToUpperInvariant())), true); AudioDirector.Ui("ui_confirm"); m.LastEureka = null; }
        if (m.LastBounty is { } lb)
        {
            var f = lb.Split('|');
            Toast(string.Format(Tr("TOAST_BOUNTY"), Tr("FACTION_" + f[0].ToUpperInvariant()), float.Parse(f[1], System.Globalization.CultureInfo.InvariantCulture)), true);
            AudioDirector.Ui("ui_confirm");
            m.LastBounty = null;
        }
        m.LastShieldBreak = false;
        if (m.LastEliteLoot is { } el) { Toast(string.Format(Tr("TOAST_ELITE_LOOT"), Tr("PART_" + el.ToUpperInvariant())), true); AudioDirector.Ui("ui_confirm"); m.LastEliteLoot = null; }
    }

    private string Round13Hud(Ship player)
    {
        var sb = new System.Text.StringBuilder();
        sb.Append(string.Format(Tr("HUD_ERA"), Research.Era(_sim))).Append(" · ").Append(string.Format(Tr("HUD_RESEARCH_POINTS"), Research.Points(_sim))).Append('\n'); // çağ göstergesi (görev 374)
        if (_sim.Mech.AbilityLeft > 0)
            sb.Append(string.Format(Tr("HUD_ABILITY_ON"), Tr("ABILITY_" + _sim.Mech.AbilityActive.ToUpperInvariant()), _sim.Mech.AbilityLeft)).Append('\n');
        if (player.BurnTimer > 0) sb.Append(Tr("HUD_BURNING")).Append('\n');
        if (player.ShieldBreakTimer > 0) sb.Append(Tr("HUD_SHIELD_BROKEN")).Append('\n');
        // güç açığı (görev 331): oyuncu ve filo
        var shortShips = Fleet.Members(_sim).Where(s => s.PowerRatio < 0.999f).Select(FleetUi.Name).ToList();
        if (player.PowerRatio < 0.999f) shortShips.Insert(0, Tr("ACE_YOU"));
        if (shortShips.Count > 0) sb.Append(string.Format(Tr("HUD_POWER_SHORT"), string.Join(", ", shortShips.Take(4)) + (shortShips.Count > 4 ? "…" : ""))).Append('\n');
        if (_sim.Mech.Painting && _sim.Battle is not null) sb.Append(Tr("HUD_PAINTING")).Append('\n');
        if (_sim.Mech.PirateCounter is 0 or 1 && _sim.Battle is not null) sb.Append(Tr("HUD_PIRATE_COUNTER_" + _sim.Mech.PirateCounter)).Append('\n');
        if (player.Suppression > 0.5f) sb.Append(Tr("HUD_SUPPRESSED")).Append('\n');
        int elites = _sim.Ships.Count(s => s.Elite && !s.Destroyed && s.Faction == 1);
        if (elites > 0) sb.Append(string.Format(Tr("HUD_ELITES"), elites)).Append('\n');
        if (_sim.Mech.ResearchQueue.Count > 0 && Research.Techs.FirstOrDefault(t => t.Id == _sim.Mech.ResearchQueue[0]) is { } q)
            sb.Append(string.Format(Tr("HUD_RESEARCH_NEXT"), Tr("TECH_" + q.Id.ToUpperInvariant()), Research.Points(_sim), ResearchQueue.Cost(_sim, q))).Append('\n');
        return sb.ToString();
    }
}
