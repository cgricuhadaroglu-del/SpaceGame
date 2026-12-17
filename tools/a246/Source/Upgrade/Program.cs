using Mono.Cecil;
using Mono.Cecil.Cil;

// A previously linked runtime must not receive the same hooks twice.
using var mod=ModuleDefinition.ReadModule("ref/Uzay.dll");
using var next=ModuleDefinition.ReadModule("Hooks/bin/Release/net8.0/SpaceNext.dll");
MethodReference Hook(string name)=>mod.ImportReference(next.GetType("SpaceNext.Hooks").Methods.Single(m=>m.Name==name));
TypeDefinition Type(string name)=>mod.GetType("Uzay.Game."+name);
FieldDefinition Field(string type,string name)=>Type(type).Fields.Single(f=>f.Name==name);
MethodDefinition Method(string type,string name)=>Type(type).Methods.Single(m=>m.Name==name);
if (args.Contains("--linked"))
{
    var linked = mod.GetTypes().SelectMany(t => t.Methods).Where(m => m.HasBody)
        .SelectMany(m => m.Body.Instructions).Select(op => op.Operand).OfType<MethodReference>()
        .Where(m => m.DeclaringType.FullName == "SpaceNext.Hooks").Select(m => m.Name).ToHashSet();
    if (!linked.Contains("CaptainMenu201") || !linked.Contains("DrawDeck200") || !linked.Contains("Hatch196"))
        throw new InvalidDataException("Missing required game hooks");
    if ((string)Field("Main", "Version").Constant != "0.246") WriteRelease();
    return;
}
// Optional arguments are inlined. Retain the save's explicit WorldRev on load.
int bumped=0;
foreach(var m in Type("Main").Methods.Where(m=>m.HasBody))
foreach(var op in m.Body.Instructions)
    if(op.Operand is MethodReference {Name:"CreateWorld"} && op.Previous.OpCode==OpCodes.Ldc_I4_2)
    {
        op.Previous.OpCode=OpCodes.Ldc_I4_3;
        bumped++;
    }
if(bumped!=2)throw new InvalidDataException($"New game and tutorial WorldRev sites: {bumped}");
void Redirect(string name,string hook,params int[] args)
{
    var m=Method("ShipView",name);
    m.Body=new MethodBody(m);
    var il=m.Body.GetILProcessor();
    foreach(int i in args)il.Emit(OpCodes.Ldarg,m.Parameters[i]);
    il.Emit(OpCodes.Call,Hook(hook));
    il.Emit(OpCodes.Ret);
}
Redirect("DrawShapedArmor","Armor197",0,1,2,5);
Redirect("ShapeIcon","Panel197",0);

Redirect("MaterialIcon","Material197",0);
Redirect("DrawMaterialArmor","MaterialBox197",0,1,2,3);
var place=Method("EditorScreen","TryPlace");
var pi=place.Body.GetILProcessor();
var success=place.Body.Instructions.Last(i=>i.OpCode==OpCodes.Ldc_I4_1);
if(success.Next.OpCode!=OpCodes.Ret) throw new InvalidDataException();
pi.InsertBefore(success,Instruction.Create(OpCodes.Ldarg_0));
pi.InsertBefore(success,Instruction.Create(OpCodes.Ldfld,Field("EditorScreen","_status")));
pi.InsertBefore(success,Instruction.Create(OpCodes.Call,Hook("ClearStatus197")));

var tile=Method("EditorSkin","StyleTile");
tile.Body=new MethodBody(tile);
var tileIL=tile.Body.GetILProcessor();
tileIL.Emit(OpCodes.Ldarg_0);
tileIL.Emit(OpCodes.Ldarg_1);
tileIL.Emit(OpCodes.Call,Hook("Tile197"));
tileIL.Emit(OpCodes.Ret);

var title=Method("TitleScreen","_Ready");
var ti=title.Body.GetILProcessor();
var ret=title.Body.Instructions.Last();
ti.InsertBefore(ret,Instruction.Create(OpCodes.Ldarg_0));
ti.InsertBefore(ret,Instruction.Create(OpCodes.Ldfld,Field("TitleScreen","_root")));
ti.InsertBefore(ret,Instruction.Create(OpCodes.Call,Hook("Menu197")));
var process=Method("TitleScreen","_Process");
process.Body=new MethodBody(process);
process.Body.GetILProcessor().Emit(OpCodes.Ret);

var update=Method("EditorScreen","UpdateCarry");
var ui=update.Body.GetILProcessor();
var call=update.Body.Instructions.First(i=>i.Operand==Method("EditorScreen","Validate"));
var item=(VariableDefinition)call.Previous.Previous.Operand;
if(item.VariableType.Name!="CarryItem") throw new InvalidDataException();
void Add(Instruction i)=>ui.InsertBefore(call,i);
Add(Instruction.Create(OpCodes.Ldarg_0));
Add(Instruction.Create(OpCodes.Ldfld,Field("EditorScreen","_hull")));
Add(Instruction.Create(OpCodes.Ldloc,item));
Add(Instruction.Create(OpCodes.Ldfld,Field("CarryItem","Def")));
Add(Instruction.Create(OpCodes.Ldloc_0));
foreach(string name in new[]{"Pos","Rot"}){
    Add(Instruction.Create(OpCodes.Ldloc,item));
    Add(Instruction.Create(OpCodes.Ldflda,Field("CarryItem",name)));
}
Add(Instruction.Create(OpCodes.Call,Hook("Align197")));
var validate=Method("EditorScreen","Validate");
var vi=validate.Body.GetILProcessor();
var after=validate.Body.Instructions.Single(i=>i.Operand==Field("EditorScreen","_grid")).Next;
vi.InsertBefore(after,Instruction.Create(OpCodes.Ldarg_1));
vi.InsertBefore(after,Instruction.Create(OpCodes.Ldfld,Field("CarryItem","Def")));
vi.InsertBefore(after,Instruction.Create(OpCodes.Call,Hook("Grid197")));
// Keep palette and carried item on the same IDs and bounds as the ship.
var overlay=Method("EditorOverlay","_Draw");
foreach(var m in new[]{overlay, Method("EditorScreen","FillPartList")})
{
    var art=m.Body.Instructions.Single(i=>i.Operand is MethodReference r && r.Name=="get_Art" && r.DeclaringType.Name=="PartDef");
    foreach(var check in m.Body.Instructions.Where(i=>i.Operand is MethodReference r &&
        r.DeclaringType.Name=="Logistics" && r.Name is "IsQuarters" or "IsCorridor"))
    {
        // The grid includes actual icons for these previously untextured modules.
        if(check.Next.OpCode!=OpCodes.Brtrue || check.Next.Operand is not Instruction skip ||
           skip.OpCode!=OpCodes.Ldnull) throw new InvalidDataException("Unexpected icon path");
        check.Next.OpCode=OpCodes.Pop;
        check.Next.Operand=null;
    }
    art.OpCode=OpCodes.Call;
    art.Operand=Hook("EditorModule198");
}
var rect=overlay.Body.Instructions.Single(i=>i.Offset==0x1343);
if(rect.Operand is not MethodReference {Name:"Grow"} || rect.Previous.Operand is not 4f)
    throw new InvalidDataException("Unexpected editor preview bounds");
rect.Previous.Operand=0f;

// Extend the existing opt-in editor self-test with a successful edit round trip.
var test=Method("EditorScreen","SelfTest");
var log=test.Body.Instructions.Single(i=>i.Operand as string=="undo erase").Next;
var anchor=log.Next;
var ilTest=test.Body.GetILProcessor();
foreach(string action in new[]{"Redo","Undo"})
{
    ilTest.InsertBefore(anchor,Instruction.Create(OpCodes.Ldarg_0));
    ilTest.InsertBefore(anchor,Instruction.Create(OpCodes.Call,Method("EditorScreen",action)));
    ilTest.InsertBefore(anchor,Instruction.Create(OpCodes.Ldloc_0));
    ilTest.InsertBefore(anchor,Instruction.Create(OpCodes.Ldstr,action+" erase A246"));
    ilTest.InsertBefore(anchor,Instruction.Create(OpCodes.Callvirt,(MethodReference)log.Operand));
}
var refresh=Method("CrewPanel","Refresh");
refresh.Body=new MethodBody(refresh);
var ri=refresh.Body.GetILProcessor();
foreach(string name in new[]{"_rows","_summary"}){
    ri.Emit(OpCodes.Ldarg_0);
    ri.Emit(OpCodes.Ldfld,Field("CrewPanel",name));
}
ri.Emit(OpCodes.Ldarg_1);
ri.Emit(OpCodes.Call,Hook("Watch199"));
ri.Emit(OpCodes.Ret);
var box=Method("UiTheme","Box");
var round=box.Body.Instructions.Single(i=>i.Operand is MethodReference r && r.Name=="SetCornerRadiusAll");
round.Previous.OpCode=OpCodes.Ldc_I4_1;
round.Previous.Operand=null;
var open=Method("GalaxyMap","Open");
var mapIL=open.Body.GetILProcessor();
var mapEnd=open.Body.Instructions.Last();
mapEnd.OpCode=OpCodes.Ldarg_0;
mapIL.Emit(OpCodes.Ldarg_0);
mapIL.Emit(OpCodes.Ldfld,Field("GalaxyMap","_canvas"));
mapIL.Emit(OpCodes.Ldarg_1);
mapIL.Emit(OpCodes.Call,Hook("Chart199"));
mapIL.Emit(OpCodes.Ret);
var oi=overlay.Body.GetILProcessor();
var worldBox=overlay.Body.Instructions.Single(i=>i.Offset==0x11f8);
if(worldBox.Operand is not MethodReference{Name:"WorldRect"})throw new InvalidDataException();
var atItem=worldBox.Next.Next;
var carryVar=(VariableDefinition)atItem.Operand;
oi.InsertBefore(atItem,Instruction.Create(OpCodes.Ldarg_0));
oi.InsertBefore(atItem,Instruction.Create(OpCodes.Ldloc,(VariableDefinition)worldBox.Next.Operand));
foreach(string f in new[]{"Def","Rot"}){
    oi.InsertBefore(atItem,Instruction.Create(OpCodes.Ldloc,carryVar));
    oi.InsertBefore(atItem,Instruction.Create(OpCodes.Ldfld,Field("CarryItem",f)));
}
oi.InsertBefore(atItem,Instruction.Create(OpCodes.Call,Hook("Plume199")));
var report=overlay.Body.Instructions.Single(i=>i.Operand is MethodReference r && r.DeclaringType.Name=="Interior" && r.Name=="For");
report.Operand=Hook("Feed199");
var finish=(Instruction)report.Previous.Previous.Operand;
oi.InsertBefore(finish,Instruction.Create(OpCodes.Ldarg_0));
oi.InsertBefore(finish,Instruction.Create(OpCodes.Ldloc,(VariableDefinition)report.Previous.Operand));
oi.InsertBefore(finish,Instruction.Create(OpCodes.Ldarg_0));
oi.InsertBefore(finish,Instruction.Create(OpCodes.Ldfld,Field("EditorOverlay","Editor")));
oi.InsertBefore(finish,Instruction.Create(OpCodes.Call,Method("EditorScreen","get_Hover")));
oi.InsertBefore(finish,Instruction.Create(OpCodes.Call,Hook("FeedBadges199")));
void EditorEnd(string method,string hook,params string[] fields)
{
    var m=Method("EditorScreen",method);
    var p=m.Body.GetILProcessor();
    var end=m.Body.Instructions.Last();
    foreach(var f in fields){
        p.InsertBefore(end,Instruction.Create(OpCodes.Ldarg_0));
        p.InsertBefore(end,Instruction.Create(OpCodes.Ldfld,Field("EditorScreen",f)));
    }
    p.InsertBefore(end,Instruction.Create(OpCodes.Call,Hook(hook)));
}
EditorEnd("BuildToolbar","Yard199","_undoBtn","_crewBtn");
EditorEnd("UpdateUndoButtons","History199","_undoBtn","_redoBtn","_history");
var toolbar=Method("EditorScreen","BuildToolbar");
var tail=toolbar.Body.Instructions.Last();
var toolIL=toolbar.Body.GetILProcessor();
toolIL.InsertBefore(tail,Instruction.Create(OpCodes.Ldarg_0));
toolIL.InsertBefore(tail,Instruction.Create(OpCodes.Ldarg_0));
toolIL.InsertBefore(tail,Instruction.Create(OpCodes.Ldfld,Field("EditorScreen","_undoBtn")));
toolIL.InsertBefore(tail,Instruction.Create(OpCodes.Call,Hook("PlanTools199")));
var picked=Method("EditorScreen","PickPart");
var pickedIL=picked.Body.GetILProcessor();
var pickedEnd=picked.Body.Instructions.Last();
pickedIL.InsertBefore(pickedEnd,Instruction.Create(OpCodes.Ldarg_0));
pickedIL.InsertBefore(pickedEnd,Instruction.Create(OpCodes.Call,Hook("PlanPick199")));
// Allow islands only during drafting. ShipBuilder still checks the final layout.
var paint=Method("EditorScreen","PaintShaped");
var connected=paint.Body.Instructions.Last(i=>i.Operand is MethodReference r && r.Name=="Connected");
paint.Body.GetILProcessor().InsertBefore(connected,Instruction.Create(OpCodes.Ldarg_0));
connected.Operand=Hook("Editable199");
foreach(string name in new[]{"FlyTest","TestFight","Save","Export"}){
    var m=Method("EditorScreen",name);
    var il=m.Body.GetILProcessor();
    var entry=m.Body.Instructions.First();
    il.InsertBefore(entry,Instruction.Create(OpCodes.Ldarg_0));
    il.InsertBefore(entry,Instruction.Create(OpCodes.Call,Hook("Launch199")));
    il.InsertBefore(entry,Instruction.Create(OpCodes.Brtrue,entry));
    if(name=="Export") {
        var done=new MethodReference("get_CompletedTask",m.ReturnType,m.ReturnType){HasThis=false};
        il.InsertBefore(entry,Instruction.Create(OpCodes.Call,done));
    }
    il.InsertBefore(entry,Instruction.Create(OpCodes.Ret));
}
var mirrors=overlay.Body.Instructions.Single(i=>i.Operand is MethodReference r && r.Name=="Mirrors");
oi.InsertBefore(mirrors,Instruction.Create(OpCodes.Ldarg_0));
mirrors.Operand=Hook("Mirror199");
var startDraw=overlay.Body.Instructions.First();
oi.InsertBefore(startDraw,Instruction.Create(OpCodes.Ldarg_0));
oi.InsertBefore(startDraw,Instruction.Create(OpCodes.Call,Hook("Blueprint199")));
var keys=Method("EditorScreen","_UnhandledInput");
var keyIL=keys.Body.GetILProcessor();
var firstKey=keys.Body.Instructions.First();
keyIL.InsertBefore(firstKey,Instruction.Create(OpCodes.Ldarg_0));
keyIL.InsertBefore(firstKey,Instruction.Create(OpCodes.Ldarg_1));
keyIL.InsertBefore(firstKey,Instruction.Create(OpCodes.Call,Hook("PlanCancel199")));
var ready=Method("EditorScreen","_Ready");
var readyIL=ready.Body.GetILProcessor();
var readyEnd=ready.Body.Instructions.Last();
readyEnd.OpCode=OpCodes.Ldarg_0;
readyIL.Emit(OpCodes.Ldarg_0);
readyIL.Emit(OpCodes.Ldfld,Field("EditorScreen","_undoBtn"));
readyIL.Emit(OpCodes.Call,Hook("Workspace199"));
readyIL.Emit(OpCodes.Ret);
var career=Method("EditorScreen","SetupCareer");
var sandbox=career.Body.Instructions.Single(i=>i.Operand is FieldReference f&&f.Name=="Sandbox");
career.Body.GetILProcessor().InsertAfter(sandbox,Instruction.Create(OpCodes.Call,Hook("Free199")));
EditorEnd("UpdatePanel","StudioButton199","_flyBtn");
foreach(var (method,hook) in new[]{("FlyTest","TryStudio199"),("Back","BackStudio199")})
{
    var m=Method("EditorScreen",method);
    var il=m.Body.GetILProcessor();
    var entry=m.Body.Instructions.First();
    il.InsertBefore(entry,Instruction.Create(OpCodes.Ldarg_0));
    il.InsertBefore(entry,Instruction.Create(OpCodes.Call,Hook(hook)));
    il.InsertBefore(entry,Instruction.Create(OpCodes.Brfalse,entry));
    il.InsertBefore(entry,Instruction.Create(OpCodes.Ret));
}
foreach(string name in new[]{"NewWorld","LoadSlot"})
{
    var m=Method("Main",name);
    m.Body.GetILProcessor().InsertBefore(m.Body.Instructions.First(),Instruction.Create(OpCodes.Call,Hook("ResetStudio199")));
}
var mainReady=Method("Main","_Ready");
var mi=mainReady.Body.GetILProcessor();
var lastReady=mainReady.Body.Instructions.Last();
lastReady.OpCode=OpCodes.Ldarg_0;
mi.Emit(OpCodes.Call,Hook("CheckStudio199"));
mi.Emit(OpCodes.Ret);
// Preserve deck data on load, snapshot, rebase, and JSON export.
var current=Method("EditorScreen","CurrentBlueprint");
var currentIL=current.Body.GetILProcessor();
var currentRet=current.Body.Instructions.Last();
currentRet.OpCode=OpCodes.Ldarg_0;
currentIL.Emit(OpCodes.Call,Hook("SaveDeck200"));
currentIL.Emit(OpCodes.Ret);
var loadDeck=Method("EditorScreen","LoadBlueprint");
var loadIL=loadDeck.Body.GetILProcessor();
var afterHull=loadDeck.Body.Instructions.Single(i=>i.OpCode==OpCodes.Stfld && i.Operand is FieldReference f && f.Name=="_hull").Next;
loadIL.InsertBefore(afterHull,Instruction.Create(OpCodes.Ldarg_0));
loadIL.InsertBefore(afterHull,Instruction.Create(OpCodes.Ldarg_1));
loadIL.InsertBefore(afterHull,Instruction.Create(OpCodes.Call,Hook("LoadDeck200")));
var shapeIL=paint.Body.GetILProcessor();
var saveHull=paint.Body.Instructions.Single(i=>i.OpCode==OpCodes.Stfld && i.Operand is FieldReference f && f.Name=="_hull");
// The IL already has [this, newHull] at this point. Keep this instruction as the branch target.
var storeField=(FieldReference)saveHull.Operand;
saveHull.OpCode=OpCodes.Ldarg_0;
saveHull.Operand=null;
var nextShift=saveHull.Next;
foreach(string coord in new[]{"set_X","set_Y"}){
    var shift=paint.Body.Instructions.Single(i=>i.Operand is MethodReference r&&r.Name==coord).Previous.Previous.Previous;
    shapeIL.InsertBefore(nextShift,Instruction.Create(OpCodes.Ldloc,(VariableDefinition)shift.Operand));
}
shapeIL.InsertBefore(nextShift,Instruction.Create(OpCodes.Call,Hook("Slide200")));
shapeIL.InsertBefore(nextShift,Instruction.Create(OpCodes.Stfld,storeField));
var lastOverlay=overlay.Body.Instructions.Last();
lastOverlay.OpCode=OpCodes.Ldarg_0;
oi.Emit(OpCodes.Call,Hook("DrawDeck200"));
oi.Emit(OpCodes.Ret);
foreach(var (name,hook) in new[]{("_UnhandledInput","DeckInput200"),("PollMouse","DeckActive200")})
{
    var m=Method("EditorScreen",name);
    var il=m.Body.GetILProcessor();
    var entry=m.Body.Instructions.First();
    il.InsertBefore(entry,Instruction.Create(OpCodes.Ldarg_0));
    if(name=="_UnhandledInput")il.InsertBefore(entry,Instruction.Create(OpCodes.Ldarg_1));
    il.InsertBefore(entry,Instruction.Create(OpCodes.Call,Hook(hook)));
    il.InsertBefore(entry,Instruction.Create(OpCodes.Brfalse,entry));
    il.InsertBefore(entry,Instruction.Create(OpCodes.Ret));
}
// Preserve the built-in captain page and the normal quest formatting.
var captain=Method("CaptainPanel","Refresh");
var capIl=captain.Body.GetILProcessor();
var capFirst=captain.Body.Instructions.First();
capIl.InsertBefore(capFirst,Instruction.Create(OpCodes.Ldarg_0));
foreach(string fieldName in new[]{"_root","_sim"})
{
    capIl.InsertBefore(capFirst,Instruction.Create(OpCodes.Ldarg_0));
    capIl.InsertBefore(capFirst,Instruction.Create(OpCodes.Ldfld,Field("CaptainPanel",fieldName)));
}
capIl.InsertBefore(capFirst,Instruction.Create(OpCodes.Call,Hook("CaptainMenu201")));
capIl.InsertBefore(capFirst,Instruction.Create(OpCodes.Brfalse,capFirst));
capIl.InsertBefore(capFirst,Instruction.Create(OpCodes.Ret));
var quest=Method("QuestTracker","Base");
var qIl=quest.Body.GetILProcessor();
var qFirst=quest.Body.Instructions.First();
var qPop=Instruction.Create(OpCodes.Pop);
qIl.InsertBefore(qFirst,Instruction.Create(OpCodes.Ldarg_1));
qIl.InsertBefore(qFirst,Instruction.Create(OpCodes.Ldarg_2));
qIl.InsertBefore(qFirst,Instruction.Create(OpCodes.Call,Hook("EchoLine201")));
qIl.InsertBefore(qFirst,Instruction.Create(OpCodes.Dup));
qIl.InsertBefore(qFirst,Instruction.Create(OpCodes.Brfalse,qPop));
qIl.InsertBefore(qFirst,Instruction.Create(OpCodes.Ret));
qIl.InsertBefore(qFirst,qPop);
WriteRelease();

void WriteRelease()
{
    LinkJump();
    LinkMap();
    LinkStarName();
    LinkMining();
    LinkCombat();
    LinkDeckClock();
    LinkRadar216();
    LinkConsole216();
    var shutdown = Method("AudioDirector","_ExitTree");
    if (!shutdown.Body.Instructions.Any(op => op.Operand is MethodReference method &&
        method.DeclaringType.FullName=="SpaceNext.Hooks" && method.Name=="ReleaseVoices"))
    {
        var exit = shutdown.Body.GetILProcessor();
        var start = shutdown.Body.Instructions.First();
        exit.InsertBefore(start, Instruction.Create(OpCodes.Ldarg_0));
        exit.InsertBefore(start, Instruction.Create(OpCodes.Call, Hook("ReleaseVoices")));
    }
    // The menu and feedback text contain the inlined C# version constant.
    var original = (string)Field("Main", "Version").Constant;
    const string current = "0.246";
    if (string.IsNullOrWhiteSpace(original)) throw new InvalidDataException("Missing game version");
    Field("Main", "Version").Constant = current;
    foreach (var type in mod.GetTypes())
    foreach (var method in type.Methods.Where(m => m.HasBody))
    foreach (var op in method.Body.Instructions)
        if (op.OpCode == OpCodes.Ldstr && op.Operand is string text && text.Contains(original))
            op.Operand = text.Replace(original, current);
    mod.Write(args[0]);
}

// DrawDoorLeaves and its previous-frame timestamp share the t local.
// Feed both from the same interpolated simulation clock as the crew.
void LinkDeckClock()
{
    var ops = Method("ShipView","DrawInteriorLive").Body.Instructions;
    // This runtime already uses the shared clock. Accept only the known patched instruction pattern.
    if (ops.Any(op => op.OpCode == OpCodes.Ldsfld && op.Operand is FieldReference {Name:"SimTime"} &&
            op.Next.OpCode == OpCodes.Nop && op.Next.Next.OpCode == OpCodes.Nop &&
            op.Next.Next.Next.OpCode == OpCodes.Nop && op.Next.Next.Next.Next.OpCode == OpCodes.Nop &&
            op.Next.Next.Next.Next.Next.OpCode == OpCodes.Stloc_1) &&
        ops.Any(op => op.Operand is MethodReference {Name:"DrawDoorLeaves"} && op.Previous.OpCode == OpCodes.Ldloc_1))
        return;
    var read = ops.Single(op => op.OpCode == OpCodes.Call &&
        op.Operand is MethodReference {DeclaringType.FullName:"Godot.Time", Name:"GetTicksMsec"});
    var scale = read.Next.Next.Next;
    if (read.Next.OpCode != OpCodes.Conv_R_Un || read.Next.Next.OpCode != OpCodes.Conv_R4 ||
        scale.OpCode != OpCodes.Ldc_R4 || (float)scale.Operand != .001f ||
        scale.Next.OpCode != OpCodes.Mul || scale.Next.Next.OpCode != OpCodes.Stloc_1 ||
        !ops.Any(op => op.Operand is MethodReference {Name:"DrawDoorLeaves"} &&
            op.Previous.OpCode == OpCodes.Ldloc_1))
        throw new InvalidDataException("Unknown interior animation clock");
    read.OpCode = OpCodes.Ldsfld;
    read.Operand = Field("ShipView","SimTime");
    for (var op = read.Next; op != scale.Next.Next; op = op.Next)
    {
        op.OpCode = OpCodes.Nop;
        op.Operand = null;
    }
}

// Keep the original state and input methods. All map artwork and line
// primitives are submitted by the same grid layer as the local chart.
void LinkMap()
{
    var galaxy=Type("GalaxyMap");
    if(galaxy.Methods.Where(m=>m.HasBody).SelectMany(m=>m.Body.Instructions)
        .Any(op=>op.Operand is MethodReference {Name:"NavSky"}))return;
    void PassCanvas(string name,string destination)
    {
        var method=Method("GalaxyMap",name);
        method.Body=new MethodBody(method);
        var il=method.Body.GetILProcessor();
        il.Emit(OpCodes.Ldarg_0);
        il.Emit(OpCodes.Ldfld,Field("GalaxyMap","_canvas"));
        foreach(var p in method.Parameters)il.Emit(OpCodes.Ldarg,p);
        il.Emit(OpCodes.Call,Hook(destination));
        il.Emit(OpCodes.Ret);
    }
    PassCanvas("DrawSky","NavSky");
    PassCanvas("DrawStarShape","NavStar");
    foreach(var name in new[]{"DrawMap","DrawTrait"})
    foreach(var op in Method("GalaxyMap",name).Body.Instructions)
    {
        if(op.Operand is not MethodReference r)continue;
        var hook=(r.DeclaringType.Name,r.Name) switch
        {
            ("Glow","Disc")=>"NavHalo",
            ("CanvasItem","DrawArc")=>"NavRing",
            ("CanvasItem","DrawCircle")=>"NavDot",
            ("CanvasItem","DrawLine")=>"NavLine",
            ("CanvasItem","DrawPolyline")=>"NavPath",
            ("CanvasItem","DrawDashedLine")=>"NavDashes",
            ("CanvasItem","DrawColoredPolygon")=>"NavBadge",
            ("CanvasItem","DrawRect")=>r.Parameters.Count==5?"NavBoxAA":"NavBox",
            _=>null
        };
        if(hook==null)continue;
        var dest=Hook(hook);
        if(r.Parameters.Count+(r.HasThis?1:0)!=dest.Parameters.Count)throw new InvalidDataException(r.FullName);
        op.OpCode=OpCodes.Call;
        op.Operand=dest;
    }
}

// Keep CombatFx projectile drawing and its muzzle smoke. The new layer takes
// ownership of the remaining events after Simulation.Update, before drawing.
void LinkCombat()
{
    var sync = Method("CombatFx","Sync");
    if (sync.Body.Instructions.Any(op => op.Operand is MethodReference {Name:"BattleFrame"})) return;
    var il = sync.Body.GetILProcessor();
    var first = sync.Body.Instructions[0];
    il.InsertBefore(first,Instruction.Create(OpCodes.Ldarg_0));
    il.InsertBefore(first,Instruction.Create(OpCodes.Ldarg_1));
    il.InsertBefore(first,Instruction.Create(OpCodes.Call,Hook("BattleFrame")));

    var spawn = Method("CombatFx","Spawn");
    il = spawn.Body.GetILProcessor();
    first = spawn.Body.Instructions[0];
    il.InsertBefore(first,Instruction.Create(OpCodes.Ldarg_1));
    il.InsertBefore(first,Instruction.Create(OpCodes.Call,Hook("UseMuzzle")));
    il.InsertBefore(first,Instruction.Create(OpCodes.Brtrue,first));
    il.InsertBefore(first,Instruction.Create(OpCodes.Ret));

    // Only replace the duplicate particle passes in UpdateGfx. The existing
    // camera, salvage, local lights, audio and standalone VFX demo stay intact.
    var gfx = Method("Main","UpdateGfx");
    il = gfx.Body.GetILProcessor();
    int replaced=0;
    foreach(var op in gfx.Body.Instructions.ToArray())
    {
        if (op.Operand is not MethodReference f || f.DeclaringType.Name!="GpuFx" ||
            f.Name is not ("Explosion" or "PartBlast" or "Impact")) continue;
        if (!f.HasThis || f.ReturnType.MetadataType!=MetadataType.Void)
            throw new InvalidDataException("Unexpected particle call "+f.Name);
        op.OpCode=OpCodes.Pop;
        op.Operand=null;
        for(int i=0;i<f.Parameters.Count;i++)il.InsertAfter(op,Instruction.Create(OpCodes.Pop));
        replaced++;
    }
    if(replaced!=3) throw new InvalidDataException("Combat particle call sites: "+replaced);
    // RoomLife and the exterior overlay now own the burning fitting. Follow
    // the original timer's skip target, leaving jump arrivals and engine lights
    // intact. Branch before the accumulator so it cannot grow while paused.
    var timer = Field("Main","_fireTick");
    var gate = gfx.Body.Instructions.Single(op => op.OpCode == OpCodes.Ldfld &&
        op.Operand == timer && op.Next.OpCode == OpCodes.Ldc_R8 && (double)op.Next.Operand == .18d);
    var skip = gate.Next.Next;
    var update = gate.Previous.Previous;
    var entry = update.Previous.Previous.Previous.Previous.Previous;
    if (skip.OpCode != OpCodes.Blt_Un || skip.Operand is not Instruction exit ||
        exit.Offset <= skip.Offset || entry.OpCode != OpCodes.Ldarg_0 ||
        entry.Next.OpCode != OpCodes.Ldarg_0 || entry.Next.Next.Operand != timer ||
        update.OpCode != OpCodes.Stfld || update.Operand != timer ||
        !gfx.Body.Instructions.Any(op => op.Offset > skip.Offset && op.Offset < exit.Offset &&
            op.Operand is MethodReference {Name:"Burst", DeclaringType.Name:"GpuFx"}))
        throw new InvalidDataException("Unknown fire timer block in Main.UpdateGfx");
    entry.OpCode = OpCodes.Br;
    entry.Operand = exit;
}

// Keep ore cluster labels intact. Only the size-26 system caption follows the stellar limb.
void LinkStarName()
{
    var ops = Method("WorldDecor", "DrawTierLabels").Body.Instructions;
    if (ops.Any(op => op.Operand is MethodReference {Name:"WorldStarName"})) return;
    var label = ops.Single(op => op.Operand is MethodReference {Name:"WorldLabel"} &&
        op.Previous.OpCode == OpCodes.Ldc_I4_S && (sbyte)op.Previous.Operand == 26);
    label.OpCode = OpCodes.Call;
    label.Operand = Hook("WorldStarName");
}

// A single pass owns the cutting beam and the ore stream. Do not run the
// legacy impact pass too, as it would add a second point on the old radius.
void LinkMining()
{
    var m = Method("CombatFx", "DrawMining");
    m.Body = new MethodBody(m);
    var il = m.Body.GetILProcessor();
    il.Emit(OpCodes.Ldarg_0);
    il.Emit(OpCodes.Ldarg_0);
    il.Emit(OpCodes.Ldfld,Field("CombatFx","_sim"));
    il.Emit(OpCodes.Ldarg_0);
    il.Emit(OpCodes.Ldfld,Field("CombatFx","_alpha"));
    il.Emit(OpCodes.Call,Hook("BoreBeam"));
    il.Emit(OpCodes.Ret);
}
// Call LinkRadar216(); inside WriteRelease().
void LinkRadar216()
{
    var main = Type("Main");
    var scope = main.NestedTypes.Single(t=>t.Name=="Hud10Layer");
    // Keep the existing Extent() used by right-click -> world navigation.
    var range = scope.Methods.Single(m=>m.Name=="Extent");
    foreach (var (layer, hook) in new[]{("Hud10Layer","Radar216"),("Hud31Layer","RadarNav216")})
    {
        var owner = main.NestedTypes.Single(t=>t.Name==layer);
        var host = owner.Fields.Single(f=>f.Name=="Main");
        var draw = owner.Methods.Single(m=>m.Name=="_Draw");
        draw.Body = new MethodBody(draw);
        var il = draw.Body.GetILProcessor();
        var ret = Instruction.Create(OpCodes.Ret);
        void MainValue(string property)
        {
            il.Emit(OpCodes.Ldarg_0);
            il.Emit(OpCodes.Ldfld,host);
            il.Emit(OpCodes.Call,Method("Main","get_"+property));
        }
        MainValue("SimRef");
        il.Emit(OpCodes.Brfalse,ret);
        il.Emit(OpCodes.Ldarg_0);
        MainValue("SimRef");
        if (owner==scope) { il.Emit(OpCodes.Dup); il.Emit(OpCodes.Call,range); }
        MainValue("Nav31");
        il.Emit(OpCodes.Call,Hook(hook));
        il.Append(ret);
    }
}

// Install after all contextual buttons are created. The simulation continues to own
// hotkeys, actions, visibility, tooltips, alerts and the player state.
void LinkConsole216()
{
    var tip=Method("TipCard","_Ready");
    bool Linked(MethodDefinition method, string name) => method.Body.Instructions.Any(
        instruction => instruction.Operand is MethodReference call &&
            call.DeclaringType.FullName=="SpaceNext.Hooks" && call.Name==name);
    if (Linked(tip,"DockTip216") && Linked(Method("Main","SetupHud"),"Cockpit216")) return;
    var dock=tip.Body.GetILProcessor();
    var done=tip.Body.Instructions.Single(i=>i.OpCode==OpCodes.Ret);
    foreach (var name in new[]{"_panel","_text"})
    {
        dock.InsertBefore(done,Instruction.Create(OpCodes.Ldarg_0));
        dock.InsertBefore(done,Instruction.Create(OpCodes.Ldfld,Field("TipCard",name)));
    }
    dock.InsertBefore(done,Instruction.Create(OpCodes.Call,Hook("DockTip216")));
    var setup=Method("Main","SetupHud");
    var add=setup.Body.GetILProcessor();
    var end=setup.Body.Instructions.Single(i=>i.OpCode==OpCodes.Ret);
    foreach (var name in new[]{"_info","_stats","_bar","_actionBar","_speedBar","_toast","_nearbyPanel"})
    {
        add.InsertBefore(end,Instruction.Create(OpCodes.Ldarg_0));
        add.InsertBefore(end,Instruction.Create(OpCodes.Ldfld,Field("Main",name)));
    }
    add.InsertBefore(end,Instruction.Create(OpCodes.Call,Hook("Cockpit216")));
    var gauge=Type("Main").NestedTypes.Single(t=>t.Name=="HudGauge");
    var draw=gauge.Methods.Single(m=>m.Name=="_Draw");
    var host=gauge.Fields.Single(f=>f.Name=="Main");
    draw.Body=new MethodBody(draw);
    var il=draw.Body.GetILProcessor();
    il.Emit(OpCodes.Ldarg_0);
    il.Emit(OpCodes.Ldarg_0);
    il.Emit(OpCodes.Ldfld,host);
    il.Emit(OpCodes.Ldfld,Field("Main","_sim"));
    il.Emit(OpCodes.Ldarg_0);
    il.Emit(OpCodes.Ldfld,gauge.Fields.Single(f=>f.Name=="Bottom"));
    il.Emit(OpCodes.Ldarg_0);
    il.Emit(OpCodes.Ldfld,host);
    il.Emit(OpCodes.Ldfld,Field("Main","_ctxPrompt"));
    il.Emit(OpCodes.Call,Hook("Readouts216"));
    il.Emit(OpCodes.Ret);
}

// Mirror Main.StartSequence in the linked distribution, retaining its delegates,
// pause restore, arrival localization and map/contract handlers.
void LinkJump()
{
    var ready = Method("Main","_Ready").Body.Instructions;
    if (ready.Any(op => op.Operand is MethodReference { Name: "JumpTrial" })) return;
    var flag = ready.Single(op => op.Operand as string == "--jump-demo");
    var offset = ready.SkipWhile(op=>op!=flag).Take(33).Single(op => op.OpCode==OpCodes.Ldc_R4 && (float)op.Operand==34f);
    if (flag.Previous.Operand is not MethodReference {Name:"Args"} ||
        flag.Next.Operand is not MethodReference {Name:"Contains"} ||
        offset.Next.Operand is not 10f || offset.Next.Next.OpCode!=OpCodes.Newobj ||
        offset.Next.Next.Next.Operand is not MethodReference {Name:"op_Addition"})
        throw new InvalidDataException("Unrecognized gate demo");
    void Clear(Instruction i) { i.OpCode=OpCodes.Nop; i.Operand=null; }
    Clear(flag.Previous);
    Clear(flag);
    flag.Next.Operand=Hook("JumpTrial");
    offset.OpCode=OpCodes.Call;
    offset.Operand=Hook("TrialGateOffset");
    Clear(offset.Next);
    Clear(offset.Next.Next);

    var callbacks=Method("Main","StartSequence").Body.Instructions.Where(i=>i.OpCode==OpCodes.Ldftn)
        .Select(i=>((MethodReference)i.Operand).Resolve()).ToArray();
    var move=callbacks.Single(m=>m.Body.Instructions.Any(i=>i.Operand is MethodReference { Name:"ResetViews" }));
    var finish=callbacks.Single(m=>m.Body.Instructions.Any(i=>i.Operand is MethodReference { Name:"AutoSave" }));
    var closure=move.DeclaringType;
    var owner=closure.Fields.Single(f=>f.FieldType.FullName=="Uzay.Game.Main");
    var result=new FieldDefinition("transitionSucceeded",FieldAttributes.Private,mod.TypeSystem.Boolean);
    closure.Fields.Add(result);
    var invoke=move.Body.Instructions.Single(i=>i.Operand is MethodReference { Name:"Invoke" });
    var save=finish.Body.Instructions.Single(i=>i.Operand is MethodReference { Name:"AutoSave" }).Previous.Previous;
    if (finish.DeclaringType!=closure || invoke.Next.OpCode!=OpCodes.Pop ||
        save.Previous.Operand is not MethodReference {Name:"set_Paused"} || save.OpCode!=OpCodes.Ldarg_0)
        throw new InvalidDataException("Unrecognized jump sequence");
    var il=move.Body.GetILProcessor();
    il.InsertBefore(move.Body.Instructions.First(),Instruction.Create(OpCodes.Ldarg_0));
    il.InsertBefore(invoke,Instruction.Create(OpCodes.Ldarg_0));
    il.InsertBefore(invoke,Instruction.Create(OpCodes.Ldfld,owner));
    il.InsertBefore(invoke,Instruction.Create(OpCodes.Ldfld,Field("Main","_sim")));
    invoke.OpCode=OpCodes.Call;
    invoke.Operand=Hook("SwitchSystem");
    var store=invoke.Next;
    store.OpCode=OpCodes.Stfld;
    store.Operand=result;
    var reset=store.Next;
    il.InsertBefore(reset,Instruction.Create(OpCodes.Ldarg_0));
    il.InsertBefore(reset,Instruction.Create(OpCodes.Ldfld,result));
    il.InsertBefore(reset,Instruction.Create(OpCodes.Brfalse,move.Body.Instructions.Last()));

    // Always restore the previous pause state, including failures and skips.
    il=finish.Body.GetILProcessor();
    il.InsertBefore(save,Instruction.Create(OpCodes.Ldarg_0));
    il.InsertBefore(save,Instruction.Create(OpCodes.Ldfld,result));
    il.InsertBefore(save,Instruction.Create(OpCodes.Brtrue,save));
    il.InsertBefore(save,Instruction.Create(OpCodes.Ldarg_0));
    il.InsertBefore(save,Instruction.Create(OpCodes.Ldfld,owner));
    il.InsertBefore(save,Instruction.Create(OpCodes.Call,Hook("JumpFailure")));
    il.InsertBefore(save,Instruction.Create(OpCodes.Ldc_I4_1));
    il.InsertBefore(save,Instruction.Create(OpCodes.Call,Method("Main","Toast")));
    il.InsertBefore(save,Instruction.Create(OpCodes.Ret));
}
