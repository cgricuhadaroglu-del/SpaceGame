using System.Runtime.CompilerServices;
using Godot;
using Uzay.Game;
using Uzay.Sim;
using Uzay.Sim.Data;
using Uzay.Sim.Flight;

namespace SpaceNext;

public static partial class Hooks
{
    static float MachineTime => ShipView.SimTime;
    static readonly ConditionalWeakTable<Ship, MachineDrive> drives = new();

    // The open deck paints machinery below the suits. The closed hull uses the
    // live exterior layer instead. Never stack both passes during a roof fade.
    static void MachineDeck(ShipView view, CanvasItem layer, bool interior, bool hidden=false)
    {
        if (view.Ship is not {} ship || view.GetParent() is EditorScreen) return;
        float cover = InteriorRoof(view);
        var d = ship.Design;
        bool fleet = HasFleetArt(d) || RaiderHull(ship);
        if (interior != (fleet && cover < .75f)) return;
        float power = ship.Disabled || ship.Destroyed ? 0 : ship.PowerRatio;
        float time = MachineTime;
        float thrust = ship.SpoolTime > .01f && ship.Control.Thrust > 0 ? ship.Throttle : ship.Control.Thrust;
        var drive = drives.GetOrCreateValue(ship);
        drive.Sample(time,power,Mathf.Max(Mathf.Abs(thrust),Mathf.Abs(ship.Control.Strafe)),ship.Heat);
        // Sampling stays live when a camera pan hides the hardware.
        if (hidden) return;
        bool light = !interior && DistantFittings(view);
        float angle = drive.Turns * Mathf.Tau;
        float u = Units.PixelsPerUnit;
        bool vent = !interior && Series(d) == "poyraz";
        foreach (int i in FlightGeometry.For(d).Machines)
        {
            var p = d.Parts[i];
            string id = p.Def.Id;
            bool engine = p.Def.Category == PartCategory.Engine;
            if (!engine && id is not ("reactor_small" or "fabricator" or "refinery")
                && !(vent && id is ("shield_generator" or "cargo_bay"))) continue;
            if (!ship.IsPartAlive(i) || ArmorState.Broken(ship.Cells,i)) continue;
            if (engine) { NozzleMotion(view,layer,i,time,cover,light); continue; }
            if (id is "fabricator" or "refinery")
            {
                if (fleet) WorksMotion(ship,layer,i,time,cover,power > 0 && ship.PowerOk);
                continue;
            }
            if (!fleet) continue;
            var box = ModuleBox196(d,p);
            var center = box.GetCenter();
            float rot = Mathf.DegToRad(p.Rot);
            float phase = angle + i * 1.97f;
            float intensity = power * (.68f + .23f * drive.Load + .09f * Mathf.Cos(phase * 3));
            var metal = Colors.White.Lerp(new Color("845a49"),1-Mathf.Clamp(ship.PartHp[i]/Math.Max(1,p.Def.Hp),0,1));
            if (id == "reactor_small")
            {
                float span = Mathf.Min(box.Size.X,box.Size.Y);
                if (interior)
                {
                    Mount197(layer,"pr_core_light",box,rot,new Color(Colors.White,intensity));
                    Mount197(layer,"pr_contacts",Square196(center,span*.64f),rot-phase,metal);
                }
                else
                {
                    var hub = Square196(center,span*.55f);
                    if (!light)
                    {
                        Mount197(layer,"pr_socket",hub,rot,metal);
                        Mount197(layer,"pr_impeller",hub,rot+phase,metal);
                        Mount197(layer,"pr_bearing",hub,rot,metal);
                    }
                    Mount197(layer,"pr_dynamos",hub,rot,new Color(Colors.White,intensity));
                }
            }
            else if (vent)
            {
                // Align the banks with the same local half of the module as FleetHull.
                for (int y=0; y<p.Def.Height; y++)
                {
                    float lift = (.5f+.5f*Mathf.Sin(phase + y*.83f))*(.041f+.014f*drive.Load);
                    var offset = new Vector2((p.Def.Width-1)*.5f,y+.5f-.5f*p.Def.Height-lift);
                    var bank = Square196(center+offset.Rotated(rot)*u,u);
                    Mount197(layer,"pr_louvres",bank,rot,metal);
                }
            }
        }
        if (trace && view.IsPlayer && Engine.GetProcessFrames()%48==0)
            GD.Print($"[Machine] t={time:F3} drive={thrust:F2} supply={power:F2} load={drive.Load:F2} shaft={drive.Turns:F4} interior={interior}");
    }
}
