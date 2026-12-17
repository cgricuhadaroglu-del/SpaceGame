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
        b.TextureFilter=CanvasItem.TextureFilterEnum.LinearWithMipmaps;
        b.AddThemeFontSizeOverride("font_size",14);
        b.AddThemeConstantOverride("icon_max_width",78);
        b.CustomMinimumSize=new Vector2(117,98);
        WorkshopButton(b,category,4,true);
    }

    public static void Menu197(Control root)
    {
        root.GetViewport().UseHdr2D=false;
        var stack = root.GetChildren().OfType<VBoxContainer>().First();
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
        var closeGuide=Chip(content,L("BACK"),()=>{guide.Hide();stack.Show();read.GrabFocus();});
        closeGuide.FocusMode=Control.FocusModeEnum.All;
        read.Pressed+=()=>{stack.Hide();guide.Show();closeGuide.GrabFocus();};
        if(Args().Contains("--autopilot") && Args().Contains("--guide199")){stack.Hide();guide.Show();}
        if(Args().Contains("--autopilot") && Args().Contains("--studio199") && !studioChecked)
            Callable.From(()=>OpenStudio199(root)).CallDeferred();
        BridgeMenu(root,stack);
    }
}
