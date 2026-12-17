using Godot;
using Uzay.Sim.Flight;

namespace SpaceNext;

public static partial class Hooks
{
    // Anchors match the 64 units per cell used by pr_bridge and pr_quarters.
    // Rotate local offsets with the mount, never with the camera.
    static void Habitat210(Ship ship, CanvasItem layer, bool detail)
    {
        var design = ship.Design;
        if (!detail || !HasFleetArt(Series(design)) || RaiderHull(ship) ||
            ship.Disabled || ship.Destroyed || ship.PowerRatio <= 0) return;
        float time = MachineTime;
        int available = Budget(12);
        bool hauling = false, servicing = false, gunnery = false;
        if (ship.Agents is {} agents)
            foreach (var a in agents)
            {
                hauling |= a.Carry != 0;
                servicing |= a.Task == 3 && a.Path == null && a.Wait > 0;
                gunnery |= a.Task == 4 && a.Path == null;
            }

        for (int i = 0; i < design.Parts.Count && available > 0; ++i)
        {
            var p = design.Parts[i];
            if (p.Def.Id is not ("bridge" or "quarters") ||
                !ship.IsPartAlive(i) || ArmorState.Broken(ship.Cells,i)) continue;
            available--;
            var center = ModuleBox196(design,p).GetCenter();
            float pitch = DeckUnit / 64;
            float angle = Mathf.DegToRad(p.Rot);
            float supply = ship.PowerRatio * Mathf.Clamp(ship.PartHp[i]/Math.Max(1,p.Def.Hp),0f,1f);
            var tint = new Color(Colors.White, supply);
            Vector2 At(float x,float y) => center + new Vector2(x,y).Rotated(angle)*pitch;
            if (p.Def.Id == "quarters")
            {
                if (ship.Crew != 0)
                    Mount197(layer,"pr_hab_lamp",Square196(At(38,41),32*pitch),angle,tint);
                continue;
            }
            float pulse = Soften(.5f+.5f*Mathf.Sin(time*3.2f));
            var panel = new Color(Colors.White,supply*(.7f+.3f*pulse));
            Mount197(layer,"pr_hab_signal",Square196(At(9,-16),12*pitch),angle,panel);
            Mount197(layer,"pr_hab_signal",Square196(At(9,13),12*pitch),angle+Mathf.Pi,panel);
            Mount197(layer,"pr_hab_scope",Square196(At(37,0),32*pitch),angle+time*1.4f,tint);
            // Upper keys indicate gunnery, lower keys indicate supply and repair calls.
            if (gunnery || ship.Control.Fire)
                Mount197(layer,"pr_hab_work",Square196(At(.25f,-12.5f),8*pitch),angle,panel);
            if (hauling || servicing)
                Mount197(layer,"pr_hab_work",Square196(At(.25f,16.5f),8*pitch),angle,
                         servicing ? new Color(1,.55f,.35f,panel.A) : panel);
        }
    }
}
