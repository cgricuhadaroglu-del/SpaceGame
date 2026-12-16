using Godot;
using Uzay.Game;
using Uzay.Sim;
using System.Reflection;
using V=System.Numerics.Vector2;
namespace GridProbe;
public static class Recorder {
 static int n;
 static int wanted=int.Parse(System.Environment.GetEnvironmentVariable("CROWD")!);
 static ulong last;
 static readonly string[] rows=new string[160];
 const BindingFlags flags=BindingFlags.NonPublic|BindingFlags.Instance;
 static FieldInfo F(string name)=>typeof(Main).GetField(name,flags)!;
 static readonly FieldInfo sf=F("_sim"),vf=F("_views"),fx=F("_shipFx");
 static int[] ids=Array.Empty<int>();
 public static void Measure(Main game){
  n++;
  var sim=(Simulation)sf.GetValue(game)!;
  var views=(Dictionary<int,ShipView>)vf.GetValue(game)!;
  if(n==1){
   ids=sim.Ships.Take(wanted).Select(x=>x.Id).ToArray();
   GD.Print("GRID ",ids.Length);
   F("_holdStill").SetValue(game,true);
   F("_demoCam").SetValue(game,(Vector2?)new Vector2(0,-500*Units.PixelsPerUnit));
   F("_demoCamZoom").SetValue(game,.30f);
   sim.Mech.God=true;
  }
  var now=Time.GetTicksUsec();var delta=now-last;last=now;
  int visible=0;
  for(int i=0;i<ids.Length;i++){
   var s=sim.FindShip(ids[i]);
   if(s==null||s.Destroyed)continue;
   if(views.TryGetValue(s.Id,out var v)&&v.Visible)visible++;
   s.Teleport(new V((i%10-4.5f)*21,-500+(i/10-2.5f)*19),.1f*i);
   s.Velocity=V.Zero;
  }
  if(n<=35||n>195)return;
  var queue=(ShipFx)fx.GetValue(game)!;
  rows[n-36]=FormattableString.Invariant($"{n-35},{delta},{visible},{queue.Count},{Performance.GetMonitor(Performance.Monitor.RenderTotalDrawCallsInFrame)},{Performance.GetMonitor(Performance.Monitor.TimePhysicsProcess)},{sim.Ships.Count}");
  if(n==195){
   System.IO.File.WriteAllLines(System.Environment.GetEnvironmentVariable("FRAMEFILE")!,rows);
   GD.Print("GRID_END");
   game.GetTree().Root.PropagateNotification((int)Node.NotificationWMCloseRequest);
  }
 }
}
