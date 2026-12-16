using System.Reflection;
using System.Runtime.Loader;

if (args.Length != 2) throw new ArgumentException("Checks <original Uzay.Sim.dll> <candidate Uzay.Sim.dll>");
static string Compare(string file)
{
    var context = new AssemblyLoadContext(Path.GetFileName(file), isCollectible:true);
    try
    {
        context.LoadFromAssemblyPath(Path.GetFullPath(file));
        var tests = context.LoadFromAssemblyPath(Assembly.GetExecutingAssembly().Location);
        return (string)tests.GetType("Cases", true)!.GetMethod("Run")!.Invoke(null,null)!;
    }
    finally { context.Unload(); }
}
var a = Compare(args[0]);
var b = Compare(args[1]);
if (a != b) throw new InvalidDataException($"State difference in focused checks.\nReference\n{a}\nCandidate\n{b}");
Console.WriteLine(a);
Console.WriteLine("PASS. All targeted states match.");
