namespace Uzay.Sim.Flight;

/// <summary>
/// Bir geminin o anki komutu. Oyuncu girdisi ya da yapay zekâ bunu doldurur.
/// Hibrit kontrol (karar 16): W/S ileri-geri itki, A/D yana kayma, burun hedef açıya döner.
/// </summary>
public struct ShipControl
{
    /// <summary>-1 (geri) .. 1 (ileri).</summary>
    public float Thrust;
    /// <summary>-1 (sol) .. 1 (sağ), gemiye göre.</summary>
    public float Strafe;
    /// <summary>Burnun bakması istenen dünya açısı (radyan). null = dönmeyi durdur.</summary>
    public float? TargetAngle;
}
