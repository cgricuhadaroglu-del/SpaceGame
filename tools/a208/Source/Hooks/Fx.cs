using Godot;
using Uzay.Game;
using Uzay.Sim;
using Uzay.Sim.Data;
using Uzay.Sim.Combat;

namespace SpaceNext;

public static partial class Hooks
{
    public static Texture2D FxTexture(string sheet, int index) => Art(sheet, index);

    public static void FxEngineBox(CanvasItem layer, Rect2 box, float thrust,
        (Color color, float length, float width) scale, EngineFx.Kind kind, float time)
    {
        var head = new Vector2(box.Position.X + 1, box.GetCenter().Y);
        float len = box.Size.Y * (.64f + 1.96f * thrust) * scale.length;
        FxJet(layer, kind, head, box.Size.Y * scale.width, len, thrust, scale.color, time,
            box.Position.X + box.Position.Y, Gfx.Q > 0);
    }

    static Rect2 FxArea(Vector2 position, float radius) =>
        new(position - Vector2.One * radius, Vector2.One * (radius * 2));
    static int FxStep(float life) => Math.Clamp((int)(life * 4), 0, 3);

    // One authored frame per live engine. The attachment point is in design
    // coordinates, so broken or hidden parts never change nozzle alignment.
    public static void FxEmit(CanvasItem layer, ShipView view, float thrust, float time)
    {
        if (view.Ship is not {} ship) return;
        var design = ship.Design;
        const float unit = Units.PixelsPerUnit;
        if (ship.ShieldMax > 0 && ship.Shield > 0)
        {
            float recent = Mathf.Clamp(ship.ShieldRegenTimer / 3f, 0, 1);
            float strength = recent * ship.Shield / ship.ShieldMax;
            if (strength > .01f || Gfx.Q > 0 && (view.IsPlayer || ships < 25))
            {
                var center = -Units.ToPixels(design.Stats.CenterOfMass);
                float radius = (design.Radius - design.Stats.CenterOfMass.Length()) * unit + 6;
                Boundary(layer, center, radius, new Color(.23f, .88f, 1, .25f + .65f * strength), "shield");
            }
        }
        if (ship.Disabled || ship.Destroyed || ship.PowerRatio <= 0) return;
        // Use the live simulation clock even if a presentation redraw was
        // requested while paused. Recoil and the iris use the same clock.
        time = MachineTime;
        Jets(layer, view, unit, time);
        if (ship.Control.Thrust == 0 && ship.Control.Strafe == 0 && ship.Throttle <= .01f) return;
        bool animate = Gfx.Q > 0 && (view.IsPlayer || ships < 60);
        for (int i = 0; i < design.Parts.Count; i++)
        {
            var p = design.Parts[i];
            if (p.Def.Category != PartCategory.Engine || !ship.IsPartAlive(i) || ArmorState.Broken(ship.Cells, i)) continue;
            thrust = NozzleDrive(ship, p.Rot);
            if (thrust <= .01f) continue;
            float angle=Mathf.DegToRad(p.Rot);
            var head=Units.ToPixels(design.CellToLocal(p.CellCenter))-Vector2.FromAngle(angle)*(p.Def.Width*unit*.5f-1);
            var kind = EngineFx.Of(p.Def);
            float width = unit * Math.Min(p.Def.Width, p.Def.Height);
            float span = kind switch {
                EngineFx.Kind.Torch => 1.22f, EngineFx.Kind.Ion => 1.1f,
                EngineFx.Kind.Grav => .56f, EngineFx.Kind.Soft => .8f, _ => 1f
            };
            float len = width * (.64f + 1.96f * thrust) * span;
            layer.DrawSetTransform(head,angle,Vector2.One);
            FxJet(layer,kind,Vector2.Zero,width,len,thrust,Colors.White,time,ship.Id+i,animate);
            layer.DrawSetTransform(Vector2.Zero,0,Vector2.One);
        }
    }

    public static bool FxJet(CanvasItem layer, EngineFx.Kind kind, Vector2 head, float width,
        float len, float power, Color color, float time, float seed, bool animate)
    {
        if (len <= 0 || width <= 0 || power <= .01f) return true;
        int row = kind switch {
            EngineFx.Kind.Chemical or EngineFx.Kind.Pulse or EngineFx.Kind.Torch => 0,
            EngineFx.Kind.Soft or EngineFx.Kind.Ion => 4,
            EngineFx.Kind.Plasma or EngineFx.Kind.Nuclear or EngineFx.Kind.Antimatter => 8,
            _ => 12
        };
        float t = animate ? time : 0;
        float offset = seed * .381966f;
        var hue = JetHue(kind) * color;
        bool rings = kind is EngineFx.Kind.Pulse or EngineFx.Kind.Grav or EngineFx.Kind.Fusion;
        if (kind != EngineFx.Kind.Grav)
        {
            float shimmer = row == 4 ? 0 : Soften(.032f * Mathf.Sin(t * 14 + offset));
            len *= 1 + shimmer;
            var texture = Art("jets", row);
            var size = texture.GetSize() * (len / texture.GetWidth());
            var rect = new Rect2(head.X - len * .977f, head.Y - size.Y * .5f, len, size.Y);
            layer.DrawTextureRect(texture, rect, false, new Color(hue, (.25f + power * .62f) * hue.A));
            if (!animate) return true;
        }
        // Authored shock diamonds or annular wavefronts travel rearward.
        // Their opacity vanishes at both ends, including the phase wrap.
        int count = rings ? 3 : 2;
        float rate = kind switch
        {
            EngineFx.Kind.Grav => .68f,
            EngineFx.Kind.Pulse => 1.9f,
            EngineFx.Kind.Ion => 2.2f,
            EngineFx.Kind.Soft => .82f,
            _ => 1.32f
        };
        var packet = GridTexture(rings ? "pr_jet_wave" : "pr_jet_knot");
        var hot = hue.Lerp(Colors.White, rings ? .22f : .58f);
        for (int k = 0; k < count; k++)
        {
            float u = Mathf.PosMod(t * rate + offset + (float)k / count, 1f);
            float fade = Mathf.Sin(Mathf.Pi * u);
            float radius = width * (rings ? .28f + .52f * u : .41f - .23f * u) * (.58f + .42f * power);
            var center = head + Vector2.Left * (len * (.06f + .85f * u));
            if (kind is EngineFx.Kind.Plasma or EngineFx.Kind.Antimatter)
                center.Y += width * .11f * Mathf.Sin(12 * u + offset) * fade;
            float alpha = Soften(fade * (.36f + .51f * power)) * hue.A;
            layer.DrawTextureRect(packet, FxArea(center, radius), false, new Color(hot, alpha));
        }
        return true;
    }

    // Short side and reverse jets follow exterior cells, even on custom hulls.
    public static void Jets(CanvasItem layer, ShipView v, float unit, float time)
    {
        if (v.Ship is not {} s || s.Disabled || Gfx.Q == 0 || !Settings.ScreenShake) return;
        var a = s.Control.Strafe;
        var b = Math.Max(0, -s.Control.Thrust);
        if (Math.Abs(a) < .05f && b < .05f || !v.IsPlayer && ships > 25) return;
        var d = s.Design;
        void Nozzle(int x, int y, Vector2 normal, float power)
        {
            if (!d.Hull.IsMountCell(x, y) || s.Cells != null && !s.Cells.IsAlive(x, y)) return;
            var offset = d.CellToLocal(new(x + .5f, y + .5f));
            var pos = new Vector2(offset.X, offset.Y) * unit + normal * (unit * .47f);
            layer.DrawSetTransform(pos, (-normal).Angle(), Vector2.One);
            FxJet(layer, EngineFx.Kind.Fusion, Vector2.Zero, unit * .5f, unit * power, power,
                Colors.White, time, x + y, true);
            layer.DrawSetTransform(Vector2.Zero, 0, Vector2.One);
        }
        int w = DisplayWidth(d.Hull), h = d.Hull.Height;
        if (Math.Abs(a) > .05f)
            for (int k = 0; k < 2; k++) {
                int x = k == 0 ? w / 4 : w * 3 / 4;
                for (int j = 0; j < h; j++) {
                    int y = a > 0 ? j : h - 1 - j;
                    if (!d.Hull.IsMountCell(x, y)) continue;
                    Nozzle(x, y, a > 0 ? Vector2.Up : Vector2.Down, Math.Abs(a));
                    break;
                }
            }
        if (b > .05f)
            for (int k = 0; k < 2; k++) {
                int y = k == 0 ? h / 3 : h * 2 / 3;
                for (int x = w - 1; x >= 0; x--) {
                    if (!d.Hull.IsMountCell(x, y)) continue;
                    Nozzle(x, y, Vector2.Right, b);
                    break;
                }
            }
    }

    public static void LocalHit(ShipView v, CanvasItem layer, float[] until, float unit, float now)
    {
        if (v.Ship is not {} s || until == null || layer == null || Gfx.Q == 0) return;
        var d = s.Design;
        int budget = 4;
        for (int i = 0; budget > 0 && i < Math.Min(until.Length, d.Parts.Count); i++)
        {
            if (until[i] <= now) continue;
            if (!s.IsPartAlive(i)) { until[i] = 0; continue; }
            var rect = d.Parts[i].Rect;
            var p = d.CellToLocal(new(rect.X, rect.Y));
            var r = new Rect2(new Vector2(p.X, p.Y) * unit, new Vector2(rect.W, rect.H) * unit);
            float f = Soften(Mathf.Clamp((until[i] - now) / .28f, 0, 1));
            DeckSquares(layer, Art("glow", 14), r, new Color(Colors.White, f * .78f), unit:unit);
            budget--;
        }
    }

    public static void FxSmoke(CanvasItem layer, Vector2 pos, float r, float age, Color color, float angle)
    {
        float fade = Mathf.Clamp(1f - age, 0f, 1f);
        layer.DrawSetTransform(pos, angle, Vector2.One);
        Place(layer, "fx", 4 + FxStep(age), FxArea(Vector2.Zero, r),
            new Color(color.Lightened(.35f), color.A * fade * fade));
        layer.DrawSetTransform(Vector2.Zero, 0, Vector2.One);
    }

    // Particle materials measure scale in texels. Normalize once on pool creation,
    // keeping the same footprint when sheet resolution changes.
    public static void FxParticle(GpuParticles2D emitter, GpuFx.Kind kind)
    {
        if (emitter.ProcessMaterial is not ParticleProcessMaterial material) return;
        var (sheet, cell, size) = kind switch {
            GpuFx.Kind.Fire => ("fx", 1, 38f),
            GpuFx.Kind.Sparks => ("glow", 2, 32f),
            GpuFx.Kind.Embers => ("glow", 1, 49f),
            GpuFx.Kind.Smoke => ("fx", 5, 96f),
            GpuFx.Kind.Debris => ("glow", 10, 18f),
            GpuFx.Kind.Flash => ("glow", 13, 54f),
            _ => ("glow", 12, 224f)
        };
        var texture = kind == GpuFx.Kind.Debris ? GridArt.Get("wreck_shard") : Art(sheet, cell);
        if (texture == null) return;
        emitter.Texture = texture;
        float factor = size / Math.Max(1, texture.GetWidth());
        float lo = material.ScaleMin, hi = material.ScaleMax;
        material.ScaleMin = lo * factor;
        material.ScaleMax = hi * factor;
    }

    public static bool FxShot(CanvasItem t, Projectile p, Vector2 pos, Vector2 dir, float scale, float time)
    {
        var g = p.Gun;
        bool Tagged(string name) => g?.HasTag(name) == true;
        float used = p.Life0 > 0 ? Mathf.Clamp(1 - p.Life / p.Life0, 0, 1) : 0;
        float alpha = 1;
        int cell;
        Vector2 span;
        if (p.WeaponId == "torpedo_launcher") { cell = 9; span = new(42, 16); }
        else if (p.Type == DamageType.Explosive) { cell = 8; span = new(30, 12); }
        else if (Tagged("scatter")) { cell = 4; span = new(12, 6); alpha -= used * .75f; }
        else if (Tagged("gatling") || p.WeaponId == "point_defense") { cell = 4; span = new(20, 8); }
        else if (p.Rail || Tagged("sniper")) { cell = 2; span = new(83, 13); }
        else if (p.Ion || Tagged("disruptor")) { cell = 7; span = new(30, 16); }
        else if (Tagged("thermal")) { cell = 4; span = new(59, 18); }
        else if (Tagged("thrower")) { cell = 11; span = Vector2.One * (16 + used * 21); alpha -= used * .7f; }
        else if (p.Nova) { cell = 11; span = new(30, 30); }
        else if (p.Plasma) { cell = 6; span = new(30, 16); }
        else if (p.Type == DamageType.Energy) { cell = 5; span = new(32, 14); }
        else { cell = 4; span = new(22, 9); }
        span *= scale;
        t.DrawSetTransform(pos, dir.Angle(), Vector2.One);
        var ink=new Color(Colors.White,alpha);
        var shot=Art("glow",cell);
        var size=shot.GetSize()*Mathf.Min(span.X/shot.GetWidth(),span.Y/shot.GetHeight());
        float front=span.X*.32f;
        if (span.X>size.X)
            GridRuns.Strip(t,new(-span.X*.68f,0),new(front-size.X*.5f,0),
                           new Color(ink,alpha*.65f),size.Y*.23f);
        t.DrawTextureRect(shot,new Rect2(front-size.X,-size.Y*.5f,size.X,size.Y),false,ink);
        t.DrawSetTransform(Vector2.Zero, 0, Vector2.One);
        return true;
    }

    public static bool FxMining(CanvasItem t, string name, float phase, Vector2 center, float size, Color tint)
    {
        var area = FxArea(center, size * .5f);
        if (name == "mining_impact") Place(t, "fx", 12 + FxStep(phase), area, tint);
        else Place(t, "glow", name == "ore_chunk" ? 10 : 13, area, tint);
        return true;
    }

    // The simulation still supplies positions, radii, timing and tint.
    // These render adapters use a single authored texture per event.
    public static void FxHalo(CanvasItem t, Vector2 center, float r, Color tint) =>
        Place(t, "glow", 0, FxArea(center, r * 1.4f), tint);
    public static void FxPuff(CanvasItem t, Vector2 center, float r, Color tint) =>
        Place(t, "fx", 5, FxArea(center, r * 1.3f), tint);
    public static void FxScar(CanvasItem t, Rect2 rect, Color tint, bool fill, float width, bool aa) =>
        Place(t, "glow", 14, rect, tint);

    public static void FxFlare(CanvasItem t, Vector2[] points, Color tint, Vector2[]? uv, Texture2D? original)
    {
        if (points.Length == 0) return;
        Vector2 min = points[0], max = points[0];
        foreach (var p in points) { min = min.Min(p); max = max.Max(p); }
        Place(t, "glow", 10, new Rect2(min, max - min), tint);
    }

    static void Boundary(CanvasItem target, Vector2 center, float radius, Color tint, string id = "range")
    {
        if (radius > 0) target.DrawTextureRect(GridTexture(id), FxArea(center, radius), false, tint);
    }

    public static void FxShield(CanvasItem t, Vector2 center, float r, float start, float end,
        int count, Color tint, float width, bool aa)
    {
        if (Mathf.Abs(end - start) >= Mathf.Tau - .02f)
        {
            Boundary(t, center, r, tint, "shield");
            return;
        }
        float span = Mathf.Clamp(Mathf.Abs(end - start) * r, 5, Math.Max(8, r));
        var hit = center + Vector2.FromAngle((start + end) * .5f) * r;
        Place(t, "fx", 8 + FxStep(1 - tint.A), FxArea(hit, span * .68f), tint);
    }

    static void FxRibbon(CanvasItem t, Vector2 a, Vector2 b, Color tint, float thickness, int cell)
    {
        var delta = b - a;
        float length = delta.Length();
        if (length < .1f || tint.A <= .001f) return;
        t.DrawSetTransform(a, delta.Angle(), Vector2.One);
        // Fit complete beam modules between endpoints. Subdivide the core into squares.
        var beam=Art("glow",cell);
        float ratio=(float)beam.GetWidth()/beam.GetHeight();
        int n=Math.Max(1,Mathf.RoundToInt(length/(2*thickness*ratio)));
        float step=length/n, height=step/ratio;
        for (int i=0;i<n;i++)
            t.DrawTextureRect(beam,new Rect2(i*step,-height*.5f,step,height),false,tint);
        GridRuns.Strip(t,Vector2.Zero,new(length,0),new Color(Colors.White,tint.A*.92f),thickness*.34f);
        t.DrawSetTransform(Vector2.Zero, 0, Vector2.One);
    }

    public static void FxBeam(CanvasItem t, Vector2 a, Vector2 b, Color tint, float width, bool aa) =>
        FxRibbon(t, a, b, tint, Mathf.Max(3, width * 3f), width > 2 ? 3 : 2);

    public static void FxArc(CanvasItem t, Vector2[] points, Color tint, float width, bool aa)
    {
        if (points.Length >= 2)
            FxRibbon(t, points[0], points[^1], tint, Mathf.Max(12, width * 7), 15);
    }
}
