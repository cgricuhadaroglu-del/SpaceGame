using System.Runtime.CompilerServices;
using Godot;
using Uzay.Game;
using Uzay.Sim.Data;

namespace SpaceNext;

public static partial class Hooks
{
    [UnsafeAccessor(UnsafeAccessorKind.Method,Name="BeginCarry")]
    static extern void BeginGroupCarry(EditorScreen e,List<PartPlacement> group,
        System.Numerics.Vector2 grab,bool move,bool repeat);

    sealed partial class DeckTools
    {
        bool CanBatch()=>!Active && Intro199(e)?.Visible!=true && !DrawButton199(e).ButtonPressed &&
                         Carry199(e).Count==0 && !Moving199(e) && Session.Data!=null;

        readonly WorkshopBatch.Turn turnGroup=new();

        void TransformGroup(int steps)
        {
            var selection=Selection200(e);
            var preview=turnGroup.Preview(selection,steps);
            var edit=WorkshopBatch.TryTurn(Hull,WorkshopParts(e),selection,preview,
                                           id=>Def199(e,id),Session.Data!.Build);
            if(edit!=null)
            {
                if(!edit.Selection.SequenceEqual(selection))ApplyGroup(edit);
                return;
            }
            // Keep the editor's pick-up fallback on collision. The exact checked
            // orientation and offsets become the ghost, including identical parts.
            var pivot=turnGroup.Pivot;
            BeginGroupCarry(e,selection.ToList(),pivot,true,false);
            foreach(var (item,p) in Carry199(e).Zip(preview))
            {
                item.Rot=p.Rot;
                item.Off=new System.Numerics.Vector2(p.X,p.Y)-pivot;
            }
            Update199(e);
            Status199(e).Text=TranslationServer.Translate("EDITOR_ROTATE_CARRY");
        }

        internal bool GroupKey(InputEvent ev)
        {
            if(ev is not InputEventKey {Pressed:true,Echo:false} key ||
               e.GetViewport().GuiGetFocusOwner() is LineEdit or TextEdit ||
               Intro199(e)?.Visible==true || key.MetaPressed)return false;
            if(PairKey(key) || ReviewKey(key))return true;
            if(!key.CtrlPressed && key.Keycode is Key.R or Key.Q or Key.E or Key.F &&
               CanBatch() && Selection200(e).Count>1)
            {
                if(!Left200(e)&&!Right200(e))TransformGroup(key.Keycode==Key.F?0:key.Keycode==Key.Q?-1:1);
                return true;
            }
            if(key.CtrlPressed && !key.AltPressed && key.Keycode==Key.J)
            {
                if(!Left200(e)&&!Right200(e))MatchParts(key.ShiftPressed);
                return true;
            }
            if(!key.AltPressed || key.CtrlPressed ||
               key.Keycode is not (Key.I or Key.J or Key.K or Key.L))return false;
            if(!Left200(e)&&!Right200(e))
                ShiftParts(key.Keycode==Key.J?-1:key.Keycode==Key.L?1:0,
                           key.Keycode==Key.I?-1:key.Keycode==Key.K?1:0,key.ShiftPressed);
            return true;
        }

        PartPlacement? Seed()
        {
            var selection=Selection200(e);
            if(selection.Count>0)return selection[0];
            int index=WorkshopHover(e);
            return (uint)index<WorkshopParts(e).Count ? WorkshopParts(e)[index] : null;
        }

        void MatchParts(bool category)
        {
            if(!CanBatch())return;
            if(Seed() is not {} seed){ Status199(e).Text=L("BATCH_SELECT");return; }
            var same=WorkshopBatch.Match(WorkshopParts(e),seed,category,id=>Def199(e,id));
            if(same.Count==0)return;
            var selection=Selection200(e);
            selection.Clear();
            selection.AddRange(same);
            Status199(e).Text=$"{same.Count} {L("YARD_PARTS")}   ·   "+(category?
                TranslationServer.Translate("CAT_"+Def199(e,seed.Part)!.Category.ToString().ToUpperInvariant()).ToString():
                PartNames.Name(seed.Part));
            Overlay200(e).QueueRedraw();
        }

        void ShiftParts(int dx,int dy,bool swap)
        {
            if(!CanBatch())return;
            if(Seed() is not {} seed){ Status199(e).Text=L("BATCH_SELECT");return; }
            var selection=Selection200(e);
            var parts=WorkshopParts(e);
            var edit=WorkshopBatch.TryMove(Hull,parts,selection.Count>0?selection:[seed],dx,dy,swap,
                                          id=>Def199(e,id),Session.Data!.Build);
            if(edit==null)
            {
                Status199(e).Text=L(swap?"BATCH_SWAPFAIL":"YARD_NOSPACE");
                return;
            }
            ApplyGroup(edit);
            Status199(e).Text=L(swap?"BATCH_SWAPPED":"BATCH_MOVED")+"   ·   Ctrl+Z";
        }

        void ApplyGroup(WorkshopBatch.Change edit)
        {
            var parts=WorkshopParts(e);
            var selection=Selection200(e);
            Remember199(e);
            parts.Clear();
            parts.AddRange(edit.Parts);
            selection.Clear();
            selection.AddRange(edit.Selection);
            Rebuild200(e);
        }

        internal void SelectionBar(HFlowContainer panel)
        {
            var bar=new HFlowContainer{Visible=false,SizeFlagsHorizontal=Control.SizeFlags.ExpandFill};
            bar.AddThemeConstantOverride("h_separation",4);
            bar.AddThemeConstantOverride("v_separation",3);
            bar.CustomMinimumSize=new(402,0);
            panel.AddChild(bar);
            var count=Caption(bar,"",14,yardInk);
            count.CustomMinimumSize=new(92,30);
            count.VerticalAlignment=VerticalAlignment.Center;
            Button Tool(string name,string tip,Action run, Color ink)
            {
                var b=Chip(bar,name,run);
                b.SizeFlagsHorizontal=Control.SizeFlags.ShrinkBegin;
                b.CustomMinimumSize=new(36,30);
                b.ClipText=false;
                b.TooltipText=tip;
                b.AddThemeFontSizeOverride("font_size",14);
                WorkshopButton(b,ink,7);
                return b;
            }
            Tool(L("BATCH_MATCH")+"  Ctrl+J",L("BATCH_MATCH")+"  Ctrl+J",()=>MatchParts(false),yardInk);
            Tool(L("BATCH_KIND"),L("BATCH_KIND")+"  Ctrl+Shift+J",()=>MatchParts(true),yardInk);
            Tool(L("PAIR_GROUP"),L("PAIR_HINT"),SelectPartners,blue);
            Tool(L("PAIR_INVERT"),L("PAIR_INVERT_TIP"),InvertSelection,blue);
            var swap=Tool(L("BATCH_SWAP"),L("BATCH_SWAPHINT")+"  Alt+Shift+I/J/K/L",()=>{},gold);
            swap.ToggleMode=true;
            var key=Caption(bar,"Alt",14,blue);
            key.CustomMinimumSize=new(28,30);
            key.VerticalAlignment=VerticalAlignment.Center;
            foreach(var (label,x,y) in new[]{("← J",-1,0),("↑ I",0,-1),("↓ K",0,1),("→ L",1,0)})
                Tool(label,L("BATCH_MOVE")+"  Alt+"+label[^1]+"\n"+L("BATCH_SWAPHINT")+"  Alt+Shift+"+label[^1],
                     ()=>ShiftParts(x,y,swap.ButtonPressed),blue);
            int last=-1;
            Overlay200(e).Draw+=()=>
            {
                int n=CanBatch()?Selection200(e).Count:0;
                if(n==last)return;
                last=n;
                bar.Visible=n>0;
                count.Text=$"{n} {L("YARD_PARTS")}";
                swap.Disabled=n!=1;
                if(n!=1)swap.SetPressedNoSignal(false);
            };
        }
    }
}
