using System.Numerics;
using Uzay.Sim.AI;
using Uzay.Sim.Combat;
using Uzay.Sim.Data;
using Uzay.Sim.Flight;
using Uzay.Sim.Ships;

namespace Uzay.Sim.World;

/// <summary>Füze başlığı (görev 741): HE genel, EMP kalkan ve sistem bozar, AP zırh deler ama ağır döner.</summary>
public enum MissileType { He, Emp, Ap }

/// <summary>
/// Füze sistemi (tur 32, kullanıcı 18:59Z: "Füze sistemi istiyorum. Gemiler füze atabilsin").
/// Güdümlü silahlar (homing &gt; 0) fırlatıcıdır: mermi deposundan değil füze stoğundan (Ship.Missiles) yer,
/// atmak için hedefe kilit gerekir (LockTime sn; ECM uzatır, tarayıcı kısaltır, algılayıcı menzili sınırlar).
/// Uçuşta: hızlanma evresi, ECM karıştırması (hedefini kaybeder), nokta savunma can düşürür (ağır füze 2-3 isabet ister).
/// Başlık türü filo için seçilir (Mech.MissileType), türler teknolojiyle açılır. Stok istasyonda parayla dolar.
/// </summary>
public static class Missiles
{
    public const float LockTime = 1.6f, LockDecay = 1.5f, JamPerEcm = 0.6f, BoostRate = 0.45f, BoostMax = 1.45f, StartSpeed = 0.65f;
    public const float PricePerTier = 6f, RetargetRange = 60f;
    public static readonly string[] TypeKeys = { "MISSILE_HE", "MISSILE_EMP", "MISSILE_AP" };

    public static bool IsLauncher(PartDef d) => d.IsGun && d.Homing > 0;
    public static bool IsStore(PartDef d) => d.HasTag("missile_store");

    /// <summary>Tasarımın füze stoğu: fırlatıcıların şarjörü + mühimmat depoları; teknoloji yalnız bizim gemilere.</summary>
    public static int Stock(ShipDesign d) =>
        d.Parts.Sum(p => IsLauncher(p.Def) ? Math.Max(4, p.Def.Magazine) : IsStore(p.Def) ? p.Def.Magazine : 0);

    public static int Max(Simulation sim, Ship s) =>
        (int)MathF.Round(s.MissileMax * (s.Faction == 0 && Research.Has(sim, "t_magazines") ? 1.5f : 1f));

    public static bool HasLauncher(Ship s) => s.MissileMax > 0;

    public static bool Unlocked(Simulation sim, MissileType t) => t switch
    {
        MissileType.Emp => sim.Mech.ResearchAll || Research.Has(sim, "t_missile_emp"),
        MissileType.Ap => sim.Mech.ResearchAll || Research.Has(sim, "t_missile_ap"),
        _ => true,
    };

    /// <summary>Geminin attığı başlık: bizimkiler filo seçimini, korsanlar çağa göre kimlikten türeyeni kullanır.</summary>
    public static MissileType TypeOf(Simulation sim, Ship s)
    {
        if (s.Faction == 0) return Unlocked(sim, (MissileType)sim.Mech.MissileType) ? (MissileType)sim.Mech.MissileType : MissileType.He;
        int era = Research.Era(sim);
        return era >= 3 && s.Id % 4 == 0 ? MissileType.Ap : era >= 2 && s.Id % 3 == 0 ? MissileType.Emp : MissileType.He;
    }

    /// <summary>Sıradaki açık başlığa geçer; döner: yeni tür.</summary>
    public static MissileType Cycle(Simulation sim)
    {
        for (int i = 1; i <= 3; i++)
        {
            var t = (MissileType)((sim.Mech.MissileType + i) % 3);
            if (Unlocked(sim, t)) { sim.Mech.MissileType = (int)t; return t; }
        }
        return (MissileType)sim.Mech.MissileType;
    }

    public static float DamageFactor(MissileType t) => t switch { MissileType.Emp => 0.55f, MissileType.Ap => 1.15f, _ => 1f };
    public static float TurnFactor(Simulation sim, Ship s, MissileType t) =>
        (t == MissileType.Ap ? 0.7f : 1f) * (s.Faction == 0 && Research.Has(sim, "t_guidance") ? 1.3f : 1f);
    /// <summary>Nokta savunmanın düşürmesi için gereken isabet.</summary>
    public static int HpOf(PartDef d) => d.HasTag("torpedo") ? 3 : d.Tier >= 4 && !d.HasTag("swarm") ? 2 : 1;

    public static float LockSeconds(Simulation sim, Ship s, Ship target)
    {
        float t = LockTime * (1f + 2f * Ecm.Evade(target));
        if (target.Design.Hull.SizeClass == 0) t *= 1.3f;
        if (s.Design.Parts.Any(p => p.Def.Category == PartCategory.Scanner)) t *= 0.7f;
        if (s.Faction == 0 && Research.Has(sim, "t_guidance")) t *= 0.6f;
        return t;
    }

    /// <summary>Kilit ilerlemesi (her kare, CombatModel): hedef değişince sıfırlanır, görüş yoksa düşer.</summary>
    public static void StepLock(Simulation sim, Ship s, Ship? target, float dt)
    {
        if (s.MissileMax <= 0) return;
        if (target is null || !Sensors.Sees(sim, s, target))
        {
            s.LockProgress = MathF.Max(0, s.LockProgress - LockDecay * dt);
            if (s.LockProgress <= 0) s.LockId = 0;
            return;
        }
        if (s.LockId != target.Id) { s.LockId = target.Id; s.LockProgress = 0; }
        s.LockProgress = MathF.Min(1f, s.LockProgress + dt / LockSeconds(sim, s, target));
    }

    public static bool Locked(Ship s, Ship? target) => target is not null && s.LockId == target.Id && s.LockProgress >= 1f;

    /// <summary>Fırlatıcı atabilir mi: stok var, hedefe kilit tamam (hedefsiz oyuncu güdümsüz atabilir), füze tasarrufu küçük hedefe atmaz.</summary>
    public static bool CanLaunch(Simulation sim, Ship s, Ship? target)
    {
        if (s.Missiles <= 0) return false;
        if (target is null) return s.Id == sim.PlayerShipId;
        if (s.Faction == 0 && sim.Mech.MissileSaver && (target.Ai == AiKind.Drone || target.Design.Hull.SizeClass == 0)) return false;
        return Locked(s, target);
    }

    /// <summary>Uçuş (her kare): hızlanma, ECM karıştırması, hedef ölünce yeniden hedefleme (güdüm teknolojisi).</summary>
    public static void Guide(Simulation sim, Projectile p, float dt)
    {
        float speed = p.Velocity.Length();
        if (p.BoostTo > 0 && speed < p.BoostTo && speed > 0.01f)
            p.Velocity *= MathF.Min(p.BoostTo / speed, 1f + BoostRate * dt * (p.BoostTo / speed));
        if (p.HomingTargetId is not int id) return;
        var tgt = sim.FindShip(id);
        if (tgt is null || tgt.Destroyed)
        {
            p.HomingTargetId = p.Faction == 0 && Research.Has(sim, "t_guidance") ? NearestHostile(sim, p)?.Id : null;
            return;
        }
        float ecm = Ecm.Evade(tgt);
        if (ecm <= 0 || Vector2.DistanceSquared(tgt.Position, p.Position) > 40f * 40f) return;
        // belirlenimci zar: kare ve konumdan
        uint h = unchecked((uint)(sim.Clock.Tick * 2654435761L) ^ (uint)(p.OwnerId * 97) ^ (uint)(int)(p.Position.X * 13 + p.Position.Y * 7));
        if ((h % 10000) / 10000f < ecm * JamPerEcm * dt) { p.HomingTargetId = null; p.Jammed = true; sim.Mech.MissilesJammed++; }
    }

    private static Ship? NearestHostile(Simulation sim, Projectile p)
    {
        Ship? best = null; float bd = RetargetRange * RetargetRange;
        var cand = sim.QueryBuffer; cand.Clear();
        sim.Grid.Query(p.Position, RetargetRange, cand);
        foreach (var o in cand)
        {
            if (o.Destroyed || o.Disabled || o.Faction == p.Faction) continue;
            float d = Vector2.DistanceSquared(o.Position, p.Position);
            if (d < bd) { bd = d; best = o; }
        }
        return best;
    }

    /// <summary>Nokta savunma isabeti: can düşer; füze düştüyse true (listeden çıkarılır).</summary>
    public static bool PdHit(Simulation sim, Projectile p)
    {
        p.Hp--;
        if (p.Hp > 0) return false;
        if (p.Faction != 0) Career.Add(sim, "missiles_shot_down");
        return true;
    }

    public static float RestockPrice(Ship s)
    {
        int tier = s.Design.Parts.Where(p => IsLauncher(p.Def)).Select(p => p.Def.Tier).DefaultIfEmpty(1).Max();
        return PricePerTier * tier;
    }

    /// <summary>İstasyonda füze ikmali: filodaki eksikler, paranın yettiği kadar. Döner: (alınan füze, ödenen).</summary>
    public static (int Count, float Paid) Restock(Simulation sim)
    {
        int n = 0; float paid = 0;
        foreach (var s in sim.Ships.Where(s => s.Id == sim.PlayerShipId || s.Ai == AiKind.Wingman))
        {
            int max = Max(sim, s);
            float price = RestockPrice(s);
            while (s.Missiles < max && sim.Credits >= price) { s.Missiles++; sim.Credits -= price; paid += price; n++; }
        }
        return (n, paid);
    }

    /// <summary>Kare adımı: kayıttan stok yükle, limanda ikmal.</summary>
    public static void Step(Simulation sim)
    {
        var m = sim.Mech;
        if (sim.PlayerShip is not { } p) return;
        if (m.MissilePlayer != p.Id)
        {
            // yeni gemi ya da yükleme: teknoloji payı ve kayıtlı stok
            if (m.MissilePlayer == -1 && m.PlayerMissiles >= 0) p.Missiles = Math.Min(m.PlayerMissiles, Max(sim, p));
            else p.Missiles = Max(sim, p);
            m.MissilePlayer = p.Id;
        }
        m.PlayerMissiles = p.Missiles;
        if (sim.DockedStation(p) is not null)
        {
            if (!m.MissileDocked)
            {
                m.MissileDocked = true;
                var (n, paid) = Restock(sim);
                if (n > 0) m.LastRestock = $"{n}|{paid:0}";
            }
        }
        else m.MissileDocked = false;
    }
}

/// <summary>
/// Algılayıcı menzili (Cosmoteer GAP 5, görev 747): gemi yalnız algıladığı hedefe kilitlenir ve uzun menzilli silah atar.
/// Taban 90; tarayıcı parçası +35, uzun menzil tarayıcı +70; t_sensors bizim gemilere +15. Dost gemi görüyorsa paylaşılır.
/// </summary>
public static class Sensors
{
    public const float Base = 90f, PerScanner = 35f, PerLong = 70f, TechBonus = 15f, ShareRange = 220f;

    public static float Range(Simulation sim, Ship s)
    {
        float r = Base;
        var parts = s.Design.Parts;
        for (int i = 0; i < parts.Count; i++)
        {
            if (parts[i].Def.Category != PartCategory.Scanner || !s.IsPartAlive(i)) continue;
            r += parts[i].Def.HasTag("longscan") ? PerLong : PerScanner;
        }
        if (s.Faction == 0 && Research.Has(sim, "t_sensors")) r += TechBonus;
        if(s.Id==sim.PlayerShipId)r*=1+.05f*sim.Mech.CommandSkills[1];
        return r * Round21.StarSensor(sim) * Celestials.SensorFactor(sim) * BridgeOrders.Visibility(sim,s);
    }

    /// <summary>Tasarımın kâğıt üstü algılayıcı menzili (editör).</summary>
    public static float Range(ShipDesign d) =>
        Base + d.Parts.Sum(p => p.Def.Category != PartCategory.Scanner ? 0 : p.Def.HasTag("longscan") ? PerLong : PerScanner);

    public static bool Sees(Simulation sim, Ship s, Ship target)
    {
        float d2 = Vector2.DistanceSquared(s.Position, target.Position);
        float conceal = SpaceWeather.Visibility(sim.CurrentSystem,target.Position);
        float own = Range(sim, s) * Nebulae.DetectFactor(sim, target) * Celestials.DetectFactor(sim, target) * conceal;
        if (d2 <= own * own) return true;
        if (d2 > (own + ShareRange) * (own + ShareRange)) return false;
        // paylaşılan görüş: hedefi gören yakın dost
        foreach (var o in sim.Ships)
        {
            if (o == s || o.Faction != s.Faction || o.Destroyed || o.Disabled) continue;
            if (Vector2.DistanceSquared(o.Position, s.Position) > ShareRange * ShareRange) continue;
            float r = Range(sim, o) * conceal;
            if (Vector2.DistanceSquared(o.Position, target.Position) <= r * r) return true;
        }
        return false;
    }
}

/// <summary>
/// Ateş modları (Cosmoteer GAP 1, görev 745): 0 Serbest, 1 Yalnız hedef (amiral gemisinin seçtiği hedef), 2 Ateşi kes.
/// Amiral gemisi Mech.FireMode, filo grupları Mech.GroupFire[grup] kullanır. Nokta savunma her modda çalışır.
/// </summary>
public static class FireModes
{
    public const int Free = 0, TargetOnly = 1, Hold = 2;
    public static readonly string[] Keys = { "FIRE_FREE", "FIRE_TARGET", "FIRE_HOLD" };

    public static int Of(Simulation sim, Ship s)
    {
        if (s.Id == sim.PlayerShipId) return sim.Mech.FireMode;
        if (s.Ai != AiKind.Wingman) return Free;
        return sim.Mech.GroupFire.TryGetValue(s.Group, out int m) ? m : sim.Mech.GroupFire.GetValueOrDefault(-1);
    }

    /// <summary>group: -1 tüm filo (grup ayarlarını siler), 0 amiral gemisi, 1-5 kontrol grubu.</summary>
    public static void Set(Simulation sim, int group, int mode)
    {
        mode = Math.Clamp(mode, Free, Hold);
        if (group == 0) sim.Mech.FireMode = mode;
        else if (group < 0) { sim.Mech.GroupFire.Clear(); sim.Mech.GroupFire[-1] = mode; }
        else sim.Mech.GroupFire[group] = mode;
    }

    public static int Cycle(Simulation sim, int group)
    {
        int cur = group == 0 ? sim.Mech.FireMode : sim.Mech.GroupFire.GetValueOrDefault(group, sim.Mech.GroupFire.GetValueOrDefault(-1));
        Set(sim, group, (cur + 1) % 3);
        return (cur + 1) % 3;
    }

    public static bool Allows(Simulation sim, Ship s, Ship? target)
    {
        int mode = Of(sim, s);
        if (mode == Free) return true;
        if (mode == Hold) return false;
        if (target is null) return s.Id == sim.PlayerShipId;
        int? want = sim.PlayerShip?.Control.TargetId;
        return want == target.Id;
    }
}

/// <summary>
/// Kondansatör (Cosmoteer GAP 4, görev 746): enerji tamponu. Güç fazlasıyla dolar, güç açığında açığı kapatır
/// (Ship.CapFeed → PowerRatio), aşırı yüklemede (Ctrl+Y) şarj harcayıp ısıyı düşürür ve atışı hızlandırır.
/// </summary>
public static class Capacitors
{
    public const float ChargeRate = 1f, OverloadDrain = 6f, OverloadHeat = 0.6f, OverloadFire = 1.12f, IdleTrickle = 0.5f;

    public static bool IsCapacitor(PartDef d) => d.Capacity > 0;

    public static float Max(Ship s)
    {
        float m = 0;
        var parts = s.Design.Parts;
        for (int i = 0; i < parts.Count; i++) if (parts[i].Def.Capacity > 0 && s.IsPartAlive(i)) m += parts[i].Def.Capacity;
        return m;
    }

    public static float Max(ShipDesign d) => d.Parts.Sum(p => p.Def.Capacity);

    public static bool Feeding(Ship s) => s.Overload && s.Charge > 0;

    public static void Step(Ship s, float dt)
    {
        if (!s.HasCapacitor) return;
        float max = Max(s);
        s.CapFeed = 0;
        float surplus = s.CurrentStats.PowerOutput - s.CurrentStats.PowerDraw;
        if (surplus >= 0) s.Charge = MathF.Min(max, s.Charge + (surplus * ChargeRate + IdleTrickle) * dt);
        else if (s.Charge > 0)
        {
            float need = -surplus;
            s.CapFeed = need;
            s.Charge = MathF.Max(0, s.Charge - need * dt);
        }
        if (s.Overload && s.Charge > 0) s.Charge = MathF.Max(0, s.Charge - OverloadDrain * dt);
        if (s.Charge > max) s.Charge = max;
    }

    public static float Fraction(Ship s) { float m = Max(s); return m <= 0 ? 0 : s.Charge / m; }
}
