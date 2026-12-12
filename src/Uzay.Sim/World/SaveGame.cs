using System.Text.Json;
using Uzay.Sim.Data;
using Uzay.Sim.Flight;
using Uzay.Sim.Ships;

namespace Uzay.Sim.World;

/// <summary>
/// Kayıt dosyası (dilim). Dünya tanımı (economy.json) kayda girmez; yalnız değişen durum girer:
/// kredi, depo, oyuncu gemisi (şablonu gömülü, oyuncu tasarımları kaybolmasın), kargo, hasar,
/// istasyon stokları ve taşların kalan madeni.
/// Varsayım: korsanlar ve uçuştaki mermiler kaydedilmez; yüklenince sahne temiz başlar.
/// </summary>
public sealed record SaveGame
{
    public int Version { get; init; } = SimInfo.SaveFormatVersion;
    public string SavedAt { get; init; } = "";
    public float Credits { get; init; }
    public Dictionary<string, int> Inventory { get; init; } = new();
    public int PiratesKilled { get; init; }
    public ShipSave? Player { get; init; }
    public List<StationSave> Stations { get; init; } = new();
    public List<AsteroidSave> Asteroids { get; init; } = new();
}

public sealed record ShipSave
{
    public required Blueprint Blueprint { get; init; }
    public float X { get; init; }
    public float Y { get; init; }
    public float Angle { get; init; }
    public float HullHp { get; init; }
    public float Shield { get; init; }
    public float[] PartHp { get; init; } = Array.Empty<float>();
    public Dictionary<string, float> Cargo { get; init; } = new();
}

public sealed record StationSave(string Id, Dictionary<string, float> Stock);
public sealed record AsteroidSave(int Id, float Amount);

public sealed class SaveException(string message) : Exception(message);

public static class SaveSystem
{
    public static SaveGame Capture(Simulation sim, string savedAt = "")
    {
        ShipSave? player = null;
        if (sim.PlayerShip is { } p)
        {
            player = new ShipSave
            {
                Blueprint = p.Design.Blueprint,
                X = p.Position.X,
                Y = p.Position.Y,
                Angle = p.Angle,
                HullHp = p.HullHp,
                Shield = p.Shield,
                PartHp = p.PartHp.ToArray(),
                Cargo = p.Cargo.ToDictionary(kv => kv.Key, kv => kv.Value),
            };
        }
        return new SaveGame
        {
            SavedAt = savedAt,
            Credits = sim.Credits,
            Inventory = sim.Inventory.Where(kv => kv.Value > 0).ToDictionary(kv => kv.Key, kv => kv.Value),
            PiratesKilled = sim.PiratesKilled,
            Player = player,
            Stations = sim.Stations.Select(s => new StationSave(s.Id, s.Market.ToDictionary(m => m.Good, m => m.Stock))).ToList(),
            Asteroids = sim.Asteroids.Where(a => a.Amount < a.StartAmount).Select(a => new AsteroidSave(a.Id, a.Amount)).ToList(),
        };
    }

    /// <summary>
    /// Kaydı, SetupWorld ile kurulmuş bir dünyaya uygular. Gemi şablonu artık kurulamıyorsa
    /// (veri değişti) temel gemi en yakın istasyonda verilir; bilinmeyen istasyon/mal/taş yok sayılır.
    /// </summary>
    public static void Restore(Simulation sim, SaveGame save, GameCatalog catalog, BuildSettings? build = null)
    {
        if (save.Version > SimInfo.SaveFormatVersion)
            throw new SaveException($"Kayıt daha yeni bir sürümden ({save.Version} > {SimInfo.SaveFormatVersion}).");

        foreach (var s in sim.Ships.ToList()) sim.Remove(s);
        sim.Credits = save.Credits;
        sim.Inventory.Clear();
        foreach (var (id, n) in save.Inventory) if (n > 0) sim.Inventory[id] = n;
        sim.PiratesKilled = save.PiratesKilled;

        foreach (var ss in save.Stations)
        {
            var st = sim.FindStation(ss.Id);
            if (st is null) continue;
            foreach (var (good, stock) in ss.Stock)
                if (st.Entry(good) is { } m) m.Stock = stock;
        }
        var rocks = sim.Asteroids.ToDictionary(a => a.Id);
        foreach (var a in save.Asteroids)
            if (rocks.TryGetValue(a.Id, out var rock)) rock.Amount = Math.Clamp(a.Amount, 0, rock.StartAmount);

        Ship? ship = null;
        if (save.Player is { } ps)
        {
            var r = ShipBuilder.Build(ps.Blueprint, catalog, build);
            if (r.Design is not null)
            {
                ship = sim.Spawn(r.Design, new System.Numerics.Vector2(ps.X, ps.Y), ps.Angle, 0);
                if (ps.PartHp.Length == ship.PartHp.Length)
                {
                    for (int i = 0; i < ps.PartHp.Length; i++)
                    {
                        if (ps.PartHp[i] <= 0) ship.DestroyPart(i);
                        else ship.PartHp[i] = ps.PartHp[i];
                    }
                }
                ship.HullHp = Math.Clamp(ps.HullHp, 1, ship.HullMax);
                ship.Shield = Math.Clamp(ps.Shield, 0, ship.ShieldMax);
                foreach (var (g, a) in ps.Cargo) ship.AddCargo(g, a);
            }
        }
        if (ship is null && sim.BasicDesign is not null)
        {
            var st = sim.NearestStation(save.Player is { } p2 ? new System.Numerics.Vector2(p2.X, p2.Y) : System.Numerics.Vector2.Zero);
            ship = sim.Spawn(sim.BasicDesign, st?.Position ?? System.Numerics.Vector2.Zero, 0, 0);
        }
        sim.PlayerShipId = ship?.Id;
    }

    public static string ToJson(SaveGame save) => JsonSerializer.Serialize(save, GameCatalog.JsonOptions);

    public static SaveGame FromJson(string json)
    {
        try
        {
            return JsonSerializer.Deserialize<SaveGame>(json, GameCatalog.JsonOptions)
                   ?? throw new SaveException("Kayıt boş.");
        }
        catch (JsonException e)
        {
            throw new SaveException($"Kayıt okunamadı: {e.Message}");
        }
    }
}
