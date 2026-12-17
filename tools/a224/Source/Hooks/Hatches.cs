using Godot;
using Uzay.Game;

namespace SpaceNext;

public static partial class Hooks
{
    // The engine supplies the current opening fraction and danger state.
    public static void Hatch196(CanvasItem target, Vector2 a, Vector2 b, float open, bool gate, bool locked)
    {
        var span = b - a;
        if (span.LengthSquared() < .0001f) return;
        DeckHatch.Draw(target, (a + b) * .5f, span.Angle(), DeckUnit * (gate ? .96f : DeckHatch.Width),
            open, locked, new Color("70d7ff"), gate);
    }
}
