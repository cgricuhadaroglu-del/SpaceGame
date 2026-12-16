using System.Security.Cryptography;
using Mono.Cecil;
using Mono.Cecil.Cil;
using static Mono.Cecil.Cil.OpCodes;

if (args.Length != 2) throw new ArgumentException("Optimize <RC5 Uzay.Sim.dll> <output>");
byte[] input = File.ReadAllBytes(args[0]);
const string sha = "DBD42F42BBFF2E24260CD627EF49BAFD7103561C89B9F52A7A9C7846D5B3EBD2";
if (Convert.ToHexString(SHA256.HashData(input)) != sha)
    throw new InvalidDataException("Expected the original RC5 simulation assembly.");
using var module = ModuleDefinition.ReadModule(new MemoryStream(input));
using var donors = ModuleDefinition.ReadModule(typeof(Loops).Assembly.Location);
var references = module.GetMemberReferences().OfType<MethodReference>().ToList();
TypeReference Local(TypeReference t)
{
    if (t is GenericInstanceType g)
    {
        var inst = new GenericInstanceType(module.ImportReference(g.ElementType));
        foreach (var param in g.GenericArguments) inst.GenericArguments.Add(Local(param));
        return inst;
    }
    return t.FullName.StartsWith("Uzay.Sim.") ? module.GetType(t.FullName) : module.ImportReference(t);
}
MethodReference Resolve(MethodReference call)
{
    if (call.DeclaringType.FullName.StartsWith("Uzay.Sim."))
        return module.GetType(call.DeclaringType.FullName).Methods.Single(m => m.FullName == call.FullName);
    var existing = references.FirstOrDefault(m => m.FullName == call.FullName);
    if (existing != null) return existing;
    if (call.DeclaringType is GenericInstanceType g)
    {
        var target = (GenericInstanceType)Local(g);
        var ret = call.ReturnType is GenericParameter ? target.ElementType.GenericParameters[0] : Local(call.ReturnType);
        var r = new MethodReference(call.Name, ret, target) {HasThis=true};
        foreach (var p in call.Parameters) r.Parameters.Add(new ParameterDefinition(Local(p.ParameterType)));
        return r;
    }
    return module.ImportReference(call);
}
void Install(string name, MethodDefinition dest)
{
    var source = donors.GetType("Loops").Methods.Single(x => x.Name == name);
    var body = dest.Body = new MethodBody(dest) { InitLocals=true };
    foreach (var v in source.Body.Variables)
        body.Variables.Add(new VariableDefinition(Local(v.VariableType)));
    foreach (var i in source.Body.Instructions)
    {
        if (i.Operand is MethodReference call) i.Operand = Resolve(call);
        if (i.Operand is VariableDefinition v) i.Operand = body.Variables[v.Index];
        body.Instructions.Add(i);
    }
    dest.ImplAttributes |= (MethodImplAttributes)0x200;
}
Install("Needed", module.GetType("Uzay.Sim.World.Crew").Methods.Single(m =>
    m.Name=="Needed" && m.Parameters[0].ParameterType.Name=="Ship"));
Install("Rocks", module.GetType("Uzay.Sim.World.Round12").Methods.Single(m => m.Name=="BlockedByRock"));

// StepTraffic captured one object per ship in each tick. Leave the ship in
// a local until the per-arrival contract query actually needs its delegate.
{
    var method = module.GetType("Uzay.Sim.Simulation").Methods.Single(m => m.Name=="StepTraffic");
    var il = method.Body.GetILProcessor();
    var code = method.Body.Instructions;
    var ctor = code.Single(i => i.Offset == 0x13);
    var factory = (MethodReference)ctor.Operand;
    var store = code.Single(i => i.Offset == 0x21);
    var captured = (FieldReference)store.Operand;
    var ship = new VariableDefinition(captured.FieldType);
    method.Body.Variables.Add(ship);
    foreach (var i in new[] {ctor, ctor.Next, ctor.Next.Next}) { i.OpCode=Nop; i.Operand=null; }
    store.OpCode=Stloc_S;
    store.Operand=ship;
    foreach (var load in code.Where(i => i.OpCode==Ldfld && i.Operand==captured))
    {
        if (load.Previous.OpCode != Ldloc_2) throw new InvalidDataException("Unexpected closure.");
        load.Previous.OpCode=Ldloc_S;
        load.Previous.Operand=ship;
        load.OpCode=Nop;
        load.Operand=null;
    }
    var create = code.Single(i => i.Offset==0x16e);
    create.OpCode=Newobj;
    create.Operand=factory;
    var before = create.Next;
    il.InsertBefore(before,il.Create(Dup));
    il.InsertBefore(before,il.Create(Ldloc_S,ship));
    il.InsertBefore(before,il.Create(Stfld,captured));
}

// A single set belongs to each BattleState. Step fills it in order, and all
// users finish synchronously before the next tick. No shared static state.
{
    var state = module.GetType("Uzay.Sim.World.BattleState");
    var step = module.GetType("Uzay.Sim.World.Battle").Methods.Single(m => m.Name=="Step");
    var create = step.Body.Instructions.Single(i => i.Offset==0x261);
    var ctor = (MethodReference)create.Operand;
    var scratch = new FieldDefinition("_seenThisStep",
        FieldAttributes.Assembly | FieldAttributes.NotSerialized, ctor.DeclaringType);
    state.Fields.Add(scratch);
    var init = state.Methods.Single(m => m.Name==".ctor").Body.GetILProcessor();
    var ret = init.Body.Instructions.Last();
    init.InsertBefore(ret,init.Create(Ldarg_0));
    init.InsertBefore(ret,init.Create(Newobj,ctor));
    init.InsertBefore(ret,init.Create(Stfld,scratch));
    var clear = new MethodReference("Clear",module.TypeSystem.Void,ctor.DeclaringType){HasThis=true};
    var il = step.Body.GetILProcessor();
    var before = create.Next;
    create.OpCode=Ldloc_1;
    create.Operand=null;
    il.InsertBefore(before,il.Create(Ldfld,scratch));
    il.InsertBefore(before,il.Create(Dup));
    il.InsertBefore(before,il.Create(Callvirt,clear));
}

// Validate the generated code before creating the output. This also forces
// the CLR to verify the replaced methods even if the player has no traders.
using var result = new MemoryStream();
module.Write(result, new WriterParameters { DeterministicMvid = true });
byte[] bytes = result.ToArray();
var generated = System.Reflection.Assembly.Load(bytes);
var original = System.Reflection.Assembly.Load(input);
if (!original.GetReferencedAssemblies().Select(x => x.FullName).Order().SequenceEqual(
        generated.GetReferencedAssemblies().Select(x => x.FullName).Order()))
    throw new InvalidDataException("Unexpected dependencies.");
var targets = new[] { ("World.Crew","Needed"), ("World.Round12","BlockedByRock"),
                      ("Simulation","StepTraffic"), ("World.Battle","Step") };
const System.Reflection.BindingFlags all = System.Reflection.BindingFlags.Public |
    System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static |
    System.Reflection.BindingFlags.Instance;
foreach (var (type, method) in targets)
{
    var t = generated.GetType("Uzay.Sim." + type, true)!;
    foreach (var m in t.GetMethods(all).Where(m => m.Name == method))
        System.Runtime.CompilerServices.RuntimeHelpers.PrepareMethod(m.MethodHandle);
}
using var output = File.Open(args[1], FileMode.CreateNew, FileAccess.Write);
output.Write(bytes);
Console.WriteLine(Convert.ToHexString(SHA256.HashData(bytes)));
