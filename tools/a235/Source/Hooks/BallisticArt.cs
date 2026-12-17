using Godot;
using Uzay.Game;
using Uzay.Sim.Combat;
using Uzay.Sim.Data;

namespace SpaceNext;

public static partial class Hooks
{
    enum RoundKind { Shell, Tracer, Scatter, Rail, Bolt, Pulse, Ion, Thermal, Plasma, Flame, Nova, Rocket, Torpedo }

    // Share the bore signature with the projectile. Combat can also supply
    // rounds without a PartDef (e.g. an interception or a test salvo).
    static RoundKind RoundFamily(PartDef? def, string id, DamageType type, Projectile? shot = null)
    {
        if (id == "torpedo_launcher" || def?.HasTag("torpedo") == true) return RoundKind.Torpedo;
        if (id == "kor_cannon") return RoundKind.Shell;
        if (type == DamageType.Explosive || shot?.Missile == true) return RoundKind.Rocket;
        if (def?.HasTag("scatter") == true || def?.HasTag("flak") == true) return RoundKind.Scatter;
        if (id == "point_defense" || def?.HasTag("gatling") == true) return RoundKind.Tracer;
        if (shot?.Rail == true || def?.HasTag("rail") == true || def?.HasTag("sniper") == true) return RoundKind.Rail;
        if (shot?.Ion == true || id is "ion_cannon" or "disruptor") return RoundKind.Ion;
        if (id == "thermal_lance") return RoundKind.Thermal;
        if (id == "plasma_thrower") return RoundKind.Flame;
        if (shot?.Nova == true || def?.HasTag("nova") == true) return RoundKind.Nova;
        if (shot?.Plasma == true || def?.HasTag("plasma") == true) return RoundKind.Plasma;
        if (def?.HasTag("pulse") == true) return RoundKind.Pulse;
        return type == DamageType.Energy ? RoundKind.Bolt : RoundKind.Shell;
    }

    // All flashes share the same origin at the left edge, halfway down.
    // WeaponMotion moves this anchor with the barrel through the recoil stroke.
    static (string sprite, float size, Color color) BoreFire(RoundKind kind) => kind switch
    {
        RoundKind.Tracer => ("pr_gun_blast", .56f, new(1,.92f,.68f)),
        RoundKind.Scatter => ("pr_gun_blast", 1.03f, new(1,.78f,.53f)),
        RoundKind.Rail => ("pr_flash_inductor", 1.38f, Colors.White),
        RoundKind.Ion => ("pr_flash_inductor", .93f, new(.87f,.63f,1)),
        RoundKind.Plasma => ("pr_round_fork", .84f, new(.44f,1,.67f)),
        RoundKind.Nova => ("pr_round_fork", 1.2f, new(1,.84f,.33f)),
        RoundKind.Flame or RoundKind.Thermal => ("pr_round_fork", 1.02f, new(1,.46f,.13f)),
        RoundKind.Bolt => ("pr_flash_lance", 1.25f, Colors.White),
        RoundKind.Pulse => ("pr_gun_arc", .74f, new(.56f,.75f,1)),
        RoundKind.Rocket => ("pr_flash_boost", 1.07f, Colors.White),
        RoundKind.Torpedo => ("pr_flash_boost", 1.38f, new(1,.84f,.73f)),
        _ => ("pr_flash_crown", 1.19f, Colors.White)
    };

    static void FlyingRound(CanvasItem layer, Projectile shot, Vector2 pos, Vector2 direction, float scale)
    {
        var kind = RoundFamily(shot.Gun,shot.WeaponId,shot.Type,shot);
        float spent = shot.Life0 > 0 ? Mathf.Clamp(1 - shot.Life / shot.Life0, 0, 1) : 0;
        float phase = MachineTime * 21f + shot.OwnerId * .87f + shot.Life0 * 13f;
        float wave = Mathf.Sin(phase);
        // The forward end follows the physical slug. The tracer behind it is
        // part of the authored plate. Each plate has a separately tuned origin.
        (string map, float size, float pivot) = kind switch
        {
            RoundKind.Rocket => ("pr_round_rocket", 18f, .27f),
            RoundKind.Torpedo => ("pr_round_torpedo", 25f, .29f),
            RoundKind.Tracer => ("pr_round_slug", 17f, .33f),
            RoundKind.Scatter => ("pr_round_slug", 11f, .33f),
            RoundKind.Rail => ("pr_round_rail", 65f, .39f),
            RoundKind.Ion => ("pr_round_ion", 21f + wave, .125f),
            RoundKind.Plasma => ("pr_round_plasma", 23f + wave, .14f),
            RoundKind.Nova => ("pr_round_nova", 24f, 0f),
            RoundKind.Thermal => ("pr_round_slug", 42f, .33f),
            RoundKind.Flame => ("pr_round_nova", 10f + spent * 16, 0f),
            RoundKind.Pulse => ("pr_round_bolt", 19f + wave, .27f),
            RoundKind.Bolt => ("pr_round_bolt", 29f, .27f),
            _ => ("pr_round_shell", 24f, .3f)
        };
        float angle = direction.Angle();
        if (kind is RoundKind.Flame or RoundKind.Nova) angle += phase * .28f;
        layer.DrawSetTransform(pos,angle,Vector2.One * scale);
        if (kind is RoundKind.Rocket or RoundKind.Torpedo)
        {
            float boost = shot.BoostTo > 0 ? Mathf.Clamp(shot.Velocity.Length()/shot.BoostTo,.3f,1) : 1;
            float span = (16 + 2 * wave) * boost;
            var jet = GridTexture("pr_round_exhaust");
            // The stationary nozzle and both torpedo ports stay attached to
            // the projectile. Use acceleration and remaining life, never wall time.
            void Exhaust(float y, float length, float outletX, Color hot)
            {
                layer.DrawTextureRect(jet,Square196(new(outletX-length*.5f,y),length),false,hot);
                float flow = length * (1.24f + .47f*boost + .14f*Mathf.Cos(phase));
                float gain = Soften((.4f+.51f*boost)*(1-.28f*spent));
                layer.DrawTextureRect(GridTexture("pr_jet_diamond"),
                    Square196(new(outletX-flow*.5f,y),flow),false,new Color(Colors.White,gain));
            }
            var heat = new Color(1,.98f,.92f,Soften(.92f));
            float outlet = -(pivot + .41f) * size;
            if (kind == RoundKind.Torpedo)
            {
                Exhaust(-3.5f,span,outlet,heat);
                span *= 1.04f - wave * .12f;
                Exhaust(3.5f,span,outlet,heat);
            }
            else Exhaust(0,span,outlet,heat);
        }
        else if (kind is RoundKind.Bolt or RoundKind.Pulse or RoundKind.Ion)
        {
            // The head is the sampled projectile position. All optical rings
            // trail it, so the beam cannot reach a target before the shot.
            float span=size*(1.03f+.13f*wave);
            float optical=Soften((.70f-.31f*spent)*(.87f+.13f*Mathf.Cos(phase)));
            Color dye=kind==RoundKind.Ion ? new(1,.55f,1) : kind==RoundKind.Pulse ?
                      new(.9f,.78f,1) : Colors.White;
            layer.DrawTextureRect(GridTexture("pr_lance_focus"),
                Square196(new(-span*.67f,0),span),false,new Color(dye,optical));
        }
        float glow = .68f + Soften(.32f);
        var tint = kind switch
        {
            RoundKind.Scatter => new Color(1,.93f,.82f,1-spent*.73f),
            RoundKind.Pulse => new Color(.8f,.75f,1,glow),
            RoundKind.Flame => new Color(1,.62f,.24f,glow*(1-spent*.68f)),
            RoundKind.Thermal => new Color(1,.7f,.37f,glow),
            RoundKind.Shell or RoundKind.Rocket or RoundKind.Torpedo => Colors.White,
            _ => new Color(Colors.White,glow)
        };
        layer.DrawTextureRect(GridTexture(map),Square196(new(-pivot*size,0),size),false,tint);
        layer.DrawSetTransform(Vector2.Zero,0,Vector2.One);
    }
}
