using Godot;
using Uzay.Game;
using Uzay.Sim;
using Uzay.Sim.Flight;

namespace SpaceNext;

public static partial class Hooks
{
    // FlightModel ramps forward thrust through the spool, but immediately
    // cuts it on reverse. Keep side and retro motors on their own controls.
    static float NozzleDrive(Ship ship, int rotation)
    {
        float axis = ((rotation % 360 + 360) % 360) switch
        {
            90 => ship.Control.Strafe,
            180 => -ship.Control.Thrust,
            270 => -ship.Control.Strafe,
            _ => ship.SpoolTime > .01f && ship.Control.Thrust >= 0
                ? ship.Throttle : ship.Control.Thrust
        };
        return Mathf.Clamp(axis, 0, 1) * ship.PowerRatio * (ship.IonTimer > 0 ? .35f : 1);
    }

    static Color JetHue(EngineFx.Kind kind) => kind switch
    {
        EngineFx.Kind.Chemical or EngineFx.Kind.Pulse or EngineFx.Kind.Torch => new(1, .64f, .22f),
        EngineFx.Kind.Soft or EngineFx.Kind.Ion => new(.34f, .84f, 1),
        EngineFx.Kind.Plasma or EngineFx.Kind.Nuclear or EngineFx.Kind.Antimatter => new(.84f, .51f, 1),
        _ => new(.39f, 1, .81f)
    };

    // All four plates use a shared 64-cell drawing, with x=0 at the exit.
    // On a long mount register the artwork at the same aft edge as the plume.
    static void NozzleMotion(ShipView view, CanvasItem layer, int i, float time, float cover, bool light)
    {
        if (view.Ship is not {} ship) return;
        var part = ship.Design.Parts[i];
        float angle = Mathf.DegToRad(part.Rot);
        float span = Math.Min(part.Def.Width, part.Def.Height) * Units.PixelsPerUnit;
        var center = AftCenter(part, Units.ToPixels(ship.Design.CellToLocal(part.CellCenter)),
                               Units.PixelsPerUnit, angle, span);
        float supply = ship.Disabled || ship.Destroyed ? 0 : ship.PowerRatio;
        float drive = supply > 0 ? NozzleDrive(ship, part.Rot) : 0;
        var kind = EngineFx.Of(part.Def);
        float phase = time * (kind switch
        {
            EngineFx.Kind.Soft or EngineFx.Kind.Grav => 1.8f,
            EngineFx.Kind.Pulse or EngineFx.Kind.Torch => 3.55f,
            _ => 2.55f
        }) + i * 2.39f + ship.Id * .47f;
        float stroke = Mathf.Sin(phase) * supply;
        float flicker = Mathf.Sin(phase * 2 + .62f) * supply;
        float aperture = (1 - supply) * 4 + supply * 1.25f - drive * 4.15f + stroke * 1.45f;
        float pressure = supply * .58f + .12f * flicker + .29f * drive;
        float soot = 1 - Mathf.Clamp(ship.PartHp[i] / Math.Max(1f, part.Def.Hp), 0, 1);
        var steel = Colors.White.Lerp(new Color(.48f, .33f, .26f), soot);
        // At less than four displayed pixels the pump cannot resolve its vanes.
        // The same governor drives all shafts and freezes them on pause or power loss.
        if (cover > 0 && (ships < 25 || NeedFull(view)) &&
            span * span * view.GetGlobalTransformWithCanvas().X.LengthSquared() >= 18f * 18f &&
            drives.TryGetValue(ship,out var governor))
        {
            if (supply > 0)
            {
                float load = .32f * supply + .47f * drive + .17f * governor.Load;
                var hue = JetHue(kind).Lerp(Colors.White,.12f + drive * .38f);
                Mount197(layer,"pr_casing_charge",Square196(center,span),angle,
                         new Color(hue,cover * Soften(load)));
            }
            PumpWheel(layer,center,span,angle,governor.Turns * Mathf.Tau + i * .83f,
                      new Color(steel,cover));
        }
        var area = new Rect2(-32, -32, 64, 64);
        layer.DrawSetTransform(center, angle, Vector2.One * (span / 64));
        layer.DrawTextureRect(GridTexture("pr_jet_throat"), area, false, steel);
        if (supply > 0)
        {
            var hue = JetHue(kind).Lerp(Colors.White, .1f + drive * .45f);
            layer.DrawTextureRect(GridTexture("pr_jet_ignition"), area, false,
                new Color(hue, Mathf.Min(1, pressure * (.9f + .1f * cover))));
        }
        // Keep the throat, live combustion colour and plume. Only the
        // subpixel pistons and overlapping iris leaves lose their own draw.
        if (light)
        {
            layer.DrawSetTransform(Vector2.Zero,0,Vector2.One);
            return;
        }
        // A sliding compressor collar with a pair of polished pushrods. The
        // lower iris is the reflected upper plate with the bevel in shadow.
        var piston = area;
        piston.Position += new Vector2(1.95f * stroke - 1.7f * drive, 0);
        layer.DrawTextureRect(GridTexture("pr_jet_collar"), piston, false, steel);
        var vane = GridTexture("pr_jet_vane");
        area.Position += new Vector2(0, aperture);
        layer.DrawTextureRect(vane, area, false, steel);
        layer.DrawSetTransform(center, angle, new Vector2(1, -1) * (span / 64));
        layer.DrawTextureRect(vane, area, false, steel * new Color(.69f, .78f, .86f));
        layer.DrawSetTransform(Vector2.Zero, 0, Vector2.One);
    }
}
