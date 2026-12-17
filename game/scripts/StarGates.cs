using Godot;
using Uzay.Sim;
using Uzay.Sim.World;

namespace Uzay.Game;

/// <summary>Shared authored gate layers. The opening radius matches the simulation's jump radius.</summary>
internal static class StarGates
{
    private static readonly Color Cyan = new("6bfff9");
    private static readonly Color Locked = new("ff5447");
    private static readonly Color Permit = new("ffbe55");

    private static void Layer(CanvasItem canvas, string name, Vector2 center, float span, float angle, Color tint)
    {
        var texture = GridArt.Get(name);
        canvas.DrawSetTransform(center, angle, Vector2.One);
        canvas.DrawTextureRect(texture, new Rect2(-span * .5f, -span * .5f, span, span), false, tint);
        canvas.DrawSetTransform(Vector2.Zero, 0, Vector2.One);
    }

    private static void Assembly(CanvasItem canvas, Vector2 center, float span, float phase, Color metal,
                                 Color glow, float power, bool blocked, float charge = 0, float pulse = 0)
    {
        // The six emitters stay fixed to the frame. The inner rail and the field counter-rotate.
        if (blocked) phase = 0;
        float orientation = -.055f * phase;
        float energy = Mathf.Clamp(power + .42f * charge + .28f * pulse, 0, 1);
        if (!blocked && energy > 0)
        {
            Layer(canvas, "gate_flux", center, span, phase * .51f, new Color(Colors.White, energy));
            if (charge > 0)
                Layer(canvas, "gate_flux", center, span * (1 - .56f * charge), -phase * .8f,
                      new Color(Cyan, charge));
        }
        Layer(canvas, "gate_frame", center, span, orientation, metal);
        Layer(canvas, "gate_rotor", center, span, -phase * .18f, glow.Lightened(.28f));
        if (energy > 0)
            Layer(canvas, "gate_lamps", center, span, orientation, new Color(glow, .57f + .43f * energy));
        if (blocked)
            Layer(canvas, "gate_seal", center, span, 0, Locked);
        if (pulse > 0)
            Layer(canvas, "gate_flux", center, span * (2.4f - 1.4f * pulse), phase * .31f,
                  new Color(Colors.White, pulse));
    }

    internal static (string, Color) Flight(WorldDecor world, Gate gate, Simulation sim, Vector2 center,
                                          float radius, float phase)
    {
        var dest = sim.Galaxy[gate.ToSystem];
        float charge = world.ChargeGate == gate.Id ? world.Charge : 0;
        float pulse = world.PulseGate == gate.Id ? world.Pulse : 0;
        bool active = world.HighlightGate == gate.Id || charge > 0 || pulse > 0;
        bool near = active || (world.PlayerPos is { } p &&
            System.Numerics.Vector2.DistanceSquared(p, gate.Position) < 60f * 60f);
        bool ancient = AncientGates.IsAncient(gate);
        bool closed = GateClosure.IsClosed(sim, gate);
        bool blocked = closed && GateClosure.Blocks(sim, gate);
        Color faction = ancient ? Cyan : Color.FromString(sim.Galaxy.Faction(sim.CurrentSystem.Owner).Color, Colors.Gray);
        Color metal = faction.Lightened(.78f).Darkened(near ? 0f : .14f);
        Color glow = blocked ? Locked : closed ? Permit : active || ancient ? Cyan : faction.Lightened(.45f);
        string label = (ancient ? "◈ " : "→ ") + (dest.Visited ? dest.Name : "?");
        if (closed)
            label += "  " + string.Format(TranslationServer.Translate(blocked ? "GATE_CLOSED" : "GATE_CLOSED_PASS"),
                                         sim.ClosedGates[gate.Id] / 60f);
        // The inner lip sits 165 units from the center on a 512-unit artboard.
        Assembly(world, center, radius * (512f / 165f), phase, metal, glow,
                 active ? .86f : near ? .65f : .42f, blocked, charge, pulse);
        return (label, closed || active ? glow : new Color(1, .92f, .8f));
    }

    internal static void Silent(CanvasItem canvas, Vector2 center, float span, bool awake, float time)
    {
        Assembly(canvas, center, span, awake ? time : 0, awake ? new Color("badee7") : new Color("675d59"),
                 awake ? Cyan : new Color("745f49"), awake ? 1 : 0, false);
    }

    internal static Color ChartColor(Simulation sim, Gate gate) =>
        GateClosure.Blocks(sim, gate) ? Locked : GateClosure.IsClosed(sim, gate) ? Permit :
        AncientGates.IsAncient(gate) ? Cyan : Colors.White;

    internal static void Chart(CanvasItem canvas, Vector2 center, Simulation sim, Gate gate, bool selected, float phase)
    {
        var color = ChartColor(sim, gate);
        // Small dedicated silhouette keeps the six emitters visible on the chart.
        Layer(canvas, "gate", center, 46, 0, color.Lightened(.18f));
        if (GateClosure.Blocks(sim, gate))
            Layer(canvas, "gate_seal", center, 46, 0, Locked);
        else if (selected)
            Layer(canvas, "gate_flux", center, 39, phase, color);
    }
}
