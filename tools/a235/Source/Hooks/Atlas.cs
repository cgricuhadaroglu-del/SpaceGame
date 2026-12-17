using Godot;
using Uzay.Game;
using System.Globalization;
namespace SpaceNext;
public static partial class Hooks
{
    // Stable A235 slot order. Cache the uniform and insignia with each authored portrait.
    static readonly string[] PortraitRows = ["mavi","kehribar","orun","kul","orgu","korsan"];
    static readonly string[] PortraitGear = ["radio","scope","lens","guard","rank","rig"];
    static readonly ImageTexture?[] Faces = new ImageTexture?[36];
    static readonly string[] Inventory =
    [
        "navalert", "coin", "cargo", "calendar", "pointer", "medical_case",
        "ore", "ingot", "fuel_can", "crystal", "ice", "chart",
        "ration", "service_case", "gas_tank", "water_can", "electronics", "machinery",
        "sealed_case", "lab", "void_shard", "sos", "gate", "battery",
        "shield_generator", "suit", "cannon", "hullmark", "sensor", "station_trade",
        "engine_small", "carry_missile", "warning", "carry_ammo", "drill", "copper"
    ];
    static Texture2D Face(int slot)
    {
        if (Faces[slot] is { } cached) return cached;
        string kind = slot == 8 ? "lem" : PortraitRows[slot / 6];
        using var baseImage = GridArt.Get("face_" + kind).GetImage();
        using var overlay = GridArt.Get("face_" + PortraitGear[slot % 6]).GetImage();
        if (baseImage.GetSize() != overlay.GetSize()) throw new InvalidDataException("Mismatched portrait layers");
        baseImage.ClearMipmaps();
        overlay.ClearMipmaps();
        baseImage.BlendRect(overlay, new Rect2I(Vector2I.Zero, overlay.GetSize()), Vector2I.Zero);
        // The shoulder patch belongs to the actual culture, independent of headgear.
        using var uniform = GridArt.Get("pr_console_epaulet").GetImage();
        uniform.ClearMipmaps();
        baseImage.BlendRect(uniform, new Rect2I(Vector2I.Zero,uniform.GetSize()), Vector2I.Zero);
        using var insignia = GridArt.Get("pr_crest_"+PortraitRows[slot/6]).GetImage();
        insignia.ClearMipmaps();
        insignia.Resize(36,36,Image.Interpolation.Lanczos);
        baseImage.BlendRect(insignia,new Rect2I(0,0,36,36),new Vector2I(86,85));
        baseImage.GenerateMipmaps();
        return Faces[slot] = ImageTexture.CreateFromImage(baseImage);
    }
    public static Texture2D Art(string sheet, int index)
    {
        if (sheet == "portraits") return Face(index);
        string grid=sheet switch
        {
            "rocks"=>index switch {<4=>"rock",<8=>"ore",<12=>"ice",_=>"crystal"},
            "planets"=>index switch{11=>"star",2=>"frozen",3=>"lava",7 or 9=>"giant",_=>"planet"},
            "jets"=>index switch{<4=>"jet",<8=>"ionjet",<12=>"pulsejet",_=>"ionjet"},
            "parts"=>index switch{6=>"shell",15=>"soot",14=>"deck",_=>"plate"},
            "fx"=>index switch{0=>"flash",1 or 2=>"blast",3=>"spark",<8=>"dust",<12=>"pulse",_=>"spark"},
            "glow"=>index switch{2 or 3 or 15=>"beam",10=>"rock",12=>"shield",13=>"spark",_=>"pulse"},
            "world"=>index switch{6=>"gate",7=>"wreck",8 or 15=>"drone",9=>"battery",10=>"cargo",11=>"shield",12=>"sensor",_=>"gate"},
            "rooms"=>index switch{0=>"bridge",1=>"quarters",2 or 7=>"sensor",3 or 8=>"cargo",4=>"cell",5=>"vent",6=>"shield_generator",9=>"workshop",10=>"lab",11=>"bay",12=>"rack",14=>"airlock_panels",15=>"airlock_frame",_=>"corridor"},
            "crew"=>"suit",
            "sky"=>"sky",
            "icons"=>Inventory[index],
            "ships"=>(index % 3) switch { 0=>"traffic_courier", 1=>"traffic_freighter", _=>"traffic_tug" },
            _=>throw new InvalidDataException($"A235 unknown texture family {sheet}")
        };
        return GridTexture(grid);
    }
    static void Place(CanvasItem target,string sheet,int index,Rect2 rect,Color? tint=null)
    {
        FitGrid(target,Art(sheet,index),rect,tint??Colors.White);
    }
    // Use a single scale even when the live bounds and the source have different aspects.
    static void FitGrid(CanvasItem target,Texture2D art,Rect2 bounds,Color tint)
    {
        if (!bounds.HasArea()) return;
        var size=art.GetSize();
        size*=Mathf.Min(bounds.Size.X/size.X,bounds.Size.Y/size.Y);
        target.DrawTextureRect(art,new Rect2(bounds.GetCenter()-size*.5f,size),false,tint);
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
        if(sky.TextureFilter!=CanvasItem.TextureFilterEnum.LinearWithMipmaps)
            sky.TextureFilter=CanvasItem.TextureFilterEnum.LinearWithMipmaps;
        DeepSky.Draw(sky,sky.GetViewportRect().Size,sky.CameraPosition,sky.CameraZoom,sky.SystemSeed,
            sky.StarTint,Session.Sim is {} sim?WorldSeconds(sim):0,gentle||Settings.VfxScale<.45f,Settings.VfxScale<.3f,render && !Args().Contains("--no-sky-cache"));
    }
    public static void Portrait196(PortraitView view)
    {
        var size=view.Size;if(size.X<1||size.Y<1)return;
        int row=(view.Officer?.Species=="orun"?"orun":view.Culture) switch {"orun"=>2,"kul"=>3,"orgu"=>4,"korsan"=>5,"kehribar"=>1,_=>0};
        int i=Hash196((view.Officer?.Name??"")+":"+(view.Officer?.Portrait.ToString(CultureInfo.InvariantCulture)??view.Culture??""),6);
        var image=Art("portraits",row*6+i);
        var s=image.GetSize();s*=Math.Min(size.X/s.X,size.Y/s.Y);
        view.DrawTextureRect(image,new Rect2((size-s)*.5f,s),false);
    }
    static int IconSlot196(string id)
    {
        id=id.ToLowerInvariant();
        if(id.Contains("copper"))return 35;
        if(id.Contains("ore")||id.Contains("rock"))return 6;
        if(id.Contains("date"))return 3;
        if(id.Contains("scan"))return 28;
        if(id.Contains("water"))return 15;
        if(id.Contains("gas"))return 14;
        if(id.Contains("electronics"))return 16;
        if(id.Contains("machinery"))return 17;
        if(id.Contains("contraband"))return 18;
        if(id.Contains("void_shard"))return 20;
        if(id.Contains("alloy")||id.Contains("metal"))return 7;
        if(id.Contains("fuel"))return 8;
        if(id.Contains("crystal"))return 9;
        if(id.Contains("ice"))return 10;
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
    public static Texture2D Icon196(string id)=>id switch
    {
        "map_base"=>GridTexture("station_trade"),"map_fleet"=>GridTexture("pointer"),
        "ui_danger"=>GridTexture("warning"),"map_rescue"=>GridTexture("sos"),
        "ui_cargo"=>GridTexture("cargo"),"ui_credits"=>GridTexture("coin"),
        "ui_workshop"=>GridTexture("hullmark"),"ui_missions"=>GridTexture("navalert"),
        _=>Art("icons",IconSlot196(id))
    };
    public static Texture2D? LegacyFile196(string path)
    {
        path=path.ToLowerInvariant();
        if(path.Contains("_n@")||path.Contains("_n.")||path.Contains("_emit")||path.Contains("_dmg"))return null;
        if(path.Contains("background"))return Art("sky",0);
        if(path.Contains("icons"))return Icon196(Path.GetFileNameWithoutExtension(path).Split('@')[0]);
        if(path.Contains("portraits"))return Art("portraits",Hash196(path,36));
        if(path.Contains("asteroid"))return Art("rocks",Hash196(path,16));
        if(path.Contains("hulls"))return null;
        if(path.Contains("parts")||path.Contains("tiles"))return GridTexture(Path.GetFileNameWithoutExtension(path));
        if(path.Contains("explosion"))return Art("fx",Hash196(path,4));
        if(path.Contains("smoke"))return Art("fx",4+Hash196(path,4));
        if(path.Contains("shield"))return Art("fx",8+Hash196(path,4));
        if(path.Contains("engine"))return Art("jets",Hash196(path,16));
        if(path.Contains("beam")||path.Contains("shot")||path.Contains("muzzle"))return Art("glow",2+Hash196(path,4));
        if(path.Contains("/fx/"))return Art("fx",12+Hash196(path,4));
        if(path.Contains("/ui/"))return null; // use native readable panel styles, not stretched icons
        return Art("world",Hash196(path,16));
    }
    static readonly Dictionary<string, ShipArt.Entry> entries196=new();
    public static ShipArt.Entry Entry196(string kind,string id)
    {
        string key=kind+"/"+id;
        if(entries196.TryGetValue(key,out var entry))return entry;
        var im=kind.EndsWith("parts") ? GridTexture(id) : LegacyFile196(key) ?? Panel197('#');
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
        int slot=who switch
        {
            "nehir"=>0, "lem"=>8, "kuzgun"=>31, "orun" or "dort_can"=>12,
            "usta"=>11, "vela"=>10, "noor"=>4, "whisper"=>18, "tally"=>24, "one"=>25,
            _=>Hash196(who,36)
        };
        var image=Art("portraits",slot);var s=image.GetSize();s*=Math.Min(size.X/s.X,size.Y/s.Y);
        view.DrawTextureRect(image,new Rect2((size-s)*.5f,s),false);
    }
}
