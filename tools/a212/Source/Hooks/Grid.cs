using Godot;
using Uzay.Game;
using Uzay.Sim.Data;
using Uzay.Sim.Ships;
using Cell = System.Numerics.Vector2;
namespace SpaceNext;

public static partial class Hooks
{
    static (string id,bool exterior)? pendingDesign;
    static readonly string gridRoot = Path.Combine(Path.GetDirectoryName(OS.GetExecutablePath())!, "Grid");
    static readonly Dictionary<string,ImageTexture> gridTextures = new();
    static readonly ImageTexture?[] panels = new ImageTexture?[17];

    static string ModuleArt197(PartDef def,string? style)
    {
        if(def.Category==PartCategory.Armor && def.Shape==null && !gridAliases.Value.ContainsKey(def.Id.Split('@')[0]))
        {
            string material=Uzay.Sim.Combat.Arsenal.ArmorMaterial(def);
            if(material is "bio" or "crystal" or "dense" or "ceramic" or "composite")
                return "material_"+material;
        }
        return def.Id;
    }
    public static string EditorModule198(PartDef def) => ModuleArt197(def,null);
    public static ImageTexture Material197(string material)=>GridTexture("material_"+material);
    public static void MaterialBox197(CanvasItem layer,Rect2 rect,string material,Color? tint)=>
        FitGrid(layer,Material197(material),rect,tint ?? Colors.White);

    public static void ClearStatus197(Label status) => status.Text="";
    static readonly Lazy<Dictionary<string,string>> gridAliases=new(() =>
        File.ReadLines(Path.Combine(gridRoot,"modules.txt"))
            .Where(line=>line.Length>0 && line[0]!='#')
            .Select(line=>line.Split(' ',StringSplitOptions.RemoveEmptyEntries))
            .SelectMany(names=>names.Skip(1).Select(id=>(id,art:names[0])))
            .ToDictionary(pair=>pair.id,pair=>pair.art));
    static ImageTexture GridTexture(string id)
    {
        if (gridTextures.TryGetValue(id, out var cached)) return cached;
        var path = Path.Combine(gridRoot, Path.GetFileName(id));
        using var image = new Image();
        if (File.Exists(path+".svg"))
        {
            if (image.LoadSvgFromString(File.ReadAllText(path+".svg")) != Error.Ok)
                throw new InvalidDataException(path);
        }
        else
        {
            if(id.Contains('@'))return gridTextures[id]=GridTexture(id.Split('@')[0]);
            if (gridAliases.Value.TryGetValue(id,out var alias))
                return gridTextures[id]=GridTexture(alias);
            string fallback=id.Split('_',2) is [("korsan" or "kul" or "mavi" or "orgu" or "orun"),var art] ? art : "plate";
            if(id==fallback) throw new FileNotFoundException(path);
            return gridTextures[id]=GridTexture(fallback);
        }
        if(id.StartsWith("pr_",StringComparison.Ordinal)||id.StartsWith("raider_",StringComparison.Ordinal))
            image.GenerateMipmaps();
        return gridTextures[id] = ImageTexture.CreateFromImage(image);
    }

    public static ImageTexture Panel197(char shape)
    {
        int slot = CellShapes.IsShaped(shape) ? shape-'a' : 16;
        if (panels[slot] is {} texture) return texture;
        string name = slot == 16 ? "plate" : CellShapes.Families[slot/4];
        var source = GridTexture(name);
        if (slot%4 == 0) return panels[slot] = source;
        using var image = source.GetImage();
        for(int i=0;i<slot%4;i++) image.Rotate90(ClockDirection.Clockwise);
        return panels[slot] = ImageTexture.CreateFromImage(image);
    }

    public static void Armor197(CanvasItem target, Rect2 rect, char shape, Color? mod) =>
        FitGrid(target,Panel197(shape),rect,mod ?? Colors.White);

    // Only single-part placement snaps. Keep the requested rotation whenever
    // a full edge can join. No changes to support, cost or collision rules.
    public static void Align197(HullDef hull, PartDef def, Cell mouse, ref Cell pos, ref int rotation)
    {
        if (def.Shape == null) return;
        int x = (int)MathF.Floor(mouse.X), y = (int)MathF.Floor(mouse.Y);
        pos = new Cell(x+.5f, y+.5f);
        int contacts = 0;
        if ((CellShapes.Edges(hull.CellAt(x,y-1)) & 4) != 0) contacts |= 1;
        if ((CellShapes.Edges(hull.CellAt(x+1,y)) & 8) != 0) contacts |= 2;
        if ((CellShapes.Edges(hull.CellAt(x,y+1)) & 1) != 0) contacts |= 4;
        if ((CellShapes.Edges(hull.CellAt(x-1,y)) & 2) != 0) contacts |= 8;
        for (int n=0;n<4;n++)
        {
            int angle=(rotation+90*n)%360;
            if ((CellShapes.Edges(CellShapes.Char(def.Shape,angle)) & contacts)==0) continue;
            rotation=angle;
            break;
        }
    }
    public static bool Grid197(bool grid, PartDef def) => grid || def.Shape != null;

    static StyleBoxFlat Surface(string fill,string ink,int rail)
    {
        var box = new StyleBoxFlat { BgColor=new Color(fill), BorderColor=new Color(ink),
            BorderWidthLeft=rail, BorderWidthBottom=1, ContentMarginLeft=22, ContentMarginRight=20,
            ContentMarginTop=8, ContentMarginBottom=8 };
        return box;
    }
    public static void Tile197(Button b, Color category)
    {
        b.TextureFilter=CanvasItem.TextureFilterEnum.Nearest;
        b.AddThemeFontSizeOverride("font_size",15);
        b.AddThemeConstantOverride("icon_max_width",88);
        foreach(var state in new[]{"normal","hover","pressed","hover_pressed"})
        {
            var style=Surface(state=="normal"?"112032":state=="hover"?"233f56":"154755","42556a",3);
            style.BorderColor=category;
            style.ContentMarginLeft=style.ContentMarginRight=4;
            style.ContentMarginTop=style.ContentMarginBottom=5;
            b.AddThemeStyleboxOverride(state,style);
        }
    }

    public static void Menu197(Control root)
    {
        root.GetViewport().UseHdr2D=false;
        var stack = root.GetChildren().OfType<VBoxContainer>().First();
        stack.AddThemeConstantOverride("separation",10);
        var shade = root.GetChildren().OfType<TextureRect>().First();
        shade.Texture=null;
        shade.Draw+=()=>{
            var size=shade.Size;
            GridRuns.Fill(shade,new Rect2(Vector2.Zero,new Vector2(size.X*.7f,size.Y)),new Color("06111bf7"));
            float step=size.X*.3f/12;
            for (int i=0;i<12;i++)
                GridRuns.Fill(shade,new Rect2(.7f*size.X+step*i,0,step,size.Y),
                    new Color("081622",.93f-i*.08f));
        };
        shade.Resized+=shade.QueueRedraw;
        shade.OffsetRight=700;
        var logo=stack.GetChild<Control>(0);
        logo.Hide();
        var mark=new TextureRect{Texture=GridTexture("wordmark"),CustomMinimumSize=new Vector2(348,76),
            StretchMode=TextureRect.StretchModeEnum.KeepAspectCentered,ExpandMode=TextureRect.ExpandModeEnum.IgnoreSize};
        stack.AddChild(mark);
        stack.MoveChild(mark,0);
        var line=new ColorRect{Color=new Color("54dfdb"),CustomMinimumSize=new Vector2(0,3)};
        stack.AddChild(line);
        stack.MoveChild(line,1);
        var sub=stack.GetChildren().OfType<Label>().FirstOrDefault(l=>l!=logo);
        if(sub!=null){sub.Text=L("MOTTO");sub.Modulate=new Color("8cdfd3");sub.AddThemeFontSizeOverride("font_size",15);}
        var guide=new PanelContainer{AnchorLeft=.5f,AnchorRight=.5f,AnchorTop=.5f,AnchorBottom=.5f,Visible=false};
        guide.AddThemeStyleboxOverride("panel",Surface("091727ff","54dfdb",4));
        Paper.Modal(guide,810,694);
        var content=new VBoxContainer();
        content.AddThemeConstantOverride("separation",14);
        guide.AddChild(content);
        Caption(content,L("BUILD_TITLE"),26,mint);
        var scroll=new ScrollContainer{SizeFlagsVertical=Control.SizeFlags.ExpandFill,HorizontalScrollMode=ScrollContainer.ScrollMode.Disabled};
        content.AddChild(scroll);
        var steps=new VBoxContainer{SizeFlagsHorizontal=Control.SizeFlags.ExpandFill};
        steps.AddThemeConstantOverride("separation",18);
        scroll.AddChild(steps);
        int index=1;
        foreach(var icon in new[]{"reactor_small","engine_small","tri","hullmark","battery","door"}){
            var lineBox=new HBoxContainer();
            lineBox.AddThemeConstantOverride("separation",18);
            steps.AddChild(lineBox);
            lineBox.AddChild(new TextureRect{CustomMinimumSize=new(66,76),Texture=GridTexture(icon),ExpandMode=TextureRect.ExpandModeEnum.IgnoreSize,StretchMode=TextureRect.StretchModeEnum.KeepAspectCentered});
            var desc=Caption(lineBox,L(icon=="door"?"DGUIDE":"HOW"+index++),18);
            desc.ClipText=false;
            desc.CustomMinimumSize=new Vector2(0,76);
            desc.VerticalAlignment=VerticalAlignment.Center;
            desc.AutowrapMode=TextServer.AutowrapMode.WordSmart;
            desc.SizeFlagsHorizontal=Control.SizeFlags.ExpandFill;
        }
        var studio=new Button{Text=L("STUDIO"),TooltipText=L("STUDIO_TIP")};
        studio.Pressed+=()=>OpenStudio199(root);
        var read=new Button{Text=L("REFERENCE")};
        var settings=stack.GetChildren().OfType<Button>().ElementAt(2);
        stack.AddChild(studio);stack.MoveChild(studio,settings.GetIndex());
        var pilot=new Button{Text=L("QUICKSHIP")};
        pilot.Pressed+=()=>{pendingDesign=("deck_poyraz",false);OpenStudio199(root);};
        stack.AddChild(pilot);stack.MoveChild(pilot,settings.GetIndex());
        FleetHangar(root,stack,settings);
        stack.AddChild(read);stack.MoveChild(read,settings.GetIndex());
        root.AddChild(guide);
        read.Pressed+=()=>{stack.Hide();guide.Show();};
        Chip(content,L("BACK"),()=>{guide.Hide();stack.Show();});
        if(Args().Contains("--autopilot") && Args().Contains("--guide199")){stack.Hide();guide.Show();}
        if(Args().Contains("--autopilot") && Args().Contains("--studio199") && !studioChecked)
            Callable.From(()=>OpenStudio199(root)).CallDeferred();
        int i=0;
        foreach(var b in stack.GetChildren().OfType<Button>())
        {
            bool first=i++==0;
            b.Alignment=HorizontalAlignment.Left;
            b.CustomMinimumSize=new Vector2(348,52);
            b.SizeFlagsHorizontal=Control.SizeFlags.ShrinkBegin;
            b.FocusMode=Control.FocusModeEnum.All;
            b.AddThemeFontSizeOverride("font_size",20);
            b.AddThemeStyleboxOverride("normal",Surface(first?"115056":"122639",first?"6bf6d6":"436580",5));
            b.AddThemeStyleboxOverride("hover",Surface("215167","ffbb59",9));
            b.AddThemeStyleboxOverride("pressed",Surface("10626a","ffffff",9));
            b.AddThemeStyleboxOverride("focus",new StyleBoxFlat{DrawCenter=false,BorderColor=new Color("ffbd60"),BorderWidthBottom=3});
            foreach(var key in new[]{"font_color","font_hover_color","font_pressed_color","font_focus_color"})
                b.AddThemeColorOverride(key,new Color("edfaff"));
        }
        void Layout(){
            var size=root.Size;
            float s=Math.Clamp(Math.Min(size.Y/805f,size.X/580f),.35f,1f);
            stack.Scale=Vector2.One*s;
            stack.Position=new Vector2(size.X*.075f,Math.Max(12,(size.Y-stack.Size.Y*s)/2));
            shade.OffsetRight=stack.Position.X+590*s;
        }
        root.Resized+=Layout;
        stack.Resized+=Layout;
        Layout();
    }
}
