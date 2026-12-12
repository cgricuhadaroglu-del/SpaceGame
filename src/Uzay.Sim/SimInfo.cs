[assembly: System.Runtime.CompilerServices.InternalsVisibleTo("Uzay.Sim.Tests")]
namespace Uzay.Sim;

public static class SimInfo
{
    /// <summary>Kayıt uyumluluğu için çekirdek sürümü (demo kaydı tam sürümde açılacak, karar 376).</summary>
    public const int SaveFormatVersion = 2; // 2: galaksi (seed, sistem durumu)
}
