using System;
using System.Linq;
using Uzay.Sim.World;
using Xunit;

namespace Uzay.Sim.Tests;

/// <summary>Kullanıcı 14.12: gezegenlerin ayları. Tohumdan deterministik, gerçekçi oran, yörüngeler çakışmaz, 200 sistemde hızlı.</summary>
public class MoonTests
{
    private static Galaxy Make(int n = 200, int seed = 42)
    {
        var def = TestData.LoadGalaxy() with { SystemCount = n };
        return GalaxyGenerator.Generate(def, TestData.LoadEconomy(), seed);
    }

    [Fact]
    public void Moons_AreDeterministicFromSeed()
    {
        var a = Make(); var b = Make();
        for (int s = 0; s < a.Systems.Count; s += 7)
            for (int p = 0; p < a.Systems[s].Planets.Count; p++)
                Assert.Equal(Moons.For(a.Seed, a.Systems[s], p), Moons.For(b.Seed, b.Systems[s], p));
        var c = Make(seed: 43);
        int diff = 0;
        for (int s = 0; s < 40; s++)
            for (int p = 0; p < Math.Min(a.Systems[s].Planets.Count, c.Systems[s].Planets.Count); p++)
                if (!Moons.For(a.Seed, a.Systems[s], p).SequenceEqual(Moons.For(c.Seed, c.Systems[s], p))) diff++;
        Assert.True(diff > 10);
    }

    [Fact]
    public void Moons_HaveRealisticSizesAndOrbits()
    {
        var g = Make();
        int gas = 0, gasWith = 0, lava = 0, lavaWith = 0, total = 0;
        foreach (var sys in g.Systems)
            for (int p = 0; p < sys.Planets.Count; p++)
            {
                var pl = sys.Planets[p];
                var ms = Moons.For(g.Seed, sys, p);
                total += ms.Count;
                if (pl.Type == "gas") { gas++; if (ms.Count > 0) gasWith++; }
                if (pl.Type == "lava") { lava++; if (ms.Count > 0) lavaWith++; }
                Assert.True(ms.Count <= 5);
                float prevOuter = pl.Size;
                float prevPeriod = 0;
                foreach (var m in ms)
                {
                    Assert.Contains(m.Kind, Moons.Kinds);
                    Assert.True(m.Radius >= Moons.MinRadius);
                    Assert.True(m.Radius < pl.Size * 0.3f || m.Radius == Moons.MinRadius, $"ay {m.Radius} gezegen {pl.Size}");
                    Assert.True(m.Orbit - m.Radius >= prevOuter, "yörüngeler gezegene ya da önceki aya taşmamalı");
                    Assert.True(m.Period > prevPeriod, "dış ay daha yavaş döner");
                    Assert.True(m.Period >= 60f, "yavaş yörünge");
                    prevOuter = m.Orbit + m.Radius; prevPeriod = m.Period;
                }
            }
        Assert.True(gasWith > gas * 0.9, $"gaz devlerinin çoğunun ayı olur ({gasWith}/{gas})");
        Assert.True(lavaWith < lava * 0.6 + 1, $"lav dünyalarının çoğu aysız ({lavaWith}/{lava})");
        Assert.True(total > g.Systems.Count, "galakside bol ay");
    }

    [Fact]
    public void Moons_GenerateFastFor200Systems()
    {
        var g = Make();
        var sw = System.Diagnostics.Stopwatch.StartNew();
        int n = 0;
        foreach (var sys in g.Systems)
            for (int p = 0; p < sys.Planets.Count; p++) n += Moons.For(g.Seed, sys, p).Count;
        Assert.True(sw.ElapsedMilliseconds < 200, $"{sw.ElapsedMilliseconds} ms");
        Assert.True(n > 0);
    }

    [Fact]
    public void MoonAngle_AdvancesSlowly()
    {
        var m = new Moon("crater", 1, 20, Moons.BasePeriod * MathF.Pow(2, 1.5f), 0.5f, 1, false, 0, 1);
        float a0 = Moons.Angle(m, 0), a1 = Moons.Angle(m, 1);
        Assert.Equal(0.5f, a0, 3);
        Assert.InRange(a1 - a0, 0.001f, 0.05f);
        var r = m with { Dir = -1 };
        Assert.True(Moons.Angle(r, 1) < a0);
    }
}
