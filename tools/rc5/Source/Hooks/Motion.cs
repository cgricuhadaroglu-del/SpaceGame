using Godot;
using Uzay.Game;
namespace SpaceNext;
public static partial class Hooks {
 public static void Jets(CanvasItem layer,ShipView v,float unit,float time){
  if(v.Ship is not {} s||s.Disabled||Gfx.Q==0||!Settings.ScreenShake)return;
  var a=s.Control.Strafe;var b=Math.Max(0,-s.Control.Thrust);
  if((Math.Abs(a)<.05f&&b<.05f)||!v.IsPlayer&&ships>25)return;
  var d=s.Design;
  // Attach the nozzle to a surviving exterior cell, with thrust opposite to the command.
  void Nozzle(int x,int y,Vector2 normal,float power){
   if(!d.Hull.IsMountCell(x,y)||s.Cells!=null&&!s.Cells.IsAlive(x,y))return;
   var offset=d.CellToLocal(new System.Numerics.Vector2(x+.5f,y+.5f));
   var pos=new Vector2(offset.X,offset.Y)*unit+normal*(unit*.47f);
   float len=unit*power*(.82f+.1f*Mathf.Sin(time*31+s.Id));
   var width=normal.Orthogonal()*(unit*.155f);
   layer.DrawColoredPolygon(stackalloc Vector2[] {pos-width,pos+width,pos+normal*len},new Color(.25f,.76f,1,.58f),ReadOnlySpan<Vector2>.Empty,null);
   layer.DrawLine(pos,pos+normal*(len*.47f),new Color(.85f,1,1,.9f),unit*.09f,true);
  }
  int w=DisplayWidth(d.Hull),h=d.Hull.Height;
  if(Math.Abs(a)>.05f)for(int k=0;k<2;k++){
   int x=k==0?w/4:w*3/4;
   for(int j=0;j<h;j++){int y=a>0?j:h-1-j;if(!d.Hull.IsMountCell(x,y))continue;Nozzle(x,y,a>0?Vector2.Up:Vector2.Down,Math.Abs(a));break;}
  }
  if(b>.05f)for(int k=0;k<2;k++){
   int y=k==0?h/3:h*2/3;
   for(int x=w-1;x>=0;x--)if(d.Hull.IsMountCell(x,y)){Nozzle(x,y,Vector2.Right,b);break;}
  }
 }
 public static void LocalHit(ShipView v,CanvasItem layer,float[] until,float unit,float now){
  if(v.Ship is not {} s||until==null||layer==null)return;
  var d=s.Design;int budget=4;
  for(int i=0;i<Math.Min(until.Length,d.Parts.Count);i++){
   if(until[i]<=now)continue;
   if(!s.IsPartAlive(i)){until[i]=0;continue;}
   if(!Settings.ScreenShake||budget<=0||Gfx.Q==0)continue;
   var rect=d.Parts[i].Rect;
   var p=d.CellToLocal(new System.Numerics.Vector2(rect.X,rect.Y));
   var r=new Rect2(new Vector2(p.X,p.Y)*unit,new Vector2(rect.W,rect.H)*unit).Grow(-.7f);
   float f=Soften(Mathf.Clamp((until[i]-now)/.28f,0,1));
   layer.DrawRect(r,new Color(1,.47f,.13f,f*f*.26f));
   layer.DrawRect(r,new Color(1,.84f,.4f,f*.6f),false,1);
   budget--;
  }
 }
}
