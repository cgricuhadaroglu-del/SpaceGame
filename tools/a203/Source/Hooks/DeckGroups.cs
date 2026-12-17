using Godot;
using Uzay.Game;
using Uzay.Sim.Data;
using Uzay.Sim.Ships;
using Uzay.Sim.World;
using System.Runtime.CompilerServices;
using CellPoint=System.Numerics.Vector2;

namespace SpaceNext;

public static partial class Hooks
{
    [UnsafeAccessor(UnsafeAccessorKind.Field,Name="_mirrorPick")]
    static extern ref OptionButton MirrorPicker200(EditorScreen editor);
    [UnsafeAccessor(UnsafeAccessorKind.Field,Name="_sel")]
    static extern ref List<PartPlacement> Selection200(EditorScreen editor);
    [UnsafeAccessor(UnsafeAccessorKind.Field,Name="_clip")]
    static extern ref List<PartPlacement> Clip200(EditorScreen editor);
    [UnsafeAccessor(UnsafeAccessorKind.Method,Name="Paste")]
    static extern void Paste200(EditorScreen editor);

    sealed partial class DeckTools
    {
        readonly HBoxContainer groups=new(),brushes=new();
        readonly OptionButton designs=new(){CustomMinimumSize=new(240,34),FitToLongestItem=false};
        readonly Blueprint[] fleet=GameCatalog.Parse<Blueprint[]>(File.ReadAllText(Path.Combine(gridRoot,"fleet.json")))
            .Select(b=>b with{NameKey=L(b.NameKey[5..])}).ToArray();
        readonly OptionButton slots=new(){CustomMinimumSize=new(278,34),FitToLongestItem=false};
        Button boxBrush=null!,lineBrush=null!,gradient=null!,skin200=null!;
        readonly ColorPickerButton endInk=new(){Color=new Color("4bceff"),EditAlpha=false,CustomMinimumSize=new(52,34)};
        CellPoint? boxStart;
        static string GroupPath(int slot)=>ProjectSettings.GlobalizePath($"user://groups/section{slot}.json");

        void ExtraTools(HFlowContainer row)
        {
            skin200=Chip(row,L("EXTERIOR"),()=>Overlay200(e).QueueRedraw(),135);
            skin200.ToggleMode=true;
            skin200.Toggled+=on=>Accent(skin200,on,mint);
            row.AddChild(brushes);
            boxBrush=Chip(brushes,L("WBOX"),()=>{},108);
            boxBrush.ToggleMode=true;
            boxBrush.TooltipText=L("WPANEL");
            lineBrush=Chip(brushes,L("STROKE"),()=>{},80);
            lineBrush.ToggleMode=true;
            boxBrush.Toggled+=on=>{if(on)lineBrush.ButtonPressed=false;Accent(boxBrush,on,mint);};
            lineBrush.Toggled+=on=>{if(on)boxBrush.ButtonPressed=false;Accent(lineBrush,on,mint);};
            gradient=Chip(brushes,L("GRADIENT"),()=>{},95);
            gradient.ToggleMode=true;
            gradient.Toggled+=on=>{
                if(on&&!boxBrush.ButtonPressed)lineBrush.ButtonPressed=true;
                Accent(gradient,on,mint);
                endInk.Visible=on;
            };
            endInk.TooltipText=L("ENDINK");
            endInk.Visible=false;
            brushes.AddChild(endInk);
            Chip(brushes,L("WROOM"),()=>PaintSelection(false),157);
            Chip(brushes,L("WCLEAR"),()=>PaintSelection(true),156);
            row.AddChild(groups);
            groups.AddChild(slots);
            Chip(groups,L("WSAVE"),SaveGroup,162);
            Chip(groups,L("WLOAD"),UseGroup,152);
            ListSlots(0);
            row.AddChild(designs);
            designs.AddItem(L("DESIGNS"));
            foreach(var b in fleet)designs.AddItem(b.NameKey);
            designs.ItemSelected+=i=>{
                if(i>0)
                {
                    Load(e,fleet[(int)i-1]);
                    if(Plan.Finish=="poyraz")CenterPilot();
                }
                designs.Select(0);
            };
        }
        void ExtraRefresh()
        {
            brushes.Visible=mode==2;
            skin200.Visible=mode is 0 or 2;
            groups.Visible=mode==4;
            if(mode!=2)boxStart=null;
            if(mode==4)ListSlots(Math.Max(0,slots.Selected));
            designs.Visible=mode==0;
        }
        List<PartPlacement> Read(int i)
        {
            try
            {
                var file=new FileInfo(GroupPath(i));
                if(!file.Exists||file.Length>512000)return [];
                var parts=GameCatalog.Parse<List<PartPlacement>>(File.ReadAllText(file.FullName));
                if(parts.Count>2048||parts.Any(p=>p==null||string.IsNullOrWhiteSpace(p.Part)||
                    !float.IsFinite(p.X)||!float.IsFinite(p.Y)||Math.Abs(p.X)>512||Math.Abs(p.Y)>512||
                    p.Rot is not (0 or 90 or 180 or 270)||Def199(e,p.Part)==null))return [];
                return parts;
            }
            catch(Exception err) when(err is IOException or UnauthorizedAccessException or DataException){return [];}
        }
        void ListSlots(int selected)
        {
            slots.Clear();
            for(int i=0;i<6;i++){
                var items=Read(i);
                string text=items.Count==0?L("EMPTY"):$"{items.Count} ×   "+PartNames.Name(items[0].Part);
                slots.AddItem($"{i+1}    /    "+text);
            }
            slots.Select(selected);
        }
        void SaveGroup()
        {
            var parts=Selection200(e);
            if(parts.Count==0){Status199(e).Text=L("WPICKSEL");return;}
            string file=GroupPath(slots.Selected);
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(file)!);
                File.WriteAllText(file+".tmp",GameCatalog.ToJson(parts));
                File.Move(file+".tmp",file,true);
                ListSlots(slots.Selected);
                Status199(e).Text=L("WSTORED")+"  "+parts.Count;
            }
            catch(Exception err) when(err is IOException or UnauthorizedAccessException){Status199(e).Text=L("WERR");}
        }
        void UseGroup()
        {
            var parts=Read(slots.Selected);
            if(parts.Count==0){Status199(e).Text=L("WERR");return;}
            Mode(0);
            Clip200(e)=parts;
            Paste200(e);
        }
        IEnumerable<(int,int)> Box(CellPoint a,CellPoint b)
        {
            if(lineBrush.ButtonPressed)
            {
                var p=Snap(a);
                var q=Snap(b);
                int n=(int)Math.Max(Math.Abs(q.X-p.X),Math.Abs(q.Y-p.Y));
                for(int j=0;j<=n;j++)
                {
                    var point=CellPoint.Lerp(p,q,j/(float)Math.Max(1,n));
                    int x=(int)MathF.Round(point.X),y=(int)MathF.Round(point.Y);
                    if(Hull.IsCell(x,y))yield return (x,y);
                }
                yield break;
            }
            int x0=Math.Max(0,(int)Math.Floor(Math.Min(a.X,b.X)));
            int y0=Math.Max(0,(int)Math.Floor(Math.Min(a.Y,b.Y)));
            for(int y=y0;y<Hull.Height&&y<=Math.Max(a.Y,b.Y);y++)
            for(int x=x0;x<Hull.Width&&x<=Math.Max(a.X,b.X);x++)
                if(Hull.IsCell(x,y))yield return (x,y);
        }
        void PaintSelection(bool clear)
        {
            if(Design is not {} d||Selection200(e).Count==0){Status199(e).Text=L("WPICKSEL");return;}
            var cells=d.Parts.Where(p=>Selection200(e).Any(q=>p.Def.Id==q.Part&&p.CX==q.X&&p.CY==q.Y))
                .SelectMany(p=>Logistics.CellsOf(p,Hull.Width,Hull.Height));
            PaintCells(cells,clear);
        }
        CellPoint Snap(CellPoint p)=>new(Math.Clamp(MathF.Floor(p.X),-1,Hull.Width),Math.Clamp(MathF.Floor(p.Y),-1,Hull.Height));
        Color Blend(int x,int y,CellPoint first,CellPoint lastPoint)
        {
            if(!gradient.ButtonPressed)return color.Color;
            var a=Snap(first);
            var axis=Snap(lastPoint)-a;
            float amount=CellPoint.Dot(new CellPoint(x,y)-a,axis)/Math.Max(1,axis.LengthSquared());
            return color.Color.Lerp(endInk.Color,Math.Clamp(amount,0,1));
        }
        void PaintCells(IEnumerable<(int,int)> cells,bool clear,CellPoint? first=null,CellPoint? tip=null)
        {
            var changed=new Dictionary<(int,int),Mark>();
            foreach(var (a,b) in cells)
            {
                int rgb=RGB200(first.HasValue&&tip.HasValue?Blend(a,b,first.Value,tip.Value):color.Color);
                foreach(var (x,y,mx,my) in Points(a,b))
                    if(Hull.IsCell(x,y))changed.TryAdd((x,y),Stamp(x,y,mx,my) with{Rgb=rgb});
            }
            if(changed.Count==0)return;
            var marks=Plan.Paint.Where(p=>p.Layer!=layer.Selected||!changed.ContainsKey((p.X,p.Y))).ToList();
            if(!clear)marks.AddRange(changed.Values);
            Single(Plan with{Paint=marks.ToArray()});
        }
    }
}
