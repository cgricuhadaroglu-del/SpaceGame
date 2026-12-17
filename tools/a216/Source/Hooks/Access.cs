using Godot;
using System.Runtime.CompilerServices;
using Uzay.Game;
namespace SpaceNext;
public static partial class Hooks {
 const string FileName="user://space-access.cfg";
 static bool gentle;
 public static void Accessibility(Node menu){
  using var cfg=new ConfigFile();
  gentle=cfg.Load(FileName)==Error.Ok && cfg.GetValue("assist","gentle",false).AsBool();
  foreach(var n in menu.FindChildren("*","BaseButton",true,false)){
   if(n is not Button b)continue;
   string t=b.Text.ToLowerInvariant();
   if(!t.Contains("shake")&&!t.Contains("sars")&&!t.Contains("titreş"))continue;
   bool tr=TranslationServer.GetLocale().StartsWith("tr");
   var cb=new CheckBox{Name="GentleFlash",Text=tr?"Hasar parlamasını azalt":"Reduce damage flashes",ButtonPressed=gentle};
   var host=b.GetParent();host.AddChild(cb);host.MoveChild(cb,b.GetIndex()+1);
   cb.Toggled+=active=>{
    gentle=active;
    using var settings=new ConfigFile();
    settings.SetValue("assist","gentle",gentle);
    if(settings.Save(FileName)!=Error.Ok)GD.PushWarning("SpaceGame: access setting could not be saved");
   };
   break;
  }
 }
 public static float Soften(float strength)=>gentle?strength*.23f:strength;
 sealed class Marker {public int State=-1; public ulong Wear; public CanvasItem? Live;}
 static readonly ConditionalWeakTable<ShipView,Marker> markers=new();
 static int State(ShipView v)=>v.Ship is not {} s?0:(target==s.Id?1:0)+(v.IsPlayer&&s.HullHp<=.3f*s.HullMax?2:0);
 public static void TargetChanged(ShipView v,CanvasItem? layer){
  // Sync has already applied the current interpolated pose, even if the body was cached.
  if (v.Visible && lighting.TryGetValue(v,out var surface))LightShip(v,surface.Cover,false);
  if(!v.Visible || v.Ship is not {} ship)return;
  var m=markers.GetOrCreateValue(v);
  if(ship.CrewLog==null && !CompactView(v) && InteriorRoof(v)>=.75f)
   (m.Live??=v.GetNodeOrNull<CanvasItem>("Live"))?.QueueRedraw();
  ulong wear=ArmorState.Stamp(ship);
  if(wear!=m.Wear)
  {
   m.Wear=wear;
   v.QueueRedraw();
   if(trace && v.IsPlayer)GD.Print($"[Armor] ship={ship.Id} stamp={wear} missing={ship.Cells?.D.Count-ship.Cells?.Alive??0}");
  }
  if(layer==null)return;
  int n=State(v);
  if(n==m.State)return;m.State=n;layer.QueueRedraw();
 }
 public static void Marks(ShipView v,CanvasItem layer,float unit){
  if(v.Ship is not {} s)return;
  int k=State(v);if(k==0&&!v.IsPlayer)return;
  float z=Math.Max(.24f,v.GetViewport().GetCamera2D()?.Zoom.X??1);
  var c=Vector2.Up*(s.Design.Radius*unit+12/z);
  var fg=(k&2)!=0?new Color(1,.67f,.23f):v.IsPlayer?new Color(.42f,1,.91f):new Color(1,.86f,.58f);
  Vector2[] points=(k&2)!=0?new[]{new Vector2(-6,5),new Vector2(0,-6),new Vector2(6,5),new Vector2(-6,5)}:
   v.IsPlayer?new[]{new Vector2(-5,2),new Vector2(0,-3),new Vector2(5,2)}:new[]{new Vector2(-5,0),new Vector2(0,-5),new Vector2(5,0),new Vector2(0,5),new Vector2(-5,0)};
  for(int i=0;i<points.Length;i++)points[i]=c+points[i]/z;
  void Stroke(Color ink,float width){
   for(int i=1;i<points.Length;i++)GridRuns.Strip(layer,points[i-1],points[i],ink,width/z);
  }
  Stroke(new Color(.03f,.06f,.1f,.9f),3.8f);
  Stroke(fg,1.7f);
 }
 public static void Talk(PortraitView p,float t){
  if(!p.UseDelegateArt||p.Officer==null||!Settings.ScreenShake||Gfx.Q==0||t<=0)return;
  string? id=p.Culture switch{"mavi"=>"noor_stern","korsan"=>"kuzgun_smug","orun"=>"dort_can_bright","kul"=>"whisper_static","orgu"=>"tally_count","kehribar"=>"vela_polite",_=>null};
  if(id==null)return;
  // Short greeting when the delegate first appears, then return to existing idle and blink animation.
  float f=Mathf.PosMod(t,8.5f);
  if(f>.99f||f<.1f)return;
  // Portraits combine the grid uniform, face and equipment.
 }
}
