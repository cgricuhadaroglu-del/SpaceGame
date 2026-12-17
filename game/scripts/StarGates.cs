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

    private static Rect2 Bounds(Vector2 center, float span) =>
        new(center - Vector2.One * (span * .5f), Vector2.One * span);

    // Each quadrant of the atlas is a complete stage of the light travelling
    // along the stepped rail. The hull and all emitters stay fixed to their cells.
    private static void Flux(CanvasItem canvas, Vector2 center, float span, int frame, Color tint)
    {
        var texture = GridArt.Get("gate_flux");
        var size = texture.GetSize() * .5f;
        var source = new Rect2(new Vector2(frame & 1, (frame >> 1) & 1) * size, size);
        canvas.DrawTextureRectRegion(texture, Bounds(center, span), source, tint);
    }

    private static void Assembly(CanvasItem canvas, Vector2 center, float span, float phase, Color metal,
                                 Color glow, float power, bool blocked, float charge = 0, float pulse = 0)
    {
        var rect = Bounds(center, span);
        float energy = Mathf.Clamp(power + .42f * charge + .28f * pulse, 0, 1);
        int frame = Mathf.FloorToInt(phase * 4);
        canvas.DrawTextureRect(GridArt.Get("gate_frame"), rect, false, metal);
        canvas.DrawTextureRect(GridArt.Get("gate_rotor"), rect, false, glow.Lightened(.28f));
        // Four fixed copper induction banks share the chassis footprint.
        // Only the signal responds to the simulation clock and gate status.
        canvas.DrawTextureRect(GridArt.Get("pr_portal_bus"), rect, false, metal);
        if (energy > 0)
        {
            float cycle = .68f + .22f * Mathf.Cos(phase * Mathf.Tau);
            float strength = blocked ? .78f : Mathf.Clamp(energy * cycle + charge + pulse, 0f, 1f);
            canvas.DrawTextureRect(GridArt.Get("pr_portal_phase"), rect, false, new Color(glow, strength));
        }
        if (energy > 0)
            canvas.DrawTextureRect(GridArt.Get("gate_lamps"), rect, false, new Color(glow, .65f + .35f * energy));
        if (blocked)
        {
            canvas.DrawTextureRect(GridArt.Get("gate_seal"), rect, false, Locked);
            return;
        }
        if (energy > 0)
            Flux(canvas, center, span, frame, new Color(Colors.White, energy));
        if (charge > 0)
            Flux(canvas, center, span * (16 - Mathf.Round(charge * 9)) / 16, frame + 1, new Color(Cyan, charge));
        if (pulse > 0)
            Flux(canvas, center, span * (16 + Mathf.Round((1 - pulse) * 20)) / 16, frame + 2,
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
        Color metal = Colors.White.Darkened(near ? 0f : .14f);
        Color glow = blocked ? Locked : closed ? Permit : active || ancient ? Cyan : Cyan.Lerp(faction, .17f);
        string label = (ancient ? "◈ " : "→ ") + (dest.Visited ? dest.Name : "?");
        if (closed)
            label += "  " + string.Format(TranslationServer.Translate(blocked ? "GATE_CLOSED" : "GATE_CLOSED_PASS"),
                                         sim.ClosedGates[gate.Id] / 60f);
        Assembly(world, center, StructureGrid.Gate.Span(radius), phase, metal, glow,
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

    internal static void Preview(CanvasItem canvas,Vector2 center,Simulation sim,Gate gate,float phase,float size)
    {
        var color=GateClosure.IsClosed(sim,gate)?ChartColor(sim,gate):Cyan;
        Assembly(canvas,center,size,phase,Colors.White,color,.84f,GateClosure.Blocks(sim,gate));
    }

    internal static void Chart(CanvasItem canvas, Vector2 center, Simulation sim, Gate gate, bool selected, float phase)
    {
        var color = ChartColor(sim, gate);
        var rect = Bounds(center, 46);
        canvas.DrawTextureRect(GridArt.Get("gate"), rect, false, color.Lightened(.18f));
        if (GateClosure.Blocks(sim, gate))
            canvas.DrawTextureRect(GridArt.Get("gate_seal"), rect, false, Locked);
        else if (selected)
            Flux(canvas, center, 36, Mathf.FloorToInt(phase * 4), color);
    }
}
