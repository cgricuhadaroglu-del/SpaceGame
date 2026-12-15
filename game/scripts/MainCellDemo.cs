using System.Linq;
using Godot;
using Uzay.Sim.Combat;
using Uzay.Sim.Flight;
using NVec = System.Numerics.Vector2;

namespace Uzay.Game;

/// <summary>Bulutta görsel kontrol: `-- --autopilot --cell-demo`. Filoya iki büyük gemi ekler, gövdelerinden ısırık alır ve kıçlarını keser.</summary>
public partial class Main
{
    private void CellDemo(Ship p)
    {
        p.Teleport(p.Position + new NVec(0, -240), 0); p.Velocity = NVec.Zero;
        foreach (var id in new[] { "heavy_cruiser", "battleship" })
            if (_sim.ShipyardDesigns.FirstOrDefault(d => d.Blueprint.Id == id) is { } md) Uzay.Sim.World.Fleet.Add(_sim, md, p.Position, p.Style);
        Uzay.Sim.World.Fleet.Regroup(_sim, p.Position, 0);
        _holdStill = true; _sim.Mech.PatrolTimer = -1; _camera.StepZoom(-1);
        int row = 0;
        foreach (var s in _sim.Ships.Where(s => s.Faction == 0 && s != p)) { s.Teleport(p.Position + (row == 0 ? new NVec(-30, -22) : new NVec(6, 24)), 0); s.Velocity = NVec.Zero; row++; }
        GetTree().CreateTimer(1.0).Timeout += () =>
        {
            int r2 = 0;
            foreach (var s in _sim.Ships.Where(s => s.Faction == 0 && s != p)) { s.Teleport(p.Position + (r2 == 0 ? new NVec(-22, -12) : new NVec(4, 15)), 0); s.Velocity = NVec.Zero; s.AngularVelocity = 0; r2++; }
            foreach (var s in _sim.Ships.Where(s => s.Faction == 0 && !s.Destroyed && HullDamage.Applies(s)).ToList())
            {
                var hc = HullDamage.Ensure(s);
                var d = hc.D;
                int ax = d.Anchor >= 0 ? d.Anchor % d.W : d.W / 2;
                // hasarlı bölge: geminin ortasında is ve çatlak
                for (int i = 0; i < hc.Hp.Length; i++)
                    if (hc.Hp[i] > 0 && (i * 7 + s.Id) % 5 == 0) hc.Hp[i] = hc.MaxHp * 0.3f;
                // üst kenardan ısırık
                int bx = Mathf.Clamp(ax + (ax > d.W / 2 ? -3 : 3), 1, d.W - 2);
                for (int y = 0; y < Mathf.Max(2, d.H / 3); y++)
                    for (int x = bx - 1; x <= bx + (y == 0 ? 1 : 0); x++) HullDamage.DestroyCell(_sim, s, x, y);
                // köprünün uzak yanında bir sütunu kes: o yan enkaz olarak ayrılır
                int col = ax > d.W / 2 ? Mathf.Max(1, d.W / 4) : Mathf.Min(d.W - 2, d.W * 3 / 4);
                for (int y = 0; y < d.H; y++) HullDamage.DestroyCell(_sim, s, col, y);
            }
        };
    }
}
