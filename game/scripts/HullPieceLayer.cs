using Godot;

namespace Uzay.Game;

/// <summary>
/// Kopan bölümler simülasyondaki dönme merkezlerini ve ömürlerini korur.
/// </summary>
public partial class HullPieceLayer : Node2D
{
    public Main Main = null!;
    private bool _had;

    public override void _Process(double delta)
    {
        bool any = Main.Sim31 is { } sim && sim.Chunks.Count > 0;
        if (any || _had) QueueRedraw();
        _had = any;
    }

    public override void _Draw() => Wreckage.Debris(this, Main.Sim31);
}
