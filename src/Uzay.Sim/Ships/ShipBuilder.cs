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
    public static BuildResult Build(Blueprint bp, GameCatalog catalog)
    {
        var issues = new List<BuildIssue>();
        if (!catalog.Hulls.TryGetValue(bp.Hull, out var hull))
        {
            issues.Add(new BuildIssue(BuildIssueCode.UnknownHull));
            return new BuildResult(null, issues);
        }

        var occupied = new int[hull.Width, hull.Height];
        for (int x = 0; x < hull.Width; x++)
            for (int y = 0; y < hull.Height; y++)
                occupied[x, y] = -1;

        var placed = new List<PlacedPart>();
        for (int i = 0; i < bp.Parts.Count; i++)
        {
            var p = bp.Parts[i];
            if (!catalog.Parts.TryGetValue(p.Part, out var def))
            {
                issues.Add(new BuildIssue(BuildIssueCode.UnknownPart, i));
                continue;
            }
            if (p.Rot is not (0 or 90 or 180 or 270))
            {
                issues.Add(new BuildIssue(BuildIssueCode.InvalidRotation, i));
                continue;
            }
            bool swap = p.Rot is 90 or 270;
            int w = swap ? def.Height : def.Width;
            int h = swap ? def.Width : def.Height;

            // Varsayım (adım 2): motorlar yalnız geriye bakar (Rot 0); yön itkisi adım 4'te açılabilir.
            if (def.Category == PartCategory.Engine && p.Rot != 0)
            {
                issues.Add(new BuildIssue(BuildIssueCode.EngineNotFacingBack, i));
                continue;
            }

            bool inside = true, overlap = false;
            for (int cx = p.X; cx < p.X + w && inside; cx++)
                for (int cy = p.Y; cy < p.Y + h; cy++)
                {
                    if (!hull.IsMountCell(cx, cy)) { inside = false; break; }
                    if (occupied[cx, cy] >= 0) overlap = true;
                }
            if (!inside) { issues.Add(new BuildIssue(BuildIssueCode.OutsideHull, i)); continue; }
            if (overlap) { issues.Add(new BuildIssue(BuildIssueCode.Overlap, i)); continue; }

            for (int cx = p.X; cx < p.X + w; cx++)
                for (int cy = p.Y; cy < p.Y + h; cy++)
                    occupied[cx, cy] = i;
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

    public static ShipStats ComputeStats(HullDef hull, IReadOnlyList<PlacedPart> parts)
    {
        var half = new Vector2(hull.Width / 2f, hull.Height / 2f);

        // Kütle noktaları: gövde kütlesi takılabilir hücrelere eşit dağılır.
        var masses = new List<(Vector2 pos, float mass, float selfInertia)>();
        int cells = hull.MountCellCount;
        float cellMass = hull.Mass / cells;
        for (int y = 0; y < hull.Height; y++)
            for (int x = 0; x < hull.Width; x++)
                if (hull.IsMountCell(x, y))
                    masses.Add((new Vector2(x + 0.5f, y + 0.5f) - half, cellMass, cellMass * 2f / 12f));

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
            Cargo = parts.Sum(p => p.Def.Cargo),
            Hp = hull.Hp + parts.Sum(p => p.Def.Hp),
            ShieldCapacity = parts.Sum(p => p.Def.ShieldCapacity),
            ShieldRegen = parts.Sum(p => p.Def.ShieldRegen),
        };
    }
}
