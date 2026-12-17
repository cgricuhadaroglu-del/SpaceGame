using System.Numerics;
using System.Text.Json;
using Uzay.Sim.AI;
using Uzay.Sim.Combat;
using Uzay.Sim.Data;
using Uzay.Sim.Flight;
using Uzay.Sim.Ships;

namespace Uzay.Sim.World;

/// <summary>
/// Savaş duruşu (Cosmoteer GAP 2, görev 751): tasarıma kayıtlıdır (Blueprint.Stance). Mesafe 0 yakın / 1 orta / 2 uzak,
/// yön 0 burun / 1 yan (borda) / 2 kıç (çekilerek), yörünge hedefin çevresinde döner. Filo emri (Saldır/Git) geçersiz kılar.
/// </summary>
public static class CombatStance
{
    public static readonly float[] DistanceShare = { 0.35f, 0.6f, 0.9f };
    public static readonly string[] DistanceKeys = { "STANCE_NEAR", "STANCE_MID", "STANCE_FAR" };
    public static readonly string[] FacingKeys = { "STANCE_BOW", "STANCE_SIDE", "STANCE_STERN" };

    public static StanceDef Of(Ship s) => s.Design.Blueprint.Stance ?? StanceDef.Default;

    /// <summary>Filo emri duruşu geçersiz kılar mı (açık Saldır/Git emri altında tasarım duruşu uygulanmaz).</summary>
    public static bool Overridden(Ship s) => s.Order is FleetOrder.Attack or FleetOrder.Move or FleetOrder.GateRetreat;

    public static Blueprint With(Blueprint bp, StanceDef st) => bp with { Stance = st.Equals(StanceDef.Default) ? null : st };

    /// <summary>Tasarımdan önerilen duruş: uzun menzil uzak, taretli ağır gemi borda, kısa menzil yakın burun.</summary>
    public static StanceDef Suggest(ShipDesign d)
    {
        float range = d.Parts.Where(p => p.Def.IsGun).Select(p => p.Def.Range).DefaultIfEmpty(0).Max();
        int turrets = d.Parts.Count(p => p.Def.Category == PartCategory.Turret), fixedGuns = d.Parts.Count(p => p.Def.Category == PartCategory.Weapon);
        int dist = range >= 70 ? 2 : range <= 35 ? 0 : 1;
        int facing = turrets > fixedGuns && d.Hull.SizeClass >= 2 ? 1 : 0;
        return new StanceDef(dist, facing, d.Hull.SizeClass <= 1 && dist < 2);
    }

    /// <summary>FleetAi.Fight için: tercih edilen mesafe, burun açısı kayması, yörünge.</summary>
    public static (float Preferred, float AngleOffset, float Strafe, bool AnyAngleFire) Apply(Ship s, float range)
    {
        if (Overridden(s) || s.Design.Blueprint.Stance is not { } st) return (range * 0.6f, 0f, (s.Id % 2 == 0 ? 1f : -1f) * 0.6f, false);
        float off = st.Facing switch { 1 => (s.Id % 2 == 0 ? 1f : -1f) * MathF.PI / 2f, 2 => MathF.PI, _ => 0f };
        float strafe = st.Orbit ? (s.Id % 2 == 0 ? 1f : -1f) : 0f;
        return (range * DistanceShare[Math.Clamp(st.Distance, 0, 2)], off, strafe, st.Facing != 0);
    }
}

/// <summary>
/// Yok olan parçayı yeniden kurma (Cosmoteer GAP 7, görev 752): ambardaki onarım kitiyle, savaş dışında.
/// Parça fiyatına göre 1-4 kit; parça yarı canla döner. Amiral gemisi ve filo gemileri için.
/// </summary>
public static class Rebuild
{
    public const float KitValue = 800f, StartHp = 0.5f;
    public const int MaxKits = 4;

    public static int KitsFor(PartDef d) => Math.Clamp((int)MathF.Ceiling(d.Price / KitValue), 1, MaxKits);

    public static List<int> Destroyed(Ship s)
    {
        var list = new List<int>();
        for (int i = 0; i < s.PartHp.Length; i++) if (s.PartHp[i] <= 0) list.Add(i);
        return list;
    }

    public static int KitsNeeded(Ship s) => Destroyed(s).Sum(i => KitsFor(s.Design.Parts[i].Def));

    public static TradeResult Part(Simulation sim, Ship s, int index)
    {
        if (sim.PlayerShip is not { } p) return TradeResult.NotDocked;
        if (sim.Battle is not null) return TradeResult.Busy;
        if (index < 0 || index >= s.PartHp.Length || s.PartHp[index] > 0) return TradeResult.NotSold;
        int kits = KitsFor(s.Design.Parts[index].Def);
        if (p.CargoOf(FieldRepair.Good) < kits) return TradeResult.NotEnoughCargo;
        p.AddCargo(FieldRepair.Good, -kits);
        s.RestorePart(index);
        s.PartHp[index] = s.Design.Parts[index].Def.Hp * StartHp;
        s.RecomputeStats();
        Career.Add(sim, "parts_rebuilt");
        return TradeResult.Ok;
    }

    /// <summary>Kit yettiğince hepsini kurar (ucuzdan pahalıya). Döner: kurulan parça sayısı.</summary>
    public static int All(Simulation sim, Ship s)
    {
        int n = 0;
        foreach (int i in Destroyed(s).OrderBy(i => KitsFor(s.Design.Parts[i].Def)))
            if (Part(sim, s, i) == TradeResult.Ok) n++;
        return n;
    }
}

/// <summary>Bütçeli arena düellosu (Cosmoteer GAP 13, görev 753): iki taraf aynı bütçeyle, gemi sayısı bütçeden.</summary>
public static class BudgetArena
{
    public static readonly float[] Budgets = { 4000f, 12000f, 30000f, 80000f };
    public const int MaxShips = 8;

    /// <summary>Tasarımın fiyatına göre bütçe basamakları (1, 2, 3, 5 gemilik; bine yuvarlanır). Sabit liste geç oyun fiyatlarına yetmiyordu.</summary>
    public static float[] Tiers(ShipDesign d)
    {
        float p = MathF.Max(1000f, Fleet.Price(d));
        return new[] { 1f, 2f, 3f, 5f }.Select(k => MathF.Ceiling(p * k / 1000f) * 1000f).ToArray();
    }

    public static int Count(ShipDesign d, float budget) => Math.Clamp((int)(budget / MathF.Max(1f, Fleet.Price(d))), 0, MaxShips);
    public static bool Fits(ShipDesign d, float budget) => Count(d, budget) >= 1;

    /// <summary>Bütçeye sığan rakip tasarımlar (pahalıdan ucuza).</summary>
    public static List<ShipDesign> Rivals(IEnumerable<ShipDesign> stock, float budget) =>
        stock.Where(d => d.Parts.Any(p => p.Def.IsGun) && Fits(d, budget)).OrderByDescending(Fleet.Price).ToList();

    public static ArenaReport? Fight(Simulation sim, ShipDesign mine, ShipDesign rival, float budget, float maxSeconds = Arena.MaxSeconds)
    {
        int a = Count(mine, budget), b = Count(rival, budget);
        if (a < 1 || b < 1) return null;
        return Arena.Fight(sim, mine, a, rival, b, maxSeconds);
    }
}

/// <summary>
/// Yönlü itki (Cosmoteer 1.0 GAP 3, görev 761): motorun baktığı yön önemlidir. 0° ileri iter, 180° geri (fren),
/// 90/270° yana. Tüm motorlar 0° ise eski davranış aynen kalır (ileri pay 1).
/// </summary>
public static class Thrusters
{
    public readonly record struct Shares(float Forward, float Back, float Side);

    public static Shares Of(ShipDesign d)
    {
        float f = 0, b = 0, s = 0;
        foreach (var p in d.Parts)
        {
            if (p.Def.Thrust <= 0) continue;
            int rot = ((p.Rot % 360) + 360) % 360;
            if (rot == 0) f += p.Def.Thrust; else if (rot == 180) b += p.Def.Thrust; else s += p.Def.Thrust;
        }
        float total = f + b + s;
        return total <= 0 ? new Shares(1, 0, 0) : new Shares(f / total, b / total, s / total);
    }
}

/// <summary>
/// Gemide üretim (Cosmoteer 1.0 GAP 6, görev 762): "fabricator" etiketli parça ambardaki alaşımı füzeye, mermiye
/// ya da (elektronikle) onarım kitine çevirir. Yalnız bizim filo; Interval saniyede bir iş.
/// </summary>
public static class Fabricator
{
    public static float Rate(MechState m)=>1+.08f*m.CommandSkills[5]+(BridgeOrders.Active(m,9)?.5f:0);
    public const float Interval = 12f;
    public const int MissilesPerAlloy = 4, RoundsPerAlloy = 20, KitStock = 4;

    public static bool Has(Ship s) => Round19.HasAlive(s, "fabricator");

    public static void Step(Simulation sim, float dt)
    {
        if (sim.PlayerShip is not { } p) return;
        var m = sim.Mech;
        bool manual=m.WorkOrders.Count!=0;
        float rate=Rate(m);
        BridgeOrders.Tick(m,dt);
        Manufacturing.Advance(sim,p,dt*rate);
        if(m.AutoFactoryPaused || manual)return;
        m.FabTimer += dt*rate;
        if (m.FabTimer < Interval) return;
        m.FabTimer = 0;
        var fleet = sim.Ships.Where(s => !s.Destroyed && (s.Id == p.Id || s.Ai == AiKind.Wingman)).ToList();
        var cargo=RoomCargo.For(p);
        foreach(var factory in fleet.Where(Has))
        {
            int room=-1;
            if(factory==p)
            {
                room=Enumerable.Range(0,p.Design.Parts.Count).FirstOrDefault(i=>p.IsPartAlive(i) &&
                    p.Design.Parts[i].Def.HasTag("fabricator")&&Doors.For(p.Design).Accessible(p.Design.Parts[i].CellCenter)
                    &&cargo.Available("alloy",i)>=1,-1);
                if(room<0)continue;
            }
            if (cargo.Available("alloy",room)<1)continue;
            if (fleet.FirstOrDefault(s => s.MissileMax > 0 && s.Missiles < Missiles.Max(sim, s)) is { } ms)
            { cargo.Consume("alloy",1,room); ms.Missiles = Math.Min(Missiles.Max(sim, ms), ms.Missiles + MissilesPerAlloy); m.LastFab = "missile"; }
            else if (factory==p && p.AmmoMax-p.Ammo>=RoundsPerAlloy && p.CargoOf(Ordnance.Case)<1)
            {
                // Automatic orders use the same press, cargo and crew as manual
                // orders. Never spend an entire alloy on one missing round.
                var batch=Manufacturing.Recipes.First(r=>r.Output==Ordnance.Case);
                if(Manufacturing.Check(p,batch)==Manufacturing.Status.Ready)
                    Manufacturing.Enqueue(m,batch);
                return;
            }
            else if (fleet.FirstOrDefault(s => s!=p && s.AmmoMax-s.Ammo>=RoundsPerAlloy && s.CargoOf(Ordnance.Case)<1) is { } am)
            { cargo.Consume("alloy",1,room); am.Ammo += RoundsPerAlloy; m.LastFab = "ammo"; }
            else if (p.CargoOf(FieldRepair.Good) < KitStock && cargo.Available("electronics",room) >= 1)
            { cargo.Consume("alloy",1,room); cargo.Consume("electronics",1,room); cargo.StoreOutput(FieldRepair.Good,room); m.LastFab = "kit"; }
            else return;
            Career.Add(sim, "fabricated");
        }
    }
}

/// <summary>Kopan gövde parçası (görsel): büyük gemi yok olunca bölünür, parçalar sürüklenir.</summary>
public sealed record HullChunk(Vector2 Pos, Vector2 Vel, float Angle, float Spin, string Hull, string Style, int Piece, int Pieces);

/// <summary>
/// Gemi bölünmesi (Cosmoteer 1.0 GAP 8, görev 763, yalnız yakın simülasyon): orta ve büyük gemi yok olunca
/// 2-4 gövde parçasına ayrılır; her parça hurda (alaşım) taşıyan enkaz bırakır, görüntü katmanı sürüklenen
/// parçaları çizer (Mech.Chunks, kayıtsız). Canlı geminin ikiye bölünüp savaşmaya devam etmesi YOK (bilinçli sadeleştirme).
/// </summary>
public static class Breakup
{
    public const float NearRange = 260f;

    public static int Pieces(ShipDesign d) => d.Hull.SizeClass switch { <= 1 => 0, 2 => 2, 3 => 3, _ => 4 };

    public static void OnDestroyed(Simulation sim, Ship s)
    {
        int n = Pieces(s.Design);
        if (n == 0 || s.Ai == AiKind.Drone) return;
        if (sim.PlayerShip is { } p && Vector2.DistanceSquared(p.Position, s.Position) > NearRange * NearRange) return;
        var rng = new Random(unchecked(s.Id * 7919 + sim.Day));
        for (int i = 0; i < n; i++)
        {
            float a = s.Angle + (i - (n - 1) / 2f) * 0.9f + (float)rng.NextDouble() * 0.5f;
            var dir = new Vector2(MathF.Cos(a + MathF.PI / 2), MathF.Sin(a + MathF.PI / 2)) * (i % 2 == 0 ? 1 : -1);
            var vel = s.Velocity * 0.5f + dir * (2f + (float)rng.NextDouble() * 3f);
            sim.Mech.Chunks.Add(new HullChunk(s.Position, vel, s.Angle, ((float)rng.NextDouble() - 0.5f) * 0.8f, s.Design.Hull.Id, s.Style, i, n));
            if (s.Id != sim.PlayerShipId && sim.Economy.Goods.Any(g => g.Id == "alloy"))
                sim.CurrentSystem.Wrecks.Add(new Wreck { Id = sim.NextWreckId++, Position = s.Position + dir * (s.Design.Radius * 0.6f + i * 3f), Cargo = new() { ["alloy"] = 1 + s.Design.Hull.SizeClass }, Life = 240f });
        }
        if (sim.Mech.Chunks.Count > 40) sim.Mech.Chunks.RemoveRange(0, sim.Mech.Chunks.Count - 40);
    }
}

/// <summary>Amiral çağrısı (Cosmoteer 1.0 GAP 11, görev 764): tüm filo emirlerini bırakıp amiral gemisine toplanır.</summary>
public static class Rally
{
    public const float Duration = 10f, Cooldown = 20f;

    public static bool CanRecall(Ship s) => s.Ai == AiKind.Wingman && !s.Destroyed && !s.Disabled &&
        s.Order is not (FleetOrder.Scout or FleetOrder.Trade);

    public static int Call(Simulation sim)
    {
        if (sim.PlayerShip is not { Destroyed: false, Disabled: false } || sim.Mech.RallyCd > 0) return 0;
        int n = 0;
        foreach (var s in Fleet.Members(sim))
        {
            if (!CanRecall(s)) continue;
            s.Control.TargetId = null; s.Control.Fire = false;
            s.Order = FleetOrder.Escort; s.OrderTarget = 0; s.HoldAtStation = false; s.FleetState = FleetState.Working;
            Waypoints.Clear(sim, s);
            n++;
        }
        if (n == 0) return 0;
        sim.Mech.RallyTimer = Duration; sim.Mech.RallyCd = Cooldown;
        Career.Add(sim, "rallies");
        return n;
    }

    public static void Step(Simulation sim, float dt)
    {
        if (sim.Mech.RallyTimer > 0) sim.Mech.RallyTimer = MathF.Max(0, sim.Mech.RallyTimer - dt);
        if (sim.Mech.RallyCd > 0) sim.Mech.RallyCd = MathF.Max(0, sim.Mech.RallyCd - dt);
    }
}

/// <summary>
/// Patlayıcı ayırıcı (Cosmoteer GAP 9, görev 765): yanan ya da ağır hasarlı parçayı gemiden atar; yangın yayılmaz,
/// parça kaybolur (sonra kitle yeniden kurulabilir). Yalnız amiral gemisi, parça başına.
/// </summary>
public static class Jettison
{
    public static bool Can(Ship s, int part) =>
        part >= 0 && part < s.PartHp.Length && s.PartHp[part] > 0 && s.Design.Parts[part].Def.Category != PartCategory.Bridge;

    /// <summary>En çok yanan parçayı seçer (yoksa -1).</summary>
    public static int Worst(Ship s)
    {
        if (s.CrewLog is not { } c) return -1;
        int best = -1; float bf = 0;
        for (int i = 0; i < c.Fire.Length; i++) if (c.Fire[i] > bf && Can(s, i)) { bf = c.Fire[i]; best = i; }
        return best;
    }

    public static bool Part(Simulation sim, Ship s, int part)
    {
        if (!Can(s, part)) return false;
        if (s.CrewLog is { } c) c.Fire[part] = 0;
        s.PartHp[part] = 0;
        s.OnPartDestroyed(part);
        Salvage.Spill(sim,s,part);
        var pos = s.Position + FlightModel.Rotate(s.Design.PartCenterLocal(part), s.Angle);
        sim.Emit(new CombatEvent(CombatEventKind.PartDestroyed, pos, s.Id, part));
        Career.Add(sim, "jettisoned");
        return true;
    }
}

/// <summary>
/// Savaşta çekici ışın (Cosmoteer GAP 10, görev 766): çekici ışınlı gemimiz hedefindeki daha küçük gemiyi yavaşlatır
/// ve kendine çeker; hızlı küçük gemiler kaçamaz. Menzil Round19.TractorRange × 1.5.
/// </summary>
public static class TractorCombat
{
    public const float Range = 45f, Drag = 0.9f, Pull = 3f;

    public static void Step(Simulation sim, float dt)
    {
        foreach (var s in sim.Ships)
        {
            if (s.Faction != 0 || s.Destroyed || s.Disabled || s.TractorTarget == 0 && s.CurrentTargetId is null) continue;
            s.TractorTarget = 0;
            if (s.CurrentTargetId is not int id || !Round19.HasAlive(s, "tractor")) continue;
            if (sim.FindShip(id) is not { Destroyed: false } t || t.Faction == s.Faction) continue;
            if (t.Design.Hull.SizeClass >= s.Design.Hull.SizeClass && t.Design.Stats.Mass >= s.Design.Stats.Mass) continue;
            var to = s.Position - t.Position;
            float d = to.Length();
            if (d > Range || d < 1f) continue;
            t.Velocity = t.Velocity * MathF.Max(0f, 1f - Drag * dt) + to / d * Pull * dt;
            s.TractorTarget = t.Id;
        }
    }
}

/// <summary>Mod yükleme raporu.</summary>
public sealed record ModReport(List<string> Mods, int Parts, int Hulls, int Ships, List<string> Errors);

/// <summary>
/// Mod yükleyici (Cosmoteer 1.0 GAP 14, görev 767; karar 399: önce veri/sanat modları). Klasör düzeni:
/// mods/&lt;ad&gt;/parts/*.json, hulls/*.json, ships/*.json, sprites/&lt;parça ya da gövde kimliği&gt;.png.
/// Yalnız YENİ kimlik ekler (var olanı değiştirmez); hatalı dosya atlanır ve rapora yazılır. Kod çalıştırmaz.
/// </summary>
public static class Mods
{
    public const int MaxFiles = 400;

    public static ModReport Load(GameCatalog cat, string dir, List<Blueprint>? ships = null)
    {
        var rep = new ModReport(new(), 0, 0, 0, new());
        if (!Directory.Exists(dir)) return rep;
        int parts = 0, hulls = 0, nShips = 0, files = 0;
        foreach (var mod in Directory.GetDirectories(dir).OrderBy(x => x, StringComparer.Ordinal))
        {
            string name = Path.GetFileName(mod);
            rep.Mods.Add(name);
            foreach (var (sub, kind) in new[] { ("hulls", 0), ("parts", 1), ("ships", 2) })
            {
                string d = Path.Combine(mod, sub);
                if (!Directory.Exists(d)) continue;
                foreach (var f in Directory.GetFiles(d, "*.json").OrderBy(x => x, StringComparer.Ordinal))
                {
                    if (++files > MaxFiles) { rep.Errors.Add($"{name}: dosya sınırı ({MaxFiles})"); break; }
                    try
                    {
                        string json = File.ReadAllText(f);
                        if (kind == 0)
                        {
                            var h = JsonSerializer.Deserialize<HullDef>(json, GameCatalog.JsonOptions)!;
                            if (cat.Hulls.ContainsKey(h.Id)) { rep.Errors.Add($"{name}/{Path.GetFileName(f)}: gövde zaten var ({h.Id})"); continue; }
                            cat.AddHull(h); hulls++;
                        }
                        else if (kind == 1)
                        {
                            var p = JsonSerializer.Deserialize<PartDef>(json, GameCatalog.JsonOptions)!;
                            if (cat.Parts.ContainsKey(p.Id)) { rep.Errors.Add($"{name}/{Path.GetFileName(f)}: parça zaten var ({p.Id})"); continue; }
                            cat.AddPart(p); parts++;
                        }
                        else
                        {
                            var bp = JsonSerializer.Deserialize<Blueprint>(json, GameCatalog.JsonOptions)!;
                            var built = ShipBuilder.Build(bp, cat);
                            if (built.Design is null) { rep.Errors.Add($"{name}/{Path.GetFileName(f)}: tasarım kurulamadı"); continue; }
                            ships?.Add(bp); nShips++;
                        }
                    }
                    catch (Exception e) { rep.Errors.Add($"{name}/{Path.GetFileName(f)}: {e.Message}"); }
                }
            }
        }
        return rep with { Parts = parts, Hulls = hulls, Ships = nShips };
    }

    /// <summary>Mod sprite dosyaları: kimlik → dosya yolu.</summary>
    public static Dictionary<string, string> Sprites(string dir)
    {
        var map = new Dictionary<string, string>();
        if (!Directory.Exists(dir)) return map;
        foreach (var mod in Directory.GetDirectories(dir).OrderBy(x => x, StringComparer.Ordinal))
        {
            string d = Path.Combine(mod, "sprites");
            if (!Directory.Exists(d)) continue;
            foreach (var f in Directory.GetFiles(d, "*.png")) map[Path.GetFileNameWithoutExtension(f)] = f;
        }
        return map;
    }
}

/// <summary>34. tur adımları.</summary>
public static class Round34
{
    public static void Step(Simulation sim, float dt)
    {
        Fabricator.Step(sim, dt);
        Rally.Step(sim, dt);
        TractorCombat.Step(sim, dt);
        Celestials.Step(sim, dt);
    }
}
