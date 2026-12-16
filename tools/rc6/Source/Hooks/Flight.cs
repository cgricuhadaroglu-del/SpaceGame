using Godot;
using Uzay.Game;
using System.Runtime.CompilerServices;
namespace SpaceNext;
public static partial class Hooks {
 public static void Warm(Node owner) {
  GD.Print("[SpaceNext] A195 RC6");InitPerformance();InitHullPool(owner);var args=Args();soak=args.Contains("--autopilot")&&args.Contains("--soak192");probe=soak||args.Contains("--metrics192");
  if(DisplayServer.GetName()=="headless")return;
  foreach(var family in new[]{"selection_ring","armor_spark","notification_glint","damage_vignette"})
    for(int i=0;i<4;i++) FxAtlas.Frame(family,i);
  for(int i=0;i<16;i++){
   string p="sprites_bl/asteroids/asteroid_"+i;
   ShipArt.File(p+".webp");ShipArt.File(p+"_n.webp");
  }
 }
 public static int Tab(TabContainer t)=>t.CurrentTab;
 public static void Subscribe(TradePanel panel,TabContainer tabs){
  tabs.TabChanged += _=>{if(panel.IsOpen)panel.Refresh();};
 }
}
