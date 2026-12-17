using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using SpaceNext;
using Uzay.Sim;
using Uzay.Sim.AI;
using Uzay.Sim.Flight;
using Uzay.Sim.World;

namespace Uzay.Game;

/// <summary>Shared by the editor build and the linked Windows runtime. No gameplay state is modified.</summary>
internal static class FlightConsole
{
    private static Color Snow => new("e8f4fc");
    private static Color Aqua => new("63ebd3");
    private static Color Steel => Settings.AccessMode == 2 ? Colors.White : new("abc4d8");
    private static Color Amber => new("ffc26a");
    private static Color Alert => new("ff7968");

    private static StyleBoxFlat Frame(string fill, string line, int x, int y, int rail = 0)
    {
        var box = new StyleBoxFlat { BgColor = new Color(fill), BorderColor = new Color(line),
            ContentMarginLeft = x, ContentMarginRight = x, ContentMarginTop = y, ContentMarginBottom = y };
        box.SetBorderWidthAll(1);
        if (rail > 0) box.BorderWidthLeft = rail;
        return box;
    }

    private static void Switch(Button b)
    {
        b.AddThemeStyleboxOverride("normal", Frame("091827f5","2f485e",7,4));
        b.AddThemeStyleboxOverride("hover", Frame("183949","62d4cb",7,4,3));
        b.AddThemeStyleboxOverride("pressed", Frame("145150","67f7d9",7,4,3));
        b.AddThemeStyleboxOverride("hover_pressed", Frame("195e5e","92ffec",7,4,3));
        b.AddThemeStyleboxOverride("disabled", Frame("0a1621d8","233348",7,4));
        b.AddThemeFontSizeOverride("font_size",14);
        b.AddThemeFontOverride("font",UiTheme.Strong);
        b.AddThemeColorOverride("font_color",Snow);
        b.AddThemeColorOverride("font_pressed_color",Aqua);
        b.AddThemeColorOverride("font_hover_color",Colors.White);
    }

    private static string ActionArt(string key) => key switch
    {
        "ACT_MAP" => "map", "ACT_SCAN" => "scan", "ACT_POWER" => "power",
        "ACT_STATION" or "ACT_OUTPOST" => "port", "ACT_WORKSHOP" => "workshop",
        "ACT_FLEET" or "ACT_RALLY" => "fleet", "ACT_HELP" => "help", "ACT_REPAIR" => "repair",
        "ACT_CAPTAIN" => "pilot", "ACT_EMPIRE" => "culture", "ACT_CODEX" => "book",
        "ACT_OVERDRIVE" or "ACT_JUMP" or "ACT_ABILITY_EVASIVE" => "speed",
        "ACT_FIRE_MODE" or "ACT_MISSILE_TYPE" or "ACT_ABILITY_BARRAGE" => "fire",
        "ACT_ABILITY_SHIELD_WALL" => "shield", "ACT_SUBSYSTEM" or "ACT_PING" => "scan",
        _ => "intel"
    };

    private static TextureRect Icon(string name, float size) => new()
    {
        CustomMinimumSize = new(size,size), ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
        StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered, Texture = GridArt.Get(name),
        TextureFilter = CanvasItem.TextureFilterEnum.LinearWithMipmaps, MouseFilter = Control.MouseFilterEnum.Ignore
    };

    // Keep first-run tips in the left column, below the system badge.
    // The lower edge must remain clear for the nearby list and flight actions.
    internal static void DockTip(PanelContainer panel, Label text)
    {
        panel.SetAnchorsPreset(Control.LayoutPreset.TopLeft);
        panel.GrowVertical=Control.GrowDirection.End;
        panel.AddThemeStyleboxOverride("panel",Frame("071525f5","315068",10,9,3));
        text.CustomMinimumSize=Vector2.Zero;
        text.AddThemeFontSizeOverride("font_size",15);
        var header=panel.GetChild<VBoxContainer>(0).GetChild<HBoxContainer>(0);
        foreach(var button in header.GetChildren().OfType<Button>())
        {
            Switch(button);
            button.AddThemeFontSizeOverride("font_size",13);
        }
        panel.Position=new(14,64);
        panel.Size=new(ConsoleLayout.ListClearance-18,0);
    }

    internal static void Attach(Label info, Label stats, HudBar bar, HFlowContainer actions, HBoxContainer speed, Label toast, PanelContainer nearby)
    {
        if (info.HasMeta("flight_console")) return;
        info.SetMeta("flight_console",true);
        var badge = Frame("071525f7","315068",12,8,3);
        badge.ContentMarginLeft = 45;
        info.AddThemeStyleboxOverride("normal",badge);
        info.AddThemeColorOverride("font_color",Snow);
        info.AddThemeFontOverride("font",UiTheme.Strong);
        info.AddThemeFontSizeOverride("font_size",16);
        info.AddThemeConstantOverride("outline_size",0);
        info.OffsetTop=8;
        var crest=Icon("pr_ui_map",28);
        crest.Position=new(8,5);
        info.AddChild(crest);
        string? last=null;
        void Flag()
        {
            if (Session.Sim is not {} sim) return;
            var owner=sim.Galaxy.Faction(sim.CurrentSystem.Owner);
            if (last==owner.Id) return;
            last=owner.Id;
            var style=owner.ArtStyle;
            crest.Texture=GridArt.Get(owner.Id!="none" && style is "mavi" or "korsan" or "kul" or "orgu" or "kehribar" or "orun"
                ? "pr_crest_"+style : "pr_ui_map");
        }
        info.Draw+=Flag;
        nearby.AddThemeStyleboxOverride("panel",Frame("071525ee","325268",10,8,3));
        stats.AddThemeStyleboxOverride("normal",Frame("071525e8","315068",12,8));
        stats.AddThemeColorOverride("font_color",Snow);
        toast.AddThemeStyleboxOverride("normal", Frame("091b2af5","3f978e",14,6,3));
        toast.AddThemeColorOverride("font_color",Aqua);
        bar.AddThemeStyleboxOverride("panel",Frame("071525f7","315068",11,5));
        var row=bar.GetChild<HBoxContainer>(0);
        row.AddThemeConstantOverride("separation",20);
        string[] badges={"coin","cargo","danger","clock"};
        for (int i=0;i<Math.Min(row.GetChildCount(), badges.Length);i++)
        {
            var item=row.GetChild<HBoxContainer>(i);
            var texture=item.GetChildren().OfType<TextureRect>().FirstOrDefault();
            if (texture==null)
            {
                texture=Icon("pr_ui_"+badges[i],26);
                item.AddChild(texture);
                item.MoveChild(texture,0);
            }
            texture.Texture=GridArt.Get("pr_ui_"+badges[i]);
            texture.TextureFilter=CanvasItem.TextureFilterEnum.LinearWithMipmaps;
            texture.CustomMinimumSize=new(26,26);
            var value=item.GetChildren().OfType<Label>().First();
            value.AddThemeFontOverride("font",UiTheme.HeadFont);
            value.AddThemeFontSizeOverride("font_size",18);
        }
        speed.AddThemeConstantOverride("separation",3);
        foreach(var b in speed.GetChildren().OfType<Button>())
        {
            Switch(b);
            b.CustomMinimumSize=new(36,30);
            if (b.GetIndex()==0)
            {
                b.Text="";
                b.Icon=GridArt.Get("pr_ui_pause");
                b.IconAlignment=HorizontalAlignment.Center;
                b.AddThemeConstantOverride("icon_max_width",17);
            }
        }
        actions.AddThemeConstantOverride("h_separation",3);
        foreach(var b in actions.GetChildren().OfType<Button>())
        {
            Switch(b);
            if (!b.HasMeta("key") || b.GetChild(0) is not HBoxContainer inner) continue;
            var key=(string)b.GetMeta("key");
            inner.AddThemeConstantOverride("separation",5);
            var label=inner.GetChild<Label>(0);
            label.AddThemeColorOverride("font_color",Snow);
            label.AddThemeFontSizeOverride("font_size",14);
            var cap=inner.GetChild<Control>(1);
            cap.AddThemeStyleboxOverride("panel",Frame("152e41","365772",4,1));
            cap.GetChild<Label>(0).AddThemeColorOverride("font_color",new Color("a0dfee"));
            // Keep the original children at indices 0 and 1 for live key remapping.
            label.AddThemeStyleboxOverride("normal",new StyleBoxEmpty { ContentMarginLeft=22 });
            var symbol=Icon("pr_ui_"+ActionArt(key),18);
            label.AddChild(symbol);
            symbol.AnchorTop=symbol.AnchorBottom=.5f;
            symbol.OffsetTop=-9;
            symbol.OffsetBottom=9;
            symbol.OffsetRight=18;
        }
        actions.ChildEnteredTree+=n=>{ if(n is Button b) Switch(b); };
        void Resize()
        {
            float vp=actions.GetViewportRect().Size.X;
            int extent=Math.Min(1460,ConsoleLayout.Space((int)vp));
            actions.OffsetLeft=ConsoleLayout.Start((int)vp,extent)-vp/2;
            actions.OffsetRight=actions.OffsetLeft+extent;
            row.AddThemeConstantOverride("separation",vp<1050 ? 8 : 20);
        }
        actions.GetViewport().SizeChanged+=Resize;
        actions.TreeExiting+=()=>actions.GetViewport().SizeChanged-=Resize;
        Resize();
    }

    private readonly record struct Cell(string Art, string Label, string Value, float Fill,
        Color Color, string State="", int Alarm=0, float Fill2=-1, bool NoBar=false);

    internal static void Draw(Control screen, Simulation sim, float bottom, (string Label, string Key)? prompt)
    {
        if (sim.PlayerShip is not {} p) return;
        var cells=BuildCells(p,sim, screen);
        int width=(int)screen.GetViewportRect().Size.X;
        var layout=ConsoleLayout.Fit(width,(int)bottom,cells.Count);
        var normal=UiTheme.Body;
        var strong=UiTheme.HeadFont;
        var culture=TranslationServer.GetLocale().StartsWith("tr") ?
            System.Globalization.CultureInfo.GetCultureInfo("tr-TR") : System.Globalization.CultureInfo.InvariantCulture;
        void Fill(float x,float y,float w,float h,Color c) => GridRuns.Fill(screen,new Rect2(x,y,w,h),c);
        void Caption(Font f,float x,float y,float w,int size,string text,Color ink,HorizontalAlignment align=HorizontalAlignment.Left)
        {
            while(size>11 && f.GetStringSize(text,HorizontalAlignment.Left,-1,size).X>w) --size;
            screen.DrawString(f,new(x,y),text,align,w,size,ink);
        }
        string notice="";
        var tone=Aqua;
        if (sim.Battle is not null)
        {
            float share=BattlePower.Share(sim);
            int foes=sim.Ships.Count(s=>s.Faction!=0 && !s.Destroyed && !s.Disabled && s.Ai==AiKind.Pirate);
            notice=string.Format(screen.Tr("GAUGE_COMBAT"),foes,screen.Tr(share>=.6f?"HUD_ODDS_GOOD":share>=.4f?"HUD_ODDS_EVEN":"HUD_ODDS_BAD"));
            tone=share>=.6f?Aqua:share>=.4f?Amber:Alert;
        }
        else if (sim.Clock.Paused) notice=string.Format(screen.Tr("GAUGE_PAUSED"), Keybinds.Label("pause"));
        else if (prompt is {} pr) notice=$"[{pr.Key}]   {pr.Label}";
        if (notice.Length!=0)
        {
            int w=Math.Min(width-36,(int)Math.Ceiling(strong.GetStringSize(notice,HorizontalAlignment.Left,-1,16).X)+32);
            int x=(width-w)/2;
            Fill(x,layout.Top-31,w,26,new Color("061321ef"));
            Fill(x,layout.Top-31,3,26,tone);
            Fill(x+w-3,layout.Top-31,3,26,tone);
            Caption(strong,x,layout.Top-13,w,16,notice,tone,HorizontalAlignment.Center);
        }
        float pulse=Settings.VfxQuality==0 || !Settings.PostFx ? 0 :
            .16f*(1+MathF.Sin((float)(sim.Clock.SimSeconds%Math.Tau)*6));
        for (int i=0;i<cells.Count;++i)
        {
            var c=cells[i];
            var (x,y)=layout.Slot(i,cells.Count);
            int w=layout.Width-3, h=layout.Height-3;
            Color toneBar=c.Alarm==2?Alert.Lightened(pulse):c.Alarm==1?Amber:c.Color;
            Fill(x,y,w,h,c.Alarm==2?new Color("391c28"):new Color("071424f8"));
            Fill(x,y,w,1,c.Alarm==0?new Color("38536c"):toneBar);
            Fill(x,y+1,2,h-1,toneBar);
            var xy=new Vector2(x+9,y+5);
            screen.DrawTextureRect(GridArt.Get("pr_console_socket"),new(xy,new(30,30)),false);
            screen.DrawTextureRect(GridArt.Get(c.Art),new(xy+new Vector2(3,3),new(24,24)),false);
            int span=w-52;
            var label=c.Label.ToUpper(culture);
            if (c.State.Length==0)
            {
                int vw=(int)Math.Ceiling(strong.GetStringSize(c.Value,HorizontalAlignment.Left,-1,18).X);
                if (vw+normal.GetStringSize(label,HorizontalAlignment.Left,-1,13).X+5<=span)
                {
                    Caption(normal,x+44,y+25,span-vw-4,13,label,Steel);
                    Caption(strong,x+44,y+26,span,18,c.Value,Snow,HorizontalAlignment.Right);
                }
                else
                {
                    Caption(normal,x+44,y+15,span,12,label,Steel);
                    Caption(strong,x+44,y+33,span,18,c.Value,Snow);
                }
            }
            else
            {
                Caption(normal,x+44,y+15,span,12,label+" · "+c.State,toneBar);
                Caption(strong,x+44,y+33,span,18,c.Value,toneBar);
            }
            int pitch=h>50?11:9, count=(w-17)/pitch;
            int lit=c.NoBar ? Math.Clamp((int)c.Fill,0,count) :
                ConsoleLayout.Segments(c.Fill,count);
            float start=x+(w-count*pitch)/2+1;
            for(int j=0;j<count;j++)
            {
                float pos=start+j*pitch;
                if (c.NoBar && j>=lit)
                {
                    Fill(pos+2,y+h-pitch/2-6,3,3,new Color("293f50"));
                    continue;
                }
                Fill(pos,y+h-pitch-4,pitch-2,pitch-2,j<lit?toneBar:new Color("1d3447"));
                if(j<lit) Fill(pos,y+h-pitch-4,pitch-2,2,new Color(1,1,1,.28f));
            }
            if (c.Fill2>=0)
            {
                Fill(x+8,y+h-4,w-16,2,new Color("213647"));
                Fill(x+8,y+h-4,(int)((w-16)*Math.Clamp(c.Fill2,0,1)),2,new Color("79bcff"));
            }
        }
    }

    private static List<Cell> BuildCells(Ship p, Simulation sim, Control screen)
    {
        var list = new List<Cell>(7);
        string T(string k) => screen.Tr(k);
        float hullF = p.HullMax > 0 ? p.HullHp / p.HullMax : 0;
        var hullCol = hullF < 0.25f ? Alert : hullF < 0.5f ? Amber : Aqua;
        list.Add(new Cell("pr_ui_hull", T("GAUGE_HULL"), $"{p.HullHp:0}/{p.HullMax:0}", hullF, hullCol,
            hullF < 0.25f ? T("GAUGE_CRITICAL") : "", hullF < 0.25f ? 2 : hullF < 0.5f ? 1 : 0));
        if (p.ShieldMax > 0)
        {
            bool down = p.Shield <= 0.5f;
            list.Add(new Cell("pr_ui_shield", T("GAUGE_SHIELD"), $"{p.Shield:0}/{p.ShieldMax:0}", p.Shield / p.ShieldMax, new Color("6eafff"), down ? T("GAUGE_DOWN") : "", down ? 1 : 0));
        }
        var s = p.CurrentStats;
        bool shortP = s.PowerDraw > s.PowerOutput + 0.01f && p.CapFeed <= 0;
        float use = s.PowerOutput > 0 ? s.PowerDraw / s.PowerOutput : 1;
        list.Add(new Cell("pr_ui_power", T("GAUGE_ENERGY"), $"{s.PowerDraw:0.#}/{s.PowerOutput:0.#}", Math.Min(use, 1f), shortP ? Alert : Amber,
            shortP ? T("GAUGE_SHORT") : "", shortP ? 2 : 0, p.HasCapacitor ? Capacitors.Fraction(p) : -1));
        if (p.AmmoMax > 0)
        {
            float af = (float)p.Ammo / p.AmmoMax;
            list.Add(new Cell("carry_ammo", T("GAUGE_AMMO"), $"{p.Ammo}/{p.AmmoMax}", af, new Color("dfdaff"),
                p.Ammo == 0 ? T("GAUGE_EMPTY") : af < 0.2f ? T("GAUGE_LOW") : "", p.Ammo == 0 ? 2 : af < 0.2f ? 1 : 0));
        }
        if (p.MissileMax > 0)
        {
            float mf = (float)p.Missiles / p.MissileMax;
            list.Add(new Cell("carry_missile", T("GAUGE_MISSILES"), $"{p.Missiles}/{p.MissileMax}", mf, Amber,
                p.Missiles == 0 ? T("GAUGE_EMPTY") : "", p.Missiles == 0 ? 1 : 0));
        }
        float cap = Heat.Cap(p.Design);
        float hf = cap > 0 ? p.Heat / cap : 0;
        if (p.Overheated || hf > 0.3f) // ısı yalnız önemliyken
            list.Add(new Cell("pr_ui_danger", T("GAUGE_HEAT"), $"%{hf * 100:0}", hf, p.Overheated ? Alert : Amber.Lerp(Alert, Mathf.Clamp((hf - 0.5f) * 2, 0, 1)),
                p.Overheated ? T("GAUGE_OVERHEAT") : "", p.Overheated ? 2 : hf > 0.75f ? 1 : 0));
        float kits = p.CargoOf(FieldRepair.Good);
        if (sim.Mech.RepairKitTimer > 0)
            list.Add(new Cell("pr_ui_repair", T("GAUGE_KITS"), T("GAUGE_REPAIRING"), 1-sim.Mech.RepairKitTimer/FieldRepair.Duration, Aqua));
        else if (kits > 0 || hullF < 0.5f)
            list.Add(new Cell("pr_ui_repair", T("GAUGE_KITS") + " [" + Keybinds.Label("repair_kit") + "]", $"{kits:0}", kits, Aqua, "", kits <= 0 && hullF < 0.5f ? 1 : 0, -1, true));
        return list;
    }
}
