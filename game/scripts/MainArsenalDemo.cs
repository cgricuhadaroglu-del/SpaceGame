using System.Collections.Generic;
using System.Linq;
using Godot;
using Uzay.Sim.Data;
using Uzay.Sim.Flight;
using Uzay.Sim.Ships;
using NVec = System.Numerics.Vector2;

namespace Uzay.Game;

/// <summary>
/// Bulutta görsel kontrol (v0.61): `-- --autopilot --arsenal-demo=engines|weapons|armor [--arsenal-style=<ırk>]`.
/// engines: her motor teknolojisinden bir deneme gemisi, tam itkide yerinde tutulur (alev ve iz yan yana kıyaslanır).
/// weapons: her silah ailesinden bir gemi, karşıdaki hedef gemilere ateş eder.
/// armor: sekiz zırh malzemesi tek gövdede yan yana.
/// </summary>
public partial class Main
{
    private static readonly string[] DemoEngines = { "engine_medium", "engine_pulse", "engine_ion", "engine_ion_array", "engine_afterburner", "engine_nuclear", "engine_plasma", "engine_fusion", "engine_torch", "engine_antimatter", "engine_grav" };
    private static readonly string[] DemoWeapons = { "cannon", "gatling", "scatter_cannon", "sniper_cannon", "pulse_laser", "disruptor", "thermal_lance", "plasma_thrower", "rocket_salvo", "turret_gatling" };
    private static readonly string[] DemoArmor = { "armor_plate", "armor_composite", "armor_ceramic", "armor_dense", "armor_crystal", "armor_bio", "armor_reactive", "armor_nanite" };

    private ShipDesign? DemoDesign(string id, string hull, int w, int h, IEnumerable<PartPlacement> parts)
    {
        // v0.68: `--arsenal-style=<ırk>` deneme gemilerini o ırkın çizimiyle kurar (hedef gemi hariç)
        var look = id == "demo_target" ? null : OS.GetCmdlineUserArgs().FirstOrDefault(x => x.StartsWith("--arsenal-style="))?.Substring("--arsenal-style=".Length);
        var bp = new Blueprint { Id = id + (look ?? ""), Hull = hull, Look = string.IsNullOrEmpty(look) ? null : look, Shape = Enumerable.Repeat(new string('#', w), h).ToArray(), Parts = parts.ToList() };
        var r = ShipBuilder.Build(bp, _data.Catalog, _data.Build);
        if (r.Design is null) GD.Print("ARSENAL demo kurulamadı ", id, ": ", string.Join(", ", r.Issues.Select(i => i.Code.ToString())));
        return r.Design;
    }

    private void ArsenalDemo(Ship p, string mode)
    {
        var cat = _data.Catalog;
        var origin = p.Position + new NVec(0, -400);
        p.Teleport(origin + new NVec(-200, 0), 0); p.Velocity = NVec.Zero;
        _holdStill = true; _sim.Mech.PatrolTimer = -1; _sim.Mech.God = true; _sim.Mech.ResearchAll = true;
        var held = new List<(Ship S, NVec At)>();
        var vp = GetViewportRect().Size;
        float U = Units.PixelsPerUnit;
        // v0.62: `weapons:id,id,...` ile kendi listen (ateş animasyonu kontrolü); `:close` eklenirse yakın zum
        var demoWeapons = DemoWeapons; bool close = false;
        if (mode.StartsWith("weapons:"))
        {
            var ids = mode.Substring(8).Split(',').ToList();
            close = ids.Remove("close");
            demoWeapons = ids.Where(cat.Parts.ContainsKey).ToArray(); mode = "weapons";
        }
        if (mode == "engines")
        {
            int n = DemoEngines.Length, cols = 3, rows = (n + cols - 1) / cols;
            for (int i = 0; i < n; i++)
            {
                var e = cat.Parts[DemoEngines[i]];
                var parts = new List<PartPlacement>
                {
                    new(e.Id, e.Width / 2f, e.Height % 2 == 0 ? 2f : 2.5f),
                    new("reactor_fusion", e.Width + 1.5f, 2.5f), new("bridge", e.Width + 4f, 2.5f),
                };
                if (DemoDesign("demo_" + e.Id, "hull_frigate", e.Width + 5, 5, parts) is not { } d) continue;
                var at = origin + new NVec((i % cols) * 27f, (i / cols) * 9f);
                var s = _sim.Spawn(d, at, 0, 0);
                s.Control.Thrust = 1f;
                held.Add((s, at));
            }
            _demoCam = Units.ToPixels(origin + new NVec(20f, (rows - 1) * 4.5f));
            _demoCamZoom = Mathf.Min(vp.X / (84f * U), vp.Y / ((rows * 9f + 6f) * U));
        }
        else if (mode == "weapons")
        {
            int n = demoWeapons.Length, rows = close ? n : (n + 1) / 2;
            // hedef: kalkansız zırh bloğu (her atış şeridinin karşısında bir tane), ateş etmez
            var tparts = new List<PartPlacement> { new("reactor_small", 2f, 1f), new("bridge", 2f, 2.5f), new("engine_small", 2.5f, 4.5f) };
            for (int y = 0; y < 5; y++) tparts.Add(new(y % 2 == 0 ? "armor_plate" : "armor_dense", 0.5f, y + 0.5f));
            var target = DemoDesign("demo_target", "hull_frigate", 3, 5, tparts);
            for (int i = 0; i < n; i++)
            {
                var wdef = cat.Parts[demoWeapons[i]];
                var parts = new List<PartPlacement>
                {
                    new("reactor_fusion", 1.5f, 1.5f), new("bridge", 4f, 0.5f), new("cargo_bay", 4f, 2f),
                    new(wdef.Id, 5f + wdef.Width / 2f, wdef.Height % 2 == 0 ? 1f : 1.5f),
                };
                if (DemoDesign("demo_" + wdef.Id, wdef.MinClass >= 4 ? "hull_dreadnought" : wdef.MinClass >= 3 ? "hull_battleship" : "hull_frigate", 5 + wdef.Width, wdef.Height > 3 ? 5 : 3, parts) is not { } d) continue;
                var at = origin + new NVec((i / rows) * 36f, (i % rows) * 7f);
                var s = _sim.Spawn(d, at, 0, 0);
                s.Control.Fire = true; s.Toughness = 50f;
                if (OS.GetCmdlineUserArgs().FirstOrDefault(x => x.StartsWith("--arsenal-style=")) is { } ast) s.Style = ast.Substring("--arsenal-style=".Length);
                held.Add((s, at));
                if (target is null) continue;
                var tat = at + new NVec(17f, 0);
                var t = _sim.Spawn(target, tat, 0, 1);
                t.Toughness = 400f;
                held.Add((t, tat));
            }
            _demoCam = Units.ToPixels(origin + new NVec(26f, (rows - 1) * 3.5f));
            _demoCamZoom = Mathf.Min(vp.X / (72f * U), vp.Y / ((rows * 7f + 3f) * U));
            if (close) { _demoCam = Units.ToPixels(origin + new NVec(11f, (Mathf.Min(rows, 3) - 1) * 3.5f)); _demoCamZoom = Mathf.Min(vp.X / (30f * U), vp.Y / ((Mathf.Min(rows, 3) * 7f + 1f) * U)); }
        }
        else
        {
            var parts = new List<PartPlacement> { new("reactor_small", 1f, 2f), new("bridge", 3f, 1.5f), new("engine_small", 0.5f, 3.5f) };
            for (int i = 0; i < DemoArmor.Length; i++) parts.Add(new(DemoArmor[i], 0.5f + i, 0.5f));
            if (DemoDesign("demo_armor", "hull_frigate", DemoArmor.Length, 4, parts) is { } d)
            {
                var s = _sim.Spawn(d, origin, 0, 0);
                held.Add((s, origin));
            }
            _demoCam = Units.ToPixels(origin);
            _demoCamZoom = vp.X / (12f * U);
        }
        // gemileri yerinde tut: itki ve ateş açık kalır, konum her karede geri alınır
        var timer = new Timer { WaitTime = 0.016, Autostart = true };
        timer.Timeout += () =>
        {
            foreach (var (s, at) in held)
            {
                if (s.Destroyed) continue;
                s.Position = at; s.Velocity = NVec.Zero; s.AngularVelocity = 0;
                if (s.Faction == 0 && mode == "engines") s.Control.Thrust = 1f;
                if (s.Faction == 0 && mode == "weapons") s.Control.Fire = true;
                if (s.Faction != 0) { s.Control.Fire = false; s.Angle = 0; }
            }
        };
        AddChild(timer);
    }
}
