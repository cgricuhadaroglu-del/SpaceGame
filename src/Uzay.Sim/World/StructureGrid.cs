using System.Numerics;
using System.Xml.Linq;
using Uzay.Sim.Data;

namespace Uzay.Sim.World;

/// <summary>
/// Bir yapı türünün değişmez modül planı. Yerleşim, paketteki aynı dosyanın kökündeki
/// hücre başvurularından bir kez çözülür. Renk, piksel çözünürlüğü ve süsler okunmaz.
/// Tüm konumlar, yapının merkezi başlangıç alınarak dünya biriminde verilir.
/// </summary>
public sealed class StructureGrid
{
    private static readonly string[] Kinds = ["trade", "frontier", "mining", "forge", "farm", "factory", "refinery", "alien"];
    private static readonly Dictionary<string, StructureGrid> Stations = Kinds.ToDictionary(k => k, k => new StructureGrid(k));
    public static StructureGrid Gate { get; } = new("gate");
    private readonly string?[,] _modules;
    private readonly bool[,] _connected;
    private readonly Vector2[] _docks;
    private readonly float _openingRadius;

    public string Kind { get; }
    public int Size => _modules.GetLength(0);
    public int DockCount => _docks.Length;
    public string? this[int x, int y] => Inside(x, y) ? _modules[x, y] : null;
    private bool Inside(int x, int y) => (uint)x < Size && (uint)y < Size;

    internal static StructureGrid ForStation(StationDef def)
    {
        var kind = def.Id == "station_outpost" ? "frontier" :
            !string.IsNullOrEmpty(def.Kind) ? def.Kind :
            def.Id.Contains("forge") ? "forge" : def.Id.Contains("mining") ? "mining" : "trade";
        return Stations.GetValueOrDefault(kind, Stations["trade"]);
    }

    private StructureGrid(string kind)
    {
        Kind = kind;
        bool gate = kind == "gate";
        _modules = Layout(gate ? "gate_frame" : "station_" + kind, gate);
        // Bir istasyonda birbirine bağlı katı modüller, kapıda ise merkezden
        // ulaşılabilecek boş hücreler işlevseldir. Köşeden temas bağlantı kurmaz.
        _connected = new bool[Size, Size];
        var queue = new Queue<(int X, int Y)>();
        void Visit(int x, int y)
        {
            if (!Inside(x, y) || _connected[x, y] || (_modules[x, y] is null) != gate) return;
            _connected[x, y] = true;
            queue.Enqueue((x, y));
        }
        Visit(Size / 2, Size / 2);
        var docks = new List<Vector2>();
        float nearest = float.PositiveInfinity;
        while (queue.TryDequeue(out var p))
        {
            if (gate && (p.X == 0 || p.Y == 0 || p.X == Size - 1 || p.Y == Size - 1))
                throw new InvalidDataException("Gate aperture is not enclosed");
            if (_modules[p.X, p.Y] == "lock") docks.Add(Offset(p.X, p.Y));
            Visit(p.X - 1, p.Y); Visit(p.X + 1, p.Y);
            Visit(p.X, p.Y - 1); Visit(p.X, p.Y + 1);
        }
        for (int y = 0; y < Size; y++)
        for (int x = 0; x < Size; x++)
        {
            if (_modules[x, y] is null) continue;
            if (!gate && !_connected[x, y]) throw new InvalidDataException($"Disconnected {kind} cell ({x},{y})");
            // En yakın kare kenarı veya köşesi. Çıkıntıların hiçbiri geçiş yarıçapına giremez.
            var edge = Vector2.Max(Vector2.Zero, Vector2.Abs(Offset(x, y)) - new Vector2(.5f));
            nearest = Math.Min(nearest, edge.Length());
        }
        if (gate ? !(nearest > 0 && float.IsFinite(nearest)) : docks.Count == 0)
            throw new InvalidDataException($"Missing center or dock in {kind}");
        _openingRadius = nearest;
        _docks = docks.ToArray();
    }

    private Vector2 Offset(int x, int y) => new(x + .5f - Size / 2, y + .5f - Size / 2);

    /// <summary>Etkinlik yarıçapına karşılık gelen tam yapı genişliği. Seviye yalnızca istasyonu büyütür.</summary>
    public float Span(float radius, int level = 1) => Kind == "gate"
        ? radius * Size / _openingRadius
        : radius * 2 * (1.345f + .085f * Math.Clamp(level, 1, StationGrowth.MaxLevel));

    public (int X, int Y) CellAt(Vector2 offset, float radius, int level = 1)
    {
        var cell = offset * (Size / Span(radius, level));
        return ((int)MathF.Floor(cell.X) + Size / 2, (int)MathF.Floor(cell.Y) + Size / 2);
    }

    public Vector2 Center(int x, int y, float radius, int level = 1) => Offset(x, y) * (Span(radius, level) / Size);

    public bool InOpening(Vector2 offset, float radius)
    {
        if (Kind != "gate" || !(offset.Length() <= radius)) return false;
        // Tam kenarda eski eşik dahildir. Sınırda kalan hücreyi merkez yönünden seç.
        var (x, y) = CellAt(offset * .999999f, radius);
        return Inside(x, y) && _connected[x, y];
    }

    public Vector2 NearestDock(Vector2 offset, float radius, int level = 1)
    {
        float pitch = Span(radius, level) / Size;
        var local = offset / pitch;
        var nearest = _docks[0];
        float best = Vector2.DistanceSquared(local, nearest);
        for (int i = 1; i < _docks.Length; i++)
        {
            float d = Vector2.DistanceSquared(local, _docks[i]);
            if (d < best) { best = d; nearest = _docks[i]; }
        }
        return nearest * pitch;
    }

    /// <summary>Girişin karşısında, tüccarın varış alanı içinde kalan bağlı bir iç hücreye yönel.</summary>
    internal Vector2 Approach(Vector2 incoming, float radius, int level)
    {
        var dock = NearestDock(incoming, radius, level);
        var target = Vector2.Normalize(dock) * (radius * .35f);
        var (x, y) = CellAt(target, radius, level);
        return _connected[x, y] ? Center(x, y, radius, level) : Vector2.Zero;
    }

    // Sadece sabit, projeyle derlenen 16 birimlik kareler ve kapının 90° dönen dört bankı kabul edilir.
    private static string?[,] Layout(string name, bool gate)
    {
        using var data = typeof(StructureGrid).Assembly.GetManifestResourceStream("Structure." + name)
            ?? throw new InvalidDataException("Missing structure " + name);
        var root = XElement.Load(data);
        XNamespace svg = "http://www.w3.org/2000/svg", link = "http://www.w3.org/1999/xlink";
        int size = gate ? 32 : 16;
        if ((string?)root.Attribute("viewBox") != $"0 0 {size * 16} {size * 16}") throw new InvalidDataException(name);
        var result = new string?[size, size];
        var defs = root.Element(svg + "defs")!.Elements(svg + "g").ToDictionary(e => (string)e.Attribute("id")!);
        string Reference(XElement e) => ((string)e.Attribute(link + "href")!)[1..];
        void Stamp(XElement e, int turns)
        {
            string id = Reference(e);
            int u = (int?)e.Attribute("x") ?? 0, v = (int?)e.Attribute("y") ?? 0;
            if (!defs.ContainsKey(id) || u % 16 != 0 || v % 16 != 0 || e.Attribute("transform") != null)
                throw new InvalidDataException($"Invalid {name} module {id}");
            int width = id switch { "generator" => 4, "coil" => 2, _ => 1 };
            for (int j = 0; j < width; j++)
            for (int i = 0; i < width; i++)
            {
                int x = u / 16 + i, y = v / 16 + j;
                for (int n = 0; n < turns; n++) (x, y) = (size - 1 - y, x);
                if ((uint)x >= size || (uint)y >= size || result[x, y] != null)
                    throw new InvalidDataException($"Invalid {name} cell ({x},{y})");
                result[x, y] = id;
            }
        }
        foreach (var e in root.Elements(svg + "use"))
        {
            if (!gate) { Stamp(e, 0); continue; }
            if (Reference(e) != "bank") throw new InvalidDataException(name);
            int turns = (string?)e.Attribute("transform") switch
            {
                null => 0, "rotate(90 256 256)" => 1, "rotate(180 256 256)" => 2, "rotate(270 256 256)" => 3,
                _ => throw new InvalidDataException("Unexpected gate rotation")
            };
            foreach (var module in defs["bank"].Elements(svg + "use")) Stamp(module, turns);
        }
        return result;
    }
}
