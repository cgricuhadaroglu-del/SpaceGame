using Godot;
using Uzay.Game;
using Uzay.Sim.Data;

namespace SpaceNext;

public static partial class Hooks
{
    // One contact, two exposures. Each plate points out of its struck flank.
    // The perpendicular slit on a laser, long rail jet and conical spray of
    // a shell are still recognisable at low detail, without relying on hue.
    static void DrawStrike(CombatStamps stamps, GameCatalog? catalog, in BattleTimeline.Cue cue,
        Vector2 at, float radius, float age, float rotation, ref int budget)
    {
        float travel = age*(2-age);
        if (cue.Owner <= 0)
        {
            // An interception or rock impact has no metal flank.
            stamps.Draw("pr_melt_sparks",Square196(at,radius*(.45f+1.74f*travel)),rotation,
                new Color(Colors.White,Soften(1-age)));
            return;
        }
        string id = cue.WeaponId ?? "";
        PartDef? gun = null;
        if (id.Length != 0) catalog?.Parts.TryGetValue(id,out gun);
        var kind = id == "nova_arc" ? RoundKind.Nova : RoundFamily(gun,id,cue.Damage);
        // Size includes the transparent rim. A square with side 2.22r has
        // a corner reach of 1.57r and fits the layer's existing 1.6r check.
        (string stamp, float side, Color tint) = kind switch
        {
            RoundKind.Rail => ("pr_strike_rail",2.22f,Colors.White),
            RoundKind.Tracer => ("pr_strike_chips",1.21f,new(1,.95f,.74f)),
            RoundKind.Scatter => ("pr_strike_chips",1.76f,new(1,.74f,.5f)),
            RoundKind.Shell => ("pr_strike_chips",2.17f,Colors.White),
            RoundKind.Ion => ("pr_strike_arc",2.22f,Colors.White),
            RoundKind.Nova => ("pr_strike_arc",2.14f,new(1,.68f,.31f)),
            RoundKind.Plasma => ("pr_strike_plasma",2.19f,new(.49f,1,.76f)),
            RoundKind.Flame => ("pr_strike_plasma",1.84f,new(1,.46f,.15f)),
            RoundKind.Thermal => ("pr_strike_plasma",2.12f,new(1,.68f,.23f)),
            RoundKind.Pulse => ("pr_strike_laser",1.67f,new(.82f,.7f,1)),
            _ => ("pr_strike_laser",2.22f,Colors.White)
        };
        float spread = kind == RoundKind.Rail ? Mathf.Min(1,travel*1.52f) : travel;
        float fade = 1-Mathf.SmoothStep(.17f,1,age);
        float angle = cue.Outward + ((cue.Seed % 11)-5)*.022f;
        stamps.Draw(stamp,Square196(at,radius*side*(.39f+.61f*spread)),angle,new Color(tint,Soften(fade)));

        if (budget <= 0) return;
        bool solid = cue.Damage == DamageType.Kinetic;
        // Metal follows the faster pressure jet. Energy flashes shrink to an
        // anchored heat scar which the timeline removes on repair/detachment.
        float intensity = solid ? Mathf.SmoothStep(.08f,.19f,age)*(1-Mathf.SmoothStep(.34f,1,age))
                                : 1-Mathf.SmoothStep(.04f,.38f,age);
        if (intensity < .01f) return;
        float size = solid ? .22f+1.58f*age : .45f+travel;
        stamps.Draw(solid ? "pr_flash_spall" : "pr_blast_igniter",Square196(at,radius*size),
            rotation+.29f*age,new Color(tint,Soften(intensity*.84f)));
        --budget;
    }

    static void WarheadFront(CombatStamps stamps, in BattleTimeline.Cue cue,
        Vector2 at, float radius, float age, ref int budget)
    {
        if (budget <= 0 || age >= .45f || cue.Owner <= 0 || cue.Damage != DamageType.Explosive ||
            string.IsNullOrEmpty(cue.WeaponId) || cue.WeaponId is "torpedo_splash" or "blackhole") return;
        float t = age/.45f;
        bool torpedo = cue.WeaponId == "torpedo_launcher";
        float spread = t*(2-t);
        float span = radius*(.64f+2.21f*spread);
        // The shaped charge has a pair of lateral vents. A torpedo's heavier
        // casing vents along the normal and cools into a red pressure rim.
        Color tint = torpedo ? new(1,.66f,.49f) : Colors.White;
        stamps.Draw("pr_strike_wave",Square196(at,span),cue.Outward+(torpedo ? 0 : Mathf.Pi*.5f),
            new Color(tint,Soften(1-Mathf.SmoothStep(.27f,1,t))));
        --budget;
    }
}
