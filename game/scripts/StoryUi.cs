using System;
using System.Linq;
using Godot;
using Uzay.Sim;
using Uzay.Sim.World;

namespace Uzay.Game;

/// <summary>
/// Ana hedefin karar paneli ve son ekranı (görev 78, karar 351). Karar paneli Sessiz Kapı'da yavaşlayınca açılır;
/// üç son, karşılanmayan koşul gri ve nedeniyle. Son ekranı: başlık, kısa düz metin, kariyer satırı, "devam et".
/// İkisi de açıkken oyun durur (Main).
/// </summary>
public partial class StoryUi : CanvasLayer
{
    private PanelContainer _choice = null!, _ending = null!;
    private VBoxContainer _options = null!;
    private Label _endTitle = null!, _endText = null!, _endStats = null!;
    private Simulation? _sim;

    public event Action<string>? Chosen;
    public event Action? Closed;

    public bool ChoiceOpen => _choice.Visible;
    public bool EndingOpen => _ending.Visible;
    public bool IsOpen => ChoiceOpen || EndingOpen;

    private static string Tr(string k) => TranslationServer.Translate(k);

    public override void _Ready()
    {
        Layer = 9;
        _choice = Center(new Vector2(560, 0));
        var v = new VBoxContainer();
        v.AddThemeConstantOverride("separation", 10);
        _choice.AddChild(v);
        v.AddChild(Paper.Title(Tr("CHOICE_TITLE"), 24));
        v.AddChild(Text(Tr("CHOICE_INTRO"), 520));
        _options = new VBoxContainer();
        _options.AddThemeConstantOverride("separation", 8);
        v.AddChild(_options);
        var later = Paper.Button(Tr("CHOICE_LATER"), () => { _choice.Visible = false; Closed?.Invoke(); }, false);
        later.SizeFlagsHorizontal = Control.SizeFlags.ShrinkEnd;
        v.AddChild(later);

        _ending = Center(new Vector2(640, 0));
        var e = new VBoxContainer();
        e.AddThemeConstantOverride("separation", 12);
        _ending.AddChild(e);
        _endTitle = Paper.Title("", 30);
        e.AddChild(_endTitle);
        _endText = Text("", 600);
        e.AddChild(_endText);
        e.AddChild(new HSeparator());
        _endStats = Text("", 600);
        e.AddChild(_endStats);
        var cont = Paper.Button(Tr("ENDING_CONTINUE"), () => { _ending.Visible = false; Closed?.Invoke(); }, false);
        cont.SizeFlagsHorizontal = Control.SizeFlags.ShrinkEnd;
        e.AddChild(cont);
    }

    private PanelContainer Center(Vector2 min)
    {
        var p = new PanelContainer { CustomMinimumSize = min, Visible = false };
        p.SetAnchorsPreset(Control.LayoutPreset.Center);
        p.GrowHorizontal = Control.GrowDirection.Both; p.GrowVertical = Control.GrowDirection.Both;
        Paper.Apply(p);
        AddChild(p);
        return p;
    }

    private static Label Text(string t, float w)
    {
        var l = new Label { Text = t, AutowrapMode = TextServer.AutowrapMode.WordSmart, CustomMinimumSize = new Vector2(w, 0) };
        l.AddThemeColorOverride("font_color", Paper.Ink);
        return l;
    }

    public void OpenChoice(Simulation sim)
    {
        _sim = sim;
        foreach (var c in _options.GetChildren()) c.QueueFree();
        foreach (var id in Story.Endings)
        {
            string key = id.ToUpperInvariant();
            bool ok = Story.CanChoose(sim, id);
            var box = new VBoxContainer();
            var b = Paper.Button(Tr("CHOICE_" + key), () => Chosen?.Invoke(id));
            b.Disabled = !ok;
            box.AddChild(b);
            string desc = Tr("CHOICE_" + key + "_TEXT");
            if (!ok && id == "seal")
                desc += "\n" + string.Format(Tr("CHOICE_SEAL_NEED"), sim.PlayerShip?.CargoOf(Species.RareGood) ?? 0, Story.SealShards);
            var d = Text(desc, 520);
            d.AddThemeFontSizeOverride("font_size", 14);
            box.AddChild(d);
            _options.AddChild(box);
        }
        _choice.Visible = true;
        UiFx.In(_choice);
    }

    public void CloseChoice() => _choice.Visible = false;

    public void ShowEnding(Simulation sim, string ending)
    {
        _choice.Visible = false;
        string key = ending.ToUpperInvariant();
        _endTitle.Text = Tr("ENDING_" + key + "_TITLE");
        _endText.Text = Tr("ENDING_" + key + "_TEXT");
        // ana hikâye son sözleri: oyuncunun seçimlerine göre (MainStory.EpilogueKeys)
        var epi = MainStory.EpilogueKeys(sim);
        if (epi.Count > 0) _endText.Text += "\n\n" + string.Join("\n\n", epi.Select(k => Tr(k)));
        _endStats.Text = string.Format(Tr("ENDING_STATS"), sim.Day + 1, sim.PiratesKilled, sim.Galaxy.Systems.Count(s => s.Visited),
            Career.Score(sim), Tr(Career.RankKey(sim)));
        _ending.Visible = true;
        UiFx.In(_ending);
        AudioDirector.Ui("ui_confirm");
    }
}
