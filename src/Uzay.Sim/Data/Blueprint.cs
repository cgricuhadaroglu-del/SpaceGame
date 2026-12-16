namespace Uzay.Sim.Data;

/// <summary>
/// Gemi şablonu: gövde + yerleştirilmiş parçalar. Editör bunu JSON olarak kaydeder.
/// Dosya: game/data/ships/&lt;id&gt;.json (hazır şablonlar).
/// </summary>
public sealed record Blueprint
{
    public required string Id { get; init; }
    /// <summary>strings.csv anahtarı (ör. SHIP_LIGHT_SCOUT).</summary>
    public string NameKey { get; init; } = "";
    public required string Hull { get; init; }
    public List<PartPlacement> Parts { get; init; } = new();
    /// <summary>İsteğe bağlı çizilmiş gövde şekli ('#' dolu, '.' boş); null = şablon gövdenin kendi şekli (C13).</summary>
    public string[]? Shape { get; init; }
    public DeckPlan? Deck { get; init; }
    /// <summary>Savaş duruşu (tur 34, Cosmoteer GAP 2); null = varsayılan (orta mesafe, burun, yörüngesiz).</summary>
    public StanceDef? Stance { get; init; }
    /// <summary>Karo gövde görünümü (v0.44): benzersiz gemilerin kendi paleti (kor, yolcu, filiz, sur, gri); null = sahibinin stili.</summary>
    public string? Look { get; init; }
    /// <summary>Irka özel gemi (v0.57): "kehribar", "mavi", "korsan", "orun", "kul", "orgu"; null = ortak tersane tasarımı.
    /// Irk gemisi yalnız o ırkın filolarında ve tersanesinde çıkar (<see cref="World.RaceKit"/>).</summary>
    public string? Race { get; init; }
    /// <summary>Irk filosundaki yeri: "hauler", "corvette", "frigate", "cruiser", "battleship", "dreadnought"; null = boyuttan türetilir.</summary>
    public string? Role { get; init; }
}

/// <summary>Mesafe 0 yakın / 1 orta / 2 uzak; yön 0 burun / 1 yan / 2 kıç; yörünge.</summary>
public sealed record StanceDef(int Distance = 1, int Facing = 0, bool Orbit = false)
{
    public static readonly StanceDef Default = new();
}

/// <summary>
/// Serbest yerleşim (karar 20, 247; 12.12.2026 "tamamen serbest + soket"): konum ondalıklıdır.
/// </summary>
/// <param name="Part">Parça kimliği.</param>
/// <param name="X">Parça MERKEZİ, gövde ızgarası koordinatında (hücre birimi, 0 = gövdenin sol kenarı).</param>
/// <param name="Y">Parça merkezi, 0 = gövdenin üst kenarı.</param>
/// <param name="Rot">Saat yönünde 0, 90, 180, 270 derece.</param>
public sealed record PartPlacement(string Part, float X, float Y, int Rot = 0);
