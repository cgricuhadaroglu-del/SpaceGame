using Godot;
using Uzay.Game;
using Uzay.Sim.Ships;

namespace SpaceNext;

public static partial class Hooks
{
    static string CultureStyle(ShipDesign design) =>
        design.Blueprint.Look ?? design.Blueprint.Race ?? "kehribar";

    static Color CultureInk(string id) => new(id switch {
        "mavi"=>"84cfff", "kehribar"=>"ffbf59", "korsan"=>"ff8768",
        "orun"=>"76e9b1", "kul"=>"ff93aa", "orgu"=>"ebeddc",
        _=>"58e2ce"
    });

    static void CultureChoice(Button button,string style,string culture,string model)
    {
        // The crest, label and ship name all belong to the same focusable button.
        button.TextureFilter=CanvasItem.TextureFilterEnum.LinearWithMipmaps;
        button.Text=culture;
        button.TooltipText=culture+"   /   "+model;
        button.Icon=GridTexture("pr_crest_"+style);
        button.AddThemeConstantOverride("h_separation",12);
        button.AddThemeConstantOverride("icon_max_width",50);
        button.CustomMinimumSize=new(0,62);
        button.AddThemeFontSizeOverride("font_size",16);
        button.AddThemeStyleboxOverride("hover",Bar199(true,CultureInk(style)));
        button.AddThemeStyleboxOverride("focus",new StyleBoxFlat{
            DrawCenter=false,BorderWidthBottom=2,BorderColor=CultureInk(style)});
        button.TextOverrunBehavior=TextServer.OverrunBehavior.TrimEllipsis;
    }

    static void CultureProfile(Control canvas,string style,string culture,string subject,
                               ShipDesign? ship,string? port,int index)
    {
        var size=canvas.Size;
        var ink=CultureInk(style);
        var white=new Color("eff7ff");
        var muted=new Color("b8cde0");
        var font=canvas.GetThemeDefaultFont();
        DeepSky.Draw(canvas,size,Vector2.Zero,1,42+index,ink,0,true,true);
        GridRuns.Fill(canvas,new Rect2(Vector2.Zero,size),new Color("0613257c"));

        void Write(string text,float x,float y,float room,int sizePx,Color tone)
        {
            if(room<1)return;
            while(sizePx>13 && font.GetStringSize(text,HorizontalAlignment.Left,-1,sizePx).X > room)
                sizePx--;
            canvas.DrawString(font,new Vector2(x,y),text,HorizontalAlignment.Left,room,sizePx,tone);
        }

        GridRuns.Fill(canvas,new Rect2(0,0,size.X,78),new Color("0b2136ef"));
        GridRuns.Strip(canvas,new(0,78),new(size.X,78),new Color(ink,.46f),2);
        FitGrid(canvas,GridTexture("pr_crest_"+style),new Rect2(16,8,62,62),Colors.White);
        float textWidth=size.X-110;
        int row=Array.IndexOf(PortraitRows,style);
        if(size.X>=590 && row>=0)
        {
            // Catalogue order differs from the portrait atlas, whose slot 8 belongs to Lem.
            int gear=style switch { "mavi"=>4, "kehribar"=>1, "orun"=>2, "korsan"=>5, "kul"=>3, _=>0 };
            var frame=new Rect2(Mathf.Floor(size.X)-84,5,68,68);
            GridRuns.Fill(canvas,frame,new Color("031120"));
            FitGrid(canvas,Face(row*PortraitGear.Length+gear),frame,Colors.White);
            GridRuns.Border(canvas,frame.Grow(1),new Color(ink,.72f),2);
            textWidth-=90;
        }
        Write($"{index+1:00}  /  {CulturePlans.Length:00}     {culture}",94,27,textWidth,16,ink);
        Write(subject,94,59,textWidth,25,white);

        // Keep the two views comparable without estimating any part or dock counts.
        float y=size.Y-86;
        GridRuns.Fill(canvas,new Rect2(0,y,size.X,86),new Color("0a1d31f2"));
        GridRuns.Strip(canvas,new(0,y),new(size.X,y),new Color("29435a"));
        FitGrid(canvas,GridTexture("pr_ui_intel"),new Rect2(19,y+9,23,23),Colors.White);
        Write(L("SIGNATURE_"+style.ToUpperInvariant()),53,y+26,size.X-66,17,muted);

        void Stat(int n,string icon,string text)
        {
            float span=(size.X-16)/3;
            float x=18+span*n;
            FitGrid(canvas,GridTexture("pr_ui_"+icon),new Rect2(x,y+45,26,26),Colors.White);
            Write(text,x+36,y+64,span-48,18,white);
            if(n>0)GridRuns.Strip(canvas,new(x-12,y+43),new(x-12,y+74),new Color("335069"));
        }
        if(ship!=null)
        {
            Stat(0,"hull",$"{ship.Hull.Width} × {ship.Hull.Height}");
            Stat(1,"workshop",$"{ship.Parts.Count} {L("RAIDER_PARTS")}");
            Stat(2,"fire",$"{ship.Parts.Count(p=>p.Def.IsGun)} {L("RAIDER_WEAPONS")}");
        }
        else if(port!=null)
        {
            var plan=PortLayout.Grid(port);
            Stat(0,"port",$"{L("HANGAR_GRID")}   {plan.Size} × {plan.Size}");
            Stat(1,"hangar",$"{L("HANGAR_LOCKS")}   {plan.DockCount}");
            Stat(2,"settings",$"{L("BERTH_PAIRS")}   {PortLayout.Count(plan)}");
        }
    }
}
