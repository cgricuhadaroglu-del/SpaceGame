using System.Numerics;
using Uzay.Sim.AI;
using Uzay.Sim.Combat;
using Uzay.Sim.Data;
using Uzay.Sim.Flight;
using Uzay.Sim.Ships;

namespace Uzay.Sim.World;

/// <summary>
/// Büyük filo savaşı ölçeği (MVP eksik raporu madde 1; karar Q463 savaş başına 200+ gemi, Q493 NPC filoları eşit ölçek,
/// Q511 dev filo savaşı "vay" anı). Yeni sistem değil: var olan armada ve cephe akınları çağla birlikte büyür ve karşısına
/// aynı ölçekte cumhuriyet savunma filosu çıkar. Böylece 200+ gemilik savaş, oyuncunun tek başına 200 gemi kurmasını
/// gerektirmez (kullanıcı 14.12 02:44Z: "yalnız 200 gemiye ulaşmak çok zor olmalı").
///
/// Filolar karışık boyutludur: çoğunluk küçük akıncı/avcı, her sekizinci gemi muhrip ya da kruvazör, geç çağda taşıyıcı ve
/// zırhlı amiral gemisi. Saflar sıra sıra dizilir (okunurluk: iki cephe karşı karşıya), uzak gemiler SimLod ile seyrek düşünür.
/// </summary>
/// <summary>Süren büyük savaşın dalga durumu (kayıtta Mech.Big).</summary>
public sealed record BigBattleState(int System, int Era, int Wave, float Timer, List<int>? Bands = null);

public static class BigBattle
{
    /// <summary>Armada korsan gemisi sayısı (tüm dalgalar), çağa göre (3. çağdan önce armada yok).</summary>
    public static int ArmadaSize(int era) => Waves(era).Sum();

    /// <summary>
    /// Armada dalgaları (karar Q486 evreler): öncü, ana gövde, ağır kanat, yedek. Dalgalar <see cref="WaveTime"/> saniyede bir
    /// ya da sahadaki armada üçte birin altına inince gelir; savaş böylece 10+ dakika sürer (Q485) ve sahada aynı anda
    /// 150-250 gemi bulunur (Q463).
    /// </summary>
    public static int[] Waves(int era) => era switch
    {
        <= 3 => new[] { 20, 18, 15, 12 },
        4 => new[] { 36, 32, 28, 24, 20 },
        _ => new[] { 55, 50, 45, 40, 35, 30 },
    };

    /// <summary>Sahadaki dalga %10'un altına inince sıradaki dalga en geç bu kadar sonra gelir (kısa soluklanma).</summary>
    public const float Breather = 30f;

    public const float WaveTime = 150f;

    /// <summary>Armada gemilerinin dayanıklılık çarpanı (armada gazileri): savunma ile denk bir savaş için.</summary>
    public const float ArmadaTough = 1.0f;

    /// <summary>Armadaya karşı cumhuriyet savunma filosu: her korsan dalgasının bu oranı (oyuncu filosu farkı kapatır).</summary>
    public const float DefenseShare = 0.6f;

    /// <summary>Cephe akını çağ çarpanı: 1. çağda 1, her çağ +0,6 (5. çağda 3,4 kat).</summary>
    public static float FrontScale(int era) => 1f + 0.6f * (Math.Clamp(era, 1, Research.MaxEra) - 1);

    /// <summary>Savunma gemilerinin ömrü (sn): savaş bitince çekilirler.</summary>
    public const float DefenderLife = 600f;

    /// <summary>Sıra aralığı (birim): gemi yarıçapının iki katından az olmaz.</summary>
    public const float RowGap = 11f;

    /// <summary>Korsan armadası: verilen merkezde karışık boyutlu korsan filosu. Döner: doğan gemilerin kimlikleri.</summary>
    public static List<int> SpawnPirates(Simulation sim, Vector2 center, float facing, int count, int era) => SpawnPirates(sim, center, facing, count, era, out _);

    public static List<int> SpawnPirates(Simulation sim, Vector2 center, float facing, int count, int era, out int band)
    {
        var ids = new List<int>();
        band = 0;
        if (sim.PirateDesign is null || count <= 0) return ids;
        band = ++sim.Mech.BandSerial;
        var heavy = HeavyPool(sim, era, pirate: true);
        string style = sim.Galaxy.Def.Factions.FirstOrDefault(f => f.Kind == FactionKind.Pirate)?.ArtStyle ?? "";
        int leader = 0;
        // korsan armadası yalnız akıncı değildir: ele geçirilmiş tersane gemileri (hafif) ve her sekizinci gemi ağır
        var light = sim.ShipyardDesigns.Where(d => d.Parts.Any(x => x.Def.IsGun) && d.Hull.SizeClass <= 1)
            .OrderBy(d => d.Blueprint.Id, StringComparer.Ordinal).ToList();
        foreach (var (pos, i) in Rows(center, facing, count))
        {
            Ship? s;
            if (heavy.Count > 0 && i % 8 == 7)
            {
                s = sim.Spawn(RaceKit.For(sim, heavy[(i / 8) % heavy.Count], style, always: true), pos, facing, 1, AiKind.Pirate);
                s.Style = style;
            }
            else if (light.Count > 0 && i % 3 != 0)
            {
                s = sim.Spawn(RaceKit.For(sim, light[i % light.Count], style, always: i % 2 == 0), pos, facing, 1, AiKind.Pirate);
                s.Style = style;
            }
            else s = sim.SpawnPirateAt(pos, facing);
            if (s is null) continue;
            s.Band = band;
            if (leader == 0) { s.Leader = true; leader = s.Id; Nemesis.OnWarband(sim, s); }
            ids.Add(s.Id);
        }
        if (ids.Count > 0) sim.Mech.Bands.Add(new BandInfo(band, ids.Count, leader, false));
        return ids;
    }

    /// <summary>
    /// Hedefi olmayan armada gemisi ilerler (PirateAi.Think çağırır): 400 birimdeki en yakın düşmana, yoksa oyuncuya doğru.
    /// Armada yerinde beklemez; savunma da devriye yapay zekâsıyla 400 birimden karşılar.
    /// </summary>
    public static bool Advance(Ship ship, Simulation sim)
    {
        if (ship.Band == 0 || sim.Mech.Big is not { Bands: { } bands } || !bands.Contains(ship.Band)) return false;
        var goal = CombatModel.FindNearestHostile(ship, sim, 400f)?.Position ?? sim.PlayerShip?.Position;
        if (goal is not { } g) return false;
        ref var c = ref ship.Control;
        var to = g - ship.Position;
        float d = to.Length();
        c.Fire = false; c.TargetId = null; c.Strafe = 0;
        if (d < 30f) { c.Thrust = 0; c.TargetAngle = null; return true; }
        float ang = MathF.Atan2(to.Y, to.X);
        c.TargetAngle = ang;
        c.Thrust = MathF.Cos(Angles.Delta(ship.Angle, ang)) > 0.8f ? 0.7f : 0f;
        return true;
    }

    /// <summary>Cumhuriyet savunma filosu (devriye yapay zekâsı, sistemin sahibinin üslubunda).</summary>
    public static List<int> SpawnDefenders(Simulation sim, Vector2 center, float facing, int count, int era)
    {
        var ids = new List<int>();
        var light = sim.ShipyardDesigns.Where(d => d.Parts.Any(x => x.Def.IsGun) && d.Hull.SizeClass <= 1).ToList();
        if (light.Count == 0) light = sim.ShipyardDesigns.Where(d => d.Parts.Any(x => x.Def.IsGun)).ToList();
        if (light.Count == 0 && sim.BasicDesign is { } b) light.Add(b);
        if (light.Count == 0 || count <= 0) return ids;
        var heavy = HeavyPool(sim, era, pirate: false);
        var owner = sim.Galaxy.Faction(sim.CurrentSystem.Owner);
        string style = owner.Kind == FactionKind.Republic ? owner.ArtStyle
            : sim.Galaxy.Def.Factions.FirstOrDefault(f => f.Kind == FactionKind.Republic)?.ArtStyle ?? "";
        foreach (var (pos, i) in Rows(center, facing, count))
        {
            var d = heavy.Count > 0 && i % 6 == 5 ? heavy[(i / 6) % heavy.Count] : light[i % light.Count];
            var s = sim.Spawn(RaceKit.For(sim, d, style), pos, facing, 0, AiKind.Patrol);
            s.Style = style;
            s.PatrolLife = DefenderLife;
            ids.Add(s.Id);
        }
        return ids;
    }

    /// <summary>Çağa göre ağır gemiler: 3. çağ muhrip/kruvazör, 4. çağ + taşıyıcı, 5. çağ + zırhlı.</summary>
    public static List<ShipDesign> HeavyPool(Simulation sim, int era, bool pirate)
    {
        int maxClass = era >= 5 ? 4 : era >= 4 ? 3 : era >= 2 ? 2 : 1;
        return sim.ShipyardDesigns.Where(d => d.Parts.Any(x => x.Def.IsGun) && d.Hull.SizeClass >= 2 && d.Hull.SizeClass <= maxClass)
            .OrderBy(d => d.Hull.SizeClass).ThenBy(d => d.Blueprint.Id, StringComparer.Ordinal).ToList();
    }

    /// <summary>Sıra düzeni: cepheye dik satırlar, her satır en çok 12 gemi, satırlar geriye doğru.</summary>
    public static IEnumerable<(Vector2 Pos, int Index)> Rows(Vector2 center, float facing, int count)
    {
        var fwd = new Vector2(MathF.Cos(facing), MathF.Sin(facing));
        var side = new Vector2(-fwd.Y, fwd.X);
        const int perRow = 12;
        for (int i = 0; i < count; i++)
        {
            int row = i / perRow, col = i % perRow;
            int inRow = Math.Min(perRow, count - row * perRow);
            float x = (col - (inRow - 1) / 2f) * RowGap + (row % 2) * RowGap * 0.5f;
            yield return (center + side * x - fwd * (row * RowGap * 1.2f), i);
        }
    }

    private static (Vector2 Anchor, Vector2 Away) Geometry(Simulation sim, Ship p)
    {
        var st = sim.NearestStation(p.Position);
        var anchor = st?.Position ?? p.Position;
        var away = Vector2.Normalize(anchor - p.Position + new Vector2(0.01f, 0.003f));
        return (anchor, away);
    }

    /// <summary>Armada sisteme girişte: ilk dalga ile savunma filosu karşı karşıya dizilir. Döner: armada gemileri.</summary>
    public static List<int> LaunchArmada(Simulation sim, int era)
    {
        if (sim.PlayerShip is not { } p) return new List<int>();
        var ids = SpawnWave(sim, p, era, 0, out int band);
        sim.Mech.Big = new BigBattleState(sim.CurrentSystem.Id, era, 1, WaveTime, new List<int> { band });
        return ids;
    }

    /// <summary>Bir dalga: korsanlar istasyonun ötesinden, savunma (cumhuriyet sistemindeyse) istasyonla armada arasından.</summary>
    public static List<int> SpawnWave(Simulation sim, Ship p, int era, int wave, out int band)
    {
        var (anchor, away) = Geometry(sim, p);
        float toStation = MathF.Atan2(-away.Y, -away.X);
        var w = Waves(era);
        int n = w[Math.Clamp(wave, 0, w.Length - 1)];
        // dalgalar biraz yandan gelir (cephe genişler, sahada okunur kalır)
        var side = new Vector2(-away.Y, away.X) * ((wave % 2 == 0 ? 1 : -1) * 60f * wave);
        var ids = SpawnPirates(sim, anchor + away * (260f + 30f * wave) + side, toStation, n, era, out band);
        foreach (var id in ids) if (sim.FindShip(id) is { } s) { Round13.Scale(sim, s); s.Toughness *= ArmadaTough; }
        if (Reputation.RepublicOf(sim, sim.CurrentSystem) is not null)
            SpawnDefenders(sim, anchor + away * 90f - side * 0.5f, toStation + MathF.PI, (int)MathF.Round(n * DefenseShare), era);
        return ids;
    }

    /// <summary>Bu akın armadanın bir dalgası mı.</summary>
    public static bool IsArmada(Simulation sim, int band) => band != 0 && sim.Mech.Big is { Bands: { } b } && b.Contains(band);

    /// <summary>Tüm dalgalar geldi mi (gelmediyse armada yenilmiş sayılmaz).</summary>
    public static bool WavesDone(Simulation sim) => sim.Mech.Big is not { } b || b.Wave >= Waves(b.Era).Length;

    /// <summary>Kare adımı: sıradaki dalga zamanı geldi mi (ya da sahadaki armada azaldı mı).</summary>
    public static void Step(Simulation sim, float dt)
    {
        if (sim.Mech.Big is not { } b) return;
        if (sim.Mech.Armada is not { Engaged: true, Ships: { } ids } a || b.System != sim.CurrentSystem.Id || sim.PlayerShip is not { } p)
        {
            if (sim.Mech.Armada is null) sim.Mech.Big = null; // savaş bitti ya da armada yok oldu
            return;
        }
        var w = Waves(b.Era);
        if (b.Wave >= w.Length) return;
        float t = b.Timer - dt;
        int alive = ids.Count(id => !Out(sim, sim.FindShip(id)));
        if (alive <= w[b.Wave - 1] / 10) t = MathF.Min(t, Breather);
        if (t > 0) { sim.Mech.Big = b with { Timer = t }; return; }
        var add = SpawnWave(sim, p, b.Era, b.Wave, out int band);
        bool last = b.Wave + 1 >= w.Length;
        sim.Mech.Armada = a with { Ships = ids.Concat(add).ToList(), Wave2 = a.Wave2 || last };
        sim.Mech.LastArmada = "wave2|" + add.Count;
        sim.Mech.Big = b with { Wave = b.Wave + 1, Timer = WaveTime, Bands = (b.Bands ?? new List<int>()).Append(band).ToList() };
    }

    /// <summary>Armada gemisi savaş dışı mı: yok, etkisiz ya da kaçıyor ve oyuncudan uzak (kaçan iki gemi armadayı sonsuza dek açık tutmasın).</summary>
    public static bool Out(Simulation sim, Ship? s) =>
        s is null || s.Destroyed || s.Disabled
        || s.Intent == Intent.Flee && (sim.PlayerShip is not { } p || Vector2.Distance(s.Position, p.Position) > FledRange);

    public const float FledRange = 300f;

    /// <summary>Savaştaki iki tarafın sayısı (arayüz güç çubuğu): dost (oyuncu + filo + devriye), düşman (korsan + yuva).</summary>
    public static (int Friends, int Foes) Sides(Simulation sim)
    {
        int f = 0, e = 0;
        foreach (var s in sim.Ships)
        {
            if (s.Destroyed || s.Disabled) continue;
            if (s.Ai is AiKind.Pirate or AiKind.Nest) { if (s.Intent != Intent.Flee) e++; }
            else if (s.Faction == 0 && (s.Ai is AiKind.Wingman or AiKind.Patrol || s.Id == sim.PlayerShipId)) f++;
        }
        return (f, e);
    }
}
