using Uzay.Sim;
using Uzay.Sim.Data;

namespace Uzay.Game;

/// <summary>Sahneler arası paylaşılan durum (uçuş ↔ atölye). Dünya sahne değişiminde kaybolmaz.</summary>
public static class Session
{
    /// <summary>Editörden "Uç" ile gelinince oyuncuya verilecek şablon.</summary>
    public static Blueprint? FlyBlueprint;
    /// <summary>Uçuştan B ile editöre gelinince açılacak şablon.</summary>
    public static Blueprint? EditBlueprint;

    /// <summary>Süren oyun dünyası (kredi, envanter, istasyon stokları). null = yeni oyun.</summary>
    public static Simulation? Sim;
    public static GameData? Data;
    /// <summary>Ana menü bu oturumda gösterildi mi (atölyeden dönüşte tekrar çıkmaz).</summary>
    public static bool TitleShown;

    /// <summary>
    /// Kum havuzu (F9): atölye her yerde açılır, parça sınırı ve ücret yok. Tasarım denemek için.
    /// Kapalıyken (kariyer) parçalar envanterden gelir, atölye yalnız istasyonda açılır.
    /// </summary>
    public static bool Sandbox;
}
