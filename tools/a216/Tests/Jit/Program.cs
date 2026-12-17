using System.Reflection;
using System.Runtime.Loader;
using System.Runtime.CompilerServices;
var root=Path.GetFullPath(args[0]);var ctx=AssemblyLoadContext.Default;
ctx.Resolving+=(c,n)=>{var p=Path.Combine(root,n.Name+".dll");return File.Exists(p)?c.LoadFromAssemblyPath(p):null;};
int ok=0,bad=0;
foreach(var (file,types) in new[]{("Uzay","CombatFx EngineFx ShipFx GpuFx Glow SmokeFx EmitView ShipView WorldDecor Background StoryPortrait PortraitView ShipArt HullPieceLayer EditorScreen"),("SpaceNext","BattleTimeline DeckLife DeckDemo Hooks FlightConsole ConsoleLayout GridRuns TrailBatch GridArt OrbitLight PlanetScene CivicPort MiningArt RockSurface BoreEmitter SkyMotion DeepSky StellarArt NebulaArt PortCycle PortLayout DroneCycle HoistCycle BerthHangar BerthDrone BerthCargo StationIndustry StationTraffic CourierArt StarGates DeckHatch Wreckage")})
{
 var asm=ctx.LoadFromAssemblyPath(Path.Combine(root,file+".dll"));
 foreach(var type in types.Split(' ')){
  var t=asm.GetTypes().Single(t=>t.Name==type && !t.IsNested);
  foreach(var m in t.GetMethods(BindingFlags.Instance|BindingFlags.Static|BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.DeclaredOnly)){
   if(m.IsAbstract||m.ContainsGenericParameters||m.GetMethodBody()==null)continue;
   try{RuntimeHelpers.PrepareMethod(m.MethodHandle);ok++;}
   catch(Exception e){bad++;Console.WriteLine($"FAIL {t.Name}.{m.Name}: {e.GetType().Name} {e.Message}");}
  }
 }
}
Console.WriteLine($"JIT methods PASS={ok} FAIL={bad}");
Environment.ExitCode=bad>0?1:0;
