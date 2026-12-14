namespace Uzay.Sim.World;

/// <summary>Eşik kuralları (kayıtta). 0 = kapalı.</summary>
public sealed record AutoRuleSet(int RepairBelow = 0, int FuelKeep = 0, int SellAbove = 0, int Reserve = 500);

/// <summary>
/// Basit eşik otomasyonu (karar Q104 / Q345: kural düzenleyici yok, yalnız eşikler; MVP boşluk raporu madde 9, 14.12).
/// İstasyona yanaşınca saniyede bir çalışır ve ayrılmış kasa payının (<see cref="AutoRuleSet.Reserve"/>) altına inmez:
/// - Onarım: gövde yüzde X'in altındaysa oyuncu gemisini onar.
/// - Yakıt: ambarda en az N yakıt tut (istasyon satıyorsa).
/// - Satış: bir mal burada taban fiyatının yüzde X'i ve üstündeyse sat (teslimat sözleşmesinin malına dokunmaz).
/// Seçenekler sabit listelerden döner (arayüzde tek tıkla değişir).
/// </summary>
public static class AutoRules
{
    public static readonly int[] RepairSteps = { 0, 50, 75, 95 };
    public static readonly int[] FuelSteps = { 0, 4, 8, 16 };
    public static readonly int[] SellSteps = { 0, 110, 130, 150 };
    public static readonly int[] ReserveSteps = { 0, 500, 2000, 5000 };

    public static int Next(int[] steps, int cur) => steps[(Array.IndexOf(steps, cur) + 1) % steps.Length];

    /// <summary>Saniyede bir (Round17 tik'i).</summary>
    public static void Step(Simulation sim)
    {
        var r = sim.Mech.Rules;
        if (r.RepairBelow == 0 && r.FuelKeep == 0 && r.SellAbove == 0) return;
        if (sim.PlayerShip is not { } p || sim.DockedStation(p) is not { } st || Law.Refused(sim)) return;
        // önce sat (para gelir), sonra onar ve yakıt al
        if (r.SellAbove > 0)
        {
            foreach (var (good, amt) in p.Cargo.ToList())
            {
                if (good == Fuel.Good || amt < 1f || st.Entry(good) is null) continue;
                float reserved = sim.Contracts.Where(c => !c.IsTask && !c.IsEscort && c.Good == good).Sum(c => c.Amount);
                int n = (int)MathF.Floor(amt - reserved);
                if (n < 1) continue;
                if (Economy.SellPrice(sim, st, good) < sim.Good(good).BasePrice * r.SellAbove / 100f) continue;
                if (Economy.Sell(sim, p, st, good, n) == TradeResult.Ok) { Career.Add(sim, "auto_sales"); sim.Mech.LastAutoRule = "sell|" + good; }
            }
        }
        if (r.RepairBelow > 0 && p.HullHp < p.HullMax * r.RepairBelow / 100f)
        {
            float cost = Repair.Cost(sim, p);
            if (cost > 0 && sim.Credits - cost >= r.Reserve && Repair.Apply(sim, p, st) == TradeResult.Ok) sim.Mech.LastAutoRule = "repair|" + cost.ToString("0");
        }
        if (r.FuelKeep > 0 && st.Entry(Fuel.Good) is not null)
        {
            int need = (int)MathF.Ceiling(r.FuelKeep - p.CargoOf(Fuel.Good));
            need = Math.Min(need, (int)MathF.Floor(p.CargoFree));
            float price = Economy.BuyPrice(sim, st, Fuel.Good);
            if (need > 0 && !float.IsNaN(price)) need = Math.Min(need, (int)MathF.Floor((sim.Credits - r.Reserve) / MathF.Max(price, 0.01f)));
            if (need > 0 && Economy.Buy(sim, p, st, Fuel.Good, need) == TradeResult.Ok) sim.Mech.LastAutoRule = "fuel|" + need;
        }
    }
}
