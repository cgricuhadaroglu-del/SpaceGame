using System.Runtime.CompilerServices;
using Uzay.Sim.AI;
using Uzay.Sim.Combat;
using Uzay.Sim.Data;
using Uzay.Sim.Flight;
using Uzay.Sim.Ships;

namespace Uzay.Sim.World;

/// <summary>Rol ağı düğümü: dal, kademe (1-5), çağ, bedel, dışlayıcı grup, bağlı mühendislik teknolojisi, etkiler.</summary>
public sealed record WebNode(string Id, string Branch, int Tier, int Era, float Cost, Dictionary<string, float> Effects,
    string Excl = "", string Cross = "", string Gear = "");

public sealed record WebFile(List<string> Branches, List<WebNode> Nodes);

/// <summary>
/// Doktrin ağı (kullanıcı 13.12 19:30Z: "geminin rolüne göre etki edecek ciddi bir teknoloji ağı"). Mühendislik
/// teknolojileri (Research.Techs) parça/gövde açar; bu ağ rol bazlı uzmanlaşma verir. Yedi dal: line (hat gemisi),
/// escort (avcı/önleyici), carrier (taşıyıcı), support (ikmal/onarım), scout (keşif/algı), industry (maden/ticaret),
/// command (tüm filo). Bir düğüm yalnız kendi rolündeki gemilere etki eder (command hepsine). 3. ve 5. kademede
/// birbirini dışlayan iki uzmanlık vardır (Excl). Kademe n, aynı dalda kademe n-1'den bir düğüm ister; Cross bir
/// mühendislik teknolojisi ister. Bedel = Cost × Research.EraCost[Era]; puan Research.Points havuzundan. Çağ şartı
/// Research.Era (ana hikâye tavanlı). Veri: game/data/techweb.json. Durum: Simulation.TechWeb (kayıtta "Web").
/// Etki anahtarları: dmg, shield, armor, thrust, evade (gemi), drone_dmg, drones (taşıyıcı), repair, upkeep, shield_all,
/// ping, scout_time, read, lore_pts, mine, sell, fleet, dmg_all, armor_all.
/// </summary>
public static class TechWeb
{
    public static readonly string[] Roles = { "line", "escort", "carrier", "support", "scout", "industry", "command" };
    private static readonly object Gate = new();
    private static List<WebNode> _nodes = new();
    private static List<string> _branches = new(Roles);
    private static readonly ConditionalWeakTable<ShipDesign, string> RoleCache = new();
    private static readonly ConditionalWeakTable<Ship, StrongBox<(float Thrust, int Ver)>> Applied = new();

    public static IReadOnlyList<WebNode> Nodes => _nodes;
    public static IReadOnlyList<string> Branches => _branches;
    public static WebNode? Node(string id) => _nodes.FirstOrDefault(n => n.Id == id);

    public static void Load(string json)
    {
        var f = GameCatalog.Parse<WebFile>(json, "techweb.json");
        lock (Gate) { _nodes = f.Nodes; _branches = f.Branches; }
    }

    // ------------------------------------------------------------------ rol

    /// <summary>Gemi tasarımının ağdaki rolü (önbellekli).</summary>
    public static string RoleOf(ShipDesign d)
    {
        if (RoleCache.TryGetValue(d, out var r)) return r;
        r = Classify(d);
        RoleCache.AddOrUpdate(d, r);
        return r;
    }

    private static string Classify(ShipDesign d)
    {
        if (d.Parts.Any(p => p.Def.Category == PartCategory.Hangar || p.Def.Drones > 0)) return "carrier";
        int size = d.Hull.SizeClass;
        return DesignTools.Role(d) switch
        {
            "SUPPORT" => "support",
            "MINING" or "CARGO" => "industry",
            "SCOUT" => "scout",
            "COMBAT" => size >= 2 ? "line" : "escort",
            _ => size >= 2 ? "line" : "escort",
        };
    }

    // ------------------------------------------------------------------ öğrenme

    public static bool Has(Simulation sim, string id) => sim.TechWeb.Contains(id);

    public static float Cost(WebNode n) => MathF.Round(n.Cost * Research.EraCost[Math.Clamp(n.Era, 0, Research.MaxEra)]);

    /// <summary>Neden açılamıyor: "" (açılabilir), owned, era, prev, excl, cross, story.</summary>
    public static string Block(Simulation sim, WebNode n)
    {
        if (Has(sim, n.Id)) return "owned";
        if (!string.IsNullOrEmpty(n.Excl) && _nodes.Any(o => o.Id != n.Id && o.Excl == n.Excl && Has(sim, o.Id))) return "excl";
        if (n.Tier > 1 && !_nodes.Any(o => o.Branch == n.Branch && o.Tier == n.Tier - 1 && Has(sim, o.Id))) return "prev";
        if (!string.IsNullOrEmpty(n.Cross) && !Research.Has(sim, n.Cross) && !sim.Mech.ResearchAll) return "cross";
        if (!string.IsNullOrEmpty(n.Gear) && !MainStory.HasGear(sim, n.Gear) && !sim.Mech.ResearchAll) return "gear"; // rol eşyası kilidi (19:52Z)
        if (sim.Mech.ResearchAll) return "";
        if (n.Era > Research.Era(sim)) return n.Era <= Research.RawEra(sim) || Research.StoryLocked(sim) ? "story" : "era";
        if (Research.TimeLocked(sim, n.Era)) return "era";
        return "";
    }

    public static TradeResult Learn(Simulation sim, string id)
    {
        if (Node(id) is not { } n || Block(sim, n) != "") return TradeResult.NoMarket;
        float cost = Cost(n);
        if (Research.Points(sim) < cost) return TradeResult.NotEnoughCredits;
        sim.Mech.ResearchSpent += cost;
        sim.TechWeb.Add(id);
        sim.TechWebVersion++;
        Career.Add(sim, "doctrines");
        return TradeResult.Ok;
    }

    // ------------------------------------------------------------------ etkiler

    /// <summary>Rol için etki toplamı (command dalı her role eklenir; *_all anahtarları her role).</summary>
    public static float Sum(Simulation sim, string role, string key)
    {
        if (sim.TechWeb.Count == 0) return 0;
        float v = 0;
        foreach (var id in sim.TechWeb)
        {
            if (Node(id) is not { } n || !n.Effects.TryGetValue(key, out var e)) continue;
            if (n.Branch == role || n.Branch == "command" || role == "*") v += e;
        }
        return v;
    }

    private static float All(Simulation sim, string key) => Sum(sim, "*", key);

    private static bool Ours(Ship s) => s.Faction == 0 && s.Ai is AiKind.None or AiKind.Wingman;

    /// <summary>Kare başı (Round13.ApplyAll sonunda): hasar ve kalkan çarpanı (bu alanlar her kare sıfırlanır), kaçınma
    /// (Round13 her kare sıfırlar), itki (oyuncuda her kare sıfırlanır; kanat gemisinde sıfırlanmadığı için önceki
    /// çarpanı bölerek uygular).</summary>
    public static void Apply(Simulation sim)
    {
        if (sim.TechWeb.Count == 0) return;
        var mine = Fleet.Members(sim).ToList();
        if (sim.PlayerShip is { } p) mine.Add(p);
        foreach (var s in mine)
        {
            string role = RoleOf(s.Design);
            s.DamageBonus *= 1f + Sum(sim, role, "dmg") + All(sim, "dmg_all");
            s.ShieldBonus *= 1f + Sum(sim, role, "shield") + All(sim, "shield_all");
            s.EvadeBonus += Sum(sim, role, "evade");
            float th = 1f + Sum(sim, role, "thrust");
            if (s.Ai == AiKind.Wingman)
            {
                var box = Applied.GetOrCreateValue(s);
                float last = box.Value.Thrust <= 0 ? 1f : box.Value.Thrust;
                if (MathF.Abs(last - th) > 1e-4f) s.ThrustBonus = s.ThrustBonus / last * th;
                box.Value = (th, sim.TechWebVersion);
            }
            else s.ThrustBonus *= th;
        }
    }

    /// <summary>İsabet çarpanı (Round13.HitFactor): bizim gemilere gelen hasar zırh etkisiyle bölünür; bizim dronların
    /// hasarı taşıyıcı dalıyla artar.</summary>
    public static float HitFactor(Simulation sim, Projectile p, Ship target)
    {
        if (sim.TechWeb.Count == 0) return 1f;
        float k = 1f;
        if (Ours(target))
            k /= 1f + Sum(sim, RoleOf(target.Design), "armor") + All(sim, "armor_all");
        if (p.Faction == 0 && sim.FindShip(p.OwnerId) is { Ai: AiKind.Drone })
            k *= 1f + Sum(sim, "carrier", "drone_dmg");
        return k;
    }

    /// <summary>Hangar başına ek dron (Round8 hangar sayımı).</summary>
    public static int ExtraDrones(Simulation sim, Ship s) => s.Faction == 0 ? (int)MathF.Round(Sum(sim, "carrier", "drones")) : 0;

    /// <summary>Gemide bu etiketli sağlam parça sayısı (rol eşyaları: prospector, refinery, archaeology, survey, market, xeno...).</summary>
    public static int CountTag(Ship s, string tag)
    {
        int n = 0;
        var parts = s.Design.Parts;
        for (int i = 0; i < parts.Count; i++) if (parts[i].Def.HasTag(tag) && s.IsPartAlive(i)) n++;
        return n;
    }

    private static float PlayerTag(Simulation sim, string tag) => sim.PlayerShip is { } p ? Math.Min(2, CountTag(p, tag)) : 0;

    /// <summary>Kazı: rol dalı + gemideki "prospector" (+%25) ve "drill_heavy" (+%50) parçaları.</summary>
    public static float MineFactor(Simulation sim, Ship s) => s.Faction == 0
        ? 1f + Sum(sim, RoleOf(s.Design), "mine") + 0.25f * Math.Min(2, CountTag(s, "prospector")) + 0.5f * Math.Min(1, CountTag(s, "drill_heavy")) : 1f;
    /// <summary>Satış: dal + amiral gemisindeki "market" parçası (+%3).</summary>
    public static float SellFactor(Simulation sim) => 1f + Sum(sim, "industry", "sell") + 0.03f * Math.Min(1, PlayerTag(sim, "market"));
    public static float UpkeepFactor(Simulation sim) => MathF.Max(0.4f, 1f + Sum(sim, "support", "upkeep") + Sum(sim, "industry", "upkeep"));
    public static float RepairFactor(Simulation sim) => 1f + Sum(sim, "support", "repair");
    public static float PingFactor(Simulation sim) => 1f + Sum(sim, "scout", "ping");
    public static float ScoutTimeFactor(Simulation sim) => MathF.Max(0.3f, 1f + Sum(sim, "scout", "scout_time"));
    /// <summary>Kadim yer / hikâye yeri okuma hızı.</summary>
    public static float ReadFactor(Simulation sim) => 1f + Sum(sim, "scout", "read") + 0.5f * Math.Min(1, PlayerTag(sim, "archaeology"));
    public static float LorePointFactor(Simulation sim) => 1f + Sum(sim, "scout", "lore_pts");
    public static int FleetPoints(Simulation sim) => (int)MathF.Round(Sum(sim, "command", "fleet"));
}
