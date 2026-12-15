using System.Collections.Generic;
using System.Linq;
using Godot;
using Uzay.Sim.Data;
using Uzay.Sim.Flight;
using Uzay.Sim.Ships;
using NVec = System.Numerics.Vector2;

namespace Uzay.Game;

/// <summary>
/// Bulutta görsel kontrol (v0.63): `-- --autopilot --interior-demo[=ırk][:x,y,genişlik]`. Tüm iç parça türleri tek gövdede,
/// yakın zumda (çatı açık). x,y,genişlik verilirse kamera o hücreye, o kadar hücre genişliğinde bakar.
/// </summary>
public partial class Main
{
    private void InteriorDemo(Ship p, string arg)
    {
        var bits = arg.Split(':');
        ShipView.DoorDemo = true;
        string look = bits[0];
        var origin = p.Position + new NVec(0, -400);
        p.Teleport(origin + new NVec(-300, 0), 0); p.Velocity = NVec.Zero;
        _holdStill = true; _sim.Mech.PatrolTimer = -1; _sim.Mech.God = true; _sim.Mech.ResearchAll = true;
        const int W = 20, H = 13;
        var parts = new List<PartPlacement>
        {
            new("engine_medium", 1f, 2f), new("engine_ion", 0.5f, 5f), new("engine_ion", 1.5f, 5f), new("engine_nuclear", 1f, 8.5f),
            new("bridge", 3f, 0.5f), new("admiral_bridge", 3f, 1.5f), new("quarters", 5f, 1f), new("cargo_bay", 7f, 1f), new("cargo_bay_t3", 9f, 1f),
            new("ore_hold", 11.5f, 1f), new("missile_magazine", 14f, 1f), new("smuggler_hold", 16f, 0.5f), new("research_lab", 16f, 1.5f),
            new("capacitor", 2.5f, 3f), new("capacitor_large", 4f, 3f), new("refinery", 6f, 3f), new("fabricator", 8f, 3f), new("repair_bay", 10f, 3f),
            new("analysis_lab", 12f, 3f), new("shield_generator", 14f, 3f), new("hangar", 16f, 3f),
            new("reactor_small", 3f, 6f), new("supply_bay", 4.5f, 5.5f), new("market_link", 4.5f, 6.5f), new("xeno_decoder", 5.5f, 5.5f), new("radiator", 5.5f, 6.5f),
            new("archaeology_kit", 7f, 5.5f), new("radiator_large", 7f, 6.5f), new("scanner", 8.5f, 5.5f), new("ecm_suite", 8.5f, 6.5f),
            new("scanner_long", 10f, 5.5f), new("probe_launcher", 10f, 6.5f), new("tractor_beam", 12f, 5.5f), new("repair_beam", 12f, 6.5f),
            new("survey_scanner", 13.5f, 5.5f), new("prospector", 13.5f, 6.5f), new("quarters_large", 15.5f, 6.5f),
            new("capacitor_bank", 3.5f, 9.5f), new("cargo_hold_capital", 7f, 10f), new("reactor_large", 10.5f, 9.5f), new("shield_capital", 13.5f, 9.5f),
            new("laser", 18f, 0.5f), new("cannon", 18f, 2.5f),
        };
        for (int x = 2; x < 18; x++) parts.Add(new("corridor", x + 0.5f, 4.5f));
        for (int x = 2; x < 15; x++) parts.Add(new("corridor", x + 0.5f, 7.5f));
        var bp = new Blueprint { Id = "demo_interior", Hull = "hull_dreadnought", Look = look.Length > 0 ? look : null, Shape = Enumerable.Repeat(new string('#', W), H).ToArray(), Parts = parts.Where(q => _data.Catalog.Parts.ContainsKey(q.Part)).ToList() };
        var r = ShipBuilder.Build(bp, _data.Catalog, _data.Build);
        GD.Print("INTERIOR demo: ", r.Design is null ? "kurulamadı " : "tamam ", string.Join(", ", r.Issues.Select(i => i.Code.ToString())));
        if (r.Design is not { } d) return;
        var s = _sim.Spawn(d, origin, 0, 0);
        s.Style = look;
        s.AddCargo("iron_ore", s.CargoCapacity * 0.5f); s.AddCargo("alloy", 6);
        float U = Units.PixelsPerUnit;
        var vp = GetViewportRect().Size;
        float cx = W / 2f, cy = H / 2f, span = W + 1f;
        if (bits.Length > 1 && bits[1].Split(',') is { Length: 3 } v) { cx = v[0].ToFloat(); cy = v[1].ToFloat(); span = v[2].ToFloat(); }
        _demoCam = Units.ToPixels(origin + d.CellToLocal(new NVec(cx, cy)));
        _demoCamZoom = vp.X / (span * U);
        var timer = new Timer { WaitTime = 0.016, Autostart = true };
        timer.Timeout += () => { if (!s.Destroyed) { s.Position = origin; s.Velocity = NVec.Zero; s.AngularVelocity = 0; s.Angle = 0; s.Control.Thrust = 0.6f; } };
        AddChild(timer);
    }
}
