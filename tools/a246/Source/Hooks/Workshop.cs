using Godot;
using Uzay.Game;
using Uzay.Sim.Data;
using Uzay.Sim.Ships;
using System.Runtime.CompilerServices;

namespace SpaceNext;

public static partial class Hooks
{
    [UnsafeAccessor(UnsafeAccessorKind.Field,Name="_search")]
    static extern ref LineEdit WorkshopSearch(EditorScreen e);
    [UnsafeAccessor(UnsafeAccessorKind.Field,Name="_hint")]
    static extern ref RichTextLabel WorkshopHint(EditorScreen e);
    [UnsafeAccessor(UnsafeAccessorKind.Field,Name="_hover")]
    static extern ref int WorkshopHover(EditorScreen e);
    [UnsafeAccessor(UnsafeAccessorKind.Field,Name="_parts")]
    static extern ref List<PartPlacement> WorkshopParts(EditorScreen e);
    [UnsafeAccessor(UnsafeAccessorKind.Field,Name="_catButtons")]
    static extern ref List<Button> WorkshopCats(EditorScreen e);
    [UnsafeAccessor(UnsafeAccessorKind.Field,Name="_tiles")]
    static extern ref List<(PartDef Def,Button Btn)> WorkshopTiles(EditorScreen e);

    [UnsafeAccessor(UnsafeAccessorKind.Field,Name="_fitFor")]
    static extern ref Vector2I WorkshopFitSize(EditorScreen e);
    [UnsafeAccessor(UnsafeAccessorKind.Method,Name="FitZoom")]
    static extern void WorkshopFit(EditorScreen e);

    static readonly Color yardInk=new("58e2ce");
    static StyleBoxFlat YardPanel(int gap, Color accent)=>new()
    {
        BgColor=new Color("081521fc"),BorderColor=accent,
        BorderWidthTop=2,BorderWidthBottom=1,
        ContentMarginTop=gap,ContentMarginBottom=gap,
        ContentMarginLeft=gap,ContentMarginRight=gap
    };

    static void WorkshopButton(Button b, Color accent, int pad=8, bool tile=false)
    {
        foreach(var name in new[]{"normal","hover","pressed","hover_pressed","disabled"})
        {
            bool active=name is "pressed" or "hover_pressed";
            bool hovered=name is "hover" or "hover_pressed";
            bool dim=name=="disabled";
            var style=new StyleBoxFlat
            {
                BgColor=active?new Color("163142").Lerp(accent,.20f):hovered?new Color("234259"):
                    dim?new Color("0d1b2a"):new Color("13283a"),
                BorderColor=dim?new Color("223042"):new Color(accent,active||hovered?1:tile?.69f:.35f),
                BorderWidthTop=tile?2:0,BorderWidthBottom=tile?0:2,
                BorderWidthLeft=tile&&active?2:0,BorderWidthRight=tile&&active?2:0,
                ContentMarginLeft=pad,ContentMarginRight=pad,ContentMarginTop=4,ContentMarginBottom=4
            };
            b.AddThemeStyleboxOverride(name,style);
        }
        b.AddThemeColorOverride("font_color",new Color("d1e2ed"));
        b.AddThemeColorOverride("font_pressed_color",Colors.White);
        b.AddThemeColorOverride("font_hover_pressed_color",Colors.White);
        b.AddThemeColorOverride("font_disabled_color",new Color("718797"));
        b.AddThemeConstantOverride("h_separation",5);
    }

    static void WorkshopIcon(Button b,string icon,int side=20)
    {
        b.Icon=GridTexture("pr_ui_"+icon);
        b.AddThemeConstantOverride("icon_max_width",side);
        b.TextureFilter=CanvasItem.TextureFilterEnum.LinearWithMipmaps;
    }

    static void WorkshopLayout(EditorScreen editor,Button undo,PanelContainer bar)
    {
        var row=(HFlowContainer)undo.GetParent();
        var search=WorkshopSearch(editor);
        var palette=(VBoxContainer)search.GetParent();
        var fly=FlyButton199(editor);
        var column=(VBoxContainer)fly.GetParent();
        var info=column.GetChildren().OfType<ScrollContainer>().First().GetChild<VBoxContainer>(0);
        var hint=WorkshopHint(editor);
        var footer=(PanelContainer)hint.GetParent();

        // Keep the two instrument panels out of the available pan and zoom area.
        var bench=editor.GetChildren().OfType<CanvasLayer>().FirstOrDefault(l=>l.Layer==-1);
        if(bench!=null)
        {
            foreach(var child in bench.GetChildren().OfType<WorkshopTable>())child.Hide();
            var mesh=new TextureRect{Texture=GridTexture("pr_yard_mesh"),
                ExpandMode=TextureRect.ExpandModeEnum.IgnoreSize,StretchMode=TextureRect.StretchModeEnum.Tile,
                MouseFilter=Control.MouseFilterEnum.Ignore};
            bench.AddChild(mesh);
            mesh.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
            mesh.TextureRepeat=CanvasItem.TextureRepeatEnum.Enabled;
        }
        Camera199(editor).Offset=new Vector2(5,-6);
        void Header(VBoxContainer owner,string icon,Color ink)
        {
            var parent=(PanelContainer)(owner==palette?palette.GetParent():column.GetParent());
            parent.AddThemeStyleboxOverride("panel",YardPanel(12,ink));
            var title=owner.GetChild<Label>(0);
            var line=new HBoxContainer();
            line.AddThemeConstantOverride("separation",9);
            owner.AddChild(line);
            owner.MoveChild(line,0);
            line.AddChild(new TextureRect{Texture=GridTexture("pr_ui_"+icon),
                ExpandMode=TextureRect.ExpandModeEnum.IgnoreSize,CustomMinimumSize=new Vector2(27,32),
                StretchMode=TextureRect.StretchModeEnum.KeepAspectCentered});
            title.Reparent(line,false);
            title.Modulate=Colors.White;
            title.AddThemeColorOverride("font_color",ink);
            title.AddThemeFontSizeOverride("font_size",21);
        }
        Header(palette,"workshop",yardInk);
        Header(info,"ship",gold);
        foreach(var b in palette.GetChildren().OfType<Button>().Where(b=>b is not CheckBox))
        {
            WorkshopButton(b,blue);
            b.CustomMinimumSize=new Vector2(0,33);
        }
        var cats=WorkshopCats(editor);
        for(int i=0;i<cats.Count;i++)
            WorkshopButton(cats[i],i==0?yardInk:EditorSkin.Cat((PartCategory)(i-1)),7);
        palette.GetChildren().OfType<ScrollContainer>().First().CustomMinimumSize=new Vector2(0,140);
        int index=0;
        foreach(var gauge in info.GetChildren().OfType<ProgressBar>())
        {
            var label=(Label)info.GetChild(gauge.GetIndex()-1);
            var strip=new HBoxContainer();
            info.AddChild(strip);
            info.MoveChild(strip,label.GetIndex());
            var sym=new[]{"cargo","power","fire"}[index++];
            strip.AddChild(new TextureRect{Texture=GridTexture("pr_ui_"+sym),
                ExpandMode=TextureRect.ExpandModeEnum.IgnoreSize,CustomMinimumSize=new Vector2(19,19),
                StretchMode=TextureRect.StretchModeEnum.KeepAspectCentered});
            label.Reparent(strip,false);
            gauge.CustomMinimumSize=new Vector2(0,8);
        }
        foreach(var box in column.GetChildren().OfType<HBoxContainer>())
        {
            foreach(var b in box.GetChildren().OfType<Button>())
            {
                b.AddThemeFontSizeOverride("font_size",14);
                WorkshopButton(b,blue,6);
                b.SizeFlagsHorizontal=Control.SizeFlags.ExpandFill;
                if(b.Text==TranslationServer.Translate("EDITOR_SAVE").ToString())WorkshopIcon(b,"save",16);
            }
        }
        WorkshopIcon(fly,"play",22);
        WorkshopButton(fly,yardInk);
        fly.AddThemeStyleboxOverride("normal",new StyleBoxFlat{BgColor=yardInk,
            BorderWidthBottom=3,BorderColor=new Color("20847e")});
        fly.AddThemeColorOverride("font_color",new Color("062132"));
        fly.AddThemeColorOverride("font_hover_color",Colors.White);
        if(studioActive && Status199(editor).Text==L("STUDIO_INFO"))
            Status199(editor).Text="";
        bar.AddThemeStyleboxOverride("panel",YardPanel(8,new Color("32677d")));
        if(deckTools.TryGetValue(editor,out var deck))deck.ArrangeTools(row,bar,undo);
        footer.AddThemeStyleboxOverride("panel",YardPanel(9,new Color("357083")));
        WorkshopInspector(editor,hint,footer);
    }

    sealed partial class DeckTools
    {
        // Preserve each built-in control and its shortcuts. Only the containers
        // change, so deck edits and keyboard changes use the same source of truth.
        internal void ArrangeTools(HFlowContainer row,PanelContainer bar,Button undo)
        {
            var tabs=(HBoxContainer)modes[0].GetParent();
            var top=new VBoxContainer();
            top.AddThemeConstantOverride("separation",6);
            bar.AddChild(top);
            var header=new HFlowContainer();
            header.AddThemeConstantOverride("h_separation",5);
            top.AddChild(header);
            tabs.Reparent(header,false);
            string[] icons=["workshop","doors","ship","cargo","fleet"];
            for(int i=0;i<modes.Length;i++)
            {
                var b=modes[i];
                WorkshopIcon(b,icons[i],i==1?22:17);
                if(i==1)b.TooltipText=L("DHINT");
                b.ClipText=false;
                b.CustomMinimumSize=new(0,33);
                b.AddThemeFontSizeOverride("font_size",15);
            }
            var mirrorPicker=MirrorPicker200(e);
            mirrorPicker.FitToLongestItem=false;
            mirrorPicker.ClipText=true;
            mirrorPicker.CustomMinimumSize=new(149,31);
            mirrorPicker.AddThemeFontSizeOverride("font_size",14);
            var redo=(Button)row.GetChild(undo.GetIndex()+1);
            foreach(var b in new[]{undo,redo})
            {
                b.Reparent(header,false);
                b.CustomMinimumSize=new(52,33);
                WorkshopButton(b,blue);
                WorkshopIcon(b,b==undo?"undo":"redo",18);
            }
            if(studioActive)
            {
                var home=row.GetChildren().OfType<Button>().FirstOrDefault(b=>b.Text==L("BACK"));
                if(home!=null)
                {
                    home.Reparent(header,false);
                    home.CustomMinimumSize=new(0,33);
                    home.ClipText=false;
                    WorkshopButton(home,gold);
                    WorkshopIcon(home,"back",18);
                    home.AddThemeFontSizeOverride("font_size",15);
                }
            }
            var fit=new Button{TooltipText=L("YARD_FIT")+"   ·   Home",CustomMinimumSize=new(43,33),
                FocusMode=Control.FocusModeEnum.None,IconAlignment=HorizontalAlignment.Center};
            WorkshopButton(fit,blue);
            WorkshopIcon(fit,"scan");
            fit.Pressed+=()=>
            {
                Camera199(e).Position=Vector2.Zero;
                WorkshopFitSize(e)=new Vector2I(-1,-1);
                WorkshopFit(e);
            };
            header.AddChild(fit);
            var options=new HFlowContainer();
            options.AddThemeConstantOverride("h_separation",5);
            top.AddChild(options);
            var panels=Enumerable.Range(0,5).Select(_=>new HFlowContainer()).ToArray();
            foreach(var panel in panels)
            {
                panel.AddThemeConstantOverride("h_separation",5);
                top.AddChild(panel);
            }
            var keys=new[]{"ASSEMBLY","SHAPE","LAYERS","PLAN","REVIEW"};
            var buttons=new Button[panels.Length];
            void Show(int slot)
            {
                for(int j=0;j<panels.Length;j++)
                {
                    panels[j].Visible=j==slot && !Active;
                    buttons[j].SetPressedNoSignal(j==slot);
                }
            }
            int current=0;
            for(int n=0;n<buttons.Length;n++)
            {
                int slot=n;
                var b=Chip(options,L("YARD_"+keys[n]),()=>{Show(current=slot);if(slot==4)OpenReview(reviewMode);});
                b.CustomMinimumSize=new(0,32);
                b.ClipText=false;
                b.ToggleMode=true;
                b.AddThemeFontSizeOverride("font_size",15);
                WorkshopButton(b,yardInk);
                buttons[n]=b;
            }
            designs.Reparent(options,false);
            designs.CustomMinimumSize=new(145,32);
            designs.ClipText=true;
            skin200.Reparent(options,false);
            skin200.CustomMinimumSize=new(126,32);
            skin200.AddThemeFontSizeOverride("font_size",15);

            int group=0;
            foreach(var tool in buildTools)
            {
                if(tool is VSeparator){tool.Hide();continue;}
                if(tool==DrawButton199(e))group=1;
                if(tool==Supply200(e))group=2;
                if(tool is Button button && button.Text==L("PLAN"))group=3;
                tool.Reparent(panels[group],false);
                if(tool is not Button b)continue;
                b.CustomMinimumSize=new(0,31);
                b.ClipText=false;
                b.AddThemeFontSizeOverride("font_size",14);
                if(b is OptionButton)continue;
                WorkshopButton(b,b==Supply200(e)?yardInk:blue,7);
                if(b.Text.StartsWith("⟳")){b.Text=b.Text[2..];WorkshopIcon(b,"rotate",18);}
                if(b.Text.EndsWith("  Del"))WorkshopIcon(b,"trash",17);
                if(b.Text.StartsWith("? ")){b.Text=b.Text[2..];WorkshopIcon(b,"help",17);}
            }
            SelectionBar(panels[0]);
            ReviewBar(panels[4],buttons[4],()=>Show(current=4),()=>Show(current=0));
            PairTools();
            row.Reparent(top,false);
            row.AddThemeConstantOverride("h_separation",5);
            hint.Reparent(top,false);
            hint.CustomMinimumSize=new(535,23);
            void RefreshBars()
            {
                options.Visible=!Active;
                foreach(var divider in buildTools.OfType<VSeparator>())divider.Hide();
                var mirror=MirrorPicker200(e);
                var place=Active?row:panels[0];
                if(mirror.GetParent()!=place)mirror.Reparent(place,false);
                if(Active)mirror.MoveToFront();
                if(mode==2 && skin200.GetParent()!=row)skin200.Reparent(row,false);
                if(mode!=2 && skin200.GetParent()!=options)skin200.Reparent(options,false);
                row.Visible=Active;
                Show(current);
                bar.OffsetBottom=bar.OffsetTop;
            }
            // Refresh() also updates tool visibility after loading a plan.
            foreach(var b in modes)b.Pressed+=RefreshBars;
            foreach(var divider in buildTools.OfType<VSeparator>())
                divider.VisibilityChanged+=()=>{if(divider.Visible)divider.Hide();};
            hint.VisibilityChanged+=RefreshBars;
            DrawButton199(e).Toggled+=on=>{if(on)Show(current=1);};
            RefreshBars();
        }
    }
}
