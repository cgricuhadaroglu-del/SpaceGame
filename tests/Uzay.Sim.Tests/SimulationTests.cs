using Uzay.Sim;

namespace Uzay.Sim.Tests;

public class SimulationTests
{
    [Fact]
    public void Update_FiresSteppedOncePerTick_InOrder()
    {
        var sim = new Simulation();
        var ticks = new List<long>();
        sim.Stepped += ticks.Add;

        sim.Update(0.1);
        sim.Update(0.1);

        Assert.Equal(sim.Clock.Tick, ticks.Count);
        Assert.Equal(Enumerable.Range(1, ticks.Count).Select(i => (long)i), ticks);
    }
}
