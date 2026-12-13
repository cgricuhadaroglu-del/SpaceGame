using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Uzay.Sim;
using Uzay.Sim.Data;
using Uzay.Sim.World;

namespace Uzay.Game;

/// <summary>
/// Ansiklopedi (karar 335, 460): keşfettikçe açılan resimli kartlar. Solda kategoriye göre liste,
/// sağda büyük çizim + başlık + düz, kuru metin (karar 371). Açılmamış kart "???" görünür.
/// </summary>
public partial class CodexScreen : CanvasLayer
{
    private sealed record Card(string Id, string Category, string Title, string Text, Func<Texture2D?> Art, Color? Disc);

    private Simulation _sim = null!;
    private GameCatalog _catalog = null!;
    private Control _root = null!;
    private Tree _list = null!;
    private Label _title = null!, _body = null!, _progress = null!, _head = null!, _help = null!;
    private Button _close = null!;
    private Control _art = null!;
    private Card? _shown;
    private bool _shownLocked;
    private readonly List<Card> _cards = new();

    public event Action? Closed;
    public bool IsOpen => _root.Visible;

    public override void _Ready()
    {
        Layer = 26;
        _root = new Control { AnchorRight = 1, AnchorBottom = 1, Visible = false, MouseFilter = Control.MouseFilterEnum.Stop };
        AddChild(_root);
        var dim = new ColorRect { AnchorRight = 1, AnchorBottom = 1, Color = new Color(0.03f, 0.03f, 0.06f, 0.82f) };
        _root.AddChild(dim);

        var panel = new PanelContainer { AnchorLeft = 0.5f, AnchorRight = 0.5f, AnchorTop = 0.5f, AnchorBottom = 0.5f,
            OffsetLeft = -620, OffsetRight = 620, OffsetTop = -380, OffsetBottom = 380 };
        Paper.Apply(panel);
        _root.AddChild(panel);
        var v = new VBoxContainer();
        v.AddThemeConstantOverride("separation", 10);
        panel.AddChild(v);

        var head = new HBoxContainer();
        head.AddThemeConstantOverride("separation", 16);
        v.AddChild(head);
        _head = Paper.Title("", 30);
        head.AddChild(_head);
        _progress = new Label { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, VerticalAlignment = VerticalAlignment.Center };
        head.AddChild(_progress);
        _close = Paper.Button("", Close, expand: false);
        head.AddChild(_close);
        _help = new Label { Modulate = new Color(1, 1, 1, 0.75f) };
        v.AddChild(_help);

        var h = new HBoxContainer { SizeFlagsVertical = Control.SizeFlags.ExpandFill };
        h.AddThemeConstantOverride("separation", 18);
        v.AddChild(h);

        _list = new Tree { HideRoot = true, CustomMinimumSize = new Vector2(360, 0), SizeFlagsVertical = Control.SizeFlags.ExpandFill };
        _list.AddThemeColorOverride("font_color", Paper.Ink);
        _list.AddThemeColorOverride("font_selected_color", Paper.Ink);
        var bg = new StyleBoxFlat { BgColor = new Color(0.98f, 0.95f, 0.88f), BorderColor = new Color(Paper.Ink, 0.5f) };
        bg.SetBorderWidthAll(1);
        bg.SetContentMarginAll(6);
        _list.AddThemeStyleboxOverride("panel", bg);
        var sel = new StyleBoxFlat { BgColor = new Color(0.88f, 0.7f, 0.4f, 0.6f) };
        _list.AddThemeStyleboxOverride("selected", sel);
        _list.AddThemeStyleboxOverride("selected_focus", sel);
        _list.ItemSelected += () => { if (_list.GetSelected()?.GetMetadata(0).AsString() is { Length: > 0 } id) ShowCard(id); };
        h.AddChild(_list);

        var right = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        right.AddThemeConstantOverride("separation", 12);
        h.AddChild(right);
        _art = new Control { CustomMinimumSize = new Vector2(0, 360), ClipContents = true };
        _art.Draw += DrawArt;
        right.AddChild(_art);
        _title = Paper.Title("", 28);
        right.AddChild(_title);
        _body = new Label { AutowrapMode = TextServer.AutowrapMode.WordSmart, SizeFlagsVertical = Control.SizeFlags.ExpandFill };
        _body.AddThemeFontSizeOverride("font_size", 18);
        right.AddChild(_body);
    }

    public void Open(Simulation sim, GameCatalog catalog)
    {
        _sim = sim;
        _catalog = catalog;
        // metinler açılışta: dil ayarı _Ready'den sonra uygulanıyor
        _head.Text = Tr("CODEX_TITLE");
        _close.Text = Tr("CODEX_CLOSE");
        _help.Text = Tr("CODEX_HELP");
        BuildCards();
        Rebuild();
        _root.Visible = true;
        UiFx.In(_root);
    }

    public void Close()
    {
        if (!_root.Visible) return;
        _root.Visible = false;
        Closed?.Invoke();
    }

    /// <summary>Otomatik deneme: belirli bir kartı göster.</summary>
    public void Select(string id)
    {
        for (var h = _list.GetRoot()?.GetFirstChild(); h is not null; h = h.GetNext())
            for (var it = h.GetFirstChild(); it is not null; it = it.GetNext())
                if (it.GetMetadata(0).AsString() == id) { it.Select(0); _list.ScrollToItem(it); }
        ShowCard(id);
    }

    private void BuildCards()
    {
        _cards.Clear();
        var g = _sim.Galaxy.Def;
        foreach (var f in g.Factions.Where(f => f.Kind != FactionKind.None))
        {
            string hull = f.Kind == FactionKind.Pirate ? "hull_scout" : "hull_hauler";
            string style = f.ArtStyle ?? "";
            _cards.Add(new Card("faction:" + f.Id, "faction", Tr(f.NameKey), Tr($"CODEX_FACTION_{f.Id.ToUpperInvariant()}_TEXT"),
                () => ShipArt.Hull(hull, style)?.Lit.DiffuseTexture, null));
        }
        foreach (var sp in g.Species)
            _cards.Add(new Card("species:" + sp.Id, "species", Tr(sp.NameKey), Tr($"CODEX_SPECIES_{sp.Id.ToUpperInvariant()}_TEXT"),
                () => sp.Id == "orun" ? ShipArt.World("stations", "station_alien")?.Lit.DiffuseTexture : ShipArt.Icon("goods_void_shard"), new Color(sp.Color)));
        _cards.Add(Site("scan", () => ShipArt.Part("scanner")?.Lit.DiffuseTexture));
        _cards.Add(Site("rare", () => ShipArt.Icon("goods_void_shard")));
        _cards.Add(Site("gate", () => ShipArt.World("gates", "gate_ring")?.Lit.DiffuseTexture));
        _cards.Add(Site("nest", () => ShipArt.Hull("hull_nest", "korsan")?.Lit.DiffuseTexture));
        _cards.Add(Site("asteroids", () => ShipArt.Icon("goods_iron_ore")));
        _cards.Add(Site("inscription", () => ShipArt.World("gates", "gate_ring")?.Lit.DiffuseTexture));
        _cards.Add(Site("ruin", () => null));
        _cards.Add(Site("silent_gate", () => ShipArt.World("gates", "gate_ring")?.Lit.DiffuseTexture));
        _cards.Add(Site("broken_ring", () => null));
        _cards.Add(Site("sun_cage", () => null));
        _cards.Add(Site("radiation", () => null));
        _cards.Add(Site("storm", () => null));
        _cards.Add(Site("anomaly", () => ShipArt.Part("scanner")?.Lit.DiffuseTexture));
        // benzersiz olaylar (kullanıcı 13.12): bulununca açılır
        foreach (var u in Uniques.Defs)
            _cards.Add(new Card("unique:" + u.Id, "unique", Tr("UNIQUE_" + u.Id.ToUpperInvariant()), Tr("UNIQUE_" + u.Id.ToUpperInvariant() + "_TEXT")
                + (u.Part is { } up ? "\n\n" + string.Format(Tr("UNIQUE_REWARD_PART"), PartNames.Name(up)) : "")
                + (u.Title is { } ut ? "\n" + string.Format(Tr("UNIQUE_REWARD_TITLE"), Tr("TITLE_" + ut.ToUpperInvariant())) : ""),
                () => u.Part is { } pp && _catalog.Parts.TryGetValue(pp, out var pd) ? ShipArt.Part(pd.Art)?.Lit.DiffuseTexture : null, new Color(1f, 0.45f, 0.85f)));
        // kronikler ve ırk tarihleri (ana hikâye): Hane bölgesindeki kalıntı/yazıt okununca, ırk kartları hikâye adımıyla açılır
        foreach (var rid in new[] { "ennari", "ash", "orun", "tally", "azure", "amber", "pirates", "choir", "debt", "slow", "carriers" })
            _cards.Add(new Card("lore:race_" + rid, "lore", Tr("CODEX_LORE_RACE_" + rid.ToUpperInvariant()), Tr("CODEX_LORE_RACE_" + rid.ToUpperInvariant() + "_TEXT"),
                () => null, new Color(0.85f, 0.7f, 0.35f)));
        foreach (var hid in KeeperHouses.Ids)
        {
            string H = "CODEX_LORE_HOUSE_" + hid.ToUpperInvariant();
            _cards.Add(new Card("lore:house_" + hid, "lore", Tr(H), Tr(H + "_TEXT") + "\n\n" + Tr("CODEX_LORE_LOCKED_HINT"), () => null, new Color(0.95f, 0.8f, 0.4f)));
            for (int n = 1; n <= KeeperHouses.Chapters; n++)
                _cards.Add(new Card($"lore:house_{hid}_{n}", "lore", Tr($"{H}_{n}"), Tr($"{H}_{n}_TEXT"), () => null, new Color(0.95f, 0.8f, 0.4f)));
        }
        _cards.Add(Site("ancient_gate", () => ShipArt.World("gates", "gate_ring")?.Lit.DiffuseTexture));
        foreach (var s in g.StarTypes)
            _cards.Add(new Card("star:" + s.Id, "star", Tr($"CODEX_STAR_{s.Id.ToUpperInvariant()}"), Tr($"CODEX_STAR_{s.Id.ToUpperInvariant()}_TEXT"),
                () => null, new Color(s.Color)));
        foreach (var p in g.PlanetTypes)
            _cards.Add(new Card("planet:" + p.Id, "planet", Tr($"CODEX_PLANET_{p.Id.ToUpperInvariant()}"), Tr($"CODEX_PLANET_{p.Id.ToUpperInvariant()}_TEXT"),
                () => ShipArt.World("planets", "planet_" + p.Id)?.Lit.DiffuseTexture, null));
        foreach (var a in g.Archetypes)
            _cards.Add(new Card("station:" + a.Id, "station", Tr($"CODEX_STATION_{a.Id.ToUpperInvariant()}"), Tr($"CODEX_STATION_{a.Id.ToUpperInvariant()}_TEXT"),
                () => ShipArt.World("stations", "station_" + a.Id)?.Lit.DiffuseTexture, null));
        foreach (var h in _catalog.Hulls.Values.Where(h => h.Id != "hull_nest").OrderBy(h => h.Price))
        {
            string key = h.Id.Replace("hull_", "").ToUpperInvariant();
            _cards.Add(new Card("hull:" + h.Id, "hull", Tr("CODEX_HULL_" + key), Tr("CODEX_HULL_" + key + "_TEXT") + "\n\n" +
                string.Format(Tr("CODEX_HULL_STATS"), h.Hp, h.Cargo, h.Price, Tr(h.NpcOnly ? "CODEX_HULL_NPC" : "CODEX_HULL_YARD")),
                () => ShipArt.Hull(h.Id, h.Id == "hull_tower" ? "mavi" : "")?.Lit.DiffuseTexture, null));
        }
        _cards.Add(new Card("crew:crew", "crew", Tr("CODEX_CREW_CREW"), Tr("CODEX_CREW_CREW_TEXT"), () => ShipArt.Icon("ui_cargo"), null));
        foreach (var role in new[] { "pilot", "gunner", "engineer" })
            _cards.Add(new Card("crew:" + role, "crew", Tr("CODEX_CREW_" + role.ToUpperInvariant()), Tr("CODEX_CREW_" + role.ToUpperInvariant() + "_TEXT"), () => null, null));
        _cards.Add(new Card("crew:agents", "crew", Tr("CODEX_CREW_AGENTS"), Tr("CODEX_CREW_AGENTS_TEXT"), () => null, null));
        _cards.Add(Site("nebula_ion", () => null));
        _cards.Add(Site("nebula_dust", () => null));
        _cards.Add(Site("tower", () => ShipArt.Hull("hull_tower", "mavi")?.Lit.DiffuseTexture));
        _cards.Add(Site("beacon", () => null));
        foreach (var good in _sim.Economy.Goods.Select(x => x.Id))
            _cards.Add(new Card("good:" + good, "good", Tr("GOOD_" + good.ToUpperInvariant()), Tr($"CODEX_GOOD_{good.ToUpperInvariant()}_TEXT"),
                () => ShipArt.Icon("goods_" + good), null));
        foreach (var part in _catalog.Parts.Values.Where(p => !Uzay.Sim.Data.Variants.IsVariant(p.Id)).OrderBy(p => p.Id))
            _cards.Add(new Card("part:" + part.Id, "part", PartNames.Name(part.Id), PartText(part),
                () => ShipArt.Part(part.Art)?.Lit.DiffuseTexture, null));
    }

    private Card Site(string id, Func<Texture2D?> art) =>
        new("site:" + id, "site", Tr($"CODEX_SITE_{id.ToUpperInvariant()}"), Tr($"CODEX_SITE_{id.ToUpperInvariant()}_TEXT"), art, null);

    private string PartText(PartDef p)
    {
        var lines = new List<string>
        {
            string.Format(Tr("CODEX_PART_STATS"), p.Width, p.Height, p.Mass.ToString("0.#"), p.Hp.ToString("0"), p.Price.ToString("0")),
        };
        if (p.Damage > 0) lines.Add(string.Format(Tr("CODEX_PART_WEAPON"), p.Damage.ToString("0.#"), p.FireRate.ToString("0.#"), p.Range.ToString("0")));
        if (p.DamageType == Uzay.Sim.Data.DamageType.Explosive) lines.Add(Tr("CODEX_PART_EXPLOSIVE"));
        if (p.Pellets > 1) lines.Add(string.Format(Tr("CODEX_PART_PELLETS"), p.Pellets, p.Spread));
        if (p.ExplosiveResist < 1) lines.Add(string.Format(Tr("CODEX_PART_REACTIVE"), p.ExplosiveResist * 100));
        if (p.PowerOutput > 0 || p.PowerDraw > 0) lines.Add(string.Format(Tr("CODEX_PART_POWER"), p.PowerOutput.ToString("0.#"), p.PowerDraw.ToString("0.#")));
        return string.Join("\n", lines);
    }

    private void Rebuild()
    {
        _list.Clear();
        var root = _list.CreateItem();
        int open = 0;
        string? first = null;
        foreach (var cat in Codex.Categories)
        {
            var cards = _cards.Where(c => c.Category == cat).ToList();
            if (cards.Count == 0) continue;
            int n = cards.Count(c => Codex.IsUnlocked(_sim, c.Id));
            var head = _list.CreateItem(root);
            head.SetText(0, $"{Tr("CODEX_CAT_" + cat.ToUpperInvariant())}  ({n}/{cards.Count})");
            head.SetSelectable(0, false);
            head.SetCustomColor(0, new Color(0.45f, 0.25f, 0.08f));
            foreach (var c in cards)
            {
                bool on = Codex.IsUnlocked(_sim, c.Id);
                var it = _list.CreateItem(head);
                it.SetText(0, on ? c.Title : "???");
                it.SetMetadata(0, c.Id);
                if (!on) it.SetCustomColor(0, new Color(Paper.Ink, 0.4f));
                if (on) { open++; first ??= c.Id; }
            }
        }
        _progress.Text = string.Format(Tr("CODEX_PROGRESS"), open, _cards.Count);
        ShowCard(first ?? _cards.FirstOrDefault()?.Id ?? "");
    }

    private void ShowCard(string id)
    {
        _shown = _cards.FirstOrDefault(c => c.Id == id);
        if (_shown is null) return;
        _shownLocked = !Codex.IsUnlocked(_sim, id);
        _title.Text = _shownLocked ? "???" : _shown.Title;
        _body.Text = _shownLocked ? Tr("CODEX_LOCKED") : _shown.Text;
        _art.QueueRedraw();
    }

    private void DrawArt()
    {
        var size = _art.Size;
        // kart zemini: koyu uzay paneli, kâğıt çerçeve içinde
        _art.DrawRect(new Rect2(Vector2.Zero, size), new Color(0.07f, 0.08f, 0.13f));
        var rng = new RandomNumberGenerator { Seed = 7 };
        for (int i = 0; i < 90; i++)
            _art.DrawCircle(new Vector2(rng.Randf() * size.X, rng.Randf() * size.Y), rng.Randf() * 1.3f + 0.3f, new Color(1, 1, 1, rng.Randf() * 0.5f + 0.2f));
        _art.DrawRect(new Rect2(Vector2.Zero, size), Paper.Ink, false, 3);
        if (_shown is null) return;

        var c = size / 2;
        var tint = _shownLocked ? new Color(0, 0, 0, 0.92f) : Colors.White;
        if (!_shownLocked && _shown.Id.StartsWith("faction:") && _sim.Galaxy.Def.Factions.FirstOrDefault(x => "faction:" + x.Id == _shown.Id) is { } fac)
        {
            // taraf kartı (sanat turu v0.44): taraf renginde bulut + o tarafın gemilerinden kama düzeni
            var fc = new Color(fac.Color);
            for (int i = 7; i >= 1; i--) _art.DrawCircle(c + new Vector2(60, -10), 40 + i * 34, new Color(fc, 0.035f));
            for (int i = 5; i >= 1; i--) _art.DrawCircle(c + new Vector2(-180, 70), 30 + i * 26, new Color(fc.Lerp(Colors.White, 0.3f), 0.025f));
            string st = fac.ArtStyle ?? "";
            bool pir = fac.Kind == FactionKind.Pirate;
            (string hull, Vector2 off, float k)[] wing = pir
                ? new[] { ("hull_scout", new Vector2(-230, -95), 0.55f), ("hull_scout", new Vector2(-250, 85), 0.55f), ("hull_corvette", new Vector2(-90, 0), 0.7f), ("hull_destroyer", new Vector2(150, -5), 0.85f) }
                : new[] { ("hull_scout", new Vector2(-250, -100), 0.5f), ("hull_hauler", new Vector2(-240, 80), 0.5f), ("hull_frigate", new Vector2(-70, -75), 0.6f), ("hull_destroyer", new Vector2(-60, 85), 0.6f), ("hull_cruiser", new Vector2(160, 0), 0.72f) };
            foreach (var (hull, off, k) in wing)
            {
                if (ShipArt.Hull(hull, st)?.Lit.DiffuseTexture is not { } ht) continue;
                var d2 = ht.GetSize() * k;
                var at = c + off;
                // motor izi
                for (int i = 0; i < 10; i++) _art.DrawCircle(at - new Vector2(d2.X / 2 + i * 9, 0), Mathf.Max(1, d2.Y * 0.09f - i * 0.6f), new Color(fc.Lerp(Colors.White, 0.5f), 0.22f - i * 0.02f));
                _art.DrawTextureRect(ht, new Rect2(at - d2 / 2, d2), false);
            }
            _art.DrawRect(new Rect2(0, size.Y - 8, size.X, 8), fc);
        }
        else if (_shown.Disc is { } col)
        {
            // yıldız: parlama halkaları + disk
            var dc = _shownLocked ? new Color(0.15f, 0.15f, 0.18f) : col;
            for (int i = 6; i >= 1; i--) _art.DrawCircle(c, 60 + i * 18, new Color(dc, 0.05f));
            _art.DrawCircle(c, 70, dc);
            _art.DrawCircle(c - new Vector2(18, 18), 28, new Color(1, 1, 1, _shownLocked ? 0 : 0.35f));
        }
        else if (_shown.Art() is { } tex)
        {
            var ts = tex.GetSize();
            float s = Mathf.Min((size.Y - 40) / ts.Y, (size.X - 40) / ts.X);
            s = Mathf.Min(s, 4f);
            var d = ts * s;
            _art.DrawTextureRect(tex, new Rect2(c - d / 2, d), false, tint);
        }
        if (_shownLocked)
        {
            var font = ThemeDB.FallbackFont;
            _art.DrawString(font, c + new Vector2(-40, 24), "?", HorizontalAlignment.Center, 80, 96, new Color(0.9f, 0.85f, 0.7f, 0.6f));
        }
    }
}
