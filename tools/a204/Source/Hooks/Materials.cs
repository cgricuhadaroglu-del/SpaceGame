using Godot;
namespace SpaceNext;
public static partial class Hooks{
 static readonly float[][] edges={
  new[]{.85f,.82f,.67f,.84f,.91f,.86f,.72f,.7f,.91f,.68f,.65f,.9f},
  new[]{.8f,.65f,.9f,.83f,.84f,.6f,.88f,.92f,.73f,.87f,.8f,.83f},
  new[]{.7f,.82f,.75f,.92f,.74f,.67f,.58f,.85f,.9f,.77f,.82f,.61f},
  new[]{.87f,.73f,.58f,.46f,.53f,.71f,.92f,.77f,.49f,.54f,.52f,.84f},
  new[]{.48f,.57f,.84f,.89f,.79f,.58f,.44f,.67f,.76f,.96f,.69f,.62f},
  new[]{.8f,.62f,.42f,.54f,.84f,.86f,.78f,.56f,.46f,.57f,.76f,.85f},
  new[]{.97f,.4f,.62f,.44f,.95f,.39f,.7f,.49f,.78f,.35f,.93f,.41f},
  new[]{.59f,.92f,.4f,.89f,.48f,.59f,.94f,.5f,.6f,.97f,.49f,.63f},
  new[]{.94f,.48f,.86f,.48f,.73f,.45f,.93f,.48f,.72f,.46f,.83f,.48f}
 };
 public static int ProfileKey(int v,string ore)=>v+(ore=="ice"?16:ore=="crystal"?32:0);
 public static int Fracture(int v,byte[] rgba,int size,string ore){
  int key=ProfileKey(v,ore);
  var e=edges[key/16*3+v%3];
  float half=size*.5f;
  for(int y=0;y<size;y++)for(int x=0;x<size;x++){
   int k=(y*size+x)*4;if(rgba[k+3]<2)continue;
   float dx=x+.5f-half,dy=y+.5f-half;
   float phase=Mathf.PosMod(MathF.Atan2(dy,dx)*12f/Mathf.Tau,12f);
   int i=(int)phase%12;float u=phase-(int)phase;
   float limit=Mathf.Lerp(e[i],e[(i+1)%12],u);
   float d=half*limit-MathF.Sqrt(dx*dx+dy*dy);
   if(d>3)continue;
   rgba[k+3]=(byte)(rgba[k+3]*Math.Clamp(d+.5f,0,1));
   if(d>0&&dx+dy<0)for(int c=k;c<k+3;c++)rgba[c]=(byte)Math.Min(255,rgba[c]*(1.36f-.12f*d));
  }
  return key;
 }
 public static void Masks(CanvasTexture mat,Texture2D source,string family){
  if(OS.GetCmdlineUserArgs().Contains("--original-masks"))return;
  using var im=source.GetImage();if(im==null||im.IsEmpty())return;
  if(im.IsCompressed()&&im.Decompress()!=Error.Ok)return;
  im.ClearMipmaps();im.Convert(Image.Format.Rgba8);
  if(im.GetWidth()>384)im.Resize(384,Math.Max(1,im.GetHeight()*384/im.GetWidth()),Image.Interpolation.Bilinear);
  int w=im.GetWidth(),h=im.GetHeight();
  var a=im.GetData();var spec=new byte[a.Length];var packed=new byte[a.Length];
  bool organic=family.Contains("orun"),worn=family.Contains("korsan")||family.Contains("kul");
  for(int y=1;y<h-1;y++)for(int x=1;x<w-1;x++){
   int k=(y*w+x)*4;if(a[k+3]<40)continue;
   float chroma=(Math.Max(a[k],Math.Max(a[k+1],a[k+2]))-Math.Min(a[k],Math.Min(a[k+1],a[k+2])))/255f;
   float metal=organic?.21f:Math.Clamp(.91f-chroma*1.25f,.22f,.94f);
   float grain=Math.Abs(a[k-3]-a[k+5])+Math.Abs(a[k-w*4+1]-a[k+w*4+1]);
   float rough=Math.Clamp((worn?.5f:.28f)+grain/390f,.2f,.91f);
   float ao=1f-Math.Clamp(((a[k-3]+a[k+5]+a[k-w*4+1]+a[k+w*4+1])*.25f-a[k+1])/155f,0,.72f);
   packed[k]=(byte)(metal*255);packed[k+1]=(byte)(rough*255);packed[k+2]=(byte)(ao*255);packed[k+3]=a[k+3];
   for(int c=0;c<3;c++)spec[k+c]=(byte)((1-packed[k+1]/255f)*(packed[k+2]/255f)*Mathf.Lerp(27,a[k+c],packed[k]/255f));
   spec[k+3]=255;
  }
  using var gloss=Image.CreateFromData(w,h,false,Image.Format.Rgba8,spec);gloss.GenerateMipmaps();
  mat.SpecularTexture=ImageTexture.CreateFromImage(gloss);
  if(OS.GetCmdlineUserArgs().Contains("--dump-masks")){
   using var output=Image.CreateFromData(w,h,false,Image.Format.Rgba8,packed);
   output.SavePng("user://"+family.Replace('/','-')+"-mra.png");
  }
 }
}
