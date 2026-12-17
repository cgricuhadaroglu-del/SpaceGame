using Godot;
using Uzay.Game;
using Uzay.Sim.Data;
using Uzay.Sim.Ships;
using Uzay.Sim.World;

namespace SpaceNext;

public static partial class Hooks
{
    static Blueprint[] FleetPlans() =>
        GameCatalog.Parse<Blueprint[]>(File.ReadAllText(Path.Combine(gridRoot,"fleet.json")))
            .Select(b=>b with{NameKey=L(b.NameKey[5..])}).ToArray();

    // Keep one cell pitch on both axes. Each slot is drawn from the same
    // catalog parts, room boundaries and paint as the design it opens.
    static void HangarModel(CanvasItem layer, ShipDesign d, Rect2 bounds, bool outside)
    {
        var hull=d.Hull;
        bool raider=RaiderModel(d);
        float u=Mathf.Min(bounds.Size.X/hull.Width,bounds.Size.Y/hull.Height);
        var origin=bounds.GetCenter()-new Vector2(hull.Width,hull.Height)*(.5f*u);
        var map=Doors.For(d);
        Illuminate(layer,d,origin,u,outside?1:0);
        LowerHull(layer,d,origin,u);
        for(int y=0;y<hull.Height;y++)
        for(int x=0;x<hull.Width;x++)
        {
            if(!hull.IsCell(x,y))continue;
            if(map.Owner[x,y]!=-1)
            {
                if(raider && !CellShapes.IsShaped(hull.CellAt(x,y)))
                    Mount197(layer,PlateAt(x,y,hull.Height,true),new Rect2(origin+new Vector2(x,y)*u,new(u,u)),0,Colors.White);
                continue;
            }
            var cell=hull.CellAt(x,y);

            bool shaped=CellShapes.IsShaped(cell);
            Mount197(layer,shaped?FleetCorner(cell):raider&&d.Blueprint.Shape==null?PlateAt(x,y,hull.Height,true):"pr_truss",
                new Rect2(origin+new Vector2(x,y)*u,new(u,u)),
                shaped?CellShapes.Orient(cell)*Mathf.Pi*.5f:0,Colors.White);
        }
        foreach(var p in d.Parts)
        {
            var center=origin+new Vector2(p.CX,p.CY)*u;
            var size=new Vector2(p.Def.Width,p.Def.Height)*u;
            var partKey=raider?RaiderPart(p.Def):FleetPart(p.Def);
            if(partKey=="raider_plate")partKey=PlateAt((int)p.Rect.X,(int)p.Rect.Y,hull.Height,true);
            Mount197(layer,partKey,new Rect2(center-size*.5f,size),Mathf.DegToRad(p.Rot),Colors.White);
            FleetWeapon(layer,p,center,u,Colors.White);
        }
        if(outside)
        {
            FleetHull(layer,d,origin,u,1,null,preview:true);
            FleetShell(layer,d,origin,u,1);
            HullRelief(layer,d,origin,u,1);
            Paint200(layer,hull,d.Blueprint.Deck,origin,u,exterior:1);
            FinishPlates(layer,d,origin,u,1);
        }
        else
        {
            FleetWalls(layer,d,origin,u);
            Walls200(layer,d,origin,u,false);
        }
    }

    static void FleetHangar(Control title,VBoxContainer stack,Button settings)
    {
        var open=new Button{Text=L("HANGAR")};
        stack.AddChild(open);
        stack.MoveChild(open,settings.GetIndex());
        var panel=new PanelContainer{Visible=false};
        panel.AddThemeStyleboxOverride("panel",new StyleBoxFlat{
            BgColor=new Color("06101dfc"),ContentMarginTop=14,ContentMarginBottom=18,
            ContentMarginLeft=22,ContentMarginRight=22});
        title.AddChild(panel);
        panel.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        var content=new VBoxContainer();
        content.AddThemeConstantOverride("separation",12);
        panel.AddChild(content);
        var header=new HBoxContainer();
        header.AddThemeConstantOverride("separation",12);
        content.AddChild(header);
        var heading=Caption(header,L("HANGAR"),27,mint);
        heading.CustomMinimumSize=new Vector2(182,46);
        heading.VerticalAlignment=VerticalAlignment.Center;
        var note=Caption(header,L("HANGAR_HELP"),16,new Color("abc1d5"));
        note.VerticalAlignment=VerticalAlignment.Center;
        note.SizeFlagsHorizontal=Control.SizeFlags.ExpandFill;
        var rack=new GridContainer{Columns=4,SizeFlagsVertical=Control.SizeFlags.ExpandFill};
        rack.AddThemeConstantOverride("h_separation",10);
        rack.AddThemeConstantOverride("v_separation",10);
        content.AddChild(rack);
        var archive=new HBoxContainer{Visible=false,SizeFlagsVertical=Control.SizeFlags.ExpandFill};
        archive.AddThemeConstantOverride("separation",20);
        content.AddChild(archive);
        var scroll=new ScrollContainer{CustomMinimumSize=new(268,0),HorizontalScrollMode=ScrollContainer.ScrollMode.Disabled};
        archive.AddChild(scroll);
        var models=new VBoxContainer{SizeFlagsHorizontal=Control.SizeFlags.ExpandFill,SizeFlagsVertical=Control.SizeFlags.ExpandFill};
        scroll.AddChild(models);
        var display=new Control{SizeFlagsHorizontal=Control.SizeFlags.ExpandFill,ClipContents=true,
            TextureFilter=CanvasItem.TextureFilterEnum.LinearWithMipmaps};
        archive.AddChild(display);
        bool outside=true;
        bool stationView=false;
        Button? changeView=null;
        string CultureLabel(string style) => TranslationServer.Translate(style switch
        {
            "orun"=>"SPECIES_ORUN","orgu"=>"FACTION_TALLY","kul"=>"FACTION_ASH",
            "korsan"=>"FACTION_PIRATES","mavi"=>"FACTION_REPUBLIC_A",_=>"FACTION_REPUBLIC_B"
        });
        int tab=0, chosen=0;
        var choices=new List<(string name,ShipDesign? ship,string? port,Button button)>();
        void Select(int index)
        {
            chosen=index;
            for(int i=0;i<choices.Count;i++)
            {
                var ink=tab==3 && choices[i].ship is {} model
                    ? CultureInk(CultureStyle(model)) : tab==1?gold:mint;
                Accent(choices[i].button,chosen==i,ink);
            }
            display.QueueRedraw();
        }
        display.Draw+=()=>
        {
            if(choices.Count==0)return;
            var (name,ship,port,_)=choices[chosen];
            string? selectedStyle = null;
            if (tab == 3 && ship != null)
            {
                selectedStyle = CultureStyle(ship);
                if (stationView)
                {
                    port = SignaturePort(selectedStyle);
                    ship = null;
                    name = L("CIVIC_"+selectedStyle.ToUpperInvariant());
                }
            }
            var size=display.Size;
            if(size.X<100||size.Y<100)return;
            var font=display.GetThemeDefaultFont();
            var bounds=new Rect2(28,55,size.X-56,size.Y-108);
            bool profile=selectedStyle!=null && size.X>=500 && size.Y>=360;
            if(profile && selectedStyle!=null)
            {
                CultureProfile(display,selectedStyle,CultureLabel(selectedStyle),name,ship,port,chosen);
                bounds=new Rect2(24,94,size.X-48,size.Y-196);
            }
            else
            {
                GridRuns.Fill(display,new Rect2(Vector2.Zero,size),new Color("071325"));
                if(selectedStyle!=null && ship!=null)name=CultureLabel(selectedStyle)+"   /   "+name;
            }
            if(ship!=null)HangarModel(display,ship,bounds,outside);
            else
            {
                Illuminate(display,null,Vector2.Zero,1,0);
                if (port == null) return;
                var grid = PortLayout.Grid(port);
                float sizePx = Mathf.Min(bounds.Size.X,bounds.Size.Y);
                var frame = new Rect2(bounds.GetCenter()-Vector2.One*sizePx*.5f,Vector2.One*sizePx);
                FitGrid(display,GridTexture("station_"+port),frame,Colors.White);
                string culture = selectedStyle ?? WorldDecor.DemoStationStyle ?? (port == "alien" ? "orun" :
                    Session.Sim is {} sim ? sim.Galaxy.Faction(sim.CurrentSystem.Owner).ArtStyle ?? "kehribar" : "kehribar");
                CivicPort.Draw(display,frame.GetCenter(),sizePx*.5f,culture,0,true,port);
                // Catalogue is a static inspection view. Keep all locks closed and show machine housings.
                StationTraffic.DrawApproaches(display,frame.GetCenter(),sizePx/grid.Span(1,1),0,grid,1,0);
            }
            if(profile)return;
            display.DrawString(font,new(22,34),name,HorizontalAlignment.Left,size.X-44,23,tab==1?gold:mint);
            if(ship!=null)
            {
                var hull=ship.Hull;
                var guns=ship.Parts.Count(p=>p.Def.IsGun);
                string stats=$"{hull.Width} × {hull.Height}      /      {ship.Parts.Count} {L("RAIDER_PARTS")}      /      {guns} {L("RAIDER_WEAPONS")}";
                display.DrawString(font,new(22,size.Y-18),stats,HorizontalAlignment.Left,size.X-44,18,new Color("b8cae2"));
            }
        };
        display.Resized+=display.QueueRedraw;
        Button exterior=null!,deck=null!;
        void Switch(bool show)
        {
            outside=show;
            Accent(exterior,outside,mint);
            Accent(deck,!outside,mint);
            display.QueueRedraw();
            foreach(var card in rack.GetChildren().OfType<Button>())card.QueueRedraw();
        }
        Button fleet=null!,raids=null!,ports=null!,cultures=null!;
        void StationView(bool value)
        {
            stationView=value;
            if (changeView!=null)
            {
                changeView.Text=L(stationView?"CULTURE_SHIP":"CULTURE_PORT");
                changeView.Icon=GridTexture(stationView?"pr_ui_ship":"pr_ui_port");
            }
            exterior.Visible=deck.Visible=tab!=2 && !stationView;
            display.QueueRedraw();
        }
        void Page(int page)
        {
            tab=page;
            changeView=null;
            stationView=false;
            rack.Visible=tab==0;
            archive.Visible=tab!=0;
            exterior.Visible=deck.Visible=tab!=2;
            heading.Text=L(tab==0?"HANGAR":tab==1?"RAIDERS":tab==2?"PORT":"CULTURES");
            note.Text=tab==0?L("HANGAR_HELP"):"";
            Accent(fleet,tab==0,mint);
            Accent(raids,tab==1,gold);
            Accent(ports,tab==2,mint);
            Accent(cultures,tab==3,mint);
            choices.Clear();
            foreach(var child in models.GetChildren()){models.RemoveChild(child);child.QueueFree();}
            if(tab==0)return;
            void Add(string label,ShipDesign? design,string? port)
            {
                int index=choices.Count;
                var item=Chip(models,label,()=>Select(index));
                item.Alignment=HorizontalAlignment.Left;
                item.FocusMode=Control.FocusModeEnum.All;
                item.SizeFlagsVertical=Control.SizeFlags.ExpandFill;
                if(tab==3 && design!=null)
                {
                    string style=CultureStyle(design);
                    CultureChoice(item,style,CultureLabel(style),label);
                }
                choices.Add((label,design,port,item));
            }
            if(tab is 1 or 3)
            {
                var data=Session.Data??throw new InvalidDataException("Missing catalog");
                foreach(string id in tab==1?RaiderPlans:CulturePlans)
                {
                    var bp=data.Blueprints.Single(bp=>bp.Id==id);
                    var result=ShipBuilder.Build(bp,data.Catalog,data.Build);
                    if(!result.IsValid||result.Design==null)throw new InvalidDataException(id);
                    Add(TranslationServer.Translate(bp.NameKey),result.Design,null);
                }
            }
            else foreach(string type in new[]{"frontier","trade","mining","forge","factory","refinery","farm","alien"})
            {
                string label=TranslationServer.Translate("STATION_ARCH_"+type.ToUpperInvariant());
                Add(label.Replace("{0}","").Trim(),null,type);
            }
            if(tab==3)
            {
                changeView=Chip(models,L("CULTURE_PORT"),()=>StationView(!stationView));
                changeView.FocusMode=Control.FocusModeEnum.All;
                changeView.CustomMinimumSize=new Vector2(150,50);
                changeView.Icon=GridTexture("pr_ui_port");
                changeView.TextureFilter=CanvasItem.TextureFilterEnum.LinearWithMipmaps;
                changeView.AddThemeConstantOverride("icon_max_width",27);
                changeView.AddThemeConstantOverride("h_separation",12);
                Accent(changeView,true,mint);
            }
            scroll.ScrollVertical=0;
            Select(0);
        }
        fleet=Chip(header,L("RAIDER_BACK"),()=>Page(0),82);
        fleet.ClipText=false;
        raids=Chip(header,L("RAIDERS"),()=>Page(1),145);
        ports=Chip(header,L("PORT"),()=>Page(2),120);
        cultures=Chip(header,L("CULTURES"),()=>Page(3),132);
        note.ClipText=true;
        exterior=Chip(header,L("HANGAR_SHELL"),()=>Switch(true),138);
        deck=Chip(header,L("HANGAR_DECK"),()=>Switch(false),108);
        void Back()
        {
            panel.Hide();stack.Show();
            open.GrabFocus();
        }
        var back=Chip(header,L("HANGAR_BACK"),Back,118);
        foreach(var b in new[]{fleet,raids,ports,cultures,exterior,deck,back})
        {
            b.SizeFlagsHorizontal=Control.SizeFlags.ShrinkEnd;
            b.FocusMode=Control.FocusModeEnum.All;
        }
        void Populate()
        {
            if(rack.GetChildCount()!=0)return;
            var data=Session.Data??throw new InvalidDataException("Missing catalog");
            foreach(var bp in FleetPlans())
            {
                var result=ShipBuilder.Build(bp,data.Catalog);
                if(!result.IsValid || result.Design==null)
                    throw new InvalidDataException(bp.Id+" "+string.Join(" ",result.Issues));
                var d=result.Design;
                var names=bp.NameKey.Split('·',2,StringSplitOptions.TrimEntries);
                var card=new Button{SizeFlagsVertical=Control.SizeFlags.ExpandFill,
                    SizeFlagsHorizontal=Control.SizeFlags.ExpandFill,ClipContents=true,
                    TextureFilter=CanvasItem.TextureFilterEnum.LinearWithMipmaps};
                rack.AddChild(card);
                card.AddThemeStyleboxOverride("normal",Surface("0e2031","233f54",1));
                card.AddThemeStyleboxOverride("hover",Surface("173147","62efcf",3));
                card.AddThemeStyleboxOverride("pressed",Surface("194255","f9bd60",3));
                card.AddThemeStyleboxOverride("focus",new StyleBoxFlat{DrawCenter=false,
                    BorderWidthBottom=2,BorderColor=mint});
                card.Draw+=()=>
                {
                    var size=card.Size;
                    if(size.X<55||size.Y<60)return;
                    int type=Math.Clamp((int)(size.X/16),14,22);
                    var font=card.GetThemeDefaultFont();
                    var ink=card.IsHovered()?mint:new Color("e8f1f6");
                    card.DrawString(font,new Vector2(15,type+8),names[0],HorizontalAlignment.Left,
                        size.X*.55f,type,ink);
                    if(names.Length==2)
                        card.DrawString(font,new Vector2(size.X*.51f,type+7),names[1],HorizontalAlignment.Right,
                            size.X*.49f-16,type-2,new Color("97b4c9"));
                    HangarModel(card,d,new Rect2(14,type+16,size.X-28,size.Y-type-28),outside);
                };
                card.Resized+=card.QueueRedraw;
                card.Pressed+=()=>
                {
                    pendingDesign=(bp.Id,outside);
                    OpenStudio199(title);
                };
            }
        }
        void Show()
        {
            Populate();
            stack.Hide();panel.Show();
            Page(0);
            Switch(outside);
            rack.GetChild<Button>(0).GrabFocus();
        }
        open.Pressed+=Show;
        if(Args().Contains("--autopilot") && Args().Contains("--hangar"))
            Callable.From(()=>
            {
                Show();
                Switch(!Args().Contains("--show-deck"));
                foreach(string arg in Args())
                {
                    if(arg.StartsWith("--inspect=",StringComparison.Ordinal)){Page(1);Select(Array.IndexOf(RaiderPlans,arg[10..]));}
                    if(arg.StartsWith("--facility=",StringComparison.Ordinal)){Page(2);Select(choices.FindIndex(e=>e.port==arg[11..]));}
                    if(arg.StartsWith("--culture=",StringComparison.Ordinal))
                    {
                        int index=Array.IndexOf(CulturePlans,arg[10..]+"_cruiser");
                        if(index>=0){Page(3);Select(index);StationView(Args().Contains("--show-port"));}
                    }
                }
                GD.Print($"HANGAR page={tab} choice={chosen} options={choices.Count}");
                GD.Print($"HANGAR ships={rack.GetChildCount()} exterior={outside}");
            }).CallDeferred();
    }
}
