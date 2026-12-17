using Godot;
using Uzay.Game;
using Uzay.Sim;
using Uzay.Sim.World;
using System.Runtime.CompilerServices;
namespace SpaceNext;

public static partial class Hooks
{
    static readonly ConditionalWeakTable<CaptainPanel,Logbook> books201=new();
    [UnsafeAccessor(UnsafeAccessorKind.Method,Name="Refresh")]
    static extern void Refresh201(CaptainPanel panel);
    public static bool CaptainMenu201(CaptainPanel panel,VBoxContainer root,Simulation? sim)
    {
        if(sim==null||root==null)return false;
        if(!books201.TryGetValue(panel,out var book))
        {
            book=new Logbook(panel,root);
            books201.Add(panel,book);
        }
        return book.Update(sim);
    }

    public static string? EchoLine201(QuestEntry e,string where)=>e.Kind is not ("echo" or "watch")?null:
        "◇  "+L(e.Id)+(e.Need==0?"":$"   {e.Done}/{e.Need} "+L("QSEC"))+"   "+where;

    sealed partial class Logbook
    {
        readonly CaptainPanel panel;
        readonly VBoxContainer root;
        readonly HBoxContainer tabs=new();
        readonly List<Button> sections=new();
        Label? scanStatus;
        Simulation sim=null!;
        int page;
        string stamp="";
        internal Logbook(CaptainPanel panel,VBoxContainer root)
        {
            this.panel=panel;
            this.root=root;
            var scroll=root.GetParent();
            var host=scroll.GetParent();
            host.AddChild(tabs);
            host.MoveChild(tabs,scroll.GetIndex());
            foreach(var key in new[]{"E_CAP","E_TITLE","T_TITLE","T_TEAM","LW_TAB"})
            {
                int index=sections.Count;
                sections.Add(Chip(tabs,L(key),()=>{page=index;node=0;Refresh();}));
            }
        }
        void Refresh()
        {
            stamp="";
            Refresh201(panel);
        }
        void Clear()
        {
            foreach(var child in root.GetChildren()){root.RemoveChild(child);child.QueueFree();}
        }
        internal bool Update(Simulation current)
        {
            if(sim!=current){sim=current;page=0;stamp="";}
            if(stamp=="")for(int i=0;i<sections.Count;i++)Accent(sections[i],i==page,mint);
            sections[4].Text = LastWatch.Phase(sim)==LastWatch.Stage.Offer ? "◆ "+L("LW_TAB") : L("LW_TAB");
            if(page==0)stamp="captain";
            if(page==0)return false;
            if(page==1)Journal();else if(page==4)WatchPage();else Talents();
            return true;
        }
        Label Paragraph(string text,Color? color=null,int size=17)
        {
            var b=Caption(root,text,size,color);
            b.AutowrapMode=TextServer.AutowrapMode.WordSmart;
            b.ClipText=false;
            b.SizeFlagsHorizontal=Control.SizeFlags.ExpandFill;
            return b;
        }
        void Journal()
        {
            var e=sim.MainStory.Echo;
            int n=e.Chapter;
            var ship=sim.PlayerShip;
            var hold=ship==null||n!=1||e.Node!=1?null:RoomCargo.For(ship);
            int alloy=(int)(hold?.Available("alloy")??0),electronics=(int)(hold?.Available("electronics")??0);
            bool here=e.Active&&EchoLog.Destination(sim)==sim.CurrentSystem.Id;
            int distance=here&&ship!=null?(int)System.Numerics.Vector2.Distance(ship.Position,EchoLog.Point(sim)):0;
            int act=EchoLog.Act(sim);
            bool pending=e.Pending;
            bool canWork=here&&ship is {Destroyed:false,Disabled:false}&&distance<=EchoLog.Radius&&EchoLog.Nearby(sim);
            string progress=here&&!e.Returning&&!pending?L("E_RANGE")+$"   {distance} / {EchoLog.Radius} m    ·    "+
                L(EchoLog.Key(e))+$"    {(int)e.Elapsed}/{EchoLog.Seconds(e)} "+L("QSEC"):"";
            var signature=$"{n}/{act}/{e.SystemId}/{e.Node}/{e.Extra}/{e.SeekExtra}/{e.Pinned}/{here}/{canWork}/{alloy}/{electronics}/{EchoLog.AtHome(sim)}/{e.Matched}/{e.Hint}/{e.Reply}/{e.Bands}/{e.Aligned}/{e.Interference}";
            if(signature==stamp)
            {
                if(scanStatus!=null)scanStatus.Text=progress;
                return;
            }
            stamp=signature;
            scanStatus=null;
            Clear();
            var header=new HBoxContainer();
            root.AddChild(header);
            header.AddChild(new TextureRect{Texture=GridTexture("echo"),CustomMinimumSize=new Vector2(52,52),
                ExpandMode=TextureRect.ExpandModeEnum.IgnoreSize,Modulate=gold});
            Caption(header,L("E_TITLE")+$"    {n} / {EchoLog.Cases.Length}",24,gold).SizeFlagsHorizontal=Control.SizeFlags.ExpandFill;
            if(n<EchoLog.Cases.Length)
            {
                int need=EchoLog.Cases[n].Act;
                if(act==0)Paragraph(L("E_OFF"),gold);
                else if(act<need)Paragraph(L("E_LOCK")+"  "+need,gold);
                else
                {
                    Paragraph(L("E_NAME"+n),mint,21);
                    Paragraph(L("E_STORY"+n));
                    if(!e.Active)Chip(root,L("E_ACCEPT"),()=>{EchoLog.Accept(sim);Refresh();});
                    else
                    {
                        if(n==4)Receiver(e);
                        var sys=sim.Galaxy[EchoLog.Destination(sim)];
                        var row=new HBoxContainer();
                        root.AddChild(row);
                        Chip(row,L("E_PIN"+(e.Pinned?1:0)),()=>{e.Pinned=!e.Pinned;Refresh();});
                        if(!pending)Chip(row,L("E_MARK")+"  ·  "+sys.Name,()=>{
                            if(here&&panel.GetParent() is Main main)Navigator(main)=EchoLog.Point(sim);
                            else Route.Set(sim,sys.Id);
                            e.Pinned=true;
                            Refresh();
                        });
                        if(!pending&&!e.Returning)Paragraph(L("E_INSTR"),blue,15);
                        for(int j=0;j<EchoLog.Cases[n].Times.Length&&!(n==4&&e.Returning);j++)
                        {
                            bool done=j<e.Node;
                            bool current=j==e.Node&&!pending;
                            Paragraph((done?"✓   ":current?"◆   ":"◇   ")+L($"E_{n}_{j}"),done?mint:current?gold:blue);
                        }
                        if(progress.Length>0)scanStatus=Paragraph(progress,canWork?mint:blue);
                        if(e.Comparing)
                        {
                            Paragraph(L("E_TAPE")+$"  02:13:{EchoLog.FirstStamp(e):00}",gold);
                            var options=new HBoxContainer();
                            root.AddChild(options);
                            for(int j=0;j<3;j++)
                            {
                                int pick=j;
                                Chip(options,$"02:13:{EchoLog.Stamp(e,pick):00}",()=>{EchoLog.Compare(e,pick);Refresh();});
                            }
                            Paragraph(L(e.Hint?"E_HINT":"E_FIVE"),blue);
                        }
                        if(n==2&&e.Matched)Paragraph(L(e.Hint?"E_MATCH":"E_FIRST"),mint);
                        if(e.Answering)
                        {
                            Paragraph(L("E_BROADCAST"),gold);
                            var options=new HBoxContainer();
                            root.AddChild(options);
                            foreach(bool voice in new[]{true,false})
                                Chip(options,L(voice?"E_VOICE":"E_QUIET"),()=>{EchoLog.Answer(e,voice);Refresh();});
                        }
                        if(n==3&&e.Reply>=0)Paragraph(L(e.Reply==1?"E_VOICE":"E_QUIET"),mint);
                        if(n==1&&e.Node==1)
                        {
                            var install=Chip(root,L("E_FIX")+"    "+Good200("alloy")+$" {alloy}/2    "+Good200("electronics")+$" {electronics}/1",
                                ()=>{EchoLog.Install(sim);Refresh();});
                            install.Disabled=!canWork||alloy<2||electronics<1;
                        }
                        if((e.Returning||e.SeekExtra)&&!e.Extra)
                            Chip(root,L(e.SeekExtra?"E_SKIP":"E_OPTIN"),
                                ()=>{EchoLog.ToggleExtra(e);Refresh();});
                        if(e.Extra)Paragraph("✓   "+L("E_EXTRA"+n),mint);
                        if(e.Returning)
                        {
                            Paragraph(L("E_HOME")+"   ·   "+WorldDecor.StationName(sys.Stations[0]),gold);
                            Paragraph(L("E_CHOICE"+n));
                            var pick=new HBoxContainer();
                            root.AddChild(pick);
                            foreach(bool archive in new[]{true,false})
                                Chip(pick,L(archive?"E_ARCHIVE":"E_CREW"),()=>{EchoLog.Resolve(sim,archive);Refresh();}).Disabled=!EchoLog.AtHome(sim);
                        }
                        if(n==4)Paragraph(L("E_PAST")+"    ·    "+L("E_R")+" +"+EchoLog.ArchiveBonus(e)+"    ·    "+L("E_M")+" +"+EchoLog.CrewBonus(e),blue);
                        Paragraph(L("E_REWARD")+$"   {EchoLog.Reward(e)} ¢   ·   "+L("E_POINT")+(e.Extra?"   ·   "+L("E_BONUS"):""),gold);
                    }
                }
            }
            if(n>0)Paragraph(L("E_RECORD"),blue,18);
            if(n>=4&&e.Reply>=0)Paragraph(L(e.Reply==1?"E_SPOKEN":"E_SILENT"),gold);
            for(int k=n-1;k>=0;k--)
                Paragraph(L("E_NAME"+k)+"   ·   "+L("E_"+e.Decisions[k]+k),mint,16);
        }
    }
}
