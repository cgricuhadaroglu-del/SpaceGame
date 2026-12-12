using System;
using Godot;

namespace Uzay.Game;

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
    public event Action? NewGameRequested;
    public event Action? QuitRequested;

    public bool IsOpen => _panel.Visible;

    public override void _Ready()
    {
        Layer = 30;
        _panel = new PanelContainer
        {
            AnchorLeft = 0.5f, AnchorRight = 0.5f, AnchorTop = 0.5f, AnchorBottom = 0.5f,
            OffsetLeft = -220, OffsetRight = 220, OffsetTop = -210, OffsetBottom = 210,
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
        _main.AddChild(Paper.Button(Tr("MENU_NEW_GAME"), () => NewGameRequested?.Invoke()));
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
    }

    private void Changed()
    {
        Settings.Apply(GetTree());
        Settings.Save();
    }

    private void ShowSettings(bool on)
    {
        _main.Visible = !on;
        _settings.Visible = on;
    }

    public void Open()
    {
        _status.Text = "";
        _loadButton.Disabled = SaveService.Latest() is null;
        ShowSettings(false);
        _panel.Visible = true;
    }

    public void Close() => _panel.Visible = false;

    public void SetStatus(string text)
    {
        _status.Text = text;
        _loadButton.Disabled = SaveService.Latest() is null;
    }
}
