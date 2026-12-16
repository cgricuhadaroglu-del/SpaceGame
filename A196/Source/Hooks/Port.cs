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
  float az=angle+i*Mathf.Tau/3+(.14f*Mathf.Sin(Mathf.Tau*p));
  return (Vector2.FromAngle(az)*Mathf.Lerp(2.46f,1.69f,dock),az+Mathf.Pi*(1-Mathf.SmoothStep(.39f,.52f,p)+Mathf.SmoothStep(.92f,1,p)),dock);
 }
 public static Texture2D? Service(string path,WorldDecor world,Station station,Vector2 c,float r,float t,string style){
  uint seed=23;foreach(var ch in station.Id)seed=unchecked(seed*37+ch);
  float phi=(seed%3141)*.002f;
  float clock=Settings.ScreenShake?t:0;
  if(style=="orun"){
   for(int i=0;i<7;i++){
    float a=phi+i*Mathf.Tau/7;
    float k=.5f+.5f*Mathf.Cos(clock*1.3f-i*.86f);
    var color=new Color(.46f,.92f,.84f,.14f+.25f*k);
    world.DrawArc(c,r*(.42f+.024f*k),a,a+.57f,12,color,Math.Max(1,r*.012f),true);
    var tip=c+Vector2.FromAngle(a+.57f)*r*(.42f+.024f*k);
    world.DrawCircle(tip,r*(.015f+.009f*k),color);
   }
  }
  var drone=ShipArt.File(path);
  if(drone==null)return null;
  int count=Gfx.Q>=2?3:1;
  for(int i=0;i<count;i++){
   var lane=Lane(clock,phi,i);
   var p=c+r*lane.Pos;float size=.16f*r;
   var vehicle=i==1?ShipArt.File("sprites_bl/hulls/hull_hauler@2x.webp")??drone:drone;
   var light=new Color(.43f,1,.88f,.78f);
   world.DrawSetTransform(p,lane.Heading,Vector2.One);
   world.DrawTextureRect(vehicle,new Rect2(-Vector2.One*size*.5f,Vector2.One*size),false);
   if(i==1&&ShipArt.Icon("goods_alloy") is {} box)world.DrawTextureRect(box,new Rect2(-.35f*size,-.16f*size,.33f*size,.33f*size),false);
   world.DrawCircle(Vector2.Left*size*.42f,Math.Max(.85f,size*.072f),light);
   world.DrawSetTransform(Vector2.Zero,0,Vector2.One);
   if(lane.Docked>.92f)world.DrawArc(p,.65f*size,phi,phi+4.8f,18,new Color(light,(lane.Docked-.92f)*6),1f,true);
  }
  return null; // already rendered; do not draw the legacy orbital loop
 }
}
