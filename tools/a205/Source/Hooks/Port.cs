using Godot;
using Uzay.Game;
using Uzay.Sim.World;

namespace SpaceNext;

public static partial class Hooks
{
    static void PortTraffic(WorldDecor world, Vector2 center, float radius, float clock, float phase, Station station)
    {
        StationTraffic.DrawApproaches(world, center, radius, clock, phase, station, Gfx.Q >= 2 ? 3 : 1);
    }

    // Existing linked runtimes expect this signature and a null result to skip
    // the old orbital drawing pass.
    public static Texture2D? Service(string path, WorldDecor world, Station station, Vector2 c,
                                     float r, float t, string style)
    {
        uint seed = 23;
        foreach (var ch in station.Id) seed = unchecked(seed * 37 + ch);
        PortTraffic(world, c, r, Settings.ScreenShake ? t : 0f, (seed % 3141) * .002f, station);
        return null;
    }

    // Recording camera only. Follow a real berth and the same approach phase
    // as flight, without moving the station, changing growth or forcing traffic.
    static void PortTour(Main main)
    {
        if(Session.Sim is not {} sim || sim.Stations.FirstOrDefault() is not {} st)return;
        var center=WorldPoint(st.Position);
        float r=st.Def.Radius*DecorUnit;
        uint seed=23;
        foreach(char ch in st.Id)seed=unchecked(seed*37+ch);
        float phase=(seed%3141)*.002f;
        var index=Args().Contains("--tug")?2:Args().Contains("--freighter")?1:0;
        Span<Vector2> occupied=stackalloc Vector2[3];
        for(int i=0;i<=index;i++)
        {
            if(!StationTraffic.TryBerth(st,r,phase+i*Mathf.Tau/3,occupied[..i],out var pos))return;
            occupied[i]=pos;
        }
        var lockPosition=occupied[index];
        var t0=WorldSeconds(sim);
        float bow=r*(index==0?.17f:index==1?.194f:.195f);
        bool close=Args().Contains("--berth-close");
        var timer=new Godot.Timer{WaitTime=1d/60,Autostart=true};
        void Frame()
        {
            var clock=WorldSeconds(sim);
            float t=clock-t0;
            var lane=StationTraffic.Lane(st,r,lockPosition,bow,Settings.ScreenShake?clock:0,index);
            float weight=close?1f:Mathf.SmoothStep(1.2f,5.2f,t)-Mathf.SmoothStep(10,14,t);
            SupplyCamera(main)=center+lockPosition.Lerp(lane.Pos,.62f)*weight;
            float span=Mathf.Lerp(st.Grid.Span(r,st.Level)*1.31f,1.34f*r,weight);
            SupplyZoom(main)=main.GetViewportRect().Size.Y/span;
        }
        Frame();
        timer.Timeout+=Frame;
        main.AddChild(timer);
        GD.Print($"PORT {st.Grid.Kind} berth={index} level={st.Level}");
    }
}
