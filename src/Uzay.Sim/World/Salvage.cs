using System.Numerics;
using Uzay.Sim.AI;
using Uzay.Sim.Flight;

namespace Uzay.Sim.World;

/// <summary>Uzayda duran kargo: düşen gemilerin enkazı (karar 326, 330).</summary>
public sealed class Wreck
{
    public int Id { get; init; }
    public Vector2 Position { get; init; }
    public Dictionary<string, float> Cargo { get; init; } = new();
    /// <summary>Kalan ömür (sn). Bitince kaybolur.</summary>
    public float Life { get; set; }
    /// <summary>Oyuncunun kendi gemisinin enkazı: daha uzun durur, korsanlar yağmalar.</summary>
    public bool FromPlayer { get; init; }
    /// <summary>Kazıda kopan zengin parça (karar 365): küçük, kısa ömürlü, yanından geçince toplanır.</summary>
    public bool Fragment { get; init; }
    public float Total => Cargo.Values.Sum();
    /// <summary>Görsel (14.12 enkaz): enkazın kaldığı geminin gövdesi, ırk stili, açısı ve yarıçapı. Kayda yazılmaz; boşsa çizim tohumdan seçer.</summary>
    public string? Hull { get; init; }
    public string? Style { get; init; }
    public float Angle { get; init; }
    public float Radius { get; init; }
}

/// <summary>
/// Enkaz ve ganimet (karar 326: yakınlıkla toplama + ambar sınırı; karar 330: kaybedilen kargo enkazda kalır,
/// geri alınabilir ama korsanlar alabilir). Enkaz yalnız oyuncunun bulunduğu sistemde işler.
/// </summary>
public static class Salvage
{
    public const float PickupRange = 3f;
    public const float PirateLootRange = 10f;
    public const float PirateLootRate = 0.5f;
    public const float LootLife = 180f;
    public const float PlayerWreckLife = 900f;

    public static void Spill(Simulation sim,Ship ship,int part)
    {
        if((uint)part>=ship.Design.Parts.Count || ship.IsPartAlive(part) ||
           ship.Design.Parts[part].Def.Cargo<=0 || ship.CargoUsed<=0)return;
        float angle=ship.Angle+part*2.399963f;
        foreach(var (id,n) in RoomCargo.For(ship).UnloadDestroyed(part))
        {
            int count=Math.Clamp((int)MathF.Ceiling(n/6),1,5);
            for(int i=0;i<count;i++)
            {
                angle+=2.399963f;
                var dir=new Vector2(MathF.Cos(angle),MathF.Sin(angle));
                sim.CurrentSystem.Wrecks.Add(new Wreck {
                    Id=sim.NextWreckId++, FromPlayer=ship.Id==sim.PlayerShipId,
                    Position=ship.Position+dir*(ship.Design.Radius+Round19.PickupRange(ship)+3+i),
                    Fragment=true, Life=LootLife, Cargo=new(){[id]=n/count}
                });
            }
        }
    }

    /// <summary>Düşen gemiden enkaz bırak: oyuncunun ambarı, tüccarın taşıdığı mal, korsanın ganimet tablosu.</summary>
    public static Wreck? Drop(Simulation sim, Ship ship, bool isPlayer, Random rng)
    {
        var cargo = new Dictionary<string, float>();
        foreach (var (g, v) in ship.Cargo) if (v > 0.05f) cargo[g] = v;
        if (ship.Ai == AiKind.Trader && ship.Trade is { Good: { } tg, Amount: > 0 } run)
            cargo[tg] = cargo.GetValueOrDefault(tg) + run.Amount;
        if (ship.Ai == AiKind.Pirate)
        {
            // korsan ganimeti: çoğunlukla cevher, bazen kristal ya da alaşım
            double r = rng.NextDouble();
            if (r < 0.55) cargo["iron_ore"] = cargo.GetValueOrDefault("iron_ore") + 2 + rng.Next(4);
            else if (r < 0.8) cargo["crystal"] = cargo.GetValueOrDefault("crystal") + 1 + rng.Next(2);
            else if (r < 0.92) cargo["alloy"] = cargo.GetValueOrDefault("alloy") + 1 + rng.Next(2);
        }
        if (cargo.Count == 0) return null;
        var w = new Wreck
        {
            Id = sim.NextWreckId++, Position = ship.Position, Cargo = cargo,
            Life = isPlayer ? PlayerWreckLife : LootLife, FromPlayer = isPlayer,
            Hull = ship.Design.Hull.Custom ? null : ship.Design.Hull.Id, Style = ship.Style, Angle = ship.Angle, Radius = ship.Design.Radius,
        };
        sim.CurrentSystem.Wrecks.Add(w);
        return w;
    }

    /// <summary>Her adım: ömür, korsan yağması, oyuncunun toplaması. Toplananlar sim.Pickups'a yazılır.</summary>
    public static void Step(Simulation sim, float dt)
    {
        var list = sim.CurrentSystem.Wrecks;
        if (list.Count == 0) return;
        var player = sim.PlayerShip;
        float range=player==null?0:Round19.PickupRange(player)+player.Design.Radius+
            (BridgeOrders.Active(sim.Mech,4)?5:0);
        foreach (var w in list)
        {
            w.Life -= dt;
            if (w.FromPlayer && sim.Ships.Any(s => s.Ai == AiKind.Pirate && Vector2.Distance(s.Position, w.Position) < PirateLootRange))
                Take(w, PirateLootRate * dt);
            if (player is null || player.Destroyed) continue;
            if (Vector2.DistanceSquared(player.Position,w.Position)>range*range)continue;
            foreach (var g in w.Cargo.Keys.ToList())
            {
                float n = MathF.Min(w.Cargo[g], player.CargoFree);
                if (n <= 0.001f) break;
                player.AddCargo(g, n);
                if (w.Fragment) sim.Extraction.Record(ExtractionKind.Collection, player.Id, w.Id, g, w.Position, player.Position, n);
                w.Cargo[g] -= n;
                if (w.Cargo[g] <= 0.001f) w.Cargo.Remove(g);
                sim.Pickups.Add((g, n));
            }
        }
        list.RemoveAll(w => w.Life <= 0 || w.Total <= 0.001f);
    }

    private static void Take(Wreck w, float amount)
    {
        foreach (var g in w.Cargo.Keys.ToList())
        {
            float n = MathF.Min(w.Cargo[g], amount);
            w.Cargo[g] -= n;
            amount -= n;
            if (w.Cargo[g] <= 0.001f) w.Cargo.Remove(g);
            if (amount <= 0) return;
        }
    }
}
