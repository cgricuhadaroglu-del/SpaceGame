using System.Numerics;

namespace Uzay.Sim.World;

public static class SpaceWeather
{
    public static bool Safe(StarSystem sys, Vector2 p) =>
        sys.Stations.Any(s=>Vector2.DistanceSquared(s.Position,p)<MathF.Pow(20+s.Def.Radius,2)) ||
        sys.Gates.Any(g=>Vector2.DistanceSquared(g.Position,p)<400);

    public static void Place(Galaxy galaxy)
    {
        foreach(var sys in galaxy.Systems)
        {
            sys.Weather.Clear();
            var random=new Random(unchecked(galaxy.Seed * 997 + sys.Id * 16381 + 199));
            float radius=sys.StarType switch{"blue"=>56,"red"=>35,_=>43};
            sys.Weather.Add(new("solar",sys.StarPosition,radius+random.Next(9)));
            int clouds=sys.Id==galaxy.StartSystem?1:random.Next(1,4);
            for(int i=0;i<clouds;i++)
            for(int j=0;j<48;j++)
            {
                float a=random.NextSingle()*MathF.Tau;
                float r=random.Next(43,79);
                var center=sys.StarPosition+new Vector2(MathF.Cos(a),MathF.Sin(a))*random.Next(145,310);
                if(sys.Id==galaxy.StartSystem && center.Length()<r+125)continue;
                if(sys.Gates.Any(g=>Vector2.Distance(g.Position,center)<r+55) ||
                   sys.Stations.Any(s=>Vector2.Distance(s.Position,center)<r+s.Def.Radius+65) ||
                   sys.Weather.Any(z=>Vector2.Distance(z.Center,center)<r+z.Radius+6))continue;
                sys.Weather.Add(new("fog",center,r));
                break;
            }
        }
    }

    public static float Visibility(StarSystem sys,Vector2 at)
    {
        foreach(var zone in sys.Weather)
        {
            if(zone.Kind!="fog")continue;
            float d=Vector2.DistanceSquared(zone.Center,at);
            if(d<zone.Radius*zone.Radius)
                return 0.45f+0.55f*d/(zone.Radius*zone.Radius);
        }
        return 1;
    }
}
