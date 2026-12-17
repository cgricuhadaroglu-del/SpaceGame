using System.Runtime.CompilerServices;
using Godot;
using Uzay.Game;
using Uzay.Sim.Data;
using Uzay.Sim.Ships;

namespace SpaceNext;

public static partial class Hooks
{
    [UnsafeAccessor(UnsafeAccessorKind.Method,Name="Available")]
    static extern int WorkshopAvailable(EditorScreen e,string id);

    static void WorkshopInspector(EditorScreen e,RichTextLabel hint,PanelContainer footer)
    {
        var box=new VBoxContainer{MouseFilter=Control.MouseFilterEnum.Ignore};
        footer.AddChild(box);
        var line=new HBoxContainer{MouseFilter=Control.MouseFilterEnum.Ignore};
        line.AddThemeConstantOverride("separation",10);
        box.AddChild(line);
        var icon=new TextureRect{ExpandMode=TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode=TextureRect.StretchModeEnum.KeepAspectCentered,CustomMinimumSize=new(37,37),
            MouseFilter=Control.MouseFilterEnum.Ignore};
        line.AddChild(icon);
        var name=Caption(line,"",17,yardInk);
        name.SizeFlagsHorizontal=Control.SizeFlags.ExpandFill;
        var dims=Caption(line,"",15,blue);
        var result=Caption(line,"",15);
        var scale=Caption(line,"",15,gold);
        foreach(var label in new[]{name,dims,result,scale})
        {
            label.ClipText=label==name;
            label.MouseFilter=Control.MouseFilterEnum.Ignore;
        }
        hint.Reparent(box,false);
        var overlay=Overlay200(e);
        var remaining=new Dictionary<string,int>();
        // Read the same live CarryItem as placement. No parallel collision or price rules.
        var handles=new Node2D();
        overlay.AddChild(handles);
        overlay.Draw+=handles.QueueRedraw;
        handles.Draw+=()=>
        {
            var hull=Hull199(e);
            if(hull==null)return;
            var held=Carry199(e);
            var parts=WorkshopParts(e);
            var zoom=Camera199(e).Zoom.X;
            scale.Text=$"{zoom:0.0}×";
            var cell=Cell200(e);
            PartDef? part=null;
            int rotation=0;
            string state="";
            var ink=blue;
            bool focus=false;
            if(held.Count>0)
            {
                var item=held[0];
                part=item.Def;
                rotation=item.Rot;
                cell=item.Pos;
                focus=held.Count==1;
                bool moving=Moving199(e);
                int ready=0;
                remaining.Clear();
                foreach(var candidate in held)
                {
                    if(candidate.Issue!=null)continue;
                    if(!moving)
                    {
                        var id=candidate.Def.Id;
                        if(!remaining.TryGetValue(id,out int left))left=WorkshopAvailable(e,id);
                        remaining[id]=left-1;
                        if(left<=0)continue;
                    }
                    ready++;
                }
                // A move is all-or-nothing. Pasting accepts a subset, so report
                // the number of eligible originals before optional mirrors.
                bool ok=ready==held.Count;
                bool partial=!moving && !ok && ready>0;
                ink=ok?yardInk:partial?gold:new Color("ff927e");
                state=L(ok||partial?"YARD_ON":"YARD_NOSPACE");
                if(partial)state+=$"  {ready}/{held.Count}";
                if(ok && focus && item.Grow is {Count:>0} grow)state+=$"  +{grow.Count} "+L("YARD_GROW");
            }
            else if(!DrawButton199(e).ButtonPressed && !DeckActive200(e) &&
                WorkshopHover(e) is int hit && hit>=0 && hit<parts.Count)
            {
                var item=parts[hit];
                part=Def199(e,item.Part);
                cell=new(item.X,item.Y);
                rotation=item.Rot;
                ink=gold;
                focus=true;
            }
            else if(e.GetViewport().GuiGetHoveredControl() is Button tile)
            {
                foreach(var entry in WorkshopTiles(e))
                    if(entry.Btn==tile){part=entry.Def;break;}
            }
            result.Text=state;
            result.Modulate=ink;
            icon.PivotOffset=icon.Size*.5f;
            icon.RotationDegrees=rotation;
            if(part!=null)
            {
                var (w,h)=PlacedPart.Footprint(part,rotation);
                name.Text=focus && held.Count==0? TranslationServer.Translate("CAT_"+part.Category.ToString().ToUpperInvariant()).ToString() :
                    held.Count>1?$"{held.Count} "+L("YARD_PARTS"):PartNames.Name(part.Id);
                // HoverLine shows catalogue size. Show the actual rotated footprint here.
                dims.Text=focus && held.Count==0?$"{w} × {h}    X {cell.X:0.#}    Y {cell.Y:0.#}    {rotation}°":held.Count>1?$"{rotation}°":$"{w} × {h}     {rotation}°     {part.Mass:0.#} t";
                icon.Texture=GridTexture(EditorModule198(part));
                if(focus)
                {
                    const float u=Units.PixelsPerUnit;
                    var point=new Vector2(cell.X-hull.Width*.5f,cell.Y-hull.Height*.5f)*u;
                    var span=new Vector2(w,h)*u*.5f;
                    float side=Mathf.Min(17/zoom,Mathf.Min(span.X,span.Y));
                    var extent=span+Vector2.One*(4/zoom-side*.5f);
                    for(int i=0;i<4;i++)
                    {
                        var corner=point+new Vector2(i is 0 or 3?-extent.X:extent.X,i<2?-extent.Y:extent.Y);
                        Mount197(handles,"pr_yard_grip",new Rect2(corner-Vector2.One*side*.5f,Vector2.One*side),i*Mathf.Pi*.5f,ink);
                    }
                }
            }
            else
            {
                name.Text=$"{parts.Count} "+L("YARD_PARTS");
                dims.Text=$"{hull.Width} × {hull.Height}";
                result.Text=$"X {Mathf.FloorToInt(cell.X)}    Y {Mathf.FloorToInt(cell.Y)}";
                icon.Texture=GridTexture("pr_ui_ship");
            }
        };
    }
}
