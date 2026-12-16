using System.Numerics;
using System.Reflection;
using Uzay.Sim;
using Uzay.Sim.AI;
using Uzay.Sim.Data;
using Uzay.Sim.Flight;
using Uzay.Sim.Ships;
using Uzay.Sim.World;

public static class Cases
{
    private const BindingFlags Any = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static;
    static void Require(bool pass, string message)
    {
        if (!pass) throw new InvalidDataException(message);
    }
    static void Set(object obj, string property, object value) =>
        obj.GetType().GetProperty(property, Any)!.SetValue(obj, value);

    public static string Run()
    {
        var lines = new List<string>();
        var sim = new Simulation(null,null);
        var parts = new List<PlacedPart>();
        var design = new ShipDesign(new Blueprint { Id="checks", Hull="sample" }, new HullDef { Id="sample", Layout = new[] {"#"} }, parts,
            new ShipStats { Hp=100, Mass=10, Inertia=1 });
        Ship Add(AiKind ai, int x) => sim.Spawn(design,new Vector2(x,0),0,ai==AiKind.Pirate ? 1 : 0,ai);
        var player = Add(AiKind.None,0);
        Set(sim,"PlayerShipId",player.Id);

        // Include all categories and repeat with the same modified list.
        Require(Crew.Needed(player)==0,"Nonzero crew on empty layout");
        foreach (var category in Enum.GetValues<PartCategory>())
        {
            parts.Add(new PlacedPart(new PartDef { Id=category.ToString(), Category=category },0,0,0,1,1));
            Require(Crew.Needed(player)==parts.Sum(p => Crew.Needed(p.Def)),"Crew total mismatch");
        }
        lines.Add($"crew {parts.Count} {Crew.Needed(player)}");
        parts.Clear();
        Require(Crew.Needed(player)==0,"Stale crew value after clearing parts");

        var station = new Station(new StationDef { Id="checks", Radius=10 });
        var goods = new MarketEntry { Good="sample", Stock=11 };
        station.Market.Add(goods);
        sim.CurrentSystem.Stations.Add(station);
        Ship Trader(int x, int amount)
        {
            var t = Add(AiKind.Trader,x);
            Set(t,"Trade", new TradeRun { Destination=Vector2.Zero, Station=station.Id, Good="sample", Amount=amount });
            return t;
        }
        var one = Trader(0,3);
        var waiting = Trader(20,5);
        var two = Trader(0,7);
        var sid = sim.CurrentSystem.Id;
        foreach (Ship t in new[]{one, waiting})
            sim.Contracts.Add(new Contract { Kind="escort", Id=$"escort-{t.Id}", EscortShip=t.Id,
                FromSystem=sid, ToSystem=sid, FromStation=station.Id, ToStation=station.Id, Good="sample", Reward=10 });
        var traffic = typeof(Simulation).GetMethod("StepTraffic", Any)!;
        void Arrivals()
        {
            traffic.Invoke(sim, new object[]{1f/60});
            lines.Add($"trade {goods.Stock:R} {sim.TradeRunsCompleted} {sim.Credits:R} {sim.Contracts.Count} {sim.ContractsCompleted} {sim.LastEscortArrived} {sim.LastEscortResult} " +
                string.Join(',',sim.Ships.Select(s=>s.Id)));
        }
        Arrivals();
        Require(goods.Stock==21 && sim.TradeRunsCompleted==2 && sim.Contracts.Count==1 &&
            sim.Contracts[0].EscortShip==waiting.Id && one.Trade==null && two.Trade==null && waiting.Trade!=null,
            "Same-step arrivals or escort completion differed");
        Set(waiting,"Position",Vector2.Zero);
        Arrivals();
        Require(goods.Stock==26 && sim.TradeRunsCompleted==3 && sim.Contracts.Count==0,"Delayed escort failure");
        Arrivals();
        Require(goods.Stock==26 && sim.TradeRunsCompleted==3,"Delivery counted twice");

        var first = Add(AiKind.Pirate,10);
        var second = Add(AiKind.Pirate,15);
        Set(first,"Shield",15f);
        Set(second,"Shield",30f);
        var battle = new BattleState { System=sid, PlayerId=player.Id, PlayerHp=player.HullHp+player.Shield };
        Set(sim,"Battle",battle);
        var step = typeof(Battle).GetMethod("Step",Any)!;
        void Advance()
        {
            step.Invoke(null,new object[]{sim,1f/60});
            lines.Add($"battle {battle.Time:R} {battle.DamageDealt:R} {battle.DamageTaken:R} " +
                string.Join(',',battle.Hostiles.Select(h=>$"{h.Key}={h.Value:R}")));
        }
        Advance();
        Require(battle.Hostiles.Keys.SequenceEqual(new[]{first.Id,second.Id}),"Missing tracked ships");
        ((List<Ship>)sim.Ships).Remove(first);
        Set(second,"Shield",17f);
        Set(second,"Position",new Vector2(200,0));
        Advance();
        Require(battle.Hostiles.Keys.SequenceEqual(new[]{second.Id}),"Stale tracked ship or lost distant ship");
        Require(battle.DamageDealt==28f,"Missing change to tracked ship value");
        ((List<Ship>)sim.Ships).Remove(second);
        Advance();
        Require(battle.Hostiles.Count==0 && battle.DamageDealt==45f,"Last tracked ship not cleared");

        var rock = typeof(Simulation).Assembly.GetType("Uzay.Sim.World.Round12", true)!
            .GetMethod("BlockedByRock",Any)!;
        bool Blocked(float x, float y) =>
            (bool)rock.Invoke(null,new object[]{sim,new Vector2(x,y)})!;
        var items = sim.CurrentSystem.Asteroids;
        items.Clear();
        Require(!Blocked(0,0),"Empty list marked as blocked");
        items.Add(new Asteroid { Good="sample", Id=1, Position=new Vector2(-50,0), Radius=2 });
        items.Add(new Asteroid { Good="sample", Id=2, Position=Vector2.Zero, Radius=5 });
        // Dot product 2*2+4*4 == 5*5*0.8 must be excluded by the strict inequality.
        Require(Blocked(2,3.99f) && !Blocked(2,4) && !Blocked(2,4.01f),"Asteroid boundary changed");
        items.RemoveAt(1);
        Require(!Blocked(0,0) && Blocked(-50,0),"Stale asteroid list");
        lines.Add("asteroid boundary and removal passed");
        return string.Join(Environment.NewLine,lines);
    }
}
