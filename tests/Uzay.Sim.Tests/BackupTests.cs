using System;
using System.Linq;
using Uzay.Sim.World;
using Xunit;

namespace Uzay.Sim.Tests;

public class BackupTests
{
    private static readonly DateTime T0 = new(2026, 12, 12, 18, 0, 0);

    [Fact]
    public void Manual_AlwaysBacksUp_AndKeepsFive()
    {
        var existing = Enumerable.Range(0, 5).Select(i => new Backups.Entry(Backups.NameFor("manual", T0.AddMinutes(i)), T0.AddMinutes(i))).ToList();
        var (b, del) = Backups.Plan("manual", existing, T0.AddMinutes(6), manual: true);
        Assert.True(b);
        Assert.Single(del);
        Assert.Equal(Backups.NameFor("manual", T0), del[0]); // en eskisi gider
    }

    [Fact]
    public void Auto_BacksUpAtMostEveryTenMinutes_AndIgnoresOtherSlot()
    {
        var existing = new[]
        {
            new Backups.Entry(Backups.NameFor("auto", T0), T0),
            new Backups.Entry(Backups.NameFor("manual", T0.AddMinutes(9)), T0.AddMinutes(9)),
        };
        Assert.False(Backups.Plan("auto", existing, T0.AddMinutes(5), false).Backup);
        Assert.True(Backups.Plan("auto", existing, T0.AddMinutes(10), false).Backup);
        Assert.Empty(Backups.Plan("auto", existing, T0.AddMinutes(10), false).Delete);
        Assert.True(Backups.Plan("auto", Array.Empty<Backups.Entry>(), T0, false).Backup);
    }
}
