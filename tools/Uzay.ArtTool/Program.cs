using System.Text.Json;
using System.Xml.Linq;
using SkiaSharp;
using Svg.Skia;

namespace Uzay.ArtTool;

/// <summary>
/// Kullanım (depo kökünden):
///   dotnet run --project tools/Uzay.ArtTool -- export      tüm SVG'leri PNG'ye çevir
///   dotnet run --project tools/Uzay.ArtTool -- export engine_small   yalnız bir tanesi
///   dotnet run --project tools/Uzay.ArtTool -- check       veri kayıtları ile çizimleri karşılaştır
/// Kurallar: docs/stil-rehberi.md ve docs/naming.md.
/// </summary>
public static class Program
{
    /// <summary>Kaynak SVG'ler @2x çizilir: 1 hücre = 32 piksel.</summary>
    public const int CellPx2x = 32;
    /// <summary>Her çıktının çevresine eklenen saydam pay (@2x piksel). Kontur shader'ı ve parıltı için.</summary>
    public const int Pad2x = 8;

    private static readonly string[] Kinds = { "hulls", "parts", "stations", "planets", "gates", "icons" };
    /// <summary>Normal map üretilmeyen türler (arayüzde düz çizilir).</summary>
    private static readonly string[] FlatKinds = { "icons" };

    public static int Main(string[] args)
    {
        string root = FindRoot();
        string cmd = args.Length > 0 ? args[0] : "export";
        string? only = args.Length > 1 ? args[1] : null;
        try
        {
            return cmd switch
            {
                "export" => Export(root, only),
                "check" => Check(root),
                "render" when args.Length > 2 => RenderDir(args[1], args[2]),
                "hd" => ExportHd(root),
                _ => Usage(),
            };
        }
        catch (Exception e)
        {
            Console.Error.WriteLine("HATA: " + e.Message);
            return 2;
        }
    }

    private static int Usage()
    {
        Console.WriteLine("Kullanım: export [kimlik] | check | render <svg-klasörü> <çıktı-klasörü> | hd");
        return 1;
    }

    private static string FindRoot()
    {
        var dir = new DirectoryInfo(Directory.GetCurrentDirectory());
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "Uzay.sln"))) dir = dir.Parent;
        return dir?.FullName ?? throw new InvalidOperationException("Uzay.sln bulunamadı; depo içinde çalıştırın.");
    }

    // ------------------------------------------------------------------ export

    private static int Export(string root, string? only)
    {
        int count = 0, problems = 0;
        foreach (var kind in Kinds)
        {
            var srcDir = Path.Combine(root, "art", "source", kind);
            if (!Directory.Exists(srcDir)) continue;
            var outDir = Path.Combine(root, "game", "assets", "sprites", kind);
            Directory.CreateDirectory(outDir);

            foreach (var svgPath in Directory.GetFiles(srcDir, "*.svg").OrderBy(p => p, StringComparer.Ordinal))
            {
                string id = Path.GetFileNameWithoutExtension(svgPath);
                if (only is not null && id != only) continue;
                if (!ValidName(id))
                {
                    Console.WriteLine($"  ATLANDI {kind}/{id}.svg: ad kurala uymuyor (küçük harf, rakam, _).");
                    problems++;
                    continue;
                }
                var written = ExportOne(svgPath, outDir, id, normals: !FlatKinds.Contains(kind));
                Console.WriteLine($"  {kind}/{id}: {string.Join(", ", written)}");
                count++;
            }
        }
        // şekil dili varyantları (karar 418): art/source/variants/<stil>/{hulls,parts}
        var varRoot = Path.Combine(root, "art", "source", "variants");
        if (Directory.Exists(varRoot))
            foreach (var styleDir in Directory.GetDirectories(varRoot).OrderBy(p => p, StringComparer.Ordinal))
                foreach (var kind in new[] { "hulls", "parts" })
                {
                    var srcDir = Path.Combine(styleDir, kind);
                    if (!Directory.Exists(srcDir)) continue;
                    var outDir = Path.Combine(root, "game", "assets", "sprites", "variants", Path.GetFileName(styleDir), kind);
                    Directory.CreateDirectory(outDir);
                    foreach (var svgPath in Directory.GetFiles(srcDir, "*.svg").OrderBy(p => p, StringComparer.Ordinal))
                    {
                        string id = Path.GetFileNameWithoutExtension(svgPath);
                        if (only is not null && id != only) continue;
                        ExportOne(svgPath, outDir, id);
                        count++;
                    }
                }
        Console.WriteLine($"Bitti: {count} çizim dışa aktarıldı, {problems} sorun.");
        return problems == 0 ? 0 : 1;
    }

    /// <summary>
    /// Parçaların yüksek çözünürlüklü seti (v0.48): 1 hücre = 64 piksel, yalnız "@2x" adlı dosyalar,
    /// game/assets/sprites_hd/{parts,variants/&lt;stil&gt;/parts}. Ardından tools/artgen/polish.py hacim ve gölge ekler.
    /// </summary>
    private static int ExportHd(string root)
    {
        Scale = 2; NormalMap.BevelRadius *= 2; NoHalf = true;
        int n = 0;
        var jobs = new List<(string src, string dst)> { (Path.Combine(root, "art", "source", "parts"), Path.Combine(root, "game", "assets", "sprites_hd", "parts")) };
        var varRoot = Path.Combine(root, "art", "source", "variants");
        if (Directory.Exists(varRoot))
            foreach (var styleDir in Directory.GetDirectories(varRoot))
                jobs.Add((Path.Combine(styleDir, "parts"), Path.Combine(root, "game", "assets", "sprites_hd", "variants", Path.GetFileName(styleDir), "parts")));
        foreach (var (src, dst) in jobs)
        {
            if (!Directory.Exists(src)) continue;
            Directory.CreateDirectory(dst);
            foreach (var svgPath in Directory.GetFiles(src, "*.svg").OrderBy(p => p, StringComparer.Ordinal))
            {
                ExportOne(svgPath, dst, Path.GetFileNameWithoutExtension(svgPath));
                n++;
            }
        }
        Console.WriteLine($"Bitti: {n} parça çizimi (64 px/hücre).");
        return 0;
    }

    private static int Scale = 1;
    private static bool NoHalf;

    private static bool ValidName(string id) => id.Length > 0 && id.All(c => c is >= 'a' and <= 'z' or >= '0' and <= '9' or '_');

    /// <summary>Önizleme için: bir klasördeki SVG'leri (alt klasörler dahil) aynı düzende PNG'ye çevirir.</summary>
    private static int RenderDir(string src, string dst)
    {
        int n = 0;
        foreach (var svgPath in Directory.GetFiles(src, "*.svg", SearchOption.AllDirectories).OrderBy(p => p, StringComparer.Ordinal))
        {
            var rel = Path.GetDirectoryName(Path.GetRelativePath(src, svgPath)) ?? "";
            var outDir = Path.Combine(dst, rel);
            Directory.CreateDirectory(outDir);
            ExportOne(svgPath, outDir, Path.GetFileNameWithoutExtension(svgPath), normals: false);
            n++;
        }
        Console.WriteLine($"Bitti: {n} çizim.");
        return 0;
    }

    private static List<string> ExportOne(string svgPath, string outDir, string id, bool normals = true)
    {
        var doc = XDocument.Load(svgPath);
        var written = new List<string>();

        bool hasEmit = FindLayer(doc, "emit") is not null;
        bool hasDmg = FindLayer(doc, "dmg") is not null;

        // Ana görüntü: hasar katmanı hariç.
        using var main = Render(WithLayers(doc, hide: new[] { "dmg" }));
        Save(main, outDir, id, "", written);

        if (normals)
        {
            using var normal = NormalMap.FromImage(main);
            Save(normal, outDir, id, "_n", written);
        }

        if (hasEmit)
        {
            using var emit = Render(OnlyLayer(doc, "emit"));
            Save(emit, outDir, id, "_emit", written);
        }
        if (hasDmg)
        {
            using var dmg = Render(WithLayers(doc, hide: Array.Empty<string>()));
            Save(dmg, outDir, id, "_dmg", written);
        }
        return written;
    }

    private static readonly XNamespace Inkscape = "http://www.inkscape.org/namespaces/inkscape";

    /// <summary>Katman adı: üst düzey grubun id'si ya da Inkscape katman etiketi (emit, dmg).</summary>
    private static string? LayerName(XElement e) =>
        (string?)e.Attribute(Inkscape + "label") ?? (string?)e.Attribute("id");

    private static XElement? FindLayer(XDocument doc, string layerId) =>
        doc.Root!.Elements().FirstOrDefault(e => LayerName(e) == layerId);

    private static XDocument WithLayers(XDocument doc, string[] hide)
    {
        var copy = new XDocument(doc);
        foreach (var e in copy.Root!.Elements().Where(e => hide.Contains(LayerName(e))).ToList())
            e.Remove();
        return copy;
    }

    private static XDocument OnlyLayer(XDocument doc, string layerId)
    {
        var copy = new XDocument(doc);
        foreach (var e in copy.Root!.Elements().ToList())
        {
            if (e.Name.LocalName == "defs") continue;
            if (e.Name.LocalName is "namedview" or "metadata") continue;
            if (LayerName(e) != layerId) e.Remove();
        }
        return copy;
    }

    /// <summary>SVG'yi @2x boyutta, çevresine saydam pay ekleyerek çizer.</summary>
    private static SKBitmap Render(XDocument doc)
    {
        using var svg = new SKSvg();
        using (var ms = new MemoryStream())
        {
            doc.Save(ms);
            ms.Position = 0;
            svg.Load(ms);
        }
        var pic = svg.Picture ?? throw new InvalidOperationException("SVG okunamadı.");
        var (w, h) = SvgSize(doc);

        var bmp = new SKBitmap(new SKImageInfo((w + 2 * Pad2x) * Scale, (h + 2 * Pad2x) * Scale, SKColorType.Rgba8888, SKAlphaType.Unpremul));
        using var canvas = new SKCanvas(bmp);
        canvas.Clear(SKColors.Transparent);
        canvas.Scale(Scale);
        canvas.Translate(Pad2x, Pad2x);
        canvas.DrawPicture(pic);
        canvas.Flush();
        return bmp;
    }

    public static (int w, int h) SvgSize(XDocument doc)
    {
        var r = doc.Root!;
        int w = ParsePx((string?)r.Attribute("width"));
        int h = ParsePx((string?)r.Attribute("height"));
        if (w <= 0 || h <= 0) throw new InvalidOperationException("SVG'de width/height piksel (px) olarak belirtilmeli (Inkscape: Belge Özellikleri > birim px).");
        return (w, h);
    }

    private static int ParsePx(string? s)
    {
        if (string.IsNullOrWhiteSpace(s)) return 0;
        s = s.Trim().Replace("px", "");
        return double.TryParse(s, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var v)
            ? (int)Math.Round(v) : 0;
    }

    private static void Save(SKBitmap bmp2x, string outDir, string id, string suffix, List<string> written)
    {
        Write(bmp2x, Path.Combine(outDir, $"{id}{suffix}@2x.png"));
        written.Add(suffix == "" ? "renk" : suffix.TrimStart('_'));
        if (NoHalf) return;
        using var half = bmp2x.Resize(new SKImageInfo(bmp2x.Width / 2, bmp2x.Height / 2, bmp2x.ColorType, bmp2x.AlphaType),
            new SKSamplingOptions(SKCubicResampler.Mitchell));
        Write(half, Path.Combine(outDir, $"{id}{suffix}@1x.png"));
    }

    private static void Write(SKBitmap bmp, string path)
    {
        using var img = SKImage.FromBitmap(bmp);
        using var data = img.Encode(SKEncodedImageFormat.Png, 100);
        using var fs = File.Create(path);
        data.SaveTo(fs);
    }

    // ------------------------------------------------------------------ check

    private static int Check(string root)
    {
        int errors = 0, warnings = 0;
        foreach (var kind in new[] { "hulls", "parts" }) // veri kaydı olan türler
        {
            var dataDir = Path.Combine(root, "game", "data", kind);
            var srcDir = Path.Combine(root, "art", "source", kind);
            var records = Directory.Exists(dataDir)
                ? Directory.GetFiles(dataDir, "*.json").ToDictionary(f => Path.GetFileNameWithoutExtension(f)!, f => JsonDocument.Parse(File.ReadAllText(f)).RootElement.Clone())
                : new Dictionary<string, JsonElement>();
            var svgs = Directory.Exists(srcDir)
                ? Directory.GetFiles(srcDir, "*.svg").ToDictionary(f => Path.GetFileNameWithoutExtension(f)!, f => f)
                : new Dictionary<string, string>();

            foreach (var (id, rec) in records.OrderBy(k => k.Key))
            {
                if (!svgs.TryGetValue(id, out var svg))
                {
                    Console.WriteLine($"  uyarı  {kind}/{id}: çizim yok (yer tutucu kutu kullanılır)");
                    warnings++;
                    continue;
                }
                var (ew, eh) = ExpectedSize(kind, rec);
                var (w, h) = SvgSize(XDocument.Load(svg));
                if (w != ew || h != eh)
                {
                    Console.WriteLine($"  HATA   {kind}/{id}.svg boyutu {w}x{h}, olması gereken {ew}x{eh} (hücre başına {CellPx2x} px)");
                    errors++;
                }
                else Console.WriteLine($"  tamam  {kind}/{id}");
            }
            foreach (var id in svgs.Keys.Where(k => !records.ContainsKey(k)).OrderBy(k => k))
            {
                Console.WriteLine($"  uyarı  {kind}/{id}.svg: bu kimlikte veri kaydı yok");
                warnings++;
            }
        }
        Console.WriteLine($"Kontrol: {errors} hata, {warnings} uyarı.");
        return errors == 0 ? 0 : 1;
    }

    private static (int w, int h) ExpectedSize(string kind, JsonElement rec)
    {
        if (kind == "hulls")
        {
            var rows = rec.GetProperty("layout").EnumerateArray().Select(r => r.GetString() ?? "").ToList();
            return (rows.Max(r => r.Length) * CellPx2x, rows.Count * CellPx2x);
        }
        int cw = rec.TryGetProperty("width", out var wEl) ? wEl.GetInt32() : 1;
        int ch = rec.TryGetProperty("height", out var hEl) ? hEl.GetInt32() : 1;
        return (cw * CellPx2x, ch * CellPx2x);
    }
}
