using System.Numerics;
using Uzay.Sim.Data;

namespace Uzay.Sim.Combat;

public sealed class Projectile
{
    public int OwnerId { get; init; }
    public int Faction { get; init; }
    public float Damage { get; init; }
    public DamageType Type { get; init; }
    /// <summary>Hangi parçadan çıktı (görsel: şekil/iz/renk, karar 308).</summary>
    public string WeaponId { get; init; } = "";

    public Vector2 Position { get; set; }
    public Vector2 PrevPosition { get; set; }
    public Vector2 Velocity { get; set; }
    /// <summary>Kalan ömür (sn).</summary>
    public float Life { get; set; }
    /// <summary>Güdümlü: hedef gemi ve dönüş hızı (radyan/sn).</summary>
    public int? HomingTargetId { get; set; }
    public float Homing { get; init; }
    /// <summary>Silah boyutu (görev 137) ve iyon (görev 139).</summary>
    public int Size { get; init; }
    public bool Ion { get; init; }
    /// <summary>13. tur: ray (zırh deler), plazma (yanık), nova (zincir), akıllı (hedef değiştirir).</summary>
    public bool Rail { get; init; }
    public bool Plasma { get; init; }
    public bool Nova { get; init; }
    public bool Smart { get; init; }
    /// <summary>Silah kademesi (görsel boyut ve parıltı, görev 327).</summary>
    public int Tier { get; init; } = 1;
    /// <summary>Kaçırdığı (sıyırıp geçtiği) gemi (görev 138).</summary>
    public int Ignore { get; set; }
    /// <summary>Füze (tur 32): nokta savunma canı, hızlanma hedefi, başlık, karıştırıldı mı.</summary>
    public bool Missile { get; init; }
    public int Hp { get; set; } = 1;
    public float BoostTo { get; init; }
    public int Payload { get; init; }
    public bool Jammed { get; set; }
    /// <summary>v0.61: menzil hasarı (başlangıç ömrü ve menzil sonu çarpanı) ve atan silahın kaydı (katman çarpanları).</summary>
    public float Life0 { get; init; }
    public float RangeDamage { get; init; } = 1f;
    public PartDef? Gun { get; init; }

    public Vector2 InterpolatedPosition(float alpha) => Vector2.Lerp(PrevPosition, Position, alpha);
}

public enum CombatEventKind
{
    Fired,
    ShieldHit,
    Hit,
    PartDestroyed,
    ShipDestroyed,
    /// <summary>Kalkan çöktü (görev 333-334).</summary>
    ShieldBreak,
    /// <summary>Gövde karesi koptu (kare kare hasar).</summary>
    HullBreak,
    /// <summary>Gövdeden bir parça ayrıldı; Radius = kare sayısının karekökü.</summary>
    ChunkLost,
}

/// <summary>Görüntü/ses katmanı için olay (kıvılcım, patlama, ses). Simülasyonu etkilemez.</summary>
public readonly record struct CombatEvent(CombatEventKind Kind, Vector2 Position, int ShipId, int PartIndex = -1, DamageType Type = DamageType.Kinetic, string WeaponId = "", float Radius = 0, int SizeClass = 0);
