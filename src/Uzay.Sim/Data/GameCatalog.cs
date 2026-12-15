using System.Text.Json;
using System.Text.Json.Serialization;

namespace Uzay.Sim.Data;

/// <summary>
/// Yüklenen tüm veri kayıtları. Dosya okumayı motor katmanı yapar ve metni buraya verir;
/// böylece çekirdek Godot'un res:// sistemine bağlı kalmaz.
/// </summary>
public sealed class GameCatalog
{
    public static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) },
    };

    private readonly Dictionary<string, PartDef> _parts = new();
    private readonly Dictionary<string, HullDef> _hulls = new();

    public IReadOnlyDictionary<string, PartDef> Parts => _parts;
    public IReadOnlyDictionary<string, HullDef> Hulls => _hulls;

    public PartDef AddPartJson(string json, string source = "?") => AddPart(Parse<PartDef>(json, source));
    public HullDef AddHullJson(string json, string source = "?") => AddHull(Parse<HullDef>(json, source));

    public PartDef AddPart(PartDef part)
    {
        if (part.Width < 1 || part.Height < 1)
            throw new DataException($"Parça '{part.Id}': genişlik/yükseklik en az 1 olmalı.");
        if (part.Mass <= 0)
            throw new DataException($"Parça '{part.Id}': kütle pozitif olmalı.");
        if (part.Shape is not null)
        {
            if (Array.IndexOf(Ships.CellShapes.Families, part.Shape) < 0 || part.Width != 1 || part.Height != 1)
                throw new DataException($"Parça '{part.Id}': biçim '{part.Shape}' bilinmiyor ya da parça 1×1 değil.");
            Ships.CellShapes.PartFamily[part.Id] = part.Shape;
        }
        if (!_parts.TryAdd(part.Id, part))
            throw new DataException($"Parça kimliği iki kez tanımlı: '{part.Id}'.");
        return part;
    }

    public HullDef AddHull(HullDef hull)
    {
        if (hull.MountCellCount == 0)
            throw new DataException($"Gövde '{hull.Id}': yerleşimde hiç '#' hücresi yok.");
        if (hull.Mass <= 0)
            throw new DataException($"Gövde '{hull.Id}': kütle pozitif olmalı.");
        if (!_hulls.TryAdd(hull.Id, hull))
            throw new DataException($"Gövde kimliği iki kez tanımlı: '{hull.Id}'.");
        return hull;
    }

    public static T Parse<T>(string json, string source = "?")
    {
        try
        {
            return JsonSerializer.Deserialize<T>(json, JsonOptions)
                   ?? throw new DataException($"{source}: boş kayıt.");
        }
        catch (JsonException e)
        {
            throw new DataException($"{source}: JSON okunamadı: {e.Message}", e);
        }
    }

    public static string ToJson<T>(T value) => JsonSerializer.Serialize(value, JsonOptions);
}

public sealed class DataException : Exception
{
    public DataException(string message, Exception? inner = null) : base(message, inner) { }
}
