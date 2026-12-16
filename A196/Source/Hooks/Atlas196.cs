using Godot;
using Uzay.Game;
using System.Globalization;
namespace SpaceNext;
public static partial class Hooks
{
    static readonly Dictionary<string, Texture2D> art196 = new(StringComparer.Ordinal);
    public static Texture2D Art(string sheet, int index)
    {
        string key=sheet=="sky"?"sky.png":$"{sheet}/{index:00}.png";
        if (art196.TryGetValue(key,out var t)) return t;
        string path="res://art196/"+key;
        byte[] data=Godot.FileAccess.GetFileAsBytes(path);
        using var src=new Image();
        if (data.Length==0 || src.LoadPngFromBuffer(data)!=Error.Ok)
            throw new InvalidDataException("A196 missing authored texture: "+path);
        src.GenerateMipmaps();
        t=ImageTexture.CreateFromImage(src);
        art196[key]=t;
        return t;
    }
    static void Place(CanvasItem target,string sheet,int index,Rect2 rect,Color? tint=null)
    {
        target.DrawTextureRect(Art(sheet,index),rect,false,tint??Colors.White);
    }
    static int Hash196(string s, int count)
    {
        uint hash=2166136261;foreach(char c in s){hash^=c;hash*=16777619;}
        return (int)(hash%(uint)count);
    }
    static Shader? directShader196;
    public static void ShipReady196(ShipView view, ShaderMaterial hull, ShaderMaterial rooms)
    {
        directShader196 ??= new Shader { Code = @"shader_type canvas_item;
render_mode unshaded;
uniform float outline_px=0.0;
uniform float paint_k=0.0;
uniform float paint_unit=32.0;
uniform vec2 sun_local=vec2(0.0);
uniform vec3 gate_light=vec3(0.0);
" };
        hull.Shader=directShader196;rooms.Shader=directShader196;
        view.TextureFilter=CanvasItem.TextureFilterEnum.LinearWithMipmaps;
    }
    public static void Sky196(Background sky)
    {
        var tex=Art("sky",0);var v=sky.GetViewportRect().Size;
        if(v.X<1||v.Y<1)return;
        var size=tex.GetSize();float z=Math.Max(v.X/size.X,v.Y/size.Y)*1.07f;
        size*=z;
        var cam=sky.CameraPosition;
        var drift=new Vector2(Mathf.Sin(cam.X*.0004f),Mathf.Sin(cam.Y*.0004f)) * (size-v)*.42f;
        sky.DrawTextureRect(tex,new Rect2((v-size)*.5f+drift,size),false);
    }
    public static void Portrait196(PortraitView view)
    {
        var size=view.Size;if(size.X<1||size.Y<1)return;
        int row=(view.Officer?.Species=="orun"?"orun":view.Culture) switch {"orun"=>2,"kul"=>3,"orgu"=>4,"korsan" or "kehribar"=>5,_=>0};
        int i=Hash196((view.Officer?.Name??"")+":"+(view.Officer?.Portrait.ToString(CultureInfo.InvariantCulture)??view.Culture??""),row==0?12:6);
        var image=Art("portraits",row*6+i);
        var s=image.GetSize();s*=Math.Min(size.X/s.X,size.Y/s.Y);
        view.DrawTextureRect(image,new Rect2((size-s)*.5f,s),false);
    }
    static int IconSlot196(string id)
    {
        id=id.ToLowerInvariant();
        if(id.Contains("ore")||id.Contains("rock"))return 6;
        if(id.Contains("alloy")||id.Contains("metal"))return 7;
        if(id.Contains("fuel"))return 8;
        if(id.Contains("crystal"))return 9;
        if(id.Contains("ice")||id.Contains("water"))return 10;
        if(id.Contains("food"))return 12;
        if(id.Contains("gear")||id.Contains("repair"))return 13;
        if(id.Contains("credit")||id.Contains("money"))return 1;
        if(id.Contains("cargo"))return 2;
        if(id.Contains("shield"))return 24;
        if(id.Contains("weapon")||id.Contains("combat"))return 26;
        if(id.Contains("gate"))return 22;
        if(id.Contains("science")||id.Contains("research"))return 19;
        if(id.Contains("engine"))return 30;
        if(id.Contains("mission")||id.Contains("quest"))return 0;
        if(id.Contains("medicine"))return 5;
        if(id.Contains("map"))return 11;
        return Hash196(id,36);
    }
    public static Texture2D Icon196(string id)=>Art("icons",IconSlot196(id));
    static int HullSlot196(string id)=>id.Contains("carrier")||id.Contains("capital")?3:id.Contains("cruiser")||id.Contains("hauler")?2:id.Contains("frigate")?1:0;
    static int PartSlot196(string id)
    {
        id=id.ToLowerInvariant();
        if(id.Contains("engine")||id.Contains("thruster"))return 4;
        if(id.Contains("reactor")||id.Contains("generator"))return 1;
        if(id.Contains("shield"))return 2;
        if(id.Contains("sensor")||id.Contains("radar"))return 3;
        if(id.Contains("battery")||id.Contains("capacitor"))return 7;
        if(id.Contains("cargo")||id.Contains("hold"))return 6;
        if(id.Contains("missile")||id.Contains("rocket"))return 11;
        if(id.Contains("gun")||id.Contains("cannon")||id.Contains("laser"))return 10;
        if(id.Contains("bridge")||id.Contains("cockpit"))return 0;
        if(id.Contains("armor")||id.Contains("hull"))return 12;
        if(id.Contains("door"))return 13;
        return 8;
    }
    static int RaceRow196(string id)=>id.Contains("mavi")?1:id.Contains("korsan")?2:id.Contains("orun")?3:id.Contains("kul")?4:id.Contains("orgu")?5:0;
    public static Texture2D? LegacyFile196(string path)
    {
        path=path.ToLowerInvariant();
        if(path.Contains("_n@")||path.Contains("_n.")||path.Contains("_emit")||path.Contains("_dmg"))return null;
        if(path.Contains("background"))return Art("sky",0);
        if(path.Contains("portraits"))return Art("portraits",Hash196(path,36));
        if(path.Contains("asteroid"))return Art("rocks",Hash196(path,16));
        if(path.Contains("hulls"))return Art("ships",RaceRow196(path)*4+HullSlot196(path));
        if(path.Contains("parts")||path.Contains("tiles"))return Art("parts",PartSlot196(path));
        if(path.Contains("explosion"))return Art("fx",Hash196(path,4));
        if(path.Contains("smoke"))return Art("fx",4+Hash196(path,4));
        if(path.Contains("shield"))return Art("fx",8+Hash196(path,4));
        if(path.Contains("engine"))return Art("jets",Hash196(path,16));
        if(path.Contains("beam")||path.Contains("shot")||path.Contains("muzzle"))return Art("glow",2+Hash196(path,4));
        if(path.Contains("/fx/"))return Art("fx",12+Hash196(path,4));
        if(path.Contains("/ui/"))return null; // use native readable panel styles, not stretched icons
        if(path.Contains("icons"))return Icon196(path);
        return Art("world",Hash196(path,16));
    }
    static readonly Dictionary<string, ShipArt.Entry> entries196=new();
    public static ShipArt.Entry Entry196(string kind,string id)
    {
        string key=kind+"/"+id;
        if(entries196.TryGetValue(key,out var entry))return entry;
        var im=LegacyFile196(key)??Art("parts",8);
        var tex=new CanvasTexture{DiffuseTexture=im};
        entry=new ShipArt.Entry(tex,null,null);
        entries196[key]=entry;return entry;
    }
    public static CanvasTexture Tile196(string id)=>Entry196("tiles",id).Lit;
}
public static partial class Hooks
{
    public static void Story196(Control view,string who,string expr)
    {
        var size=view.Size;if(size.X<1||size.Y<1)return;
        int slot=who switch {"nehir"=>0,"lem"=>8,"kuzgun"=>31,"orun"=>12,_=>Hash196(who,36)};
        var image=Art("portraits",slot);var s=image.GetSize();s*=Math.Min(size.X/s.X,size.Y/s.Y);
        view.DrawTextureRect(image,new Rect2((size-s)*.5f,s),false);
    }
}
