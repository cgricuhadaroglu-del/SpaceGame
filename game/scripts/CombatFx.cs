using System.Collections.Generic;
using Godot;
using Uzay.Sim;
using Uzay.Sim.Combat;

namespace Uzay.Game;

/// <summary>
/// Mermiler, isabet kıvılcımı, kalkan dalgası, patlama ve hedef işareti (yer tutucu efektler,
/// karar 308, 427, 455). Toplamalı ve ışıktan bağımsız çizilir. Simülasyonu etkilemez.
/// </summary>
public partial class CombatFx : Node2D
{
    private const float U = Units.PixelsPerUnit;

    private struct Fx
    {
        public CombatEventKind Kind;
        public Vector2 Pos;
        public float Age, Life, Size;
        public Color Color;
        public Vector2[] Debris;
    }

    private readonly List<Fx> _fx = new();
    private readonly RandomNumberGenerator _rng = new() { Seed = 99 };
    private Simulation? _sim;
    private float _alpha;

    public int? MarkedTargetId { get; set; }

    public override void _Ready()
    {
        Material = new CanvasItemMaterial
        {
            BlendMode = CanvasItemMaterial.BlendModeEnum.Add,
            LightMode = CanvasItemMaterial.LightModeEnum.Unshaded,
        };
        ZIndex = 10;
    }

    public void Sync(Simulation sim, float alpha, double delta)
    {
        _sim = sim;
        _alpha = alpha;
        float dt = sim.Clock.Paused ? 0f : (float)delta;

        foreach (var e in sim.Events) Spawn(e);

        for (int i = _fx.Count - 1; i >= 0; i--)
        {
            var f = _fx[i];
            f.Age += dt;
            if (f.Age >= f.Life) _fx.RemoveAt(i);
            else _fx[i] = f;
        }
        QueueRedraw();
    }

    private void Spawn(CombatEvent e)
    {
        var pos = Units.ToPixels(e.Position);
        switch (e.Kind)
        {
            case CombatEventKind.Hit when e.Type == Uzay.Sim.Data.DamageType.Explosive:
                _fx.Add(new Fx { Kind = e.Kind, Pos = pos, Life = 0.5f, Size = 30, Color = new Color(1f, 0.55f, 0.2f), Debris = Scatter(8, 60) });
                break;
            case CombatEventKind.Hit:
                _fx.Add(new Fx { Kind = e.Kind, Pos = pos, Life = 0.25f, Size = 10, Color = new Color(1f, 0.75f, 0.35f), Debris = Scatter(5, 40) });
                break;
            case CombatEventKind.ShieldHit:
                _fx.Add(new Fx { Kind = e.Kind, Pos = pos, Life = 0.3f, Size = 14, Color = new Color(0.45f, 0.9f, 1f) });
                break;
            case CombatEventKind.PartDestroyed:
                _fx.Add(new Fx { Kind = e.Kind, Pos = pos, Life = 0.6f, Size = 26, Color = new Color(1f, 0.6f, 0.25f), Debris = Scatter(10, 70) });
                break;
            case CombatEventKind.ShipDestroyed:
                _fx.Add(new Fx { Kind = e.Kind, Pos = pos, Life = 1.4f, Size = 90, Color = new Color(1f, 0.55f, 0.2f), Debris = Scatter(24, 120) });
                break;
            case CombatEventKind.Fired:
                _fx.Add(new Fx { Kind = e.Kind, Pos = pos, Life = 0.08f, Size = 6, Color = e.Type == Uzay.Sim.Data.DamageType.Energy ? new Color(1f, 0.5f, 0.45f) : new Color(1f, 0.85f, 0.5f) });
                break;
        }
    }

    private Vector2[] Scatter(int n, float speed)
    {
        n = Mathf.Max(2, Mathf.RoundToInt(n * Settings.VfxScale)); // VFX kalitesi (karar 398)
        var v = new Vector2[n];
        for (int i = 0; i < n; i++) v[i] = Vector2.FromAngle(_rng.RandfRange(0, Mathf.Tau)) * _rng.RandfRange(speed * 0.3f, speed);
        return v;
    }

    public override void _Draw()
    {
        if (_sim is null) return;

        // Mermiler: kinetik = kısa sıcak çekirdek + iz, enerji = uzun ince ışın
        foreach (var p in _sim.Projectiles)
        {
            var pos = Units.ToPixels(p.InterpolatedPosition(_alpha));
            var dir = new Vector2(p.Velocity.X, p.Velocity.Y).Normalized();
            if (p.Type == Uzay.Sim.Data.DamageType.Explosive)
            {
                // füze: duman izi + gövde + alev ucu
                for (int k = 1; k <= 5; k++)
                    DrawCircle(pos - dir * (6f + k * 6f), 2.5f + k * 0.9f, new Color(0.75f, 0.72f, 0.7f, 0.32f - k * 0.05f));
                DrawLine(pos - dir * 9f, pos + dir * 3f, Paper.Ink, 6f);
                DrawLine(pos - dir * 8f, pos + dir * 2f, new Color(0.85f, 0.85f, 0.8f), 3.6f);
                DrawCircle(pos + dir * 3f, 2f, new Color(0.85f, 0.35f, 0.23f));
                DrawCircle(pos - dir * 10f, 3f, new Color(1f, 0.8f, 0.4f, 0.9f));
            }
            else if (p.Type == Uzay.Sim.Data.DamageType.Energy)
            {
                DrawLine(pos - dir * 22f, pos, new Color(1f, 0.35f, 0.3f, 0.9f), 3f);
                DrawLine(pos - dir * 14f, pos, new Color(1f, 0.9f, 0.85f, 1f), 1.2f);
            }
            else
            {
                DrawLine(pos - dir * 16f, pos, new Color(1f, 0.6f, 0.2f, 0.5f), 3f);
                DrawCircle(pos, 2.6f, new Color(1f, 0.92f, 0.6f));
            }
        }

        foreach (var f in _fx)
        {
            float t = f.Age / f.Life;
            var c = f.Color;
            switch (f.Kind)
            {
                case CombatEventKind.ShieldHit:
                    DrawArc(f.Pos, f.Size * (0.6f + t), 0, Mathf.Tau, 24, new Color(c, 0.9f * (1 - t)), 2.5f, true);
                    break;
                case CombatEventKind.Fired:
                    DrawCircle(f.Pos, f.Size * (1 - t), new Color(c, 0.9f));
                    break;
                default:
                    // Boyalı yumuşak parıltı: iç içe saydam daireler
                    float r = f.Size * (0.4f + 0.8f * Mathf.Sqrt(t));
                    float a = 1 - t;
                    DrawCircle(f.Pos, r, new Color(c, 0.25f * a));
                    DrawCircle(f.Pos, r * 0.6f, new Color(c.Lightened(0.3f), 0.45f * a));
                    DrawCircle(f.Pos, r * 0.25f, new Color(1, 1, 0.9f, 0.8f * a));
                    if (f.Debris is not null)
                        foreach (var d in f.Debris)
                            DrawCircle(f.Pos + d * f.Age, 1.8f, new Color(1f, 0.8f, 0.4f, a));
                    break;
            }
        }

        DrawMining();

        // Hedef işareti (köşe parantezleri)
        if (MarkedTargetId is int id && _sim.FindShip(id) is { } target)
        {
            var center = Units.ToPixels(target.InterpolatedPosition(_alpha));
            float r = target.Design.Radius * U + 8f;
            var col = new Color(1f, 0.35f, 0.3f, 0.9f);
            for (int k = 0; k < 4; k++)
            {
                var corner = center + new Vector2(k % 2 == 0 ? -r : r, k < 2 ? -r : r);
                var sx = new Vector2(k % 2 == 0 ? 10 : -10, 0);
                var sy = new Vector2(0, k < 2 ? 10 : -10);
                DrawLine(corner, corner + sx, col, 2f);
                DrawLine(corner, corner + sy, col, 2f);
            }
        }
    }

    /// <summary>Madencilik ışını (karar 365): lazer parçasından taşa titrek ışın + taştan gemiye akan parçacıklar.</summary>
    private void DrawMining()
    {
        if (_sim is null) return;
        float time = (float)Time.GetTicksMsec() / 1000f;
        foreach (var ship in _sim.Ships)
        {
            if (ship.MiningTargetId is not int aid) continue;
            Uzay.Sim.World.Asteroid? rock = null;
            foreach (var a in _sim.Asteroids) if (a.Id == aid) { rock = a; break; }
            if (rock is null) continue;

            var parts = ship.Design.Parts;
            int li = -1;
            for (int i = 0; i < parts.Count; i++)
                if (parts[i].Def.Category == Uzay.Sim.Data.PartCategory.MiningLaser && ship.IsPartAlive(i)) { li = i; break; }
            if (li < 0) continue;

            var pos = ship.InterpolatedPosition(_alpha);
            float ang = ship.InterpolatedAngle(_alpha);
            var from = Units.ToPixels(pos + Uzay.Sim.Flight.FlightModel.Rotate(ship.Design.PartCenterLocal(li), ang));
            var rockPx = Units.ToPixels(rock.Position);
            var dir = (rockPx - from).Normalized();
            var to = rockPx - dir * rock.Radius * U * 0.5f;
            float flick = 0.75f + 0.25f * Mathf.Sin(time * 40f);

            DrawLine(from, to, new Color(0.3f, 1f, 0.75f, 0.35f * flick), 7f);
            DrawLine(from, to, new Color(0.75f, 1f, 0.9f, 0.9f), 2f);
            DrawCircle(to, 7f * flick, new Color(0.5f, 1f, 0.8f, 0.6f));

            // taştan gemiye akan maden zerreleri
            var ore = Color.FromString(_sim.Good(rock.Good).Color, Colors.White);
            bool full = ship.CargoFree <= 0.001f;
            for (int k = 0; k < 6 && !full; k++)
            {
                float t = Mathf.PosMod(time * 1.6f + k / 6f, 1f);
                var side = dir.Orthogonal() * Mathf.Sin(k * 2.3f + time * 3f) * 6f;
                DrawCircle(to.Lerp(from, t) + side * (1 - t), 2.6f, new Color(ore, 1f - t * 0.6f));
            }
        }
    }
}
