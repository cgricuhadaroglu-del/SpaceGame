using System.Numerics;
using Uzay.Sim.Data;

namespace Uzay.Sim.World;

public sealed record Planet(string Type, float Orbit, float Angle, float Size);

public sealed class Gate
{
    public required string Id { get; init; }
    public int System { get; init; }
    public int ToSystem { get; init; }
    public Vector2 Position { get; init; }
}

/// <summary>Bir yıldız sistemi: harita bilgisi + kendi istasyonları, taşları, kapıları (karar 28, 105, 362).</summary>
public sealed class StarSystem
{
    public int Id { get; init; }
    public required string Name { get; init; }
    public Vector2 MapPosition { get; init; }
    public required string StarType { get; init; }
    public Vector2 StarPosition { get; init; }
    public required string Owner { get; set; }
    /// <summary>Tehlike düzeyi 0-2. Korsan yuvası yok edilince bir düşer.</summary>
    public int Danger { get; set; }
    /// <summary>Korsan yuvası (korsan bölgesindeki sistemlerde).</summary>
    public bool HasNest { get; set; }
    public Vector2 NestPosition { get; set; }
    public bool NestDestroyed { get; set; }
    public bool NestAlive => HasNest && !NestDestroyed;
    /// <summary>Nadir kaynak bölgesi: uzaylı karakolu ve boşluk kırığı alanı.</summary>
    public bool RareZone { get; set; }
    /// <summary>Bulutsu (World.Nebulae), yoksa null.</summary>
    public Nebula? Nebula { get; set; }
    /// <summary>Tehlike bölgesi (World.Hazards), yoksa null.</summary>
    public Hazard? Hazard { get; set; }
    public List<Hazard> Weather { get; } = new();
    /// <summary>Megayapı (World.Lore): silent_gate, broken_ring, sun_cage; yoksa null.</summary>
    public string? Mega { get; set; }
    public Vector2 MegaPosition { get; set; }
    /// <summary>Halkasında kadim yazıt olan kapının kimliği (World.Lore).</summary>
    public string? InscribedGate { get; set; }
    /// <summary>Kadim kalıntının yeri (World.Lore), yoksa null.</summary>
    public Vector2? Ruin { get; set; }
    /// <summary>Sistem taraması yapıldı (karar 364).</summary>
    public bool Scanned { get; set; }
    public List<Planet> Planets { get; } = new();
    public List<Gate> Gates { get; } = new();
    public List<Station> Stations { get; } = new();
    public List<Asteroid> Asteroids { get; } = new();
    /// <summary>Uzayda duran enkaz/ganimet (kayıtta saklanır).</summary>
    public List<Wreck> Wrecks { get; } = new();

    /// <summary>Oyuncu bu sisteme girdi.</summary>
    public bool Visited { get; set; }
    /// <summary>Komşusuna gidildi: haritada soluk, ayrıntısı bilinmez (karar 327).</summary>
    public bool Known { get; set; }

    public Gate? GateTo(int system) => Gates.FirstOrDefault(g => g.ToSystem == system);
}

public sealed class Galaxy
{
    public int Seed { get; init; }
    public int GeneratorVersion { get; init; }
    /// <summary>Dünya düzeltme adımı (v0.57): 0 = eski kayıtların galaksisi (kadim ırk bölgesi yok), 1 = Kül ve Sayıcılar sistemleri var.
    /// Üretici sürümü değişmeden eklenen, eski kayıtları bozmayan adımlar bununla açılır; kayıt kendi değerini taşır.</summary>
    public int WorldRev { get; init; }
    public required GalaxyDef Def { get; init; }
    public List<StarSystem> Systems { get; } = new();
    public int StartSystem { get; set; }

    public StarSystem this[int id] => Systems[id];

    public IEnumerable<int> Neighbors(int system) => Systems[system].Gates.Select(g => g.ToSystem);

    public FactionDef Faction(string id) =>
        Def.Factions.FirstOrDefault(f => f.Id == id) ?? new FactionDef { Id = id, Kind = FactionKind.None };

    /// <summary>En kısa kapı yolu (atlama sayısı). onlyVisited: ara ve hedef sistemler ziyaret edilmiş olmalı.</summary>
    public List<int>? Path(int from, int to, bool onlyVisited = false)
    {
        var prev = new Dictionary<int, int> { [from] = from };
        var q = new Queue<int>();
        q.Enqueue(from);
        while (q.Count > 0)
        {
            int cur = q.Dequeue();
            if (cur == to) break;
            foreach (var n in Neighbors(cur))
            {
                if (prev.ContainsKey(n)) continue;
                if (onlyVisited && !Systems[n].Visited) continue;
                prev[n] = cur;
                q.Enqueue(n);
            }
        }
        if (!prev.ContainsKey(to)) return null;
        var path = new List<int>();
        for (int c = to; c != from; c = prev[c]) path.Add(c);
        path.Reverse();
        return path;
    }
}
