using System.Collections.Generic;
using Godot;

namespace Uzay.Game;

/// <summary>
/// Kargosuz ölen gemilerin kısa ömürlü görsel enkazı. Kayıt dosyasına girmez.
/// </summary>
public partial class WorldDecor
{
    private sealed class Hulk
    {
        public string Hull = ""; public string Style = "";
        public Vector2 Pos; public float Angle, Radius; public uint Seed; public double Born;
    }
    private readonly List<Hulk> _hulks = new();
    private const float HulkLife = 75f;
    private double _hulkClock;

    /// <summary>Kargosuz yok olan gemi için süs enkazı (en çok kaliteye göre 8/16/28).</summary>
    public void AddHulk(string hull, string style, Vector2 pos, float angle, float radiusUnits, uint seed, float age0 = 0f)
    {
        int max = Gfx.Q switch { 0 => 8, 1 => 16, _ => 28 };
        if (_hulks.Count >= max) _hulks.RemoveAt(0);
        _hulks.Add(new Hulk { Hull = hull, Style = style, Pos = pos, Angle = angle, Radius = radiusUnits, Seed = seed, Born = _hulkClock - age0 });
    }

    public void ClearHulks() => _hulks.Clear();

    private void DrawHulks(float t)
    {
        _hulkClock += GetProcessDeltaTime(); // oyun karesiyle ilerler (yavaş karede enkaz erken soğumasın)
        double now = _hulkClock;
        _hulks.RemoveAll(h => now - h.Born > HulkLife);
        foreach (var h in _hulks)
        {
            float age = (float)(now - h.Born);
            float fade = Mathf.Clamp((HulkLife - age) / 12f, 0, 1);
            float radius = h.Radius * U;
            if (View.Grow(radius * 1.8f).HasPoint(h.Pos))
                Wreckage.Hull(this, h.Pos, radius, h.Angle, h.Seed, age, fade, h.Style, true);
        }
    }
}
