using System;
using System.Linq;
using Godot;

namespace Uzay.Game;

/// <summary>Yeni oyun seçenekleri (karar 354): seed + galaksi boyutu + yıldız yoğunluğu.</summary>
public sealed record NewGameOptions(int Seed, int SystemCount, float Density);

/// <summary>Esc menüsü: devam, kaydet, yükle, yeni oyun, ayarlar, çık. Kâğıt panel (karar 423).</summary>
public partial class PauseMenu : CanvasLayer
{
    private PanelContainer _panel = null!;
    private VBoxContainer _main = null!;
    private VBoxContainer _settings = null!;
    private Button _loadButton = null!;
    private Label _status = null!;

    public event Action? ResumeRequested;
    public event Action? SaveRequested;
    public event Action? LoadRequested;
    public event Action<NewGameOptions>? NewGameRequested;

    /// <summary>Seçenek değerleri: boyut (sistem sayısı) ve yoğunluk.</summary>
    public static readonly int[] Sizes = { 16, 24, 40 };
    public static readonly float[] Densities = { 0.75f, 1f, 1.4f };
    private VBoxContainer _newGame = null!;
    private LineEdit _seed = null!;
    private OptionButton _size = null!, _density = null!;
    public event Action? QuitRequested;

    public bool IsOpen => _panel.Visible;

    public override void _Ready()
    {
        Layer = 30;
        _panel = new PanelContainer
        {
            AnchorLeft = 0.5f, AnchorRight = 0.5f, AnchorTop = 0.5f, AnchorBottom = 0.5f,
            OffsetLeft = -240, OffsetRight = 240, OffsetTop = -260, OffsetBottom = 260,
            Visible = false,
        };
        Paper.Apply(_panel);
        AddChild(_panel);
        var root = new VBoxContainer();
        _panel.AddChild(root);

        _main = new VBoxContainer();
        _main.AddThemeConstantOverride("separation", 10);
        root.AddChild(_main);
        _main.AddChild(Paper.Title(Tr("MENU_TITLE"), 28));
        _main.AddChild(Paper.Button(Tr("MENU_RESUME"), () => ResumeRequested?.Invoke()));
        _main.AddChild(Paper.Button(Tr("MENU_SAVE"), () => SaveRequested?.Invoke()));
        _loadButton = Paper.Button(Tr("MENU_LOAD"), () => LoadRequested?.Invoke());
        _main.AddChild(_loadButton);
        _main.AddChild(Paper.Button(Tr("MENU_NEW_GAME"), () => Show(_newGame)));
        _main.AddChild(Paper.Button(Tr("MENU_SETTINGS"), () => ShowSettings(true)));
        _main.AddChild(Paper.Button(Tr("MENU_QUIT"), () => QuitRequested?.Invoke()));
        _status = new Label { HorizontalAlignment = HorizontalAlignment.Center, AutowrapMode = TextServer.AutowrapMode.WordSmart };
        _main.AddChild(_status);

        _settings = new VBoxContainer { Visible = false };
        _settings.AddThemeConstantOverride("separation", 10);
        root.AddChild(_settings);
        _settings.AddChild(Paper.Title(Tr("MENU_SETTINGS"), 28));

        var full = new CheckBox { Text = Tr("SET_FULLSCREEN"), ButtonPressed = Settings.Fullscreen };
        full.AddThemeColorOverride("font_color", Paper.Ink);
        full.AddThemeColorOverride("font_pressed_color", Paper.Ink);
        full.AddThemeColorOverride("font_hover_color", Paper.Ink);
        full.Toggled += on => { Settings.Fullscreen = on; Changed(); };
        _settings.AddChild(full);

        _settings.AddChild(new Label { Text = Tr("SET_UI_SCALE") });
        var scale = new OptionButton();
        foreach (var s in Settings.UiScales) scale.AddItem($"%{s * 100:0}");
        scale.Select(Settings.UiScaleIndex);
        scale.ItemSelected += i => { Settings.UiScaleIndex = (int)i; Changed(); };
        _settings.AddChild(scale);

        _settings.AddChild(new Label { Text = Tr("SET_LANGUAGE") });
        var lang = new OptionButton();
        lang.AddItem("Türkçe");
        lang.AddItem("English");
        lang.Select(TranslationServer.GetLocale().StartsWith("tr") ? 0 : 1);
        lang.ItemSelected += i => { Settings.Locale = i == 0 ? "tr" : "en"; Changed(); };
        _settings.AddChild(lang);
        _settings.AddChild(new Label { Text = Tr("SET_LANGUAGE_NOTE"), AutowrapMode = TextServer.AutowrapMode.WordSmart, Modulate = new Color(1, 1, 1, 0.7f) });

        _settings.AddChild(Paper.Button(Tr("MENU_BACK"), () => ShowSettings(false)));

        // ---- yeni oyun ekranı
        _newGame = new VBoxContainer { Visible = false };
        _newGame.AddThemeConstantOverride("separation", 8);
        root.AddChild(_newGame);
        _newGame.AddChild(Paper.Title(Tr("NEW_TITLE"), 28));
        _newGame.AddChild(new Label { Text = Tr("NEW_SEED") });
        var seedRow = new HBoxContainer();
        _seed = new LineEdit { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, MaxLength = 10 };
        seedRow.AddChild(_seed);
        seedRow.AddChild(Paper.Button(Tr("NEW_RANDOM"), () => _seed.Text = Main.RandomSeed().ToString()));
        _newGame.AddChild(seedRow);
        _newGame.AddChild(new Label { Text = Tr("NEW_SIZE") });
        _size = new OptionButton();
        for (int i = 0; i < Sizes.Length; i++) _size.AddItem(Tr("NEW_SIZE_" + i));
        _size.Select(1);
        _newGame.AddChild(_size);
        _newGame.AddChild(new Label { Text = Tr("NEW_DENSITY") });
        _density = new OptionButton();
        for (int i = 0; i < Densities.Length; i++) _density.AddItem(Tr("NEW_DENSITY_" + i));
        _density.Select(1);
        _newGame.AddChild(_density);
        _newGame.AddChild(new Label { Text = Tr("NEW_WARNING"), AutowrapMode = TextServer.AutowrapMode.WordSmart, Modulate = new Color(1, 1, 1, 0.7f) });
        _newGame.AddChild(Paper.Button(Tr("NEW_START"), StartNew));
        _newGame.AddChild(Paper.Button(Tr("MENU_BACK"), () => Show(_main)));
    }

    private void StartNew()
    {
        // sayı değilse metnin özeti seed olur (ör. "kadim" yazılabilir)
        string t = _seed.Text.Trim();
        int seed = t.Length == 0 ? Main.RandomSeed()
            : int.TryParse(t, out var n) ? n
            : t.Aggregate(17, (h, ch) => unchecked(h * 31 + ch)) & int.MaxValue;
        NewGameRequested?.Invoke(new NewGameOptions(seed, Sizes[_size.Selected], Densities[_density.Selected]));
    }

    private void Show(Control panel)
    {
        _main.Visible = panel == _main;
        _settings.Visible = panel == _settings;
        _newGame.Visible = panel == _newGame;
        if (panel == _newGame && _seed.Text.Length == 0) _seed.Text = Main.RandomSeed().ToString();
    }

    private void Changed()
    {
        Settings.Apply(GetTree());
        Settings.Save();
    }

    private void ShowSettings(bool on) => Show(on ? _settings : _main);

    public void Open()
    {
        _status.Text = "";
        _loadButton.Disabled = SaveService.Latest() is null;
        ShowSettings(false);
        _panel.Visible = true;
    }

    public void Close() => _panel.Visible = false;

    /// <summary>Menüyü doğrudan yeni oyun ekranında açar.</summary>
    public void OpenNewGame()
    {
        Open();
        Show(_newGame);
    }

    public void SetStatus(string text)
    {
        _status.Text = text;
        _loadButton.Disabled = SaveService.Latest() is null;
    }
}
