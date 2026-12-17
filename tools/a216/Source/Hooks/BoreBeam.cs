using Uzay.Game;
using Uzay.Sim;

namespace SpaceNext;

public static partial class Hooks
{
    public static void BoreBeam(CombatFx layer, Simulation? sim, float alpha) =>
        BoreEmitter.Draw(layer, sim, alpha, gentle || Settings.VfxScale < .45f);
}
