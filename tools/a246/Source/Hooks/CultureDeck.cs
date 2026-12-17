using Godot;
using System.Runtime.CompilerServices;
using Uzay.Sim.Data;
using Uzay.Sim.Flight;
using Uzay.Sim.Ships;
using Uzay.Sim.World;

namespace SpaceNext;

public static partial class Hooks
{
    // The sockets belong to the design, not the camera. Each socket is square,
    // including the two linked seats in a wide bridge. Leave custom paint alone.
    readonly record struct DeckSocket(int Part, Vector2 Center, float Side, int Wall = -1);
    static readonly ConditionalWeakTable<ShipDesign, DeckSocket[]> DeckSockets = new();
    static DeckSocket[] FindDeckSockets(ShipDesign design)
    {
        var result = new List<DeckSocket>();
        var map = Doors.For(design);
        for (int i = 0; i < design.Parts.Count; ++i)
        {
            var part = design.Parts[i];
            var def = part.Def;
            if (def.Shape != null) continue;
            bool lane = Logistics.IsCorridor(def);
            if (!lane && !Logistics.IsQuarters(def) &&
                def.Category is not (PartCategory.Reactor or PartCategory.Bridge or PartCategory.Shield))
                continue;
            if (design.Blueprint.Deck?.Paint.Any(p =>
                part.Rect.Contains(new(p.X + .5f, p.Y + .5f))) == true) continue;
            if (lane)
            {
                // Rails only follow sealed sides. A door and its adjoining
                // travel lane stay completely clear, including at junctions.
                int x = (int)part.CX, y = (int)part.CY;
                if (part.W != 1 || part.H != 1 || !map.Walkable(x,y)) continue;
                for (int side = 0; side < 4; ++side)
                {
                    int a = x + (side == 1 ? 1 : side == 3 ? -1 : 0);
                    int b = y + (side == 2 ? 1 : side == 0 ? -1 : 0);
                    if (map.Walkable(a,b) && !map.Wall(x,y,a,b)) continue;
                    result.Add(new(i, new(part.CX, part.CY), 1, side));
                }
            }
            else if (part.W == part.H)
                result.Add(new(i, new(part.CX, part.CY), part.W));
            else if (def.Category == PartCategory.Bridge && def.Width == 2 * def.Height)
            {
                var offset = part.W > part.H ? Vector2.Right : Vector2.Down;
                var center = new Vector2(part.CX, part.CY);
                offset *= .5f * def.Height;
                result.Add(new(i, center - offset, def.Height));
                result.Add(new(i, center + offset, def.Height));
            }
        }
        return result.ToArray();
    }

    // The centre and all four approach lanes are transparent. Both the hangar
    // and live cutaway use the same sockets. The live layer checks loss and
    // wear before painting, just like the matching fittings on the outer hull.
    static void DeckFittings(CanvasItem layer, ShipDesign design, Vector2 origin, float u,
                             Ship? ship = null)
    {
        if (u <= 0 || FleetYard(design, ship) is not { } yard) return;
        var sockets = DeckSockets.GetValue(design, FindDeckSockets);
        if (sockets.Length == 0) return;
        var art = DeckFittingIds.GetValue(yard, static y =>
            new[] { "pr_insignia_" + y.Name, "pr_insignia_" + y.Name + "_lane" });
        var brace = GridTexture(art[0]);
        foreach (var socket in sockets)
        {
            int i = socket.Part;
            var tint = Colors.White;
            if (ship != null)
            {
                if (!ship.IsPartAlive(i) || ArmorState.Broken(ship.Cells, i)) continue;
                var hp = Math.Clamp(ship.PartHp[i] / Math.Max(1f, design.Parts[i].Def.Hp), 0, 1);
                tint = tint.Darkened((1 - hp) * .65f);
            }
            var box = Square196(origin + socket.Center * u, socket.Side * u);
            if (socket.Wall < 0) layer.DrawTextureRect(brace, box, false, tint);
            else Mount197(layer, art[1], box, socket.Wall * Mathf.Pi * .5f, tint);
        }
    }

    static readonly ConditionalWeakTable<Foundry, string[]> DeckFittingIds = new();
}
