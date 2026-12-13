using System.Linq;
using Godot;
using Uzay.Sim.World;

namespace Uzay.Game;

/// <summary>Hile konsolu (F8; oynama notu 13.12): yazılı komut + hızlı düğmeler. Kayıtta başarımları kapatır (karar 205).</summary>
public partial class Main
{
    private PanelContainer _cheats = null!;
    private LineEdit _cheatLine = null!;
    private Label _cheatOut = null!;

    private void SetupCheats()
    {
        var layer = new CanvasLayer { Layer = 30 };
        AddChild(layer);
        _cheats = new PanelContainer { AnchorLeft = 0.5f, AnchorRight = 0.5f, OffsetLeft = -330, OffsetRight = 330, OffsetTop = 70, Visible = false };
        Paper.Apply(_cheats);
        layer.AddChild(_cheats);
        var box = new VBoxContainer();
        box.AddThemeConstantOverride("separation", 6);
        _cheats.AddChild(box);
        box.AddChild(Paper.Title(Tr("CHEAT_TITLE"), 22));
        var warn = new Label { Text = Tr("CHEAT_WARN"), AutowrapMode = TextServer.AutowrapMode.WordSmart };
        warn.AddThemeColorOverride("font_color", new Color(0.6f, 0.15f, 0.1f));
        box.AddChild(warn);
        var quick = new HFlowContainer();
        foreach (var (label, cmd) in new[] { ("CHEAT_Q_CREDITS", "kredi 100000"), ("CHEAT_Q_TECH", "teknoloji 5"), ("CHEAT_Q_FLEET", "filo"), ("CHEAT_Q_FIGHT", "savas 10"),
                     ("CHEAT_Q_REPAIR", "onar"), ("CHEAT_Q_GOD", "tanri"), ("CHEAT_Q_MAP", "harita"), ("CHEAT_Q_REP", "itibar 80") })
            quick.AddChild(Paper.Button(Tr(label), () => RunCheat(cmd), expand: false));
        box.AddChild(quick);
        _cheatLine = new LineEdit { PlaceholderText = Tr("CHEAT_PLACEHOLDER"), ClearButtonEnabled = true };
        _cheatLine.TextSubmitted += t => { RunCheat(t); _cheatLine.Clear(); };
        box.AddChild(_cheatLine);
        _cheatOut = new Label { AutowrapMode = TextServer.AutowrapMode.WordSmart, Text = Tr("CHEAT_HELP") };
        _cheatOut.AddThemeColorOverride("font_color", Paper.Ink);
        box.AddChild(_cheatOut);
        box.AddChild(Paper.Button(string.Format(Tr("CHEAT_CLOSE"), Keybinds.Label("cheats")), () => _cheats.Visible = false, expand: false));
    }

    private void OpenCheats()
    {
        _cheats.Visible = true;
        _cheatOut.Text = _sim.Mech.Cheated ? Tr("CHEAT_HELP") : Tr("CHEAT_HELP") + "\n" + Tr("CHEAT_FIRST");
        _cheatLine.GrabFocus();
    }

    private bool HandleCheatKey(InputEventKey key)
    {
        if (key.Keycode == Key.Escape || Keybinds.Is(key, "cheats")) { _cheats.Visible = false; _cheatLine.ReleaseFocus(); }
        return true; // konsol açıkken oyun tuşları çalışmaz
    }

    private void RunCheat(string line)
    {
        var r = Cheats.Run(_sim, line, _data.Catalog);
        string text = r.Args.Length > 0 ? string.Format(Tr(r.Key), r.Args.Select(a => a is string s && s.Contains('@') ? PartNames.Name(s) : a).ToArray()) : Tr(r.Key);
        _cheatOut.Text = text;
        AudioDirector.Ui(r.Ok ? "ui_confirm" : "ui_error");
        if (r.Ok && r.Key != "CHEAT_HELP") Toast(Tr("CHEAT_TOAST") + " " + text, false);
    }
}
