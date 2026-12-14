using System.Text.Json.Serialization;
using Uzay.Sim.AI;

namespace Uzay.Sim.World;

/// <summary>
/// Komuta zinciri (14.12, MVP boşluk raporu madde 4; karar Q465 büyük filoda subay komuta zinciri, Q466 yedek komutan).
/// Filo komutanının altında en çok <see cref="MaxDeputies"/> grup komutanı (yardımcı) görev yapar.
/// Yardımcı i, kontrol grubu i+1'i yönetir: o gruptaki gemilere ek hasar/kalkan verir ve filo sınırına puan ekler.
/// Komutan kaybolursa (amiral gemisi düştü, subay kurtarma işaretinde kaldı ya da görevden alındı) en yüksek seviyeli yardımcı yerine geçer.
///
/// Kullanıcı (14.12 02:44Z): "Yalnız 200 gemiye ulaşmak çok zor olmalı". Motor 200+ gemiyi kaldırır, ama oyuncu filosu
/// komuta puanıyla ve gemi sayısıyla artan (doğrusal üstü) bakımla sıkı tutulur; bkz. <see cref="UpkeepScale"/>.
/// </summary>
public static class Command
{
    public const int MaxDeputies = 4;
    /// <summary>Yardımcının grubuna verdiği bonus, komutan bonusunun bu oranı.</summary>
    public const float DeputyShare = 0.5f;
    /// <summary>Kendi cumhuriyeti kurulduysa ek komuta puanı (karar Q480: amiral aşaması).</summary>
    public const int RepublicPoints = 16;
    /// <summary>Tersanesi olan hazır her üs için ek komuta puanı.</summary>
    public const int YardBasePoints = 4;
    /// <summary>Bakım bu gemi sayısından sonra artmaya başlar; her <see cref="UpkeepStep"/> gemide bir kat daha.</summary>
    public const int UpkeepFree = 30;
    public const float UpkeepStep = 60f;

    public static int DeputyPoints(int level) => 2 + Math.Clamp(level, 1, 3);

    /// <summary>Komuta zincirinden gelen ek puan: yardımcılar + cumhuriyet + tersaneli üsler.</summary>
    public static int ExtraPoints(Simulation sim) =>
        sim.Mech.Deputies.Sum(d => DeputyPoints(d.Level))
        + (sim.Mech.OwnRepublic is not null ? RepublicPoints : 0)
        + YardBasePoints * sim.Mech.Bases.Count(b => Round25.Ready(sim, b) && b.Modules.Contains("shipyard"));

    /// <summary>Filo büyüdükçe gemi başı bakım çarpanı: 30 gemiye kadar 1, sonra her 60 gemide +1 (90 gemide 2; 200 gemide 3,8).</summary>
    public static float UpkeepScale(int ships) => 1f + MathF.Max(0, ships - UpkeepFree) / UpkeepStep;

    /// <summary>Komutan rolündeki aday işe alındığında: komutan yoksa komutan olur; varsa yardımcı olur
    /// (daha yüksek seviyeliyse komutanla yer değiştirir). Yardımcı yeri doluysa en düşük seviyeli yardımcı istasyonda kalır.</summary>
    public static void HireCommander(Simulation sim, Officer o)
    {
        var cur = Officers.Get(sim, OfficerRole.Commander);
        if (cur is null) { sim.Officers.Add(o); return; }
        var deputy = o;
        if (o.Level > cur.Level) { sim.Officers.Remove(cur); sim.Officers.Add(o); deputy = cur; }
        var list = sim.Mech.Deputies;
        if (list.Count >= MaxDeputies)
        {
            var low = list.OrderBy(d => d.Level).First();
            if (low.Level > deputy.Level) return; // yeni gelen en zayıf: istasyonda kalır
            list.Remove(low);
        }
        list.Add(deputy);
    }

    /// <summary>Yardımcıyı görevden al (sıra numarası).</summary>
    public static TradeResult Dismiss(Simulation sim, Flight.Ship player, int index)
    {
        if (sim.DockedStation(player) is null) return TradeResult.NotDocked;
        if (index < 0 || index >= sim.Mech.Deputies.Count) return TradeResult.NotEnoughStock;
        sim.Mech.Deputies.RemoveAt(index);
        return TradeResult.Ok;
    }

    /// <summary>Komutan yoksa en yüksek seviyeli yardımcı komutayı devralır (Q466). Her adım çağrılır; ucuz.</summary>
    public static void Step(Simulation sim)
    {
        var list = sim.Mech.Deputies;
        if (list.Count == 0 || Officers.Get(sim, OfficerRole.Commander) is not null) return;
        var best = list.OrderByDescending(d => d.Level).First();
        list.Remove(best);
        sim.Officers.Add(best);
        sim.Mech.LastCommand = best.Name;
        Career.Add(sim, "commander_takeover");
    }

    /// <summary>Grubu yöneten yardımcı (grup 1..MaxDeputies).</summary>
    public static Officer? DeputyOf(Simulation sim, int group) =>
        group >= 1 && group <= sim.Mech.Deputies.Count ? sim.Mech.Deputies[group - 1] : null;

    /// <summary>Officers.Apply sonrası: yardımcısı olan gruptaki filo gemilerine ek çarpan (çarpma, Apply her adım sıfırladığı için güvenli).</summary>
    public static void Apply(Simulation sim)
    {
        if (sim.Mech.Deputies.Count == 0) return;
        foreach (var s in sim.Ships)
        {
            if (s.Ai != AiKind.Wingman || s.Destroyed || DeputyOf(sim, s.Group) is not { } d) continue;
            float k = 1f + DeputyShare * Officers.Bonus(d);
            s.DamageBonus *= k; s.ShieldBonus *= k;
        }
    }
}
