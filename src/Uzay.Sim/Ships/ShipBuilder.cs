using System.Numerics;
using Uzay.Sim.Data;

namespace Uzay.Sim.Ships;

public enum BuildIssueCode
{
    UnknownHull,
    UnknownPart,
    InvalidRotation,
    OutsideHull,
    Overlap,
    EngineNotFacingBack,
    PowerDeficit,
    OverMassLimit,
    NoEngine,
    NoBridge,
    BadShape,
    /// <summary>Büyük gemi parçası: gövde boyut sınıfı yetmiyor (PartDef.MinClass).</summary>
    HullTooSmall,
}

/// <param name="PartIndex">Şablondaki parça sırası; gemi geneli sorunlarda -1.</param>
public sealed record BuildIssue(BuildIssueCode Code, int PartIndex = -1)
{
    /// <summary>strings.csv anahtarı (editördeki kırmızı gösterge metni).</summary>
    public string TextKey => "BUILD_" + Code switch
    {
        BuildIssueCode.UnknownHull => "UNKNOWN_HULL",
        BuildIssueCode.UnknownPart => "UNKNOWN_PART",
        BuildIssueCode.InvalidRotation => "INVALID_ROTATION",
        BuildIssueCode.OutsideHull => "OUTSIDE_HULL",
        BuildIssueCode.Overlap => "OVERLAP",
        BuildIssueCode.EngineNotFacingBack => "ENGINE_FACING",
        BuildIssueCode.PowerDeficit => "POWER_DEFICIT",
        BuildIssueCode.OverMassLimit => "OVER_MASS",
        BuildIssueCode.NoEngine => "NO_ENGINE",
        BuildIssueCode.NoBridge => "NO_BRIDGE",
        BuildIssueCode.BadShape => "BAD_SHAPE",
        BuildIssueCode.HullTooSmall => "HULL_TOO_SMALL",
        _ => "UNKNOWN",
    };
}

public sealed record BuildResult(ShipDesign? Design, IReadOnlyList<BuildIssue> Issues)
{
    /// <summary>Yeşil gösterge (karar 456): sorun yok ve tasarım üretildi.</summary>
    public bool IsValid => Design is not null && Issues.Count == 0;
}

/// <summary>
/// Şablonu kontrol eder ve <see cref="ShipDesign"/> üretir. Geçersiz şablonda da (gövde biliniyorsa)
/// tasarım üretilir ki editör kırmızı parçaları gösterebilsin; sorunlu parçalar tasarıma girmez.
/// </summary>
public static class ShipBuilder
{
    public static BuildResult Build(Blueprint bp, GameCatalog catalog, BuildSettings? settings = null)
    {
        settings ??= BuildSettings.Default;
        var issues = new List<BuildIssue>();
        if (!catalog.Hulls.TryGetValue(bp.Hull, out var hull))
        {
            issues.Add(new BuildIssue(BuildIssueCode.UnknownHull));
            return new BuildResult(null, issues);
        }
        if (bp.Shape is { Length: > 0 } shape)
        {
            // geçersiz şekil de çizilir (editör gösterebilsin) ama tasarım geçerli sayılmaz
            if (CustomHull.Check(hull, shape) is not null) issues.Add(new BuildIssue(BuildIssueCode.BadShape));
            if (CustomHull.Cells(shape) > 0) hull = CustomHull.Make(hull, shape);
        }

        var placed = new List<PlacedPart>();
        for (int i = 0; i < bp.Parts.Count; i++)
        {
            var p = bp.Parts[i];
            if (!catalog.Parts.TryGetValue(p.Part, out var def))
            {
                issues.Add(new BuildIssue(BuildIssueCode.UnknownPart, i));
                continue;
            }
            var code = CheckPlacement(hull, placed, def, new Vector2(p.X, p.Y), p.Rot, settings);
            if (code is not null)
            {
                issues.Add(new BuildIssue(code.Value, i));
                continue;
            }
            var (w, h) = PlacedPart.Footprint(def, p.Rot);
            placed.Add(new PlacedPart(def, p.X, p.Y, p.Rot, w, h));
        }

        var stats = ComputeStats(hull, placed);

        if (!placed.Any(p => p.Def.Category == PartCategory.Engine))
            issues.Add(new BuildIssue(BuildIssueCode.NoEngine));
        if (!placed.Any(p => p.Def.Category == PartCategory.Bridge))
            issues.Add(new BuildIssue(BuildIssueCode.NoBridge));
        if (stats.PowerBalance < 0)
            issues.Add(new BuildIssue(BuildIssueCode.PowerDeficit));
        if (stats.Mass > stats.MassLimit)
            issues.Add(new BuildIssue(BuildIssueCode.OverMassLimit));

        return new BuildResult(new ShipDesign(bp, hull, placed, stats), issues);
    }

    /// <summary>
    /// Tek parçanın bu konuma konup konamayacağı (editörde yeşil/kırmızı gösterge, karar 456).
    /// null = uygun.
    /// </summary>
    public static BuildIssueCode? CheckPlacement(HullDef hull, IReadOnlyList<PlacedPart> existing, PartDef def,
        Vector2 center, int rot, BuildSettings? settings = null)
    {
        settings ??= BuildSettings.Default;
        if (rot is not (0 or 90 or 180 or 270)) return BuildIssueCode.InvalidRotation;
        // Yönlü itki (tur 34): motor her yöne bakabilir; 0° ileri, 180° fren, 90/270° yan itki verir.

        var (w, h) = PlacedPart.Footprint(def, rot);
        var rect = RectF.FromCenter(center, w, h);
        if (def.MinClass > hull.SizeClass) return BuildIssueCode.HullTooSmall;
        if (def.Shape is not null)
        {
            // biçimli zırh: tam kare hizasında, altındaki gövde karesi aynı biçim ve yönde olmalı
            int cx = (int)MathF.Floor(center.X), cy = (int)MathF.Floor(center.Y);
            if (MathF.Abs(center.X - cx - 0.5f) > 0.01f || MathF.Abs(center.Y - cy - 0.5f) > 0.01f || hull.CellAt(cx, cy) != CellShapes.Char(def.Shape, rot))
                return BuildIssueCode.OutsideHull;
        }
        else if (SupportFraction(hull, rect) < settings.MinSupport) return BuildIssueCode.OutsideHull;
        foreach (var o in existing)
        {
            // v0.64 (kullanıcı 15.12): biçimli kare TEK parçalıdır. Aynı kareye ikinci bir üçgen (ters, ayna ya da başka aile)
            // ya da başka bir parça konamaz; boş kalan yarı doldurulamaz. Çakışma payına (OverlapTolerance) bakılmaz.
            if ((def.Shape is not null || o.Def.Shape is not null) && rect.OverlapArea(o.Rect) > 1e-4f) return BuildIssueCode.Overlap;
            if (rect.OverlapArea(o.Rect) > settings.OverlapTolerance) return BuildIssueCode.Overlap;
        }
        return null;
    }

    /// <summary>Dikdörtgenin gövde hücreleri üstündeki alan oranı (örnekleme ile, hücre başına 4×4).</summary>
    public static float SupportFraction(HullDef hull, RectF r)
    {
        const float step = 0.25f;
        int nx = Math.Max(1, (int)MathF.Round(r.W / step));
        int ny = Math.Max(1, (int)MathF.Round(r.H / step));
        int inside = 0;
        for (int ix = 0; ix < nx; ix++)
            for (int iy = 0; iy < ny; iy++)
            {
                float x = r.X + (ix + 0.5f) * r.W / nx;
                float y = r.Y + (iy + 0.5f) * r.H / ny;
                if (hull.IsMountCell((int)MathF.Floor(x), (int)MathF.Floor(y))) inside++;
            }
        return inside / (float)(nx * ny);
    }

    public static ShipStats ComputeStats(HullDef hull, IReadOnlyList<PlacedPart> parts)
    {
        var half = new Vector2(hull.Width / 2f, hull.Height / 2f);

        // Kütle noktaları: gövde kütlesi takılabilir hücrelere eşit dağılır.
        var masses = new List<(Vector2 pos, float mass, float selfInertia)>();
        float cellMass = hull.Mass / MathF.Max(0.5f, hull.Area);
        for (int y = 0; y < hull.Height; y++)
            for (int x = 0; x < hull.Width; x++)
                if (hull.IsCell(x, y))
                {
                    float m = cellMass * CellShapes.Area(hull.CellAt(x, y)); // biçimli kare alanı kadar ağır
                    masses.Add((new Vector2(x + 0.5f, y + 0.5f) - half, m, m * 2f / 12f));
                }

        foreach (var p in parts)
            masses.Add((p.CellCenter - half, p.Def.Mass, p.Def.Mass * (p.W * p.W + p.H * p.H) / 12f));

        float total = masses.Sum(m => m.mass);
        var com = Vector2.Zero;
        foreach (var m in masses) com += m.pos * m.mass;
        com /= total;

        float inertia = 0;
        foreach (var m in masses) inertia += m.mass * (m.pos - com).LengthSquared() + m.selfInertia;

        return new ShipStats
        {
            Mass = total,
            MassLimit = hull.MassLimit,
            CenterOfMass = com,
            Inertia = inertia,
            MainThrust = parts.Sum(p => p.Def.Thrust),
            ManeuverThrust = hull.ManeuverThrust + parts.Sum(p => p.Def.ManeuverThrust),
            Torque = hull.Torque + parts.Sum(p => p.Def.Torque),
            PowerOutput = parts.Sum(p => p.Def.PowerOutput),
            PowerDraw = parts.Sum(p => p.Def.PowerDraw),
            Cargo = hull.Cargo + parts.Sum(p => p.Def.Cargo),
            Hp = hull.Hp + parts.Sum(p => p.Def.Hp),
            ShieldCapacity = parts.Sum(p => p.Def.ShieldCapacity),
            ShieldRegen = parts.Sum(p => p.Def.ShieldRegen),
            Dps = parts.Where(p => p.Def.IsGun).Sum(p => p.Def.Damage * Math.Max(1, p.Def.Pellets) * p.Def.SustainedRate),
        };
    }
}
