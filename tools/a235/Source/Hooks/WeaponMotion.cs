using Godot;
using Uzay.Game;
using Uzay.Sim.Data;
using Uzay.Sim.Flight;

namespace SpaceNext;

public static partial class Hooks
{
    // One bore length in the artwork is 64 cells. Keep the moving muzzle
    // and flash on the same rail, including on rotated two-cell mounts.
    const float BarrelStroke = 14f / 64f;

    static void WeaponMotion(CanvasItem layer, Ship ship, int i, Vector2 center, float angle,
                             float now, float age, bool low, bool pilot, bool raider, float zoom, ref int budget)
    {
        var part = ship.Design.Parts[i];
        var def = part.Def;
        bool turret = def.Category == PartCategory.Turret;
        bool cannon = pilot && def.Id is "cannon" or "flak_cannon";
        bool beam = def.DamageType == DamageType.Energy || def.Category == PartCategory.MiningLaser;
        bool online = !ship.Disabled && !ship.Destroyed;
        if (!online || age < 0) age = float.PositiveInfinity;
        bool detailed = zoom >= .86f && def.Category != PartCategory.MiningLaser;
        if (!detailed && !turret && !pilot && age >= .115f) return;

        const float u = Units.PixelsPerUnit;
        float span = u * Math.Max(def.Width, def.Height);
        var axis = Vector2.FromAngle(angle);
        var normal = new Vector2(-axis.Y, axis.X);
        bool empty = low || (def.Magazine > 0 && ship.UsesAmmo && ship.Ammo <= 0);
        float power = !online || empty || ship.Overheated || ship.PowerRatio <= .05f ? 0 : Mathf.Clamp(ship.PowerRatio, 0, 1);
        float ready = Mathf.Clamp(1 - ship.Cooldown[i] * def.FireRate, 0, 1);
        float phase = (now * .64f + i * .381966f) % 1f;
        float pulse = .5f - .5f * Mathf.Cos(phase * Mathf.Tau);
        // The gas piston strikes the stop quickly, then returns under damping.
        float recoil = Mathf.SmoothStep(0, .032f, age) * (1 - Mathf.SmoothStep(.058f, .245f, age));
        float flash = 1 - Mathf.SmoothStep(.025f, beam ? .085f : .115f, age);
        float stroke = cannon ? BarrelStroke * u * recoil : 0;

        if (turret)
        {
            // The bolted race stays with the hull. Only the head tracks the actual aim.
            Mount197(layer, "pr_gun_ring", Square196(center, span), 0, Colors.White);
            var art = raider ? RaiderPart(def) : pilot ? FleetPart(def) : ModuleArt197(def, ship.Style);
            stroke = beam ? 0 : span * .085f * recoil;
            Mount197(layer, art, Square196(center - axis * stroke, span), angle, Colors.White);
            if (beam && power > 0 && zoom > .75f)
                Mount197(layer, "pr_gun_cell", Square196(center - axis * (.055f * span), .3f * span),
                         angle + Mathf.Pi * .5f, new Color(1, .48f, .29f, power * ready * (.35f + .55f * pulse)));
        }
        else if (pilot)
        {
            float charge = power * ready * (.52f + .4f * pulse);
            FleetWeapon(layer, part, center, u, Colors.White, recoil, Math.Max(charge, Soften(flash)));
            if (cannon)
            {
                // The breech unlocks after recoil. The feed pauses open without a round.
                float slide = Mathf.SmoothStep(.046f, .115f, age) *
                              (power == 0 ? 1 : 1 - Mathf.SmoothStep(.165f, .33f, age));
                var bolt = center - axis * (slide * .15625f * u);
                Mount197(layer, "pr_gun_bolt", new Rect2(bolt - new Vector2(u, u * .5f), new(2*u, u)),
                         angle, power > 0 ? Colors.White : new Color(.47f, .42f, .39f));
                if (age >= .074f && age < .36f && zoom > .75f && budget > 0)
                {
                    float t = (age - .074f) / .286f;
                    float side = (i & 1) == 0 ? -1 : 1;
                    var ejected = center - axis * ((.51f + .4f * t) * u)
                                         + normal * (side * (.1f + .87f * t) * u);
                    Mount197(layer, "pr_gun_brass", Square196(ejected, .32f * u), angle + side * t * 5.6f,
                             new Color(1, 1, 1, 1 - Mathf.SmoothStep(.57f, 1, t)));
                    budget--;
                }
            }
            else if (def.Id == "laser")
            {
                // Opposing leaves park over the optical well on loss of supply.
                var well = center - axis * (.4375f * u);
                float gap = (.085f + .17f * charge + .18f * flash) * u;
                Mount197(layer, "pr_gun_shutter", Square196(well - normal * gap, .5f * u), angle, Colors.White);
                Mount197(layer, "pr_gun_shutter", Square196(well + normal * gap, .5f * u), angle + Mathf.Pi, Colors.White);
                if (power > 0 && zoom > .75f)
                {
                    float pass = ship.Cooldown[i] > 0 ? ready : phase;
                    var at = center + axis * ((.005f + .64f * pass) * u);
                    float gain = Mathf.Sin(pass * Mathf.Pi) * power;
                    Mount197(layer, "pr_gun_cell", Square196(at, .38f * u), angle, new Color(1, 1, 1, gain));
                }
            }
        }
        if (detailed)
        {
            var family = RoundFamily(def, def.Id, def.DamageType);
            // Turret components ride the recoiling head, fixed-gun cradles
            // remain on the deck. Both rotate around the same firing axis.
            var mount = turret ? center - axis * stroke : center;
            Ordnance(layer, def, family, mount, axis, normal, angle, power, ready,
                     age, recoil, flash, pulse, ship.PartHp[i] / Math.Max(1f, def.Hp));
        }
        // A short focusing pulse follows the actual discharge through the
        // emitter. Keep this visible even if the projectile has crossed the
        // close-up viewport in a single frame.
        if (detailed && beam && age < .19f && budget > 0 &&
            RoundFamily(def,def.Id,def.DamageType) is RoundKind.Bolt or RoundKind.Pulse or RoundKind.Ion)
        {
            float t=age/.19f;
            var emitter=center+axis*(span*.48f - stroke + (.46f*t-.17f)*u);
            var tint=def.HasTag("pulse") ? new Color(.82f,.69f,1) : Colors.White;
            Mount197(layer,"pr_lance_focus",Square196(emitter,(1.14f+.65f*t)*u),
                     angle,new Color(tint,Soften(.95f*(1-Mathf.SmoothStep(.19f,1,t)))));
        }
        if (flash > 0 && budget > 0)
        {
            float size = Math.Min(span * .78f, 1.25f * u) * (.68f + .32f * Mathf.SmoothStep(0, .045f, age));
            var muzzle = center + axis * (span * .48f - stroke);
            var burst = BoreFire(RoundFamily(def,def.Id,beam ? DamageType.Energy : def.DamageType));
            size *= burst.size;
            Mount197(layer, burst.sprite, Square196(muzzle + axis * (size * .48f), size),
                     angle, new Color(burst.color, Soften(flash)));
            budget--;
        }
    }
}
