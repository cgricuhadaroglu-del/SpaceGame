using Godot;
using Uzay.Game;
using Uzay.Sim.Ships;

namespace SpaceNext;

public static partial class Hooks
{
    // The menu retains TitleScreen's own commands, save summary and modal lifecycle.
    // Its gallery uses the same blueprint and cell pitches as the hangar.
    static void BridgeMenu(Control root,VBoxContainer stack)
    {
        var paper = new Color("f0f8ff");
        var quiet = new Color("a5bad1");
        var sea = new Color("58e2ce");
        var shade = root.GetChildren().OfType<TextureRect>().First();
        shade.Texture=null;
        shade.MouseFilter=Control.MouseFilterEnum.Ignore;
        shade.TextureFilter=CanvasItem.TextureFilterEnum.LinearWithMipmaps;
        shade.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        const float left = 460, width=364;
        float scale=1;
        var gallery=new Control{MouseFilter=Control.MouseFilterEnum.Ignore};
        root.AddChild(gallery);
        root.MoveChild(gallery,1);
        gallery.Visible=stack.Visible;
        stack.VisibilityChanged+=()=>{gallery.Visible=stack.Visible;shade.QueueRedraw();};
        shade.Draw+=()=>
        {
            var size=shade.Size;
            bool modal=!gallery.IsVisibleInTree();
            DeepSky.Draw(shade,size,Vector2.Zero,1,42,new Color("78bde1"),0,false,modal);
            GridRuns.Fill(shade,new Rect2(Vector2.Zero,size),new Color(modal?"030c1c91":"030c1c47"));
            if(modal)return;
            GridRuns.Fill(shade,new Rect2(0,0,left*scale,size.Y),new Color("06111bf5"));
            GridRuns.Strip(shade,new Vector2(left*scale,0),new Vector2(left*scale,size.Y),new Color("325066"),scale);
        };
        stack.GetChild<Control>(0).Hide();
        var mark=new TextureRect{Texture=GridTexture("wordmark"),CustomMinimumSize=new(width,77),
            StretchMode=TextureRect.StretchModeEnum.KeepAspectCentered,ExpandMode=TextureRect.ExpandModeEnum.IgnoreSize};
        stack.AddChild(mark);
        stack.MoveChild(mark,0);
        var labels=stack.GetChildren().OfType<Label>().Where(l=>l.Visible).ToArray();
        labels[0].Text=L("MOTTO");
        for(int n=0;n<labels.Length;n++)
        {
            var caption=labels[n];
            caption.Modulate=n==0?sea:quiet;
            caption.ClipText=true;
            caption.HorizontalAlignment=HorizontalAlignment.Center;
            caption.TextOverrunBehavior=TextServer.OverrunBehavior.TrimEllipsis;
            caption.AddThemeFontSizeOverride("font_size",n==0?16:15);
        }
        stack.AddThemeConstantOverride("separation",9);
        var commands=stack.GetChildren().OfType<Button>().ToArray();
        var spaces=stack.GetChildren().Where(c=>c.GetType()==typeof(Control)).Cast<Control>().ToArray();
        foreach(var space in spaces)space.Hide();
        static StyleBoxFlat FaceBox(string bg,string edge,int rail=0)=>new()
        {
            BgColor=new Color(bg),BorderColor=new Color(edge),BorderWidthLeft=rail,
            BorderWidthTop=1,BorderWidthRight=1,BorderWidthBottom=1,
            ContentMarginLeft=18,ContentMarginRight=14,ContentMarginTop=6,ContentMarginBottom=6
        };
        void Style(Button b,string? icon,float height,bool primary=false)
        {
            b.Alignment=HorizontalAlignment.Left;
            b.CustomMinimumSize=new(0,height);
            b.SizeFlagsHorizontal=Control.SizeFlags.ExpandFill;
            b.ClipText=true;
            b.TextOverrunBehavior=TextServer.OverrunBehavior.TrimEllipsis;
            b.FocusMode=Control.FocusModeEnum.All;
            b.TextureFilter=CanvasItem.TextureFilterEnum.LinearWithMipmaps;
            if(icon!=null)
            {
                b.Icon=GridTexture("pr_ui_"+icon);
                b.AddThemeConstantOverride("icon_max_width",32);
                b.AddThemeConstantOverride("h_separation",17);
            }
            b.AddThemeFontSizeOverride("font_size",primary?25:22);
            b.AddThemeStyleboxOverride("normal",primary?FaceBox("114b50","55daca",5):FaceBox("102337","263f54",1));
            b.AddThemeStyleboxOverride("hover",FaceBox("204457","55daca",4));
            b.AddThemeStyleboxOverride("pressed",FaceBox("15535b","ffbd60",4));
            b.AddThemeStyleboxOverride("focus",new StyleBoxFlat{DrawCenter=false,BorderColor=gold,BorderWidthBottom=3});
            foreach(string key in new[]{"font_color","font_hover_color","font_pressed_color","font_focus_color"})
                b.AddThemeColorOverride(key,paper);
        }
        string[] icons=["resume","play","workshop","pilot","hangar","book","settings","exit"];
        for(int i=0;i<commands.Length;i++)Style(commands[i],icons[i],i==0?64:57,i==0);
        // Keep all eight commands reachable at 720p, including long localized labels.
        var system=new HBoxContainer();
        system.AddThemeConstantOverride("separation",10);
        stack.AddChild(system);
        stack.MoveChild(system,commands[6].GetIndex());
        foreach(var b in commands.Skip(6)) b.Reparent(system,false);
        void Heading(Control before,string key)
        {
            var group=new HBoxContainer{CustomMinimumSize=new(0,36)};
            stack.AddChild(group);
            stack.MoveChild(group,before.GetIndex());
            group.AddThemeConstantOverride("separation",14);
            var label=Caption(group,L(key),15,quiet);
            label.ClipText=false;
            label.VerticalAlignment=VerticalAlignment.Center;
            var line=new ColorRect {Color=new Color("30495c"),CustomMinimumSize=new(0,1),
                SizeFlagsHorizontal=Control.SizeFlags.ExpandFill,SizeFlagsVertical=Control.SizeFlags.ShrinkCenter};
            group.AddChild(line);
        }
        Heading(commands[2],"MENU_DESIGN");
        Heading(system,"MENU_SYSTEM");
        var body=new Control{MouseFilter=Control.MouseFilterEnum.Ignore,
            TextureFilter=CanvasItem.TextureFilterEnum.LinearWithMipmaps};
        gallery.AddChild(body);
        var emblem=new TextureRect{ExpandMode=TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode=TextureRect.StretchModeEnum.KeepAspectCentered,
            TextureFilter=CanvasItem.TextureFilterEnum.LinearWithMipmaps};
        gallery.AddChild(emblem);
        var eyebrow=Caption(gallery,"",18,sea);
        var name=Caption(gallery,"",35,paper);
        var stats=Caption(gallery,"",20,paper);
        var outside=new Button{Text=L("HANGAR_SHELL")};
        var inside=new Button{Text=L("HANGAR_DECK")};
        foreach(var b in new[]{outside,inside})
        {
            gallery.AddChild(b);
            Style(b,null,46);
            b.Alignment=HorizontalAlignment.Center;
            b.AddThemeFontSizeOverride("font_size",19);
        }
        var tabs=new Button[CulturePlans.Length];
        string[] teams=["FACTION_REPUBLIC_A","FACTION_REPUBLIC_B","FACTION_PIRATES",
                        "SPECIES_ORUN","FACTION_ASH","FACTION_TALLY"];
        var ships=new ShipDesign?[tabs.Length];
        int current=0;
        bool exterior=true;
        void SetSelected(Button b,bool selected)
        {
            b.ToggleMode=true;
            b.SetPressedNoSignal(selected);
            b.AddThemeStyleboxOverride("pressed",FaceBox("103d43f2","58e2ce",2));
            b.AddThemeStyleboxOverride("hover_pressed",FaceBox("15535b","78efde",2));
            b.AddThemeStyleboxOverride("normal",FaceBox("08172bdf","30506a",1));
            b.AddThemeColorOverride("font_pressed_color",sea);
            b.AddThemeColorOverride("font_color",selected?sea:quiet);
        }
        void SelectHull(int index)
        {
            if(Session.Data is not {} data)return;
            current=index;
            string key=CulturePlans[index];
            if(ships[index]==null)
            {
                var bp=data.Blueprints.Single(b=>b.Id==key);
                var result=ShipBuilder.Build(bp,data.Catalog,data.Build);
                if(!result.IsValid||result.Design==null)throw new InvalidDataException(key);
                ships[index]=result.Design;
            }
            var ship=ships[index]!;
            string label=TranslationServer.Translate(teams[index]);
            name.Text=TranslationServer.Translate(ship.Blueprint.NameKey);
            eyebrow.Text=$"{index+1:00}  /  {tabs.Length:00}     ·     {label}";
            emblem.Texture=tabs[index].Icon;
            stats.Text=$"{ship.Hull.Width} × {ship.Hull.Height}      /      {ship.Parts.Count} {L("RAIDER_PARTS")}      /      {ship.Parts.Count(p=>p.Def.IsGun)} {L("RAIDER_WEAPONS")}";
            for(int i=0;i<tabs.Length;i++)SetSelected(tabs[i],i==index);
            SetSelected(outside,exterior);
            SetSelected(inside,!exterior);
            body.QueueRedraw();
            if(trace)GD.Print($"[Bridge] {key} exterior={exterior}");
        }
        for(int i=0;i<tabs.Length;i++)
        {
            int index=i;
            var b=tabs[i]=new Button{TooltipText=TranslationServer.Translate(teams[i])};
            gallery.AddChild(b);
            Style(b,null,82);
            b.Icon=GridTexture("pr_crest_"+CulturePlans[i].Split('_')[0]);
            b.IconAlignment=HorizontalAlignment.Center;
            b.AddThemeConstantOverride("icon_max_width",60);
            b.Pressed+=()=>SelectHull(index);
        }
        outside.Pressed+=()=>{exterior=true;SelectHull(current);};
        inside.Pressed+=()=>{exterior=false;SelectHull(current);};
        body.Draw+=()=>
        {
            if(ships[current] is not {} d || body.Size.X<1)return;
            HangarModel(body,d,new Rect2(Vector2.Zero,body.Size),exterior);
        };
        body.Resized+=body.QueueRedraw;
        var register=Caption(gallery,L("MENU_ATLAS"),16,quiet);
        gallery.Draw+=()=>
        {
            var size=gallery.Size;
            GridRuns.Fill(gallery,new Rect2(0,0,size.X,109),new Color("071729e8"));
            GridRuns.Strip(gallery,new(0,109),new(size.X,109),new Color("27495c"));
            GridRuns.Fill(gallery,new Rect2(0,size.Y-139,size.X,48),new Color("071729e8"));
        };
        gallery.VisibilityChanged+=()=>
        {
            if(gallery.IsVisibleInTree())SelectHull(current);
        };
        void Layout()
        {
            var screen=root.Size;
            if(screen.X<=0 || screen.Y<=0)return;
            scale=Mathf.Min(screen.X/1390f,screen.Y/836f);
            var virtualSize=screen/scale;
            stack.Size=new(width,0);
            stack.Scale=gallery.Scale=Vector2.One*scale;
            stack.Position=new Vector2((left-width)*.5f,(virtualSize.Y-stack.Size.Y)*.5f)*scale;
            var w=Mathf.Min(virtualSize.X-left-90,1290);
            var h=Mathf.Min(virtualSize.Y-90,1000);
            gallery.Position=new Vector2((left+virtualSize.X-w)*.5f,(virtualSize.Y-h)*.5f)*scale;
            gallery.Size=new Vector2(w,h);
            static void Place(Control item,float x,float y,float width,float height)
            {
                item.Position=new(x,y);item.Size=new(width,height);
            }
            Place(emblem,16,15,78,78);
            Place(eyebrow,111,17,w-450,27);
            Place(name,110,42,w-450,50);
            Place(outside,w-317,30,164,48);
            Place(inside,w-145,30,126,48);
            Place(register,20,h-139,300,48);
            Place(stats,w-507,h-139,486,48);
            stats.HorizontalAlignment=HorizontalAlignment.Right;
            register.VerticalAlignment=stats.VerticalAlignment=VerticalAlignment.Center;
            // Rotate the inspection stage, never stretch the component drawings.
            body.Size=new(w-82,h-322);
            body.Position=(gallery.Size-body.Size)*.5f-new Vector2(0,15);
            body.PivotOffset=body.Size*.5f;
            body.Rotation=-.076f;
            float step=(w+10)/tabs.Length;
            for(int i=0;i<tabs.Length;i++)Place(tabs[i],i*step,h-82,step-10,82);
            gallery.QueueRedraw();
            shade.QueueRedraw();
            body.QueueRedraw();
        }
        root.Resized+=Layout;
        stack.Resized+=Layout;
        Layout();
        if(gallery.IsVisibleInTree())SelectHull(current);
    }
}
