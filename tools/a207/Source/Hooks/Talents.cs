using Godot;
using Uzay.Sim.World;
namespace SpaceNext;

public static partial class Hooks
{
    sealed partial class Logbook
    {
        int node,memberId=-1;
        Button? order;
        Label? timer;
        static readonly string[] emblems=["sensor","workshop","bridge","cargo","engine_small","suit"];

        void ShowOrder()
        {
            if(order==null||timer==null)return;
            var m=sim.Mech;
            order.Disabled=m.OrderCooldown>0||sim.PlayerShip is not {Destroyed:false,Disabled:false};
            timer.Text=(BridgeOrders.Active(m,m.CommandId)?L("T_ON")+$" {Math.Ceiling(m.OrderSeconds)}   ·   ":"")+
                (m.OrderCooldown>0?L("T_WAIT")+$" {Math.Ceiling(m.OrderCooldown)}":L("T_READY"));
        }
        void Talents()
        {
            var m=sim.Mech;
            bool crew=page==3;
            if(crew&&m.Roster.Count==0)
            {
                if(stamp!="empty"){Clear();Paragraph(L("T_NONE"));stamp="empty";}
                return;
            }
            CrewMember? member=crew?Roster.Member(sim,memberId)??m.Roster[0]:null;
            if(member!=null)memberId=member.Id;
            bool committed=!crew&&BridgeOrders.FleetCommitted(sim);
            var tree=member?.Skills??m.CommandSkills;
            int budget=SkillTree.Budget(sim,member),used=tree.Spent;
            string signature=$"T{page}/{member?.Id}/{m.Roster.Count}/{m.RosterSerial}/{budget}/{used}/{node}/{committed}";
            if(signature==stamp){ShowOrder();return;}
            stamp=signature;
            order=null;
            timer=null;
            Clear();
            string prefix=crew?"T_R":"T_C";
            string Name(int id)=>L(prefix+id);
            string Detail(int id)=>L(prefix+"D"+id);
            string Hint(int id,SkillTree.Access access)=>access switch
            {
                SkillTree.Access.Locked=>L("T_NEED")+" "+Name(SkillTree.Parent(id))+" ×"+(id%5>=3?2:1),
                SkillTree.Access.Exclusive=>L("T_ONLY")+" "+Name(tree.Chosen()),
                _=>L("T_"+access)
            };
            void Change(bool refund)
            {
                if(refund&&!crew&&node==13&&BridgeOrders.FleetCommitted(sim))return;
                if(tree.Allocate(node,budget,refund))Refresh();
            }
            var top=new HBoxContainer();
            root.AddChild(top);
            if(crew)
            {
                var selector=new OptionButton{SizeFlagsHorizontal=Control.SizeFlags.ExpandFill};
                top.AddChild(selector);
                foreach(var c in m.Roster)
                {
                    selector.AddItem(c.Name+"  ·  "+L("T_LV")+" "+c.Level+"   ("+(SkillTree.Budget(sim,c)-c.Skills.Spent)+")",c.Id);
                    if(c.Id==memberId)selector.Select(selector.ItemCount-1);
                }
                selector.ItemSelected+=index=>{memberId=selector.GetItemId((int)index);Refresh();};
            }
            else Caption(top,L("T_LV")+" "+Captain.Level(sim)+"   ·   "+L("T_CASES")+" "+sim.MainStory.Echo.Chapter,17,blue)
                .SizeFlagsHorizontal=Control.SizeFlags.ExpandFill;
            Caption(top,L("T_POOL")+$"   {budget-used} / {budget}    ",20,gold);
            var reset=Chip(top,L("T_RESET"),()=>{
                if(crew||!BridgeOrders.FleetCommitted(sim))tree.Clear();
                Refresh();
            });
            reset.Disabled=used==0||committed;
            if(committed)reset.TooltipText=L("T_LIMIT");
            Paragraph(L(crew?"T_RHELP":"T_CHELP"),blue,15);
            var branches=new HBoxContainer();
            branches.AddThemeConstantOverride("separation",12);
            root.AddChild(branches);
            for(int b=0;b<3;b++)
            {
                int start=b*5,branch=b+(crew?3:0);
                var color=b==0?mint:b==1?gold:blue;
                var col=new VBoxContainer{SizeFlagsHorizontal=Control.SizeFlags.ExpandFill};
                col.AddThemeConstantOverride("separation",0);
                branches.AddChild(col);
                var head=new HBoxContainer{Alignment=BoxContainer.AlignmentMode.Center};
                col.AddChild(head);
                head.AddChild(new TextureRect{Texture=GridTexture(emblems[branch]),CustomMinimumSize=new Vector2(35,35),
                    ExpandMode=TextureRect.ExpandModeEnum.IgnoreSize,StretchMode=TextureRect.StretchModeEnum.KeepAspectCentered});
                Caption(head,L("T_PATH"+branch),17,color).ClipText=false;
                void ShowNode(Node parent,int id)
                {
                    var status=tree.State(id,budget);
                    int rank=tree[id],limit=SkillTree.Limit(id);
                    string name=Name(id);
                    var button=Chip(parent,name+"\n"+(id%5>=3?"◆  ":"")+rank+" / "+limit,()=>{node=id;Refresh();});
                    button.TooltipText=name+"   ·   "+Detail(id)+"\n"+Hint(id,status);
                    button.AddThemeFontSizeOverride("font_size",15);
                    Accent(button,id==node,color);
                    if(id!=node)button.AddThemeColorOverride("font_color",rank>0?color:
                        status==SkillTree.Access.Ready?new Color("d9f2ff"):new Color("879eb6"));
                }
                ShowNode(col,start);
                for(int row=0;row<2;row++)
                {
                    col.AddChild(new TextureRect{Texture=GridTexture(row==0?"branch":"stems"),
                        ExpandMode=TextureRect.ExpandModeEnum.IgnoreSize,CustomMinimumSize=new Vector2(0,16),
                        StretchMode=TextureRect.StretchModeEnum.KeepAspectCentered,
                        Modulate=new Color(color,tree[start]>0?1f:.42f)});
                    var pair=new HBoxContainer();
                    col.AddChild(pair);
                    ShowNode(pair,start+1+2*row);
                    ShowNode(pair,start+2+2*row);
                }
            }
            var charge=tree.State(node,budget);
            var giveBack=tree.State(node,budget,true);
            Paragraph(Name(node)+"   ·   "+Detail(node),mint,18);
            Paragraph(committed&&node==13?L("T_LIMIT"):Hint(node,charge)+(giveBack==SkillTree.Access.Dependent?"   ·   "+L("T_Dependent"):""),gold,16);
            var actions=new HBoxContainer();
            root.AddChild(actions);
            Chip(actions,L("T_BUY"),()=>Change(false)).Disabled=charge!=SkillTree.Access.Ready;
            Chip(actions,L("T_REFUND"),()=>Change(true)).Disabled=giveBack!=SkillTree.Access.Ready||(committed&&node==13);
            if(!crew&&tree.Chosen() is 4 or 9 or 14)
            {
                var row=new HBoxContainer();
                root.AddChild(row);
                order=Chip(row,L("T_GO")+"  ·  "+Name(tree.Chosen()),()=>{BridgeOrders.Activate(sim);ShowOrder();});
                timer=Caption(row,"",16,blue);
                timer.ClipText=false;
                ShowOrder();
            }
        }
    }
}
