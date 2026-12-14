using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Uzay.Sim;
using Uzay.Sim.World;

namespace Uzay.Game;

/// <summary>Hikâye metin yardımcıları: anahtar → yay, {0} yer tutucusu, adım başlığı ve yol ipucu.</summary>
public static class StoryText
{
    private static Dictionary<string, string>? _arcOfKey;

    /// <summary>Satır anahtarının ait olduğu yay (metindeki {0} o yayın hedef sistemiyle doldurulur).</summary>
    public static string ArcOf(string key)
    {
        if (_arcOfKey is null)
        {
            _arcOfKey = new();
            foreach (var a in StoryBook.Arcs)
                foreach (var st in a.Steps)
                {
                    _arcOfKey["MS_" + st.Id.ToUpperInvariant() + "_TEXT"] = a.Id;
                    foreach (var l in (st.Say ?? new()).Concat(st.Done ?? new()).Concat(st.Choice?.SelectMany(o => o.Then ?? new()) ?? Enumerable.Empty<StoryLine>()))
                        _arcOfKey.TryAdd(l.Key, a.Id);
                }
        }
        return _arcOfKey.TryGetValue(key, out var id) ? id : MainStory.MainId;
    }

    public static string Fill(Simulation sim, string key)
    {
        string text = TranslationServer.Translate(key);
        if (!text.Contains("{0}")) return text;
        var s = MainStory.State(sim, ArcOf(key));
        int sys = MainStory.TargetSystem(sim, s);
        string name = sys >= 0 ? sim.Galaxy[sys].Name : "?";
        return text.Replace("{0}", name);
    }

    public static string StepTitle(string entryId)
    {
        var parts = entryId.Split('|');
        return parts.Length < 2 ? "" : TranslationServer.Translate("MS_" + parts[1].ToUpperInvariant() + "_TITLE");
    }

    /// <summary>İpucu: adım metni + bitirme yolları (rol, ilerleme, eksik rol eşyası).</summary>
    public static string StepTip(Simulation sim, string entryId)
    {
        var parts = entryId.Split('|');
        if (parts.Length < 2) return "";
        string arcId = parts[0];
        var lines = new List<string> { Fill(sim, "MS_" + parts[1].ToUpperInvariant() + "_TEXT"), "", TranslationServer.Translate("MS_WAYS") };
        var s = MainStory.State(sim, arcId);
        foreach (var (alt, done, need, _) in MainStory.AltStatus(sim, arcId))
            lines.Add("• " + AltLine(sim, s, alt, done, need));
        return string.Join("\n", lines);
    }

    public static string AltLine(Simulation sim, ArcState? s, StoryAlt a, float done, float need)
    {
        string T(string k) => TranslationServer.Translate(k);
        int sys = s is null ? -1 : MainStory.Resolve(sim, s, a.System);
        string sysName = sys >= 0 ? sim.Galaxy[sys].Name : "";
        string good = string.IsNullOrEmpty(a.Good) ? "" : T("GOOD_" + a.Good.ToUpperInvariant());
        string key = a.Type switch
        {
            "kill" when a.Faction == "ash" => string.IsNullOrEmpty(a.System) ? "MS_ALT_KILL_ASH" : "MS_ALT_KILL_ASH_IN",
            "kill" => string.IsNullOrEmpty(a.System) ? "MS_ALT_KILL_ANY" : "MS_ALT_KILL",
            "dock" when a.Station == "alien" => "MS_ALT_DOCK_ALIEN",
            "career" => "MS_ALT_CAREER_" + a.Key.ToUpperInvariant(),
            "tech" => "MS_ALT_TECH_" + Math.Clamp((int)a.Amount, 1, 5),
            _ => "MS_ALT_" + a.Type.ToUpperInvariant(),
        };
        string text;
        try { text = string.Format(T(key), done, need, good, sysName); } catch (FormatException) { text = T(key); }
        string role = a.Role is "any" or "" ? "" : "[" + T("MS_ROLE_" + a.Role.ToUpperInvariant()) + "] ";
        string gear = string.IsNullOrEmpty(a.Gear) ? "" : "  (" + string.Format(T("MS_ALT_GEAR"), GearName(a.Gear)) + (MainStory.HasGear(sim, a.Gear) ? " ✓" : "") + ")";
        return role + text + gear;
    }

    /// <summary>Rol eşyası etiketinin okunur adı: o etiketi taşıyan temel parçanın adı.</summary>
    public static string GearName(string tag)
    {
        string id = tag switch
        {
            "archaeology" => "archaeology_kit", "xeno" => "xeno_decoder", "probe" => "probe_launcher", "market" => "market_link",
            "survey" => "survey_scanner", "lab" => "analysis_lab", "smuggler" => "smuggler_hold", _ => tag,
        };
        return PartNames.Name(id);
    }
}

/// <summary>
/// Ana hikâye arayüzü (kullanıcı 13.12 19:27Z: oyun ana hikâyeye yönlendirsin; "hikâye çok canlı olmalı").
/// Alt ortada diyalog kartı: konuşanın koddan çizilmiş yer tutucu portresi (karar 430'a dek), adı, metni, Devam (Enter).
/// Seçim adımında seçim kartı (seçenekler ipucunda sonuçlarıyla; şartı tutmayan gri ve nedenli).
/// Ödeme yolu varsa "N kr öde" düğmesi. Adım/kronik bildirimi üstte kısa yazı. Oyun durmaz (gerçek zaman + duraklat).
/// </summary>
public partial class MainStoryUi : Control
{
    private Simulation? _sim;
    private readonly Queue<StoryLine> _queue = new();
    private PanelContainer _card = null!;
    private StoryPortrait _portrait = null!;
    private Label _name = null!;
    private RichTextLabel _text = null!;
    private Button _next = null!;
    private Label _act = null!;
    private float _actTime;
    private PanelContainer _choice = null!;
    private VBoxContainer _choiceBox = null!;
    private string _choiceSig = "";
    private HBoxContainer _pay = null!;
    private string _paySig = "";
    private Label _toast = null!;
    private float _toastTime;
    private Label _atmo = null!;
    private float _atmoTime;
    private ColorRect _tint = null!;
    private string _mood = "";
    private float _poll;

    public override void _Ready()
    {
        SetAnchorsPreset(LayoutPreset.FullRect);
        MouseFilter = MouseFilterEnum.Ignore;

        // bölge havası: uzaylı bölgede ekranın hafif renk tonu (Mood) ve üstte ortam satırı (atmo)
        _tint = new ColorRect { MouseFilter = MouseFilterEnum.Ignore, Color = new Color(0, 0, 0, 0) };
        _tint.SetAnchorsPreset(LayoutPreset.FullRect);
        AddChild(_tint);
        _atmo = new Label { HorizontalAlignment = HorizontalAlignment.Center, Visible = false, MouseFilter = MouseFilterEnum.Ignore,
            AutowrapMode = TextServer.AutowrapMode.WordSmart };
        _atmo.SetAnchorsPreset(LayoutPreset.CenterTop);
        _atmo.OffsetTop = 172; _atmo.OffsetLeft = -420; _atmo.OffsetRight = 420;
        _atmo.AddThemeFontSizeOverride("font_size", 18);
        _atmo.AddThemeColorOverride("font_outline_color", new Color(0, 0, 0, 0.85f));
        _atmo.AddThemeConstantOverride("outline_size", 5);
        AddChild(_atmo);

        _act = new Label { HorizontalAlignment = HorizontalAlignment.Center, Visible = false, MouseFilter = MouseFilterEnum.Ignore };
        _act.SetAnchorsPreset(LayoutPreset.CenterTop);
        _act.OffsetTop = 120; _act.OffsetLeft = -400; _act.OffsetRight = 400;
        _act.AddThemeFontSizeOverride("font_size", 34);
        _act.AddThemeColorOverride("font_color", new Color(1f, 0.82f, 0.45f));
        _act.AddThemeColorOverride("font_outline_color", new Color(0, 0, 0, 0.8f));
        _act.AddThemeConstantOverride("outline_size", 6);
        AddChild(_act);

        _toast = new Label { HorizontalAlignment = HorizontalAlignment.Center, Visible = false, MouseFilter = MouseFilterEnum.Ignore };
        _toast.SetAnchorsPreset(LayoutPreset.CenterTop);
        _toast.OffsetTop = 74; _toast.OffsetLeft = -360; _toast.OffsetRight = 360;
        _toast.AddThemeFontSizeOverride("font_size", 18);
        _toast.AddThemeColorOverride("font_color", new Color(1f, 0.9f, 0.6f));
        _toast.AddThemeColorOverride("font_outline_color", new Color(0, 0, 0, 0.8f));
        _toast.AddThemeConstantOverride("outline_size", 4);
        AddChild(_toast);

        _card = Panel(new Color(0.95f, 0.72f, 0.35f, 0.8f));
        _card.SetAnchorsPreset(LayoutPreset.CenterBottom);
        _card.GrowHorizontal = GrowDirection.Both; _card.GrowVertical = GrowDirection.Begin;
        _card.OffsetLeft = -380; _card.OffsetRight = 380; _card.OffsetBottom = -96;
        _card.Visible = false;
        AddChild(_card);
        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", 12);
        _card.AddChild(row);
        _portrait = new StoryPortrait { CustomMinimumSize = new Vector2(104, 120) };
        row.AddChild(_portrait);
        var col = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        row.AddChild(col);
        _name = new Label();
        _name.AddThemeFontSizeOverride("font_size", 17);
        _name.AddThemeColorOverride("font_color", new Color(1f, 0.8f, 0.45f));
        col.AddChild(_name);
        _text = new RichTextLabel { FitContent = true, ScrollActive = false, CustomMinimumSize = new Vector2(560, 64), SizeFlagsHorizontal = SizeFlags.ExpandFill };
        _text.AddThemeFontSizeOverride("normal_font_size", 17);
        col.AddChild(_text);
        _next = new Button { Text = Tr("MS_CONTINUE"), SizeFlagsHorizontal = SizeFlags.ShrinkEnd, FocusMode = FocusModeEnum.None };
        _next.Pressed += Advance;
        col.AddChild(_next);

        _choice = Panel(new Color(1f, 0.6f, 0.3f, 0.9f));
        _choice.SetAnchorsPreset(LayoutPreset.Center);
        _choice.GrowHorizontal = GrowDirection.Both; _choice.GrowVertical = GrowDirection.Both;
        _choice.OffsetLeft = -340; _choice.OffsetRight = 340;
        _choice.Visible = false;
        AddChild(_choice);
        _choiceBox = new VBoxContainer();
        _choiceBox.AddThemeConstantOverride("separation", 6);
        _choice.AddChild(_choiceBox);

        _pay = new HBoxContainer { MouseFilter = MouseFilterEnum.Pass };
        _pay.SetAnchorsPreset(LayoutPreset.CenterBottom);
        _pay.GrowHorizontal = GrowDirection.Both; _pay.GrowVertical = GrowDirection.Begin;
        _pay.OffsetBottom = -60; _pay.OffsetLeft = -300; _pay.OffsetRight = 300;
        _pay.Alignment = BoxContainer.AlignmentMode.Center;
        AddChild(_pay);
    }

    private static PanelContainer Panel(Color border)
    {
        var p = new PanelContainer { MouseFilter = MouseFilterEnum.Stop };
        var st = new StyleBoxFlat { BgColor = new Color(0.06f, 0.06f, 0.08f, 0.93f), BorderColor = border,
            ContentMarginLeft = 12, ContentMarginRight = 12, ContentMarginTop = 10, ContentMarginBottom = 10 };
        st.SetBorderWidthAll(2);
        st.SetCornerRadiusAll(6);
        p.AddThemeStyleboxOverride("panel", st);
        return p;
    }

    public void Bind(Simulation sim)
    {
        if (_sim == sim) return;
        _sim = sim;
        _queue.Clear();
        _card.Visible = false;
        _choiceSig = _paySig = "";
    }

    public override void _UnhandledKeyInput(InputEvent e)
    {
        if (e is InputEventKey { Pressed: true, Echo: false } k && k.Keycode is Key.Enter or Key.KpEnter && _card.Visible)
        {
            Advance();
            GetViewport().SetInputAsHandled();
        }
    }

    public override void _Process(double delta)
    {
        float dt = (float)delta;
        if (_actTime > 0 && (_actTime -= dt) <= 0) _act.Visible = false;
        if (_toastTime > 0 && (_toastTime -= dt) <= 0) _toast.Visible = false;
        if (_atmoTime > 0)
        {
            _atmoTime -= dt;
            _atmo.Modulate = new Color(1, 1, 1, Mathf.Clamp(Mathf.Min(_atmoTime, 8f - _atmoTime), 0f, 1f));
            if (_atmoTime <= 0) _atmo.Visible = false;
        }
        var target = MoodColor(_mood);
        _tint.Color = _tint.Color.Lerp(target, Mathf.Clamp(dt * 1.5f, 0, 1));
        if (_sim is null || !_sim.MainStory.On) { _card.Visible = _choice.Visible = false; return; }
        var st = _sim.MainStory;
        if (MainStory.State(_sim, "main") is { } nms && StoryBook.Get("main") is { } narc && narc.Steps.Count > 0)
            StoryPortrait.NehirGrey = Mathf.Clamp(((float)nms.Step / narc.Steps.Count - 0.5f) * 1.7f, 0f, 0.85f);
        if (st.Lines.Count > 0)
        {
            foreach (var l in st.Lines) _queue.Enqueue(l);
            st.Lines.Clear();
            if (!_card.Visible) Advance();
        }
        if (st.LastDone is { } done)
        {
            st.LastDone = null;
            Toast(string.Format(Tr("MS_STEP_DONE"), StoryText.StepTitle(done)));
            AudioDirector.Ui("ui_confirm");
        }
        if (st.LastChronicle is { } ch)
        {
            st.LastChronicle = null;
            var p = ch.Split('|');
            Toast(string.Format(Tr("MS_CHRONICLE_TOAST"), Tr("CODEX_LORE_HOUSE_" + p[0].ToUpperInvariant()), p.Length > 1 ? p[1] : "?"));
        }
        if ((_poll -= dt) > 0) return;
        _poll = 0.25f;
        _mood = MainStory.MoodHere(_sim);
        UpdateChoice();
        UpdatePay();
    }

    /// <summary>Bölge havasının ekran tonu (çok hafif; oyun okunur kalır).</summary>
    public static Color MoodColor(string mood) => mood switch
    {
        "alien" => new Color(0.35f, 0.15f, 0.55f, 0.09f),
        "warm" => new Color(0.65f, 0.4f, 0.1f, 0.07f),
        "cold" => new Color(0.3f, 0.45f, 0.6f, 0.09f),
        "grief" => new Color(0.25f, 0.22f, 0.3f, 0.12f),
        "machine" => new Color(0.5f, 0.05f, 0.08f, 0.07f),
        "eerie" => new Color(0.15f, 0.45f, 0.3f, 0.08f),
        _ => new Color(0, 0, 0, 0),
    };

    private void Toast(string text)
    {
        _toast.Text = text;
        _toast.Visible = true;
        _toastTime = 4f;
    }

    private void Advance()
    {
        if (_sim is null) return;
        while (_queue.Count > 0)
        {
            var l = _queue.Dequeue();
            if (l.Who == "narrator" && l.Expr is "act" && l.Key.StartsWith("MS_ACT_"))
            {
                _act.Text = Tr(l.Key);
                _act.Visible = true;
                _actTime = 4f;
                AudioDirector.Ui("fanfare");
                continue;
            }
            if (l.Expr == "atmo")
            {
                _atmo.Text = StoryText.Fill(_sim, l.Key);
                _atmo.AddThemeColorOverride("font_color", (MoodColor(_mood) with { A = 1f }).Lightened(0.55f));
                _atmo.Visible = true;
                _atmoTime = 8f;
                continue;
            }
            if (l.Expr is "era" or "ship")
            {
                Toast(Tr(l.Key));
                AudioDirector.Ui("fanfare");
                continue;
            }
            _name.Text = l.Who == "narrator" ? "" : Tr("MS_WHO_" + l.Who.ToUpperInvariant());
            _text.Text = StoryText.Fill(_sim, l.Key);
            _portrait.Set(l.Who, l.Expr);
            _portrait.Visible = l.Who != "narrator";
            _next.Text = Tr("MS_CONTINUE") + (_queue.Count > 0 ? $"  ({_queue.Count})" : "") + "  [Enter]";
            _card.Visible = true;
            AudioDirector.Ui("ui_click");
            return;
        }
        _card.Visible = false;
    }

    private void UpdateChoice()
    {
        var pending = MainStory.PendingChoice(_sim!);
        if (pending is not { } pc || _card.Visible)
        {
            _choice.Visible = false;
            _choiceSig = "";
            return;
        }
        string sig = pc.Arc.Id + "|" + pc.Step.Id + "|" + string.Join(",", pc.Step.Choice!.Select(o => MainStory.CanChoose(_sim!, o)));
        _choice.Visible = true;
        if (sig == _choiceSig) return;
        _choiceSig = sig;
        foreach (var c in _choiceBox.GetChildren()) c.QueueFree();
        var head = new Label { Text = Tr("MS_CHOICE_HEAD") + ": " + Tr("MS_" + pc.Step.Id.ToUpperInvariant() + "_TITLE") };
        head.AddThemeFontSizeOverride("font_size", 20);
        head.AddThemeColorOverride("font_color", new Color(1f, 0.8f, 0.45f));
        _choiceBox.AddChild(head);
        var body = new Label { Text = StoryText.Fill(_sim!, "MS_" + pc.Step.Id.ToUpperInvariant() + "_TEXT"), AutowrapMode = TextServer.AutowrapMode.WordSmart,
            CustomMinimumSize = new Vector2(640, 0) };
        _choiceBox.AddChild(body);
        string P = "MS_" + pc.Step.Id.ToUpperInvariant() + "_OPT_";
        foreach (var o in pc.Step.Choice!)
        {
            bool can = MainStory.CanChoose(_sim!, o);
            string res = Tr(P + o.Id.ToUpperInvariant() + "_TEXT");
            var b = new Button { Text = Tr(P + o.Id.ToUpperInvariant()), Disabled = !can, Alignment = HorizontalAlignment.Left, FocusMode = FocusModeEnum.None,
                TooltipText = res + (can ? "" : "\n" + string.Format(Tr("MS_CHOICE_LOCKED"), RequireText(o.Requires))) };
            b.AddThemeFontSizeOverride("font_size", 17);
            var sub = new Label { Text = "   " + res, AutowrapMode = TextServer.AutowrapMode.WordSmart, CustomMinimumSize = new Vector2(640, 0), Modulate = new Color(1, 1, 1, can ? 0.8f : 0.45f) };
            sub.AddThemeFontSizeOverride("font_size", 14);
            string arc = pc.Arc.Id, id = o.Id;
            b.Pressed += () =>
            {
                bool ok = _sim is not null && MainStory.Choose(_sim, arc, id);
                AudioDirector.Ui(ok ? "ui_confirm" : "ui_error");
                _choiceSig = "";
            };
            _choiceBox.AddChild(b);
            _choiceBox.AddChild(sub);
        }
    }

    private string RequireText(string req)
    {
        if (req.StartsWith("credits:")) return string.Format(Tr("MS_REQ_CREDITS"), req[8..]);
        if (req.StartsWith("rep_both:")) return string.Format(Tr("MS_REQ_REP_BOTH"), req[9..]);
        if (req.StartsWith("flag:")) return Tr("MS_REQ_FLAG");
        if (req.Contains('&')) return string.Join(", ", req.Split('&').Select(RequireText));
        if (req.StartsWith("bond:") || req.StartsWith("hope:")) return Tr("MS_REQ_NEHIR");
        return req;
    }

    /// <summary>Ödeme yolu yerinde ve kredi yetiyorsa düğme.</summary>
    private void UpdatePay()
    {
        var items = new List<(string Arc, int Alt, float Price)>();
        foreach (var s in _sim!.MainStory.Arcs.Where(a => a.Known && !a.Done))
            for (int i = 0; i < (MainStory.CurrentStep(_sim, s)?.Alts?.Count ?? 0); i++)
                if (MainStory.CanPay(_sim, s.Id, i, out float price)) items.Add((s.Id, i, price));
        string sig = string.Join(",", items.Select(x => x.Arc + x.Alt + x.Price));
        if (sig == _paySig) return;
        _paySig = sig;
        foreach (var c in _pay.GetChildren()) c.QueueFree();
        foreach (var (arc, alt, price) in items)
        {
            var b = new Button { Text = string.Format(Tr("MS_PAY"), price), FocusMode = FocusModeEnum.None,
                TooltipText = arc == MainStory.MainId ? Tr("MS_MAIN_HEAD") : Tr("ARC_" + arc.ToUpperInvariant() + "_TITLE") };
            b.Pressed += () =>
            {
                bool ok = _sim is not null && MainStory.Pay(_sim, arc, alt);
                AudioDirector.Ui(ok ? "ui_confirm" : "ui_error");
                _paySig = "";
            };
            _pay.AddChild(b);
        }
    }
}

/// <summary>
/// Hikâye karakteri yer tutucu portresi (karar 430: dış sanatçı portreleri gelene dek). Her konuşanın kendi silueti,
/// rengi ve 2-3 ifadesi (ağız/kaş) koddan çizilir. Fısıltı: gri toz bulutu; Dört Çan: Orun kristal başı; Bekçi: ışık halkası.
/// </summary>
public partial class StoryPortrait : Control
{
    private string _who = "usta", _expr = "calm";
    public override void _Ready() { ClipContents = true; }

    public void Set(string who, string expr) { _who = who; _expr = expr; QueueRedraw(); }
    /// <summary>Nehir'in gri tutamı: ana hikâyenin ikinci yarısında (Perde 3'ten sonra) adım adım büyür. Arayüz her eşitlemede günceller.</summary>
    public static float NehirGrey;

    private static readonly Color Ink = new(0.12f, 0.1f, 0.09f);

    public override void _Draw()
    {
        var s = Size; float w = s.X, h = s.Y;
        var (bg, skin, hair, coat) = _who switch
        {
            "usta" => (new Color(0.32f, 0.24f, 0.16f), new Color(0.86f, 0.68f, 0.52f), new Color(0.8f, 0.8f, 0.82f), new Color(0.45f, 0.36f, 0.25f)),
            "vela" => (new Color(0.38f, 0.24f, 0.08f), new Color(0.93f, 0.78f, 0.64f), new Color(0.18f, 0.12f, 0.1f), new Color(0.85f, 0.55f, 0.15f)),
            "noor" => (new Color(0.1f, 0.2f, 0.36f), new Color(0.62f, 0.44f, 0.3f), new Color(0.12f, 0.12f, 0.14f), new Color(0.22f, 0.42f, 0.75f)),
            "kuzgun" => (new Color(0.3f, 0.08f, 0.08f), new Color(0.9f, 0.74f, 0.6f), new Color(0.08f, 0.08f, 0.1f), new Color(0.55f, 0.12f, 0.12f)),
            "nehir" => (new Color(0.1f, 0.13f, 0.2f), new Color(0.79f, 0.6f, 0.46f), new Color(0.27f, 0.17f, 0.12f), new Color(0.17f, 0.23f, 0.33f)),
            "dort_can" => (new Color(0.06f, 0.24f, 0.26f), new Color(0.55f, 0.85f, 0.85f), new Color(0.3f, 0.95f, 0.9f), new Color(0.2f, 0.5f, 0.55f)),
            _ => (new Color(0.12f, 0.12f, 0.14f), new Color(0.6f, 0.6f, 0.62f), new Color(0.45f, 0.45f, 0.48f), new Color(0.3f, 0.3f, 0.32f)),
        };
        DrawRect(new Rect2(Vector2.Zero, s), bg);
        var c = new Vector2(w / 2, h * 0.42f);
        float r = w * 0.24f;
        if (DrawAlien(c, r, w, h)) { DrawRect(new Rect2(Vector2.Zero, s), Ink, false, 2); return; }
        if (_who == "whisper")
        {
            // Kül (sanat turu v0.44): tozdan bir yüz. Baş ve omuz silueti binlerce zerreden, sağ alta doğru dağılır;
            // göz çukurları boş kalır, içlerinde tek soluk ışık. Zerreler yavaşça süzülür, titremez.
            r *= 1.4f; c.Y += r * 0.12f;
            float tt = Time.GetTicksMsec() / 1000f;
            DrawRect(new Rect2(Vector2.Zero, s), new Color(0.09f, 0.085f, 0.1f));
            for (int i = 6; i >= 1; i--) DrawCircle(c + new Vector2(0, -r * 0.1f), r * (0.5f + i * 0.28f), new Color(0.55f, 0.5f, 0.48f, 0.035f));
            var eye = _expr is "hunger" ? new Color(1f, 0.5f, 0.3f) : _expr is "keeper" ? new Color(1f, 0.85f, 0.4f) : new Color(0.8f, 0.9f, 1f);
            var rng = new Random(4217);
            var eL = c + new Vector2(-r * 0.36f, -r * 0.22f); var eR = c + new Vector2(r * 0.36f, -r * 0.22f);
            float mouthOpen = _expr is "hunger" ? 0.2f : 0.07f;
            for (int i = 0; i < 520; i++)
            {
                // baş (oval) ya da omuzlar (yay) içinde örnekle
                bool head = i < 330;
                float u = (float)rng.NextDouble(), v = (float)rng.NextDouble(), q = (float)rng.NextDouble();
                Vector2 pnt;
                if (head)
                {
                    float a = u * MathF.Tau, d = MathF.Sqrt(v);
                    pnt = c + new Vector2(MathF.Cos(a) * r * 0.82f * d, -r * 0.2f + MathF.Sin(a) * r * 1.02f * d);
                    // çene daralır
                    if (pnt.Y > c.Y + r * 0.2f) pnt.X = c.X + (pnt.X - c.X) * (1f - (pnt.Y - c.Y - r * 0.2f) / (r * 1.1f));
                }
                else
                {
                    float x = (u * 2 - 1) * r * 1.7f;
                    float top = c.Y + r * 0.95f + MathF.Abs(x) / (r * 1.7f) * r * 0.45f;
                    pnt = new Vector2(c.X + x, top + v * (s.Y - top));
                }
                // göz çukurları ve ağız boş
                if (pnt.DistanceTo(eL) < r * 0.2f || pnt.DistanceTo(eR) < r * 0.2f) continue;
                if (MathF.Abs(pnt.X - c.X) < r * 0.3f && MathF.Abs(pnt.Y - (c.Y + r * 0.42f)) < r * mouthOpen) continue;
                // sağ alta doğru dağılma: zerre uzaklaşır ve solar
                float fray = Mathf.Clamp(((pnt.X - c.X) / r + (pnt.Y - c.Y) / r - 0.5f) * 0.6f, 0, 1);
                float ph = q * MathF.Tau;
                var drift = new Vector2(MathF.Cos(tt * 0.5f + ph), MathF.Sin(tt * 0.37f + ph * 1.7f)) * (1.2f + fray * 7f);
                drift += new Vector2(1, 0.55f) * fray * (10f + 14f * ((tt * 0.12f + q) % 1f));
                // ışık sol üstten: sol üst zerreler açık, sağ alt koyu
                float lit = Mathf.Clamp(0.62f - (pnt.X - c.X) / r * 0.2f - (pnt.Y - c.Y) / r * 0.16f, 0.3f, 0.9f);
                float alpha = (0.5f + q * 0.45f) * (1f - fray * 0.75f);
                DrawCircle(pnt + drift, 1.1f + q * 1.9f * (1f - fray * 0.4f), new Color(lit, lit * 0.97f, lit * 0.95f, alpha));
            }
            // göz ışıkları: çukurun dibinde tek nokta + hale; nefes gibi açılıp kısılır
            float pulse = 0.75f + 0.25f * MathF.Sin(tt * 1.3f);
            foreach (var e in new[] { eL, eR })
            {
                DrawCircle(e, r * 0.19f, new Color(0.03f, 0.03f, 0.04f, 0.85f));
                for (int i = 3; i >= 1; i--) DrawCircle(e, r * 0.05f * i, new Color(eye, 0.12f * pulse));
                DrawCircle(e, r * 0.045f, new Color(eye, 0.95f * pulse));
            }
            if (_expr == "keeper") for (int i = 0; i < 8; i++) { float a = i * MathF.Tau / 8 + tt * 0.15f; DrawCircle(c + new Vector2(MathF.Cos(a), MathF.Sin(a) - 0.15f) * r * 1.45f, 2.6f, new Color(eye, 0.85f)); }
            DrawRect(new Rect2(Vector2.Zero, s), Ink, false, 2);
            QueueRedraw(); // toz süzülür
            return;
        }
        if (_who is "usta" or "vela" or "noor" or "kuzgun" or "nehir")
        {
            // sanat turu v0.44: insan konuşanlar ortak portre çizimiyle (PortraitArt), ifade anahtarları aynı
            var look = new Uzay.Game.PortraitArt.Look { Bg = bg, Skin = skin, HairCol = hair, Coat = coat, Trim = coat.Lightened(0.3f), Mood = Uzay.Game.PortraitArt.MoodOf(_expr), Eye = new Color(0.35f, 0.25f, 0.15f), Jaw = 0.74f };
            switch (_who)
            {
                case "usta": look.Style = Uzay.Game.PortraitArt.Hair.Receding; look.Beard = true; look.Old = true; look.Jaw = 0.84f; look.Earpiece = true; look.Eye = new Color(0.4f, 0.5f, 0.55f); break;
                case "vela": look.Style = Uzay.Game.PortraitArt.Hair.Long; look.Collar = true; look.Jaw = 0.66f; look.Rank = 3; break;
                case "noor": look.Style = Uzay.Game.PortraitArt.Hair.Cap; look.Collar = true; look.Rank = 4; look.Jaw = 0.78f; look.Trim = coat.Darkened(0.2f); break;
                // yoldaş Nehir: abisinin büyük gelen kurye ceketi (turuncu şerit), dalgalı kısa saç; bozulunca gözde gri ışık (cold/broken)
                case "nehir": look.Style = Uzay.Game.PortraitArt.Hair.Swoop; look.Trim = new Color(0.85f, 0.45f, 0.23f); look.Jaw = 0.68f; look.Scarf = true;
                    look.Eye = _expr is "cold" or "broken" ? new Color(0.62f, 0.62f, 0.66f) : new Color(0.32f, 0.22f, 0.14f);
                    look.GreyLock = _expr is "cold" or "broken" ? 1f : NehirGrey; look.Tear = _expr is "grief" or "broken";
                    if (_expr == "broken") { look.Skin = look.Skin.Lerp(new Color(0.7f, 0.7f, 0.72f), 0.35f); look.Trim = look.Trim.Lerp(new Color(0.5f, 0.5f, 0.52f), 0.5f); }
                    break;
                case "kuzgun": look.Style = Uzay.Game.PortraitArt.Hair.Mohawk; look.Patch = true; look.Scar = true; look.Scarf = true; look.Trim = new Color(0.75f, 0.2f, 0.15f); look.Jaw = 0.88f; look.Eye = new Color(0.6f, 0.5f, 0.2f); break;
            }
            Uzay.Game.PortraitArt.Bust(this, s, look);
            return;
        }
        // gövde/omuz (insan ve Orun)
        DrawRect(new Rect2(w * 0.14f, h * 0.7f, w * 0.72f, h * 0.3f), coat);
        DrawRect(new Rect2(w * 0.14f, h * 0.7f, w * 0.72f, h * 0.3f), Ink, false, 2);
        if (_who == "dort_can")
        {
            // Orun: uzun kristal baş, dört çan
            var pts = new[] { c + new Vector2(0, -r * 1.5f), c + new Vector2(r * 0.8f, 0), c + new Vector2(0, r * 1.1f), c + new Vector2(-r * 0.8f, 0) };
            DrawColoredPolygon(pts, skin);
            DrawPolyline(pts.Append(pts[0]).ToArray(), Ink, 2);
            for (int i = 0; i < 4; i++) DrawCircle(c + new Vector2(-r * 0.75f + i * r * 0.5f, -r * 1.25f + (i % 2) * 6), 4, hair);
            var glow = _expr is "bright" ? new Color(1f, 1f, 0.8f) : _expr is "dim" ? new Color(0.3f, 0.55f, 0.55f) : new Color(0.8f, 1f, 1f);
            DrawCircle(c + new Vector2(0, -r * 0.2f), r * 0.22f, glow);
            DrawRect(new Rect2(Vector2.Zero, s), Ink, false, 2);
            return;
        }
        DrawCircle(c, r, skin);
        DrawArc(c, r, 0, MathF.Tau, 32, Ink, 2);
        // saç: kişiye göre
        switch (_who)
        {
            case "usta": DrawArc(c, r * 1.02f, MathF.PI * 1.1f, MathF.PI * 1.9f, 12, hair, 5); DrawLine(c + new Vector2(-r * 0.5f, r * 0.45f), c + new Vector2(r * 0.5f, r * 0.45f), hair, 4); break;
            case "vela": DrawRect(new Rect2(c.X - r, c.Y - r * 1.05f, r * 2, r * 0.6f), hair); break;
            case "noor": DrawRect(new Rect2(c.X - r * 0.9f, c.Y - r * 1.05f, r * 1.8f, r * 0.35f), hair); DrawRect(new Rect2(c.X - r * 1.05f, c.Y - r * 1.2f, r * 2.1f, r * 0.2f), coat); break;
            case "kuzgun": DrawColoredPolygon(new[] { c + new Vector2(-r, -r * 0.2f), c + new Vector2(0, -r * 1.3f), c + new Vector2(r, -r * 0.2f), c + new Vector2(r * 0.2f, -r * 0.6f) }, hair); break;
        }
        // ifade: kaşlar ve ağız
        float ey = c.Y - r * 0.1f;
        DrawCircle(new Vector2(c.X - r * 0.38f, ey), 3, Ink);
        DrawCircle(new Vector2(c.X + r * 0.38f, ey), 3, Ink);
        float brow = _expr is "furious" or "cold" or "stern" ? 5f : _expr is "worried" or "tired" or "alarmed" ? -5f : 0f;
        DrawLine(new Vector2(c.X - r * 0.55f, ey - 9 - brow), new Vector2(c.X - r * 0.2f, ey - 9 + brow), Ink, 2);
        DrawLine(new Vector2(c.X + r * 0.2f, ey - 9 + brow), new Vector2(c.X + r * 0.55f, ey - 9 - brow), Ink, 2);
        var m = new Vector2(c.X, c.Y + r * 0.45f);
        if (_expr is "grin" or "laugh" or "smug" or "approving" or "polite")
            DrawArc(m - new Vector2(0, r * 0.15f), r * 0.3f, 0.2f, MathF.PI - 0.2f, 10, Ink, 2);
        else if (_expr is "worried" or "furious" or "tired" or "alarmed")
            DrawArc(m + new Vector2(0, r * 0.2f), r * 0.25f, MathF.PI + 0.3f, MathF.Tau - 0.3f, 10, Ink, 2);
        else
            DrawLine(m - new Vector2(r * 0.22f, 0), m + new Vector2(r * 0.22f, 0), Ink, 2);
        DrawRect(new Rect2(Vector2.Zero, s), Ink, false, 2);
    }

    /// <summary>Uzaylı konuşanlar: insan yüzü yok, kendi biçim dili (Sayıcılar küp + kırmızı çizgi, Koro tuz kristali,
    /// Borç Bekçisi göz kümesi + defter çizgileri, Yavaş Olan gezegen kabuğu, Taşıyıcı içi boş başlık + tek yıldız).</summary>
    private bool DrawAlien(Vector2 c, float r, float w, float h)
    {
        float t = (float)(Time.GetTicksMsec() / 1000.0);
        if (Uzay.Game.PortraitArt.Alien(this, Size, _who, _expr, t)) { QueueRedraw(); return true; }
        switch (_who)
        {
            case "tally":
            case "one":
            {
                DrawRect(new Rect2(0, 0, w, h), new Color(0.05f, 0.05f, 0.06f));
                int n = _who == "one" ? 1 : 3;
                for (int i = 0; i < n; i++)
                {
                    float sz = _who == "one" ? r * 1.6f : r * 0.8f;
                    var o = _who == "one" ? c : c + new Vector2((i - 1) * r * 0.95f, (i % 2) * r * 0.5f - r * 0.2f);
                    var rect = new Rect2(o - new Vector2(sz, sz) / 2, new Vector2(sz, sz));
                    DrawRect(rect, new Color(0.92f, 0.92f, 0.9f));
                    DrawRect(new Rect2(rect.Position, new Vector2(sz / 2, sz / 2)), new Color(0.1f, 0.1f, 0.12f));
                    DrawRect(new Rect2(rect.Position + new Vector2(sz / 2, sz / 2), new Vector2(sz / 2, sz / 2)), new Color(0.1f, 0.1f, 0.12f));
                    DrawRect(rect, Ink, false, 2);
                    float scan = (t * 0.8f + i * 0.33f) % 1f;
                    DrawLine(new Vector2(rect.Position.X, rect.Position.Y + sz * scan), new Vector2(rect.End.X, rect.Position.Y + sz * scan), new Color(1f, 0.15f, 0.15f, 0.9f), 2);
                }
                if (_who == "one" && _expr == "warm") DrawCircle(c, 4, new Color(1f, 0.75f, 0.35f));
                QueueRedraw();
                return true;
            }
            case "choir":
            {
                DrawRect(new Rect2(0, 0, w, h), new Color(0.25f, 0.12f, 0.02f));
                float glow = 0.6f + 0.4f * MathF.Sin(t * 2.3f);
                DrawCircle(c, r * 1.4f, new Color(1f, 0.8f, 0.4f, 0.25f * glow));
                for (int i = 0; i < 7; i++)
                {
                    float a = i * MathF.Tau / 7 + 0.3f, len = r * (0.9f + (i % 3) * 0.25f);
                    var tip = c + new Vector2(MathF.Cos(a), MathF.Sin(a)) * len;
                    var side = new Vector2(-MathF.Sin(a), MathF.Cos(a)) * r * 0.16f;
                    DrawColoredPolygon(new[] { c + side, tip, c - side }, new Color(0.95f, 0.93f, 0.88f, 0.85f));
                }
                DrawCircle(c, r * 0.25f, new Color(1f, 0.95f, 0.7f, glow));
                QueueRedraw();
                return true;
            }
            case "debt":
            {
                DrawRect(new Rect2(0, 0, w, h), new Color(0.2f, 0.14f, 0.08f));
                for (int y = 0; y < 10; y++) DrawLine(new Vector2(6, 8 + y * h / 10f), new Vector2(w - 6, 8 + y * h / 10f), new Color(0.55f, 0.45f, 0.3f, 0.35f), 1);
                DrawColoredPolygon(new[] { c + new Vector2(-r * 1.2f, r * 1.8f), c + new Vector2(0, -r * 1.3f), c + new Vector2(r * 1.2f, r * 1.8f) }, new Color(0.45f, 0.3f, 0.2f));
                var rng = new Random(9);
                for (int i = 0; i < 9; i++)
                {
                    var e = c + new Vector2((float)(rng.NextDouble() - 0.5) * r * 1.1f, (float)(rng.NextDouble() - 0.3) * r * 1.1f);
                    bool blink = ((int)(t * 1.7f) + i) % 11 == 0;
                    DrawCircle(e, 4.5f, new Color(0.95f, 0.9f, 0.7f));
                    if (!blink) DrawCircle(e, 2f, Ink);
                }
                QueueRedraw();
                return true;
            }
            case "slow":
            {
                DrawRect(new Rect2(0, 0, w, h), new Color(0.04f, 0.05f, 0.08f));
                var pc = new Vector2(w / 2, h * 1.25f);
                DrawCircle(pc, h * 0.95f, new Color(0.42f, 0.42f, 0.45f));
                for (int i = 0; i < 6; i++)
                {
                    float a = -MathF.PI / 2 + (i - 2.5f) * 0.22f + MathF.Sin(t * 0.05f + i) * 0.01f;
                    DrawArc(pc, h * (0.75f + i * 0.03f), a - 0.15f, a + 0.15f, 8, new Color(0.25f, 0.25f, 0.28f), 2);
                }
                DrawArc(pc, h * 0.95f, MathF.PI * 1.2f, MathF.PI * 1.8f, 24, new Color(0.7f, 0.8f, 1f, 0.4f), 3);
                QueueRedraw();
                return true;
            }
            case "carrier":
            {
                DrawRect(new Rect2(0, 0, w, h), new Color(0.08f, 0.07f, 0.1f));
                DrawColoredPolygon(new[] { c + new Vector2(-r * 1.3f, r * 2f), c + new Vector2(-r * 0.9f, -r * 0.6f), c + new Vector2(0, -r * 1.4f),
                    c + new Vector2(r * 0.9f, -r * 0.6f), c + new Vector2(r * 1.3f, r * 2f) }, new Color(0.22f, 0.2f, 0.26f));
                DrawCircle(c, r * 0.7f, new Color(0.02f, 0.02f, 0.03f));
                float tw = 0.5f + 0.5f * MathF.Sin(t * 1.1f);
                DrawCircle(c + new Vector2(0, -r * 0.1f), 2.5f + tw, new Color(0.85f, 0.9f, 1f, 0.6f + 0.4f * tw));
                QueueRedraw();
                return true;
            }
        }
        return false;
    }
}
