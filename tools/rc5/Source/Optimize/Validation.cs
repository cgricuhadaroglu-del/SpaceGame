using System.Reflection;

internal static class Validation
{
    public static void Run(byte[] original, byte[] optimized)
    {
        var left = Assembly.Load(original);
        var right = Assembly.Load(optimized);
        if (!left.GetReferencedAssemblies().Select(a => a.FullName).Order()
            .SequenceEqual(right.GetReferencedAssemblies().Select(a => a.FullName).Order()))
            throw new InvalidDataException("The optimized assembly's dependencies changed.");

        static Func<string[], (int,int,int)> Reader(Assembly asm)
        {
            var t = asm.GetType("Uzay.Sim.Data.HullDef", true)!;
            var instance = Activator.CreateInstance(t)!;
            var set = t.GetProperty("Layout")!.SetMethod!.CreateDelegate<Action<string[]>>(instance);
            Func<int> Get(string name) => t.GetProperty(name)!.GetMethod!.CreateDelegate<Func<int>>(instance);
            var width = Get("Width");
            var cells = Get("Cells");
            var size = Get("SizeClass");
            return rows => { set(rows); return (width(), cells(), size()); };
        }

        var before = Reader(left);
        var after = Reader(right);
        void Check(string[] rows)
        {
            if (before(rows) != after(rows)) throw new InvalidDataException("Hull scan mismatch.");
        }
        for (int count = 0; count < 256; count++) Check(new[] {new string('#', count)});
        var rng = new Random(8191);
        for (int test = 0; test < 1024; test++)
        {
            var rows = new string[rng.Next(0, 25)];
            for (int i = 0; i < rows.Length; i++)
                rows[i] = new string(Enumerable.Range(0, rng.Next(0,40)).Select(_ => ".# X"[rng.Next(4)]).ToArray());
            Check(rows);
            if (rows.Length > 0) { rows[0] += "#"; Check(rows); }
        }

        var key = right.GetType("Uzay.Sim.World.SpatialGrid", true)!
            .GetMethod("Key", BindingFlags.Static | BindingFlags.NonPublic)!.CreateDelegate<Func<int,int,long>>();
        var coords = Enumerable.Range(-128,257).Append(int.MinValue).Append(int.MaxValue).ToArray();
        var keys = new HashSet<long>();
        foreach (int x in coords)
            foreach (int y in coords)
                if (!keys.Add(key(x,y))) throw new InvalidDataException("Grid key collision.");
        Console.WriteLine($"Verified hull layout parity, dependencies and {keys.Count} unique cell keys.");
    }
}
