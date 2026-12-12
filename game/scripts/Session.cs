using Uzay.Sim.Data;

namespace Uzay.Game;

/// <summary>Sahneler arası küçük paylaşılan durum (editör ↔ uçuş).</summary>
public static class Session
{
    /// <summary>Editörden "Uç" ile gelinince oyuncuya verilecek şablon.</summary>
    public static Blueprint? FlyBlueprint;
    /// <summary>Uçuştan B ile editöre gelinince açılacak şablon.</summary>
    public static Blueprint? EditBlueprint;
}
