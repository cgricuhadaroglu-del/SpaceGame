using Godot;
using Uzay.Game;
using System.Runtime.CompilerServices;
namespace SpaceNext;
public static partial class Hooks {
 public static void Warm(Node owner) {
  pilotCover=false;
  GD.Print("[SpaceNext] A245");InitPerformance();InitHullPool(owner);var args=Args();soak=args.Contains("--autopilot")&&args.Contains("--soak192");probe=soak||args.Contains("--metrics192");
  StillCapture(owner,args);
  if(owner is Main watcher && args.Contains("--autopilot") && args.Contains("--watch-trial"))
      Callable.From(()=>WatchTrial(watcher)).CallDeferred();
  if(owner is Main investigator && args.Contains("--autopilot") && args.Contains("--echo-trial"))
      Callable.From(()=>EchoTrial(investigator)).CallDeferred();
  if(owner is Main listener && args.Contains("--autopilot") &&
      args.FirstOrDefault(a=>a.StartsWith("--capture-frames=",StringComparison.Ordinal)) is {} capture &&
      ulong.TryParse(capture["--capture-frames=".Length..],out var frames) && frames>0)
      PrepareAudioDrain(listener,frames);
  if(owner is Main arena && args.Contains("--autopilot") &&
      args.FirstOrDefault(a=>a.StartsWith("--fleet-trial=",StringComparison.Ordinal)) is {} option &&
      int.TryParse(option["--fleet-trial=".Length..],out int count))
      Callable.From(()=>FleetTrial(arena,count)).CallDeferred();
  if (owner is Main pilot && args.Contains("--autopilot") && args.Contains("--pilot-demo"))
      Callable.From(() => PilotDemo(pilot)).CallDeferred();
  if(owner is Main survey && args.Contains("--autopilot") && args.Contains("--orbit-tour"))
      Callable.From(()=>OrbitTour(survey)).CallDeferred();
  if(owner is Main ambassador && args.Contains("--autopilot") && args.Contains("--culture-tour"))
      Callable.From(()=>CultureTour(ambassador)).CallDeferred();
  if(owner is Main mineCamera && args.Contains("--autopilot") && args.Contains("--mine-tour"))
      Callable.From(()=>MiningTour(mineCamera)).CallDeferred();
  if(owner is Main skyCamera && args.Contains("--autopilot") && args.Contains("--sky-tour"))
      Callable.From(()=>SkyTour(skyCamera)).CallDeferred();
  if(owner is Main camera && args.Contains("--autopilot") && args.Contains("--port-tour"))
      Callable.From(()=>PortTour(camera)).CallDeferred();
  if (owner is Main flight && args.Contains("--autopilot") && args.Contains("--supply-demo"))
      Callable.From(() => SupplyDemo(flight)).CallDeferred();
  if(args.Contains("--editor-demo") && args.Contains("--autopilot"))
      Callable.From(()=>owner.GetTree().ChangeSceneToFile("res://scenes/Editor.tscn")).CallDeferred();
  if(args.Contains("--watch-demo") && args.Contains("--autopilot") && owner is Main main)
      Callable.From(()=> {
          if(args.Contains("--studio199")&&!Fight199(main))return;
          if(Fight199(main)&&args.Contains("--title-demo"))main.GetChildren().OfType<TitleScreen>().FirstOrDefault()?.Close();
          if(typeof(Main).GetField("_sim",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic)?.GetValue(main) is Uzay.Sim.Simulation sim) main.GetChildren().OfType<CrewPanel>().FirstOrDefault()?.Toggle(sim);
      }).CallDeferred();
  if(DisplayServer.GetName()=="headless")return;
  if(owner is Main commander) Callable.From(()=>AttachWingOrders(commander)).CallDeferred();
  foreach(var family in new[]{"selection_ring","armor_spark","notification_glint","damage_vignette"})
    for(int i=0;i<4;i++) FxAtlas.Frame(family,i);
  for(int i=0;i<16;i++){
   string p="sprites_bl/asteroids/asteroid_"+i;
   ShipArt.File(p+".webp");ShipArt.File(p+"_n.webp");
  }
 }
 public static void ReleaseVoices(AudioDirector owner) {
  foreach(var child in owner.GetChildren())
   if(child is AudioStreamPlayer voice) { voice.Stop();voice.Stream=null; }
 }
 public static int Tab(TabContainer t)=>t.CurrentTab;
 public static void Subscribe(TradePanel panel,TabContainer tabs){
  tabs.TabChanged += _=>{if(panel.IsOpen)panel.Refresh();};
  TradeDesk(panel,tabs);
  RelationsDesk(panel,tabs);
 }
}
