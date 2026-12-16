using System.Security.Cryptography;
using Mono.Cecil;
using Mono.Cecil.Cil;

if (args.Length != 2) throw new ArgumentException("Optimize <RC4 Uzay.Sim.dll> <new Uzay.Sim.dll>");
byte[] input = File.ReadAllBytes(args[0]);
const string sha = "0A55D9983711D341058B1B5597A36149C7EDD97759486316EB868B3884AE18C3";
if (Convert.ToHexString(SHA256.HashData(input)) != sha)
    throw new InvalidDataException("Expected the original RC4 simulation assembly.");
using var module = ModuleDefinition.ReadModule(new MemoryStream(input));

// The exported simulation had DisableOptimizations + EditAndContinue enabled.
// Use the same .NET 8 release JIT policy as Uzay.dll.
var debug = module.Assembly.CustomAttributes.Single(a =>
    a.AttributeType.FullName == "System.Diagnostics.DebuggableAttribute");
var mode = debug.ConstructorArguments.Single();
if ((int)mode.Value != 263) throw new InvalidDataException("Unexpected JIT policy.");
debug.ConstructorArguments[0] = new CustomAttributeArgument(mode.Type, 2);

// .NET 8 tiered JIT usually starts these methods unoptimized. The game spends
// most of every physics step here. Optimize these methods at first call.
foreach (var t in module.Types.Where(t =>  t.Namespace == "Uzay.Sim.Flight" ||
                                        t.Namespace == "Uzay.Sim.AI" ||
                                        t.Namespace == "Uzay.Sim.Combat" ||
                                        t.Name is "Simulation" or "SpatialGrid"))
    foreach (var m in t.Methods.Where(m => m.HasBody && !m.IsConstructor && m.Body.CodeSize > 24))
        m.ImplAttributes |= (MethodImplAttributes)0x0200; // MethodImplOptions.AggressiveOptimization

// Int64.GetHashCode folds the halves by XOR. Plain x,y made diagonal cells
// collide. Multiplication by an odd number permutes all 32-bit x values, so
// the keys remain unique and the x-major query order remains unchanged.
var key = module.GetType("Uzay.Sim.World.SpatialGrid").Methods.Single(m => m.Name == "Key");
var processor = key.Body.GetILProcessor();
var widen = key.Body.Instructions.Single(i => i.OpCode == OpCodes.Conv_I8);
processor.InsertBefore(widen, Instruction.Create(OpCodes.Ldc_I4, unchecked((int)0x9e3779b1u)));
processor.InsertBefore(widen, Instruction.Create(OpCodes.Mul));

// Read the current layout every time. This preserves in-place edits and
// avoids state shared between ships, sessions or threads.
var hull = module.GetType("Uzay.Sim.Data.HullDef");
var layout = hull.Methods.Single(m => m.Name == "get_Layout");
using var donors = ModuleDefinition.ReadModule(typeof(Rows).Assembly.Location);
foreach (var (getter, calculation) in new[] { ("get_Cells", "Count"), ("get_Width", "Width") })
{
    var dest = hull.Methods.Single(m => m.Name==getter);
    var source = donors.GetType("Rows").Methods.Single(m => m.Name==calculation);
    var body = dest.Body = new MethodBody(dest) { InitLocals = true };
    foreach (var local in source.Body.Variables)
        body.Variables.Add(new VariableDefinition(module.ImportReference(local.VariableType)));
    foreach (var ins in source.Body.Instructions)
    {
        if (ins.Operand is MethodReference call) ins.Operand = module.ImportReference(call);
        if (ins.Operand is VariableDefinition v) ins.Operand = body.Variables[v.Index];
        body.Instructions.Add(ins);
        if (ins.OpCode == OpCodes.Ldarg_0)
            body.Instructions.Add(Instruction.Create(OpCodes.Call, layout));
    }
}

// SizeClass branches all compare the cell count of the same layout.
var size = hull.Methods.Single(m => m.Name == "get_SizeClass");
size.Body.InitLocals = true;
size.Body.Variables.Add(new VariableDefinition(module.TypeSystem.Int32));
var reads = size.Body.Instructions.Where(i => i.Operand is MethodReference m && m.Name == "get_Cells").ToArray();
foreach (var call in reads.Skip(1))
{
    call.Previous.OpCode = OpCodes.Ldloc_0;
    call.OpCode = OpCodes.Nop;
    call.Operand = null;
}
var il = size.Body.GetILProcessor();
il.InsertAfter(reads[0], Instruction.Create(OpCodes.Stloc_0));
il.InsertAfter(reads[0], Instruction.Create(OpCodes.Dup));

using var output = new MemoryStream();
module.Write(output, new WriterParameters { DeterministicMvid = true });
var bytes = output.ToArray();
Validation.Run(input, bytes);
using var target = File.Open(args[1], FileMode.CreateNew, FileAccess.Write);
target.Write(bytes);
Console.WriteLine(Convert.ToHexString(SHA256.HashData(bytes)));
