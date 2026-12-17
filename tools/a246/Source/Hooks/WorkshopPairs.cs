using Godot;
using Uzay.Game;
using Uzay.Sim.Data;
using Uzay.Sim.Ships;
using Uzay.Sim.World;

namespace SpaceNext;

public static partial class Hooks
{
    sealed partial class DeckTools
    {
        bool PairKey(InputEventKey key)
        {
            if(Left200(e)||Right200(e)||key.ShiftPressed)return false;
            if(!key.AltPressed && !key.CtrlPressed && key.Keycode==Key.F4)
            {
                InspectFlight();
                return true;
            }
            if(!key.CtrlPressed || !CanBatch())return false;
            if(key.AltPressed)
            {
                if(key.Keycode is not (Key.Up or Key.Down))return false;
                SpreadPairs(key.Keycode==Key.Up?1:-1);
                return true;
            }
            if(key.Keycode==Key.M){SelectPartners();return true;}
            if(key.Keycode==Key.I){InvertSelection();return true;}
            if(key.Keycode is not (Key.Enter or Key.KpEnter) || reviewPanel?.Visible!=true || reviewMode!=0)
                return false;
            // A changed selection must first be drawn in this exact preview.
            if(reviewed==Design && reflection?.Edit!=null && reflected.SequenceEqual(Targets()))
                CompletePairs();
            else Overlay200(e).QueueRedraw();
            return true;
        }

        void InvertSelection()
        {
            if(!CanBatch())return;
            var selection=Selection200(e);
            var current=selection.ToHashSet();
            selection.Clear();
            selection.AddRange(WorkshopParts(e).Where(p=>!current.Contains(p)));
            Status199(e).Text=$"{selection.Count} {L("YARD_PARTS")}";
            Overlay200(e).QueueRedraw();
        }

        int PairAxis()=>reviewPanel?.Visible==true && reviewMode==0 ? reflectionAxis :
            Sym200(e) is 1 or 2 or 3 ? Sym200(e) : reflectionAxis;

        void SelectPartners()
        {
            if(!CanBatch())return;
            if(Seed() is not {} seed){Status199(e).Text=L("BATCH_SELECT");return;}
            var selection=Selection200(e);
            reflectionAxis=PairAxis();
            var group=WorkshopBatch.Partners(Hull,WorkshopParts(e),selection.Count==0?[seed]:selection,reflectionAxis);
            if(group.Count==0)return;
            selection.Clear();
            selection.AddRange(group);
            OpenReview(0);
            Status199(e).Text=$"{group.Count} {L("YARD_PARTS")}  ·  {L("PAIR_HINT")}";
        }

        void SpreadPairs(int direction)
        {
            if(!CanBatch() || Left200(e) || Right200(e))return;
            if(Seed() is not {} seed){Status199(e).Text=L("BATCH_SELECT");return;}
            var selection=Selection200(e);
            reflectionAxis=PairAxis();
            var change=WorkshopBatch.TrySpread(Hull,WorkshopParts(e),selection.Count==0?[seed]:selection,
                reflectionAxis,direction,id=>Def199(e,id),Session.Data!.Build);
            if(change==null){Status199(e).Text=L("PAIR_STOP");return;}
            ApplyGroup(change);
            Status199(e).Text=L(direction==1?"PAIR_WIDER":"PAIR_CLOSER")+"   ·   Ctrl+Z";
        }

        static (string text,int lens) FlightNote(BuildResult build)
        {
            if(!build.IsValid || build.Design is not {} design)
                return (build.Issues.Count>0 ? TranslationServer.Translate(build.Issues[0].TextKey).ToString()
                    : L("REV_WAIT"),-1);
            var doors=Doors.For(design);
            int isolated=0;
            for(int i=0;i<design.Parts.Count;i++)
                if(doors.Room[i] && !doors.Accessible(design.Parts[i].CellCenter))isolated++;
            var supply=SupplyPlan(design);
            int blocked=supply.CutOff.Count;
            return ($"{L("POWER")} {design.Stats.PowerBalance:+0.#;-0.#;0}   ·   "+
                $"{L("REV_OFF")} {isolated}   ·   {L("PAIR_STARVE")} {blocked}",
                isolated>0?1:blocked>0?2:-1);
        }

        void InspectFlight()
        {
            if(!CanBatch()){Status199(e).Text=L("REV_WAIT");return;}
            var note=FlightNote(Build199(e));
            if(note.lens>=0)OpenReview(note.lens);
            Status199(e).Text=note.text;
        }

        void PairTools()
        {
            complete.TooltipText=L("REV_ADD_TIP")+"  Ctrl+Enter";
            // A single pop-up keeps the review row usable at narrow widths.
            var menu=new MenuButton {Text=L("PAIR_TOOLS"),FocusMode=Control.FocusModeEnum.None,
                CustomMinimumSize=new(0,29),TooltipText=L("PAIR_HINT")};
            complete.GetParent().AddChild(menu);
            WorkshopButton(menu,blue,6);
            menu.AddThemeFontSizeOverride("font_size",14);
            var list=menu.GetPopup();
            list.AddItem(L("PAIR_GROUP")+"    Ctrl+M",0);
            list.AddItem(L("PAIR_INVERT")+"    Ctrl+I",1);
            list.AddSeparator();
            list.AddItem(L("PAIR_WIDER")+"    Ctrl+Alt+↑",2);
            list.AddItem(L("PAIR_CLOSER")+"    Ctrl+Alt+↓",3);
            list.IdPressed+=id=>
            {
                if(id==0)SelectPartners();
                if(id==1)InvertSelection();
                if(id==2 || id==3)SpreadPairs(id==2?1:-1);
            };
            complete.VisibilityChanged+=()=>menu.Visible=complete.Visible;
            var fly=FlyButton199(e);
            var bar=fly.GetParent();
            var probe=Chip(bar,L("PAIR_CHECK")+"  F4",InspectFlight);
            bar.MoveChild(probe,fly.GetIndex());
            probe.CustomMinimumSize=new(0,28);
            probe.AddThemeFontSizeOverride("font_size",14);
            WorkshopButton(probe,blue,6);
            BuildResult? last=null;
            Overlay200(e).Draw+=()=>
            {
                probe.Disabled=!CanBatch();
                var build=Build199(e);
                if(build==null || ReferenceEquals(last,build))return;
                last=build;
                var info=FlightNote(build);
                var ink= !build.IsValid?coral:info.lens>=0?gold:mint;
                probe.AddThemeColorOverride("font_color",ink);
                probe.Text=L("PAIR_CHECK")+"  F4"+(info.lens>=0?"  → F"+(7+info.lens):"");
                probe.TooltipText=info.text+"\n"+L("PAIR_FLIGHT_HINT");
            };
        }
    }
}
