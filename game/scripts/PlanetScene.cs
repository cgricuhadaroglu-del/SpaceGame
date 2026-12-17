using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Godot;
using Uzay.Sim.World;

namespace Uzay.Game;

/// <summary>One set of cached sprites per view. A change of system retires all of its moons.</summary>
internal static class PlanetScene
{
    private static readonly ConditionalWeakTable<CanvasItem, Sky> Views = new();
    private static readonly Lazy<Shader> Light = new(() =>
    {
        using var source = typeof(PlanetScene).Assembly.GetManifestResourceStream("Uzay.PlanetLight")
            ?? throw new System.IO.FileNotFoundException("Uzay.PlanetLight");
        using var reader = new System.IO.StreamReader(source);
        return new Shader { Code = reader.ReadToEnd() };
    });
    private static Vector2 V(System.Numerics.Vector2 p) => new(p.X,p.Y);
    private sealed class Globe
    {
        internal readonly Sprite2D Sprite;
        internal readonly ShaderMaterial Lighting;
        internal readonly Vector4[] Shadows = new Vector4[5];

        internal Globe(Node parent, string ground, string lower, Color atmosphere, Color tint, Vector4 effects)
        {
            Sprite = Place(parent, "pr_limb_disc");
            Lighting = new ShaderMaterial { Shader = Light.Value };
            Sprite.Material = Lighting;
            Lighting.SetShaderParameter("terrain", GridArt.Get(ground));
            bool giant = ground == "pr_terra_gas";
            Lighting.SetShaderParameter("relief_map", GridArt.Get("pr_clime_scarp"));
            Lighting.SetShaderParameter("wind_map", GridArt.Get(giant ? "pr_clime_vortex" : "pr_clime_surge"));
            Lighting.SetShaderParameter("relief_gain", ground switch
            {
                "pr_terra_gas" => 0f, "pr_terra_ocean" => .52f, "pr_terra_ice" => .68f, _ => .92f
            });
            Lighting.SetShaderParameter("lower_sky", GridArt.Get(lower));
            Lighting.SetShaderParameter("jet_stream", GridArt.Get("pr_clime_cirrus"));
            Lighting.SetShaderParameter("penumbra", GridArt.Get("pr_limb_shadow"));
            Lighting.SetShaderParameter("air", atmosphere);
            Lighting.SetShaderParameter("stone", tint);
            Lighting.SetShaderParameter("effects", effects);
        }

        internal void Pose(float radius, float angle, Vector3 light, Vector3 phase, float visibility, float density, int active)
        {
            Fit(Sprite, radius, angle);
            var sun = new Vector2(light.X,light.Y).Rotated(-angle);
            Lighting.SetShaderParameter("sunshine", new Vector3(sun.X,sun.Y,light.Z));
            Lighting.SetShaderParameter("phase",phase);
            Lighting.SetShaderParameter("exposure",visibility);
            Lighting.SetShaderParameter("resolution",density);
            Lighting.SetShaderParameter("count",active);
            if (active > 0) Lighting.SetShaderParameter("transit", Shadows);
        }
    }

    private static void Fit(Sprite2D sprite, float radius, float angle)
    {
        sprite.Rotation = angle;
        sprite.Scale = Vector2.One * (radius * 2f / sprite.Texture.GetWidth());
    }

    private static Sprite2D Place(Node parent, string id)
    {
        var sp = new Sprite2D { Texture = GridArt.Get(id), TextureFilter = CanvasItem.TextureFilterEnum.LinearWithMipmaps };
        parent.AddChild(sp);
        return sp;
    }

    private sealed class Body
    {
        internal readonly Node2D Group = new();
        internal readonly Globe World;
        internal readonly Sprite2D Halo;
        internal readonly Sprite2D? Back, Front;
        internal readonly List<(Moon Moon, Globe Surface)> Satellites = new();
        internal readonly int Variant;
        internal readonly float Plane, Flat, Range, SunAngle;
        internal readonly Vector3 Sun;
        internal readonly Planet Data;

        internal Body(StarSystem system, int seed, int index, bool chart)
        {
            Data = system.Planets[index];
            Variant = unchecked(seed * 131 + system.Id * 31 + index);
            bool ring = Celestials.PlanetLook(seed, system.Id, index, Data.Type).Ring;
            Plane = .4f + index * .7f;
            Flat = ring ? .32f : .58f + .08f * (index % 3);
            SunAngle = Data.Angle + Mathf.Pi;
            var sun = OrbitLight.Sun(Plane,Flat,SunAngle);
            Sun = new Vector3(sun.X,sun.Y,sun.Z);
            Range = Data.Size * (ring ? 2.15f : 1.38f);
            // Opacities of low and high clouds, ice/sea reflections, lava emission.
            var (air, properties) = Data.Type switch
            {
                "ocean" => ("42b8ffff", new Vector4(.91f,.93f,.85f,0)),
                "desert" => ("ffae64d1", new Vector4(.33f,.45f,0,0)),
                "ice" => ("83e2ffff", new Vector4(.52f,.73f,.55f,0)),
                "lava" => ("ff6623e5", new Vector4(.19f,.26f,0,1.08f)),
                "gas" => ("ffcfbcec", new Vector4(.94f,.47f,0,0)),
                _ => ("b8cbfd52",new Vector4(0,0,0,0))
            };
            var atmosphere = new Color(air);
            if (ring) Back = Place(Group,"pr_limb_ring_back");
            Halo = Place(Group,"pr_limb_halo");
            Halo.Modulate = new Color(atmosphere, atmosphere.A*.51f);
            string ground = Data.Type is "gas" or "desert" or "ice" or "ocean" or "lava" ? Data.Type : "rock";
            World = new Globe(Group,"pr_terra_"+ground, ground=="gas"?"pr_clime_giant":"pr_clime_storm",atmosphere,Colors.White,properties);
            if (ring) Front = Place(Group,"pr_limb_ring_front");
            if (chart) return;
            foreach (var moon in Moons.For(seed, system, index))
            {
                Range = Mathf.Max(Range,moon.Orbit + moon.Radius*1.15f);
                Color tint = new(moon.Kind switch { "ice"=>"94deff", "volcanic"=>"ffb196", "dust"=>"ffce94", _=>"e0dbe3" });
                var satellite = new Globe(Group,moon.Kind=="volcanic"?"pr_terra_lava":"pr_clime_moon",
                    "pr_clime_cirrus", Colors.Transparent, tint, new Vector4(0,0,0,moon.Kind=="volcanic"?.56f:0));
                Satellites.Add((moon, satellite));
            }
        }

        internal void Update(float radius, double time, bool reduced, bool chart)
        {
            float units = radius / Data.Size;
            Fit(Halo, radius*1.30f, 0);
            if (Front != null && Back != null)
            {
                Fit(Back, radius*2.05f, Plane);
                Fit(Front, radius*2.05f, Plane);
                float lit = .72f + .12f*Mathf.Sin(SunAngle-Plane);
                Front.Modulate = new Color(lit,lit,lit,.95f);
                Back.Modulate = new Color(1.53f-lit,1.53f-lit,1.58f-lit,.90f);
            }

            int count = 0;
            foreach (var (moon,surface) in Satellites)
            {
                var state = OrbitLight.Project(moon,time,Data.Size,Plane,Flat,SunAngle);
                surface.Sprite.Position = V(state.Offset)*units;
                surface.Sprite.ShowBehindParent = !state.Front;
                surface.Pose(state.Radius*units,state.Rotation,Sun,Vector3.Zero,state.Light,reduced?72:128,0);
                if (state.ShadowOpacity <= 0 || state.ShadowRadius <= 0 || count >= World.Shadows.Length) continue;
                var point = V(state.ShadowOffset).Rotated(-Plane)/Data.Size;
                World.Shadows[count++] = new Vector4(point.X,point.Y,.5f*Data.Size/state.ShadowRadius,state.ShadowOpacity);
            }
            float period = Data.Type=="gas" ? 44 : Data.Type=="rock" ? 127 : 86;
            float Turn(float factor) => OrbitLight.Spin(Variant,time,period*factor)/Mathf.Tau;
            var rotation = new Vector3(Turn(1),Turn(.83f),Turn(.65f)+.26f);
            World.Pose(radius,Plane,Sun,rotation,1,chart?96:reduced?256:384,count);
        }
    }

    private sealed class Sky
    {
        internal readonly Node2D Root = new();
        internal readonly Body?[] Bodies;
        internal readonly int Seed;
        internal readonly StarSystem System;
        internal Sky(CanvasItem host, StarSystem system, int seed, bool chart)
        {
            System = system;
            Seed = seed;
            Bodies = new Body[system.Planets.Count];
            // The playfield, its labels and contacts stay in front of every orbit.
            Root.ShowBehindParent = !chart;
            host.AddChild(Root);
        }
    }

    internal static void Draw(CanvasItem layer, StarSystem system, int seed, Vector2 star, float scale,
                              double seconds, bool reduced, float chartZoom=0)
    {
        if (DisplayServer.GetName()=="headless") return;
        bool chart = chartZoom>0;
        if (!Views.TryGetValue(layer, out var sky) || system != sky.System || seed != sky.Seed ||
            sky.Bodies.Length!=system.Planets.Count)
        {
            if (sky != null) { sky.Root.Visible = false; sky.Root.QueueFree(); Views.Remove(layer); }
            sky = new Sky(layer, system, seed, chart);
            Views.Add(layer,sky);
        }
        var viewport = layer.GetViewportRect();
        var transform = layer.GetGlobalTransformWithCanvas();
        float zoom = transform.X.Length();
        for (int i=0; i<sky.Bodies.Length; ++i)
        {
            var p = system.Planets[i];
            var center = star + Vector2.FromAngle(p.Angle)*p.Orbit*scale;
            var radius = chart ? Mathf.Clamp(p.Size*.9f*Mathf.Sqrt(chartZoom),11.5f,36f) : p.Size*scale;
            var body = sky.Bodies[i];
            float reach = chart ? radius * 2.2f : (body?.Range ?? p.Size*5.4f)*scale;
            if (!viewport.Grow(reach*zoom).HasPoint(transform * center))
            {
                if (body != null) body.Group.Visible = false;
                continue;
            }
            if (body==null)
            {
                body = sky.Bodies[i] = new Body(system,seed,i,chart);
                sky.Root.AddChild(body.Group);
            }
            body.Group.Visible = true;
            body.Group.Position = center;
            body.Update(radius,seconds,reduced,chart);
        }
    }
}
