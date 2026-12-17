using Godot;
using Uzay.Game;
using Uzay.Sim;
using Uzay.Sim.AI;
using System.Reflection;
using V=System.Numerics.Vector2;
namespace SpaceNext;
public static partial class Hooks {
 static bool soak,probe;
 static int phase=-1,lastSecond=-1;
 static ulong begin,lastTick;
 static readonly List<int> frames=new(100);
 static readonly System.Diagnostics.Process process=System.Diagnostics.Process.GetCurrentProcess();
 public static void Check(Main main,Simulation? sim,ShipFx fx){
  if(!probe||sim==null)return;
  var now=Time.GetTicksUsec();if(begin==0)begin=lastTick=now;
  int second=(int)((now-begin)/1000000);
  if(lastTick!=now)frames.Add((int)(now-lastTick));lastTick=now;
  if(second!=lastSecond){
   process.Refresh();
   GD.Print($"[MEASURE] {second} {sim.CurrentSystem.Id} {sim.Ships.Count} {fx.Count} {process.WorkingSet64/1024} {GC.GetTotalMemory(false)/1024} {GC.CollectionCount(0)} {GC.CollectionCount(2)} {main.GetTree().GetNodeCount()} {string.Join(',',frames)}");
   frames.Clear();lastSecond=second;
  }
  if(!soak)return;
  var flags=BindingFlags.NonPublic|BindingFlags.Instance;
  if(second>=1800){
   probe=false;GD.Print("[SOAK] END");main.GetType().GetMethod("Quit",flags)!.Invoke(main,null);return;
  }
  if(second/20==phase)return;
  phase=second/20;
  var type=main.GetType();
  type.GetField("_holdStill",flags)!.SetValue(main,true);
  if(phase%3==0){
   type.GetMethod("NewWorld",flags)!.Invoke(main,new object?[]{null});
   GD.Print("[SOAK] PORT ",phase);return;
  }
  if(sim.PlayerShip is not {} p){GD.Print("[SOAK] NO_SHIP");return;}
  if(phase%3==1){
   var g=sim.CurrentSystem.Gates.First();
   p.Teleport(g.Position,0);p.Velocity=V.Zero;
   type.GetMethod("StartJump",flags)!.Invoke(main,new object[]{g});
   GD.Print("[SOAK] GATE ",phase," ",sim.CurrentSystem.Id," -> ",g.ToSystem);return;
  }
  for(int i=0;i<40;i++){
   float angle=i*Mathf.Tau/40;
   V pos=p.Position+new V(MathF.Cos(angle),MathF.Sin(angle))*(32+i%4*9);
   sim.Spawn(i%2==0?sim.BasicDesign!:sim.PirateDesign!,pos,angle,i%2,AiKind.Pirate);
  }
  GD.Print("[SOAK] FLEET ",phase);
 }
}
