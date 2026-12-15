using System.Numerics;
using Uzay.Sim.AI;
using Uzay.Sim.Data;
using Uzay.Sim.Flight;

namespace Uzay.Sim.World;

/// <summary>Hikâye bildirimi (arayüz okuyup sıfırlar). Kind: stage (Stage yeni aşama), ending (Ending), hold_failed, ash_raid (Count), ash_hold (kapalı Kül sistemine giriş, Count nöbetçi).</summary>
public sealed record StoryReport(string Kind, int Stage = 0, string? Ending = null, int Count = 0);

/// <summary>
/// Ana hedef ve sonlar (görev 77-80; karar 350: hedef yavaş açılır, tam hali oyun ortasında; karar 351: 2-3 son;
/// karar 371: düz, kuru anlatım). Kadim parçalar (Lore) Sessiz Kapı'yı uyandırınca:
///   1. aşama: Orun karakoluna git; Orun kapının neden kapatıldığını anlatır.
///   2. aşama: Sessiz Kapı'nın yanındaki Kül izini incele (yavaşla, dur, oku).
///   3. aşama: Sessiz Kapı'da karar. Üç son:
///      - mühürle: ambarda 10 boşluk kırığı gerekir, harcanır. Kül baskınları biter.
///      - Orun'a bırak: anahtar Orun'a verilir; Orun itibarı ve kalıcı Orun koruması.
///      - aç: kapı tam açılır; 90 sn boyunca kapının yanında Kül dalgalarına dayan (120 birim içinde kal).
/// Uyanıştan sonra, son seçilene dek, Sessiz Kapı'ya 2 atlama ya da daha yakın sistemlerde Kül baskınları olur (görev 79).
/// Son seçilince oyun sürer (son ekranı kapanınca serbest oyun).
/// </summary>
public static class Story
{
    public const int StageOrun = 1, StageTrace = 2, StageChoice = 3, StageDone = 4;
    public const int SealShards = 10;
    public const float HoldTime = 90f;
    public const float HoldRange = 120f;
    public const float TraceOffset = 55f;
    public const float AshRaidInterval = 240f;
    public const int AshRaidReach = 2;
    public const int AshFaction = 3;
    public static readonly string[] Endings = { "seal", "orun", "open" };

    public static bool Active(Simulation sim) => sim.StoryStage is >= StageOrun and < StageDone;

    public static Station? OrunStation(Simulation sim) =>
        Species.RareSystem(sim) is { } rs ? rs.Stations.FirstOrDefault(s => s.Def.Kind == "alien") ?? rs.Stations.FirstOrDefault() : null;

    /// <summary>Kül izinin yeri: Sessiz Kapı'nın yanında, sabit kayma.</summary>
    public static Vector2? TracePosition(Simulation sim) =>
        Lore.SilentSystem(sim.Galaxy) is { } ss ? ss.MegaPosition + new Vector2(TraceOffset, -TraceOffset * 0.5f) : null;

    /// <summary>Lore uyanışı çağırır.</summary>
    public static void OnAwake(Simulation sim)
    {
        if (sim.StoryStage >= StageOrun) return;
        Advance(sim, StageOrun);
        if (Species.RareSystem(sim) is { } rs) rs.Known = true;
        sim.AshTimer = AshRaidInterval * 0.5f;
    }

    private static void Advance(Simulation sim, int stage)
    {
        sim.StoryStage = stage;
        sim.LastStory = new StoryReport("stage", stage);
    }

    /// <summary>Hedef işareti: aşamaya göre bu sistemdeki hedef (yoksa null).</summary>
    public static Vector2? Target(Simulation sim)
    {
        switch (sim.StoryStage)
        {
            case StageOrun when Species.RareSystem(sim) == sim.CurrentSystem && OrunStation(sim) is { } os: return os.Position;
            case StageTrace or StageChoice when Lore.SilentSystem(sim.Galaxy) == sim.CurrentSystem:
                return sim.StoryStage == StageTrace ? TracePosition(sim) : sim.CurrentSystem.MegaPosition;
        }
        return null;
    }

    /// <summary>Hedef sistem (rota/harita için).</summary>
    public static StarSystem? TargetSystem(Simulation sim) => sim.StoryStage switch
    {
        StageOrun => Species.RareSystem(sim),
        StageTrace or StageChoice => Lore.SilentSystem(sim.Galaxy),
        _ => null,
    };

    /// <summary>3. aşamada Sessiz Kapı'nın yanında yavaş mı (karar paneli açılabilir)?</summary>
    public static bool AtChoice(Simulation sim) =>
        sim.StoryStage == StageChoice && sim.GateHold is null && MainStory.FinalReady(sim) && sim.PlayerShip is { } p && Lore.SilentSystem(sim.Galaxy) == sim.CurrentSystem
        && Vector2.Distance(p.Position, sim.CurrentSystem.MegaPosition) < Lore.SilentRange && p.Velocity.Length() < Lore.ReadSpeed;

    public static bool CanChoose(Simulation sim, string ending) => ending switch
    {
        "seal" => sim.PlayerShip is { } p && p.CargoOf(Species.RareGood) >= SealShards,
        "orun" or "open" => true,
        _ => false,
    };

    /// <summary>Oyuncunun kararı. "open" hemen bitmez: kapı tutma başlar.</summary>
    public static bool Choose(Simulation sim, string ending)
    {
        if (!AtChoice(sim) || !CanChoose(sim, ending)) return false;
        switch (ending)
        {
            case "seal":
                sim.PlayerShip!.AddCargo(Species.RareGood, -SealShards);
                Finish(sim, "seal");
                break;
            case "orun":
                Reputation.Add(sim, "orun", 30);
                Finish(sim, "orun");
                break;
            case "open":
                sim.GateHold = HoldTime;
                sim.AshTimer = 0; // ilk dalga hemen
                break;
        }
        return true;
    }

    private static void Finish(Simulation sim, string ending)
    {
        sim.Ending = ending;
        sim.GateHold = null;
        sim.StoryStage = StageDone;
        Career.Add(sim, "ending_" + ending);
        Codex.Unlock(sim, "ending:" + ending);
        sim.LastStory = new StoryReport("ending", StageDone, ending);
    }

    public static void Step(Simulation sim, float dt)
    {
        if (sim.StoryStage < StageOrun || sim.StoryStage >= StageDone || sim.PlayerShip is not { } p) return;
        switch (sim.StoryStage)
        {
            case StageOrun:
                if (Species.RareSystem(sim) == sim.CurrentSystem && OrunStation(sim) is { } os
                    && Vector2.Distance(p.Position, os.Position) < os.Def.Radius * 2.5f)
                    Advance(sim, StageTrace);
                break;
            case StageTrace:
                if (Lore.SilentSystem(sim.Galaxy) == sim.CurrentSystem && TracePosition(sim) is { } tp
                    && Vector2.Distance(p.Position, tp) < Lore.ReadRange && p.Velocity.Length() < Lore.ReadSpeed)
                {
                    sim.TraceProgress += dt / Lore.ReadTime;
                    if (sim.TraceProgress >= 1f) { sim.TraceProgress = 0; Codex.Unlock(sim, "species:ash"); Advance(sim, StageChoice); }
                }
                else sim.TraceProgress = 0;
                break;
        }
        StepHold(sim, p, dt);
        StepAsh(sim, p, dt);
    }

    private static void StepHold(Simulation sim, Ship p, float dt)
    {
        if (sim.GateHold is not { } hold) return;
        bool inside = Lore.SilentSystem(sim.Galaxy) == sim.CurrentSystem && Vector2.Distance(p.Position, sim.CurrentSystem.MegaPosition) < HoldRange;
        if (!inside || p.Destroyed)
        {
            sim.GateHold = null;
            sim.LastStory = new StoryReport("hold_failed", sim.StoryStage);
            return;
        }
        hold -= dt;
        if (hold <= 0)
        {
            foreach (var s in sim.Ships.Where(s => s.Faction == AshFaction && !s.Destroyed)) s.HullHp = 0; // kapı açılınca gölgeler dağılır
            Finish(sim, "open");
            return;
        }
        sim.GateHold = hold;
    }

    /// <summary>Kül baskını: Sessiz Kapı'ya yakın sistemlerde aralıkla; kapı tutulurken her 20 sn'de bir dalga.</summary>
    private static void StepAsh(Simulation sim, Ship p, float dt)
    {
        if (sim.AshDesign is null || !NearSilent(sim)) return;
        sim.AshTimer -= dt;
        if (sim.AshTimer > 0) return;
        bool holding = sim.GateHold is not null;
        sim.AshTimer = holding ? 20f : AshRaidInterval;
        if (sim.Ships.Count(s => s.Faction == AshFaction && !s.Destroyed) >= (holding ? 6 : 4)) return;
        int n = holding ? 2 : 2 + (sim.StoryStage >= StageChoice ? 1 : 0);
        for (int i = 0; i < n; i++)
        {
            float a = (float)(sim.EventRng.NextDouble() * MathF.Tau);
            var pos = p.Position + new Vector2(MathF.Cos(a), MathF.Sin(a)) * 70f;
            var s = sim.Spawn(sim.AshDesign, pos, a + MathF.PI, AshFaction, AiKind.Pirate);
            s.Style = "kul";
        }
        Career.Add(sim, "ash_raids");
        sim.LastStory = new StoryReport("ash_raid", sim.StoryStage, Count: n);
    }

    public static bool NearSilent(Simulation sim)
    {
        if (Lore.SilentSystem(sim.Galaxy) is not { } ss) return false;
        if (ss == sim.CurrentSystem) return true;
        var path = sim.Galaxy.Path(sim.CurrentSystem.Id, ss.Id);
        return path is not null && path.Count <= AshRaidReach;
    }
}
