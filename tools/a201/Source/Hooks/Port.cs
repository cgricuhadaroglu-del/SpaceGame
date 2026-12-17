using Godot;
using Uzay.Game;
using Uzay.Sim.World;
namespace SpaceNext;
public static partial class Hooks {
 public static (Vector2 Pos,float Heading,float Docked) Lane(float time,float angle,int i){
  float p=Mathf.PosMod(time/(15f+i*2)+.31f*i,1);
  float inbound=Mathf.SmoothStep(0,.36f,p);
  float outbound=Mathf.SmoothStep(.55f,.93f,p);
  float dock=inbound-outbound;
  // No side drift as the engines idle and the vessel turns at the dock.
  float az=angle+i*Mathf.Tau/3+.14f*(1f-dock)*Mathf.Sin(Mathf.Tau*p);
  return (Vector2.FromAngle(az)*Mathf.Lerp(2.46f,1.69f,dock),az+Mathf.Pi*(1-Mathf.SmoothStep(.39f,.52f,p)+Mathf.SmoothStep(.92f,1,p)),dock);
 }
 static void PortTraffic(WorldDecor world, Vector2 center, float radius, float clock, float phase)
 {
     int count = Gfx.Q >= 2 ? 3 : 1;
     for (int i = 0; i < count; i++)
     {
         var lane = Lane(clock, phase, i);
         StationTraffic.Draw(world, center + radius * lane.Pos, lane.Heading,
                             radius, i, clock, lane.Docked);
     }
 }

 // Existing linked runtimes expect this signature and a null result to skip
 // the old orbital drawing pass.
 public static Texture2D? Service(string path, WorldDecor world, Station station, Vector2 c,
                                  float r, float t, string style)
 {
     uint seed = 23;
     foreach (var ch in station.Id) seed = unchecked(seed * 37 + ch);
     PortTraffic(world, c, r, Settings.ScreenShake ? t : 0f, (seed % 3141) * .002f);
     return null;
 }
}
