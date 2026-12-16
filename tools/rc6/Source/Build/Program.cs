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
{
    var m=M("ShipView","SetZoom");
    var exit=m.Body.Instructions.Last();
    if(exit.OpCode!=OpCodes.Ret || exit.Previous.Operand is not MethodReference sel || sel.Name!="SelectHull")
        throw new InvalidDataException("Unexpected ShipView layout");
    var paint=T("ShipView").NestedTypes.Single(t=>t.Name=="Layer").Fields.Single(f=>f.Name=="Paint");
    var skip=Instruction.Create(OpCodes.Brfalse,exit);
    Insert(m,exit,Self(),Field("ShipView","_rooms"),skip,
        Self(),Self(),Field("ShipView","_rooms"),Self(),Field("ShipView","_rooms"),
        Instruction.Create(OpCodes.Ldfld,paint),Arg(),Self(),Field("ShipView","_roof"),
        Self(),Field("ShipView","_sig"),Self(),Field("ShipView","_lod"),Hook("UpdateRooms"));
    var draw=M("ShipView","DrawRooms");
    var start=draw.Body.Instructions[0];
    Insert(draw,start,Self(),Arg(),Hook("ReuseRooms"),Instruction.Create(OpCodes.Brfalse,start),Instruction.Create(OpCodes.Ret));
}
Before(M("ShipView","SetGateLight",2),"GateEntry",Self(),Instruction.Create(OpCodes.Ldarg_2),
       Self(),Field("ShipView","_live"));
// RC5 already calls SkyLayer. Only specialize the source before the original
// ShaderMaterial is populated so all texture and per-frame uniforms are retained.
{
    var composite = M("Background", "CompositeSky", 4);
    var skyLoad = Invoke(composite, "Load");
    if (skyLoad.Previous.Operand as string != "res://shaders/sky_layers.gdshader" ||
        skyLoad.Operand is not GenericInstanceMethod skyGeneric ||
        skyGeneric.GenericArguments.Single().FullName != "Godot.Shader")
        throw new InvalidDataException("Unexpected sky shader load");
    composite.Body.GetILProcessor().InsertAfter(skyLoad, Hook("SkyProgram"));
}
foreach(var t in mod.GetTypes())foreach(var m in t.Methods.Where(m=>m.HasBody))
 foreach(var i in m.Body.Instructions)if(i.OpCode.OperandType==OperandType.ShortInlineBrTarget){
   var op=typeof(OpCodes).GetField(i.OpCode.Code.ToString()[..^2]);if(op!=null)i.OpCode=(OpCode)op.GetValue(null)!;
 }
mod.Write(Path.Combine(dst,"Uzay.dll"));
File.Copy(next.FileName,Path.Combine(dst,"SpaceNext.dll"),true);
