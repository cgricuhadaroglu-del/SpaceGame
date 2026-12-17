using Godot;
using Uzay.Game;
using Uzay.Sim.Data;
using Uzay.Sim.Flight;
using Uzay.Sim.Ships;
using Uzay.Sim.World;

namespace SpaceNext;

public static partial class Hooks
{
    // A firefighter arrives at CellCenter. Put the burning fitting and the nozzle
    // on the same long axis, including on rotated and one-cell installations.
    static float FireHeading(PlacedPart part, int i) =>
        (part.Rect.H > part.Rect.W ? Mathf.Pi * .5f : 0) + ((i & 1) == 0 ? 0 : Mathf.Pi);

    // Interior effects are painted before the crew. The exterior live layer
    // takes over only when RoomLife is hidden. A missing tile has no emitter.
    static void CabinEffects(Ship ship, CanvasItem layer, bool detail)
    {
        if (ship.Disabled || ship.Destroyed) return;
        int flames = Budget(12), faults = Budget(6);
        var parts = ship.Design.Parts;
        var fire = ship.CrewLog?.Fire;
        for (int i = 0; i < parts.Count; ++i)
        {
            var p = parts[i];
            float work = fire != null && i < fire.Length ? fire[i] : 0;
            bool burning = work > 0;
            if (burning ? flames <= 0 : !detail || faults <= 0 ||
                p.Def.Category == PartCategory.Armor || ship.PartHp[i] >= p.Def.Hp * .70f) continue;
            if (!ship.IsPartAlive(i) || ArmorState.Broken(ship.Cells,i)) continue;
            if (burning) flames--;
            else faults--;
            HotFitting(ship,layer,i,ModuleBox196(ship.Design,p),work,detail);
        }
    }

    static void HotFitting(Ship ship, CanvasItem layer, int i, Rect2 room, float work, bool detail)
    {
        var part = ship.Design.Parts[i];
        var def = part.Def;
        float health = Mathf.Clamp(ship.PartHp[i] / Math.Max(1,def.Hp),0,1);
        float burn = Mathf.Clamp(work / DamageControl.FireWork,0,1);
        float t = MachineTime + i * .731f;
        float wide = Mathf.Max(room.Size.X,room.Size.Y);
        float span = Mathf.Min(DeckUnit * 1.25f, wide * .79f);
        var center = room.GetCenter();
        var fitting = center + Vector2.FromAngle(FireHeading(part,i)) * Mathf.Min(wide*.32f,DeckUnit*.74f);
        var up = Vector2.Up;
        if (work > 0)
        {
            float sway = Mathf.Sin(t*7.1f) * .12f + Mathf.Sin(t*13.7f) * .08f;
            float size = span * (.42f+.58f*burn) * (1 + sway*.5f);
            var basePoint = fitting + up * (size * .18f);
            if (detail)
            {
                Place(layer,"glow",14,DeckSprite(fitting,size*1.86f),
                      new Color(1,.37f,.07f,Soften(.63f + sway)));
                // Each puff fades to zero before its travel wraps.
                for (int j=0; j<2; j++)
                {
                    float age = (t*1.18f+j*.5f)%1;
                    var plume = basePoint + new Vector2(.16f*Mathf.Sin(3*t+j)*age,-.76f*age)*size;
                    Mount197(layer,"pr_fire_plume",DeckSprite(plume,size*(.45f+.75f*age)),
                             age*.6f,new Color(Colors.White,.78f*Mathf.Sin(age*Mathf.Pi)));
                }
                var tongue = basePoint + new Vector2(-.22f,-.12f+sway)*size;
                Mount197(layer,"pr_fire_wisp",DeckSprite(tongue,size*(.79f-sway)),-.36f-sway,Colors.White);
            }
            Mount197(layer,"pr_fire_flame",DeckSprite(basePoint,size),sway,Colors.White);
            if (!detail) return;
            var tip = basePoint + new Vector2(.21f,-.23f-sway)*size;
            Mount197(layer,"pr_fire_wisp",DeckSprite(tip,size*(.63f+sway)),.24f+sway,Colors.White);
        }
        if (!detail) return;
        bool liveWire = (def.PowerDraw > 0 || def.PowerOutput > 0) && ship.PowerRatio > 0;
        float charge = t * (1.22f + .86f*(1-health));
        float cycle = charge%1;
        if (liveWire && cycle < .36f && health < .7f)
        {
            float pulse = Mathf.Sin(Mathf.Pi*cycle/.36f);
            var terminal = center - (fitting-center)*.65f;
            float angle = FireHeading(part,i) + .47f*Mathf.Sin(Mathf.Floor(charge)*7.1f);
            Mount197(layer,"pr_fire_short",DeckSprite(terminal,span*.97f),angle,
                     new Color(Colors.White,Soften(pulse)));
        }
        if (burn > 0 || (health < .4f && liveWire))
        {
            float age = (t * 2.65f)%1;
            var pos = fitting + up * span * (.08f+.65f*age);
            Mount197(layer,"pr_fire_motes",DeckSprite(pos,span*(.27f+.6f*age)),age*.64f,
                     new Color(Colors.White,Soften(Mathf.Sin(Mathf.Pi*age))));
        }
    }
}
