using Mono.Cecil;
using Mono.Cecil.Cil;
var dst=args[0]; Directory.CreateDirectory(dst);
using var mod=ModuleDefinition.ReadModule("ref/Uzay.dll");
using var next=ModuleDefinition.ReadModule("Hooks/bin/Release/net8.0/SpaceNext.dll");
MethodReference H(string name)=>mod.ImportReference(next.GetType("SpaceNext.Hooks").Methods.Single(x=>x.Name==name));
TypeDefinition T(string name)=>mod.GetType("Uzay.Game."+name);
MethodDefinition M(string type,string name,int size=-1)=>T(type).Methods.Single(m=>m.Name==name&&(size<0||m.Parameters.Count==size));
Instruction Self()=>Instruction.Create(OpCodes.Ldarg_0);
Instruction Arg()=>Instruction.Create(OpCodes.Ldarg_1);
Instruction Field(string type,string name)=>Instruction.Create(OpCodes.Ldfld,T(type).Fields.Single(f=>f.Name==name));
Instruction Hook(string name)=>Instruction.Create(OpCodes.Call,H(name));
Instruction Invoke(MethodDefinition m,string name)=>m.Body.Instructions.Single(i=>i.Operand is MethodReference a&&a.Name==name);
void Insert(MethodDefinition m,Instruction target,params Instruction[] code){
 var il=m.Body.GetILProcessor();
 foreach(var c in code)il.InsertBefore(target,c);
}
void Before(MethodDefinition m,string hook,params Instruction[] code){
 Insert(m,m.Body.Instructions.First(),code.Append(Hook(hook)).ToArray());
}
Before(M("Main","_Process"),"CacheTick",Self(),Field("Main","_sim"));
Before(M("ShipArt","Clear"),"ResetHullPool");
{
 var m=M("ShipView","SetZoom");
 var ret=m.Body.Instructions.Single(x=>x.OpCode==OpCodes.Ret);
 ret.OpCode=OpCodes.Ldarg_0;
 var code=m.Body.GetILProcessor();
 foreach(var i in new[]{Arg(),Self(),Field("ShipView","_roof"),Self(),Field("ShipView","_lod"),Self(),Field("ShipView","_gateLit"),Self(),Field("ShipView","_live"),Hook("SelectHull"),Instruction.Create(OpCodes.Ret)})code.Append(i);
 var draw=M("ShipView","_Draw");
 var start=draw.Body.Instructions[0];
 Insert(draw,start,Self(),Hook("UseHull"),Instruction.Create(OpCodes.Brfalse,start),Instruction.Create(OpCodes.Ret));
}
{
 var life=M("ShipView","DrawPartLife");
 var call=Invoke(life,"CompactView");
 if(call.Previous.OpCode!=OpCodes.Ldarg_0 || call.Next.OpCode!=OpCodes.Brtrue ||
     life.Body.Variables[0].VariableType.FullName!="System.Single")
     throw new InvalidOperationException("Unexpected detail clock");
 Insert(life,call,Self(),Field("ShipView","_t"),Instruction.Create(OpCodes.Ldloc_0),Self(),Field("ShipView","_engHeat"));
 call.Operand=H("SimpleLights");
}
// Only intercept Glow.Disc for engine trails. Keep RC4's exact fade and
// positioning math and the same additive canvas layer. No struct overlay.
{
    var draw = M("ShipFx", "DrawKind", 2);
    var kind = T("ShipFx").NestedTypes.Single(t => t.Name == "Kind");
    var disc = Invoke(draw, "Disc");
    var exit = draw.Body.Instructions.Single(i => i.OpCode == OpCodes.Ret);
    if (Convert.ToInt32(kind.Fields.Single(f => f.Name=="Trail").Constant) != 0 ||
        draw.Parameters[1].ParameterType.FullName != kind.FullName ||
        ((MethodReference)disc.Operand).DeclaringType.FullName != "Uzay.Game.Glow" ||
        disc.Previous.OpCode != OpCodes.Ldnull || draw.Body.Instructions.Last() != exit)
        throw new InvalidDataException("Unexpected trail renderer layout");
    var slot = new VariableDefinition(H("BeginTrails").ReturnType);
    draw.Body.Variables.Add(slot);
    Insert(draw, draw.Body.Instructions.First(), Self(), Arg(), Instruction.Create(OpCodes.Ldarg_2),
        Hook("BeginTrails"), Instruction.Create(OpCodes.Stloc, slot));
    Insert(draw, disc, Instruction.Create(OpCodes.Ldloc, slot));
    disc.Operand = H("QueueTrail");
    // The existing leave instruction and exception handler end point to this
    // same instruction. Keep their targets and append the new epilogue.
    exit.OpCode = OpCodes.Ldloc;
    exit.Operand = slot;
    var b = draw.Body.GetILProcessor();
    b.Append(Hook("EndTrails"));
    b.Emit(OpCodes.Ret);
}
{
    var sky = M("Background", "CompositeSky", 4);
    var visible = Invoke(sky, "set_Visible");
    var ok = sky.Body.Instructions.Last().Previous;
    if (visible.Previous.OpCode != OpCodes.Ldc_I4_1 ||
        visible.Previous.Previous.Operand is not FieldReference skyField || skyField.Name != "_sky" ||
        ok.OpCode != OpCodes.Ldc_I4_1 || ok.Previous.Operand is not MethodReference mr ||
        mr.Name != "SetShaderParameter")
        throw new InvalidDataException("CompositeSky layout changed");
    // Visibility is selected by SkyLayer. Failure exits keep original fallback.
    visible.Previous.OpCode = OpCodes.Nop;
    visible.OpCode = OpCodes.Pop;
    visible.Operand = null;
    Insert(sky,ok,Self(),Self(),Field("Background","_sky"),Self(),Field("Background","_skyMat"),
        Instruction.Create(OpCodes.Ldarg_2),Instruction.Create(OpCodes.Ldarg_3),
        Instruction.Create(OpCodes.Ldarg,sky.Parameters[3]),Hook("SkyLayer"));
}
foreach(var t in mod.GetTypes())foreach(var m in t.Methods.Where(m=>m.HasBody))
 foreach(var i in m.Body.Instructions)if(i.OpCode.OperandType==OperandType.ShortInlineBrTarget){
   var op=typeof(OpCodes).GetField(i.OpCode.Code.ToString()[..^2]);if(op!=null)i.OpCode=(OpCode)op.GetValue(null)!;
 }
mod.Write(Path.Combine(dst,"Uzay.dll"));
File.Copy(next.FileName,Path.Combine(dst,"SpaceNext.dll"),true);
