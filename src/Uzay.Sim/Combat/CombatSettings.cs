using Uzay.Sim.Data;

namespace Uzay.Sim.Combat;

public enum DamageLayer { Shield, Armor, Hull }

/// <summary>
/// Savaş ayarları. Dosya: game/data/combat.json. Hasar sırası kalkan → zırh → gövde,
/// silah türüne göre çarpanlarla (karar 348). Yönlü kalkan yok.
/// </summary>
public sealed record CombatSettings
{
    public float ShieldVsKinetic { get; init; } = 0.5f;
    public float ShieldVsEnergy { get; init; } = 1.5f;
    public float ArmorVsKinetic { get; init; } = 1.0f;
    public float ArmorVsEnergy { get; init; } = 0.6f;
    public float HullVsKinetic { get; init; } = 1.0f;
    public float HullVsEnergy { get; init; } = 1.0f;
    public float ShieldVsExplosive { get; init; } = 0.6f;
    public float ArmorVsExplosive { get; init; } = 1.4f;
    public float HullVsExplosive { get; init; } = 1.2f;

    /// <summary>Hasar aldıktan sonra kalkan yenilenmesine kadar bekleme (sn).</summary>
    public float ShieldRegenDelay { get; init; } = 3f;
    /// <summary>Sabit silahların hedefe kayabildiği açı (derece), otomatik nişan (karar 347).</summary>
    public float GimbalDegrees { get; init; } = 12f;
    /// <summary>Taret bu açı farkının altındaysa ateş eder (derece).</summary>
    public float TurretAimToleranceDegrees { get; init; } = 4f;
    /// <summary>Otomatik hedef seçerken en uzun silah menzilinin katı.</summary>
    public float AutoTargetRangeFactor { get; init; } = 1.2f;
    /// <summary>Parça yok olunca taşan hasarın gövdeye geçen oranı.</summary>
    public float OverflowToHull { get; init; } = 1.0f;
    /// <summary>
    /// Bütün mermi hasarının katı (görev 81, oyuncu notu 13.12: "gemiler çabuk ölüyor"). Oranları bozmadan savaşları uzatır;
    /// kalkan dolumu da aynı katla çarpılır (yoksa kalkan göreli olarak güçlenirdi). Tehlike bölgeleri etkilenmez.
    /// </summary>
    public float DamageScale { get; init; } = 1.0f;

    public static CombatSettings Default { get; } = new();

    public float Multiplier(DamageType type, DamageLayer layer) => (type, layer) switch
    {
        (DamageType.Kinetic, DamageLayer.Shield) => ShieldVsKinetic,
        (DamageType.Energy, DamageLayer.Shield) => ShieldVsEnergy,
        (DamageType.Kinetic, DamageLayer.Armor) => ArmorVsKinetic,
        (DamageType.Energy, DamageLayer.Armor) => ArmorVsEnergy,
        (DamageType.Kinetic, DamageLayer.Hull) => HullVsKinetic,
        (DamageType.Energy, DamageLayer.Hull) => HullVsEnergy,
        (DamageType.Explosive, DamageLayer.Shield) => ShieldVsExplosive,
        (DamageType.Explosive, DamageLayer.Armor) => ArmorVsExplosive,
        (DamageType.Explosive, DamageLayer.Hull) => HullVsExplosive,
        _ => 1f,
    };
}
