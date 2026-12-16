using System.Numerics;
using Uzay.Sim.Data;

namespace Uzay.Sim.World;

/// <summary>Taramanın sonucu (arayüz bildirimi için).</summary>
public sealed record ScanResult(string System, bool CacheFound, int Revealed, int Data);

/// <summary>
/// Sistem taraması (karar 364: modül + süre, mini oyun yok). Yavaşken (hız &lt; 3) tarama tuşu basılı tutulunca
/// tarar: tarayıcı parçası varsa ScanTime, yoksa köprü algılayıcısıyla üç katı sürede (varsayım). Her sistem bir kez taranır. Sonuç: bir tarama verisi (istasyonda
/// satılır), 2 kapı ötesine kadar sistemler haritada belirir, sisteme göre belirlenimci olarak saklı bir kargo zulası
/// (enkaz) bulunabilir.
/// </summary>
public static class Scanning
{
    public const float ScanTime = 8f;
    public const float NoScannerFactor = 3f;
    public const float MaxSpeed = 3f;
    public const float DataPrice = 120f;
    public const float CacheChance = 0.6f;

    public static bool HasScanner(Flight.Ship s) =>
        s.Design.Parts.Select((p, i) => (p, i)).Any(x => x.p.Def.Category == PartCategory.Scanner && s.IsPartAlive(x.i));

    public static bool CanScan(Simulation sim, Flight.Ship p) =>
        !sim.CurrentSystem.Scanned && p.Velocity.Length() < MaxSpeed;

    public static float TimeFor(Flight.Ship p) => HasScanner(p) ? ScanTime : ScanTime * NoScannerFactor;

    public static void Step(Simulation sim, float dt)
    {
        if (sim.PlayerShip is not { } p) return;
        if (Anomalies.Step(sim, dt)) { sim.ScanProgress = 0; return; } // anomali (görev 149)
        if (Exploration10.StepRescue(sim, dt)) { sim.ScanProgress = 0; return; } // kayıp koloni gemisi (görev 216)
        if (Derelicts.Step(sim, dt)) { sim.ScanProgress = 0; return; } // dev gemi enkazı (görev 177)
        if (Surveys.Step(sim, dt)) { sim.ScanProgress = 0; return; } // gezegen yanında: gezegen taraması (görev 127)
        if (!p.Control.Scan || !CanScan(sim, p)) { sim.ScanProgress = 0; return; }
        sim.ScanProgress += dt * p.CrewFactor * BridgeOrders.Visibility(sim,p)*(1+.10f*sim.Mech.CommandSkills[0]);
        if (sim.ScanProgress >= TimeFor(p) * Roster.NavFactor(sim)) Complete(sim);
    }

    public static ScanResult Complete(Simulation sim)
    {
        var sys = sim.CurrentSystem;
        sys.Scanned = true;
        sim.ScanProgress = 0;
        sim.SurveyData++;
        // 2 kapı ötesine kadar sistemler haritada belirir
        int revealed = 0;
        foreach (var n in sim.Galaxy.Neighbors(sys.Id))
            foreach (var m in sim.Galaxy.Neighbors(n).Append(n))
                if (!sim.Galaxy[m].Known) { sim.Galaxy[m].Known = true; revealed++; }
        // saklı zula: sisteme göre belirlenimci
        var rng = new Random(unchecked(sim.Galaxy.Seed * 131 + sys.Id * 7919 + 3));
        bool cache = rng.NextDouble() < CacheChance;
        if (cache)
        {
            string[] goods = { "electronics", "machinery", "medicine", "crystal", "alloy" };
            var have = goods.Where(g => sim.Economy.Goods.Any(x => x.Id == g)).ToArray();
            string good = have.Length > 0 ? have[rng.Next(have.Length)] : "iron_ore";
            float ang = (float)(rng.NextDouble() * MathF.Tau), r = 150 + (float)rng.NextDouble() * 100;
            sys.Wrecks.Add(new Wreck
            {
                Id = sim.NextWreckId++, Position = sys.StarPosition + new Vector2(MathF.Cos(ang), MathF.Sin(ang)) * r,
                Cargo = new Dictionary<string, float> { [good] = 4 + rng.Next(7) }, Life = 1800,
            });
        }
        Codex.Unlock(sim, "site:scan");
        Career.Add(sim, "scans");
        var res = new ScanResult(sys.Name, cache, revealed, sim.SurveyData);
        sim.LastScanResult = res;
        return res;
    }

    /// <summary>Tarama verisini herhangi bir istasyonda sat.</summary>
    public static TradeResult SellData(Simulation sim, Flight.Ship player)
    {
        if (sim.DockedStation(player) is null) return TradeResult.NotDocked;
        if (sim.SurveyData <= 0) return TradeResult.NotSold;
        if (Law.Refused(sim)) return TradeResult.Wanted;
        sim.Credits += sim.SurveyData * DataPrice;
        sim.SurveyData = 0;
        return TradeResult.Ok;
    }
}
