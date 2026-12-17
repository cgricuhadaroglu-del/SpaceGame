using Godot;
using Uzay.Game;
using Uzay.Sim;
using Uzay.Sim.Data;
using Uzay.Sim.Flight;
using Uzay.Sim.Ships;

namespace SpaceNext;

public static partial class Hooks
{
    // The fairing is a single square at the aft end even on long engines.
    // Its pump sits at (53,32) on the 64-cell casing, forward of the pistons.
    static Vector2 AftCenter(PlacedPart part, Vector2 mid, float u, float angle, float span) =>
        mid - Vector2.FromAngle(angle) * ((part.Def.Width * u - span) * .5f);

    static void PumpWheel(CanvasItem layer, Vector2 center, float span, float angle, float phase, Color tint)
    {
        var bearing = center + Vector2.FromAngle(angle) * (span * (21f/64));
        Mount197(layer, "pr_casing_rotor", Square196(bearing, span * (14f/64)), angle + phase, tint);
    }

    // Hangar and workshop park the rotor. In flight only the housing is
    // cacheable: thrust, heat and loss of power belong to the live pass.
    static void EngineCasings(CanvasItem layer, ShipDesign design, Vector2 origin, float u, float cover, Ship? ship)
    {
        if (cover <= 0) return;
        var finish = FleetYard(design, ship)?.Edge ?? Colors.White;
        var alloy = Colors.White.Lerp(finish,.43f);
        var paint = design.Blueprint.Deck?.Paint;
        for (int i = 0; i < design.Parts.Count; ++i)
        {
            var part = design.Parts[i];
            var def = part.Def;
            if (def.Category != PartCategory.Engine ||
                ship != null && (!ship.IsPartAlive(i) || ArmorState.Broken(ship.Cells,i))) continue;
            var angle = Mathf.DegToRad(part.Rot);
            float span = Math.Min(def.Width,def.Height) * u;
            var mid = origin + new Vector2(part.CX,part.CY) * u;
            var center = AftCenter(part,mid,u,angle,span);
            var box = Square196(center,span);
            float health = ship == null ? 1 : Mathf.Clamp(ship.PartHp[i] / Math.Max(1f,def.Hp),0,1);
            float fade = cover;
            if (paint is { Length: > 0 })
            {
                var rect = part.Rect;
                foreach (var mark in paint)
                    if (rect.Contains(new(mark.X+.5f,mark.Y+.5f))) { fade *= .45f; break; }
            }
            var tint = new Color(alloy.Lerp(new Color(.48f,.33f,.26f),1-health),fade);
            var casing = def.Width == 1 && def.Height == 1 ? "pr_casing_compact" : "pr_casing_fairing";
            Mount197(layer,casing,box,angle,tint);
            if (ship != null) continue;
            Mount197(layer,"pr_casing_charge",box,angle,new Color(JetHue(EngineFx.Of(def)),fade*.64f));
            PumpWheel(layer,center,span,angle,0,tint);
        }
    }
}
