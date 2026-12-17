using Godot;

namespace SpaceNext;

public static partial class Hooks
{
    // Normalized event age comes from the simulation. Pausing, zooming and
    // dropping a particle pass never advance, re-seed or restart this effect.
    static void DrawBlast(CombatStamps stamps, Vector2 center, float radius, float age, int seed, int type, bool detail)
    {
        if (!(radius > 0 && age >= 0 && age < 1)) return;
        bool reactor = type == 1, magazine = type == 2;
        int budget = detail ? Budget(24) : 0;
        float axis = (unchecked((uint)seed * 2654435769u) >> 16) * (Mathf.Tau / 65536f);
        float spin = (seed & 1) == 0 ? 1 : -1;
        float bright = Soften(1f);
        float diffuse = .42f + .58f * bright;
        Color edge = reactor ? new(.14f,.53f,1f) :
                     magazine ? new(1f,.52f,.045f) : new(1f,.23f,.045f);
        Color hot = reactor ? new(.36f,.97f,1f) :
                    magazine ? new(1f,.9f,.33f) : new(1f,.65f,.13f);
        Color white = reactor ? new(.92f,1f,1f) : new(1f,.98f,.76f);
        Color smoke = reactor ? new(.66f,.8f,1f) : new(1f,.88f,.8f);

        // A fixed orientation per plume. A fast pressure front precedes
        // the slower, rolling metal vapour and tumbling plate fragments.
        static float Travel(float t)
        {
            float f = 1 - Mathf.Clamp(t,0,1);
            return 1 - f * f;
        }
        float Fade(float start, float end) => 1 - Mathf.SmoothStep(start,end,age);
        void Stamp(string id, Vector2 at, float scale, float angle, Color ink, float opacity)
        {
            if (opacity <= .008f || scale <= 0) return;
            stamps.Draw(id,Square196(at,2 * radius * scale),angle,new Color(ink,opacity));
        }

        float pressure = Travel(age * 2.1f);
        float roll = axis + spin * age * .94f;
        float fireball = .14f + .62f * Travel(age * 2.35f);
        Stamp("pr_blast_shock",center,.18f + .9f * pressure,axis,hot,
              bright * (reactor ? .82f : .54f) * Fade(.025f,.43f));

        // Pressure outruns the rolling cloud. The outer wall is hollow so
        // surrounding damage remains readable even during multiple blasts.
        if (budget > 0 && age < .58f)
        {
            float front = .13f + 1.18f * Travel(age * 2.14f);
            Stamp("pr_nova_corona",center,front,axis + spin * age * .21f,
                  hot.Lerp(edge,age * 1.65f),
                  bright * Mathf.SmoothStep(0,.042f,age) * Fade(.16f,.58f));
        }

        // The vapour is drawn behind the incandescent front, then cools
        // to a broken cloud. Its inner edge faces the source of the blast.
        int lobes = budget >= 14 ? 4 : budget > 0 ? 3 : 1;
        for (int i = 0; i < lobes; i++)
        {
            float angle = axis + i * 2.4f;
            float t = age - .034f * i;
            if (t <= 0) continue;
            float distance = lobes == 1 ? 0 : (.34f + .083f * i) * Travel(t * 1.42f);
            var at = distance > 0 ? center + Vector2.FromAngle(angle) * (distance * radius) : center;
            float size = (lobes == 1 ? .78f : .57f - .044f * i) * (.19f + Travel(t * 1.9f));
            float mist = Mathf.SmoothStep(0,.22f,t) * Fade(.44f - .025f * i,1f);
            Stamp("pr_blast_vapour",at,size,angle + spin * t * .43f,smoke,mist * .86f);
            // The bright interior rims face the rupture. Orange metal dulls
            // to soot as it escapes the flame. Reactor gas stays cold blue.
            if (budget > 0 && !reactor && t < .87f)
            {
                float glow = Mathf.SmoothStep(.06f,.21f,t) * Fade(.44f,.87f);
                var tint = Colors.White.Lerp(new Color(.35f,.39f,.46f),Mathf.SmoothStep(.32f,.75f,t));
                Stamp("pr_nova_cinder",at,size * 1.16f,angle - spin*t*.84f,tint,
                      glow * (.32f+.57f*bright));
            }
        }

        float heat = diffuse * Fade(.20f,.61f);
        Stamp("pr_blast_billow",center,fireball,roll,edge,heat);
        Stamp("pr_blast_billow",center,fireball * (.9f - .74f * age),
              axis + 1.27f - spin * age * 1.64f,hot,diffuse * Fade(.14f,.48f));

        if (reactor)
        {
            // The field breaks up before the primary plasma flash decays.
            Stamp("pr_blast_fission",center,.24f + .7f * pressure,roll,Colors.White,
                  bright * Fade(.18f,.49f));
            if (budget >= 14)
                Stamp("pr_blast_shock",center,.18f + .69f * Travel(age * 2.5f),
                      axis + 1.1f,white,bright * Fade(.07f,.33f) * .6f);
        }
        else if (magazine)
        {
            // Sequential propellant ignitions travel down the same rack.
            var rack = Vector2.FromAngle(axis);
            for (int i = 0; i < 3; i++)
            {
                float t = (age - .07f - .13f * i) / .29f;
                if (t <= 0 || t >= 1) continue;
                float side = i == 1 ? -1 : 1;
                var origin = center + rack * ((i - 1) * radius * .42f)
                                   + rack.Orthogonal() * (side * Travel(t) * radius * .34f);
                Stamp("pr_blast_cookoff",origin,.16f + .39f * Travel(t * 1.43f),
                      axis - side * Mathf.Pi * .5f,Colors.White,
                      bright * Mathf.SmoothStep(0,.1f,t) * (1 - Mathf.SmoothStep(.25f,1,t)));
            }
        }

        if (budget > 0)
        {
            // The small fire pockets split off at different times, leaving
            // clear gaps in the smoke instead of a uniformly fading sphere.
            int pockets = budget >= 14 ? 4 : 2;
            for (int i = 0; i < pockets; ++i)
            {
                float t = (age - .05f - .057f * i) * 2.01f;
                if (t <= 0 || t >= 1) continue;
                float angle = axis + .63f + i * 2.4f;
                var at = center + Vector2.FromAngle(angle) * (radius * (.17f + Travel(t) * .49f));
                float size = (.25f + .033f * i) * (.32f + Travel(t * 2) - .78f * t);
                float energy = Mathf.SmoothStep(0,.14f,t) * (1 - Mathf.SmoothStep(.21f,1,t));
                Stamp("pr_blast_billow",at,size,angle + spin * t,hot.Lerp(edge,t),energy * diffuse);
            }
        }

        // Venting occurs inside this event's lifetime, never as a second
        // impact. Opposing streams split the blast into asymmetric lobes.
        if (budget > 0 && age < .67f)
        {
            int vents = reactor ? 4 : 2;
            for (int i=0;i<vents;i++)
            {
                float t=(age-.043f*i) * 1.96f;
                if (t<=0 || t>=1) continue;
                float angle=axis + (i & 1)*Mathf.Pi + (i/2)*1.42f + spin*t*.16f;
                float reach=Travel(t*1.45f);
                float spread=(.12f+.58f*reach) * (1-.052f*i);
                var from=center+Vector2.FromAngle(angle)*radius*(spread+.36f*reach);
                float gain=bright * Mathf.SmoothStep(0,.095f,t) * (1-Mathf.SmoothStep(.26f,1,t));
                Stamp("pr_nova_vent",from,spread,angle,white.Lerp(hot,t),gain*.91f);
            }
        }

        Stamp("pr_blast_igniter",center,.28f + .57f * Travel(age * 5),axis,
              white,bright * Fade(.035f,reactor ? .33f : .24f));

        // The smallest splinters have the fastest trajectories. The same
        // leading fragments remain visible when the fleet budget contracts.
        int trails = budget >= 24 ? 6 : budget >= 14 ? 4 : budget > 0 ? 3 : 1;
        for (int i = 0; i < trails; i++)
        {
            if (age >= .58f + i * .047f && (i >= trails/2 || age >= .94f - .06f * i)) continue;
            float angle = axis + i * 2.4f + .17f;
            var normal = Vector2.FromAngle(angle);
            float speed = .77f + .085f * ((i + (seed & 3)) % 4);
            float t = Mathf.Max(0,age - .013f * i);
            float fade = Mathf.SmoothStep(0,.053f,t) * Fade(.23f,.58f + i * .047f);
            var sparks = center + normal * (radius * speed * (.14f + .91f * Travel(t * 2.06f)));
            Stamp("pr_blast_embers",sparks,.29f - .21f * t,angle,white.Lerp(hot,t),fade * bright);
            if (i >= trails / 2) continue;
            float drift = .08f + 1.41f * t;
            var part = center + normal.Rotated(.38f) * (radius * drift * speed);
            Stamp("pr_blast_spall",part,.142f - .016f * i,angle + spin * t * (4.4f + i),
                  Colors.White.Lerp(new Color(.39f,.47f,.58f),t),
                  Mathf.SmoothStep(.03f,.16f,t) * Fade(.44f,.94f - .06f * i));
        }
    }
}
