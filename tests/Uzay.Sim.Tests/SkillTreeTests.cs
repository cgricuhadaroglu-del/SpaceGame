using Uzay.Sim.World;
using Xunit;

namespace Uzay.Sim.Tests;

public class SkillTreeTests
{
    [Fact]
    public void EachMasteryNeedsItsOwnBranchAndFourOtherRanks()
    {
        for(int id=0;id<SkillTree.Size;id++)
        {
            if(id%5<3)continue;
            int root=id-id%5;
            int parent=id-2;
            var tree=new SkillTree();
            Assert.Equal(SkillTree.Access.Locked,tree.State(parent,9));
            Assert.True(tree.Allocate(root,9));
            Assert.True(tree.Allocate(parent,9));
            Assert.Equal(SkillTree.Access.Locked,tree.State(id,9));
            Assert.True(tree.Allocate(parent,9));
            Assert.Equal(SkillTree.Access.Spend,tree.State(id,9));
            Assert.True(tree.Allocate(root,9));
            Assert.Equal(SkillTree.Access.Points,tree.State(id,4));
            Assert.True(tree.Allocate(id,5));
            Assert.Equal(id,tree.Chosen());
            Assert.Equal(SkillTree.Access.Full,tree.State(id,6));
            Assert.False(tree.Allocate(root,5,true));
            Assert.False(tree.Allocate(parent,5,true));
            Assert.True(tree.Allocate(id,5,true));
            Assert.True(tree.Allocate(parent,5,true));
            Assert.Equal(3,tree.Spent);
        }
    }

    [Fact]
    public void RefundDoesNotClearOrderCooldownOrChangeOtherCrew()
    {
        var sim=Round5Tests.NewSim();
        var m=sim.Mech;
        Roster.Sync(sim);
        var crew=m.Roster[0];
        var tree=m.CommandSkills;
        foreach(int id in new[]{5,5,7,7,9,6,6})Assert.True(tree.Allocate(id,7));
        Assert.Equal(SkillTree.Access.Exclusive,tree.State(8,8));
        Assert.True(crew.Skills.Allocate(10,SkillTree.Budget(sim,crew)));
        Assert.Equal(0,m.Roster[1].Skills.Spent);
        Assert.True(BridgeOrders.Activate(sim));
        Assert.True(BridgeOrders.Active(m,9));
        Assert.Equal(1.66f,Fabricator.Rate(m),3);
        var copy=m.Clone();
        tree.Clear();
        Assert.False(BridgeOrders.Active(m,9));
        Assert.True(BridgeOrders.Active(copy,9));
        Assert.Equal(1,copy.Roster[0].Skills[10]);
        Assert.Equal(1,crew.Skills.Spent);
        BridgeOrders.Tick(m,BridgeOrders.Duration);
        foreach(int id in new[]{0,0,2,2,4})Assert.True(tree.Allocate(id,5));
        Assert.False(BridgeOrders.Activate(sim));
        BridgeOrders.Tick(m,BridgeOrders.Cooldown-BridgeOrders.Duration);
        Assert.True(BridgeOrders.Activate(sim));
    }
}
