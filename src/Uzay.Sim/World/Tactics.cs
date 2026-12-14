using System.Numerics;
using Uzay.Sim.AI;
using Uzay.Sim.Flight;

namespace Uzay.Sim.World;

/// <summary>Düşman grubunun savaş niyeti (v0.44). Arayüz grubun üstünde gösterir.</summary>
public enum Intent : byte { None, Attack, Hold, Withdraw, Flee }

/// <summary>Mizaç: ırk ve role göre karar eşikleri. Raider korsan (çıkar peşinde, kaçar), Disciplined cumhuriyet,
/// Elusive Orun (vur kaç), Zealot Kül (çekilmez), Machine Örgü (ağ; kaçmaz, öğrenir), Guardian bekçi/adlı kaptan (çekilmez).</summary>
public enum Temper : byte { Raider, Disciplined, Elusive, Zealot, Machine, Guardian }

/// <summary>
/// Savaş yapay zekâsının taktik katmanı (v0.44; kullanıcı 13.12 20:26Z: "düşman geri çekilebilecek, kalabilecek, kullanıcı
/// güçlü ise direkt kaçmaya çalışacak"). Üç katman: (1) grup kararı burada, saniyede bir: algı menzilindeki oyuncu gücü ile
/// kendi gücünü tartar (BattlePower), mizacın eşiklerine göre Saldır / Mevzide kal / Geri çekil / Kaç seçer; karar en az
/// birkaç saniye sürer (titreme yok). (2) birey: PirateAi niyeti uygular (mevzide kovalamaz; çekilirken sağlamlar geri geri
/// ateş eder, yaralılar önden gider). (3) moral: Morale kayıpla kırılmayı sürdürür.
/// Kaçış sonsuz kovalamaca olmaz: kaçan en yakın kapıya gider, kapıda ya da 45 sn sonra sistemden çıkar. Kaçanlar komşu
/// sisteme sığınır (Mech.Escaped, haritada iz) ve oradaki kampa katılır. Kaçan gemi tam ödül vermez (FledShare).
/// </summary>
public static class Tactics
{
    public const float Sense = 200f;         // algı: bundan uzaktaki oyuncuya göre karar verilmez
    public const float DecisionTime = 6f;    // karar en az bu kadar sürer
    public const float WithdrawLimit = 20f;  // bu kadar çekildikten sonra hâlâ zayıfsa kaçar
    public const float FleeTime = 45f;       // kaçan gemi en geç bu sürede sistemden çıkar
    public const float GateReach = 14f;
    public const float FledShare = 0.3f;     // kaçan geminin kamp ödülündeki payı
    public const float AdaptPerLoss = 0.04f, AdaptMax = 0.28f; // Örgü: her kayıpta kalanlar güçlenir
    public const int EscapedCap = 8;

    /// <summary>Eşikler: güç payı (biz / toplam) bunun altındaysa kaç, çekil, mevzide kal.</summary>
    public static (float Flee, float Withdraw, float Hold) Limits(Temper t) => t switch
    {
        Temper.Raider => (0.22f, 0.34f, 0.44f),
        Temper.Disciplined => (0.12f, 0.26f, 0.38f),
        Temper.Elusive => (0.2f, 0.42f, 0f),
        _ => (0f, 0f, 0f),
    };

    public static Temper TemperOf(Simulation sim, Ship s)
    {
        if (s.Nemesis || sim.Mech.UniqueGuards.Contains(s.Id)) return Temper.Guardian;
        return s.Style switch { "orgu" => Temper.Machine, "kul" => Temper.Zealot, "orun" => Temper.Elusive, "mavi" or "kehribar" => Temper.Disciplined, _ => Temper.Raider };
    }

    public static Temper TemperOf(Simulation sim, IEnumerable<Ship> group)
    {
        Ship? first = null;
        foreach (var s in group) { if (s.Leader) return TemperOf(sim, s); first ??= s; }
        return first is null ? Temper.Raider : TemperOf(sim, first);
    }

    /// <summary>Saf karar: güç payı ve mizaçtan niyet. bold: meydan okunmuş ya da seçkin grup (eşikler yarıya iner).</summary>
    public static Intent Decide(Temper t, float share, Intent current, bool bold = false)
    {
        var (flee, withdraw, hold) = Limits(t);
        if (bold) { flee *= 0.5f; withdraw *= 0.5f; hold *= 0.5f; }
        float slack = current is Intent.Withdraw or Intent.Hold ? 0.06f : 0f; // geri dönmek için biraz daha güç ister
        if (share < flee) return Intent.Flee;
        if (share < withdraw + (current == Intent.Withdraw ? slack : 0)) return Intent.Withdraw;
        if (share < hold + (current == Intent.Hold ? slack : 0)) return Intent.Hold;
        return Intent.Attack;
    }

    public static bool Unbreakable(Simulation sim, int band)
    {
        if (BigBattle.IsArmada(sim, band)) return true; // armada lideri düşünce dağılmaz (büyük savaş, MVP eksik raporu madde 1)
        foreach (var s in sim.Ships) if (s.Band == band && !s.Destroyed) { var t = TemperOf(sim, s); return t is Temper.Machine or Temper.Guardian or Temper.Zealot; }
        return false;
    }

    /// <summary>Örgü ağı öğrenir: gruptaki her kayıp kalanların hasarını artırır. Morale.Apply'dan sonra çağrılır.</summary>
    public static void Apply(Simulation sim)
    {
        var m = sim.Mech;
        if (m.Bands.Count == 0) return;
        foreach (var b in m.Bands)
        {
            int alive = 0; bool machine = false;
            foreach (var s in sim.Ships) if (s.Band == b.Id && !s.Destroyed) { alive++; machine |= s.Style == "orgu"; }
            if (!machine || alive >= b.Size) continue;
            float k = 1f + MathF.Min(AdaptMax, (b.Size - alive) * AdaptPerLoss);
            foreach (var s in sim.Ships) if (s.Band == b.Id && !s.Destroyed) s.DamageBonus *= k;
        }
    }

    public static void Step(Simulation sim, float dt)
    {
        var m = sim.Mech;
        m.TacticClock += dt;
        if (m.TacticClock < 1f) return;
        float step = m.TacticClock; m.TacticClock = 0; m.TacticTime += step;
        StepFleeing(sim, step);
        if (sim.PlayerShip is not { Destroyed: false } p) return;

        float us = 0; bool usKnown = false;
        foreach (var g in sim.Ships.Where(s => s.Ai == AiKind.Pirate && s.Faction != 0 && s.Band != 0 && !s.Destroyed && !s.Disabled && !s.Routed && !s.Surrendered).GroupBy(s => s.Band).ToList())
        {
            var list = g.ToList();
            float near = list.Min(s => Vector2.Distance(s.Position, p.Position));
            float sense = Sense * Nebulae.DetectFactor(sim, p) * Celestials.DetectFactor(sim, p);
            m.Tactic.TryGetValue(g.Key, out var st);
            if (near > sense)
            {
                if (st.Intent != Intent.None && st.Intent != Intent.Attack) { Set(list, Intent.None); m.Tactic.Remove(g.Key); }
                continue;
            }
            if (!usKnown) { us = BattlePower.Of(sim.Ships.Where(s => s.Faction == 0 && !s.Destroyed && !s.Disabled && s.Ai != AiKind.Trader && Vector2.Distance(s.Position, p.Position) < Sense)); usKnown = true; }
            float them = BattlePower.Of(list);
            float share = us + them <= 0 ? 0.5f : them / (us + them);
            var temper = TemperOf(sim, list);
            bool bold = list.Any(s => s.CampCharge || s.Elite) || BigBattle.IsArmada(sim, g.Key);
            var want = Decide(temper, share, st.Intent, bold);
            if (st.Intent == Intent.Withdraw && want == Intent.Withdraw && m.TacticTime - st.Since > WithdrawLimit) want = Intent.Flee; // toparlanamadı
            if (want == st.Intent) continue;
            if (st.Intent != Intent.None && m.TacticTime - st.Since < DecisionTime && want != Intent.Flee) continue;
            m.Tactic[g.Key] = new TacticState(want, m.TacticTime, share);
            Set(list, want);
            string who = list.FirstOrDefault(s => s.Camp != 0) is { } cs ? Camps.Leader(sim, sim.CurrentSystem, cs.Camp - 1) : "";
            if (want == Intent.Flee) Flee(sim, list, who);
            else
            {
                if (want == Intent.Hold && temper == Temper.Raider) CallHelp(sim, list, p);
                if (st.Intent != Intent.None || want != Intent.Attack) m.LastTactic = $"{(int)want}|{list.Count}|{who}";
            }
        }
    }

    private static void Set(List<Ship> list, Intent i) { foreach (var s in list) s.Intent = i; }

    /// <summary>Mevzide kalan korsan yardım çağırır: sistemdeki öbür kamp oyuncunun üstüne gelir (grup başına bir kez).</summary>
    private static void CallHelp(Simulation sim, List<Ship> list, Ship p)
    {
        int camp = list[0].Camp; bool any = false;
        foreach (var s in sim.Ships)
            if (s.Ai == AiKind.Pirate && s.Faction == list[0].Faction && s.Camp != 0 && s.Camp != camp && !s.Destroyed && !s.Disabled && !s.Routed && !s.CampCharge
                && Vector2.Distance(s.Position, p.Position) < 900f)
            { s.CampCharge = true; s.CampPos = p.Position; any = true; }
        if (any) sim.Mech.LastTacticHelp = true;
    }

    private static void Flee(Simulation sim, List<Ship> list, string who)
    {
        var m = sim.Mech;
        var sys = sim.CurrentSystem;
        // en yakın kapı (grup merkezine göre); kapı yoksa açık uzaya
        var c = Vector2.Zero; foreach (var s in list) c += s.Position; c /= list.Count;
        Gate? gate = sys.Gates.OrderBy(g => Vector2.DistanceSquared(g.Position, c)).FirstOrDefault();
        foreach (var s in list)
        {
            s.Routed = true; s.RoutedFor = 0; s.FleeTo = gate?.Position;
            if (s.Camp != 0) m.CampFled[s.Camp - 1] = m.CampFled.GetValueOrDefault(s.Camp - 1) + 1;
        }
        if (gate is not null)
        {
            m.Escaped[gate.ToSystem] = Math.Min(EscapedCap, m.Escaped.GetValueOrDefault(gate.ToSystem) + list.Count);
            m.LastTactic = $"{(int)Intent.Flee}|{list.Count}|{who}|{gate.ToSystem}";
        }
        else m.LastTactic = $"{(int)Intent.Flee}|{list.Count}|{who}|-1";
        Career.Add(sim, "enemies_fled", list.Count);
    }

    private static void StepFleeing(Simulation sim, float step)
    {
        List<Ship>? gone = null;
        foreach (var s in sim.Ships)
        {
            if (!s.Routed || s.Destroyed || s.Faction == 0) continue;
            s.RoutedFor += step;
            if (s.RoutedFor > FleeTime || (s.FleeTo is { } to && Vector2.Distance(s.Position, to) < GateReach)) (gone ??= new()).Add(s);
        }
        if (gone is not null) foreach (var s in gone) sim.Remove(s);
    }

    /// <summary>Kaçan gemi: kapısı varsa oraya, yoksa oyuncudan uzağa. Dönüp ateş etmez.</summary>
    public static void FleeThink(Ship ship, Simulation sim)
    {
        ref var c = ref ship.Control;
        Vector2 dir;
        if (ship.FleeTo is { } to) dir = to - ship.Position;
        else dir = ship.Position - (sim.PlayerShip?.Position ?? Vector2.Zero);
        if (dir.LengthSquared() < 0.01f) dir = new Vector2(1, 0);
        c.TargetAngle = MathF.Atan2(dir.Y, dir.X);
        c.Thrust = 1; c.Strafe = 0; c.Fire = false; c.TargetId = null;
    }

    /// <summary>Niyetin bireysel uygulaması. true dönerse PirateAi olağan dövüşü atlar.</summary>
    public static bool Think(Ship ship, Simulation sim, Ship target, float dist, float range, float aim)
    {
        ref var c = ref ship.Control;
        switch (ship.Intent)
        {
            case Intent.Hold:
                if (ship.CampCharge) return false;
                // mevzi: yerinden ayrılmaz, menzile gireni vurur, uzaklaşanı kovalamaz
                c.TargetAngle = aim;
                var home = ship.Camp != 0 ? ship.CampPos : ship.Position;
                var back = home - ship.Position;
                c.Thrust = back.Length() > 25f && dist > range ? 0.5f : dist < range * 0.4f ? -0.5f : 0f;
                if (back.Length() > 25f && dist > range) c.TargetAngle = MathF.Atan2(back.Y, back.X);
                c.Strafe = (ship.Id % 2 == 0 ? 0.4f : -0.4f);
                c.Fire = dist < range * 0.95f && MathF.Abs(Angles.Delta(ship.Angle, aim)) < 0.25f;
                return true;
            case Intent.Withdraw:
                bool hurt = ship.HullHp < ship.HullMax * 0.5f;
                if (hurt || dist > range * 1.4f)
                {
                    // yaralılar önden: hedeften uzağa tam yol
                    var away = ship.Position - target.Position;
                    c.TargetAngle = MathF.Atan2(away.Y, away.X); c.Thrust = 1; c.Strafe = 0; c.Fire = false;
                }
                else
                {
                    // sağlamlar örter: yüzü hedefe dönük geri geri, ateş ederek
                    c.TargetAngle = aim; c.Thrust = -1f; c.Strafe = (ship.Id % 2 == 0 ? 0.5f : -0.5f);
                    c.Fire = dist < range * 0.95f && MathF.Abs(Angles.Delta(ship.Angle, aim)) < 0.3f;
                }
                return true;
            default: return false;
        }
    }

    /// <summary>Örgü (robot) sistemi mi: tehlikeli bölgelerin dörtte biri ağın elinde.</summary>
    public static bool MachineSystem(Simulation sim, StarSystem sys) =>
        sim.NpcDesigns.ContainsKey("orgu_igne") && Camps.Level(sim, sys) >= 2 && unchecked((uint)(sim.Galaxy.Seed * 7919 + sys.Id * 104729)) % 4 == 0;

    /// <summary>Sisteme girişte: buraya kaçmış gemiler ilk kampa katılır. Kaç gemi katıldı.</summary>
    public static int TakeEscaped(Simulation sim)
    {
        var m = sim.Mech;
        if (!m.Escaped.TryGetValue(sim.CurrentSystem.Id, out int n) || n <= 0) return 0;
        m.Escaped.Remove(sim.CurrentSystem.Id);
        return n;
    }
}

public readonly record struct TacticState(Intent Intent, float Since, float Share);
