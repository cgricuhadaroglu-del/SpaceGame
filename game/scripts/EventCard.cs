using Godot;
using Uzay.Sim.World;

namespace Uzay.Game;

/// <summary>
/// Olay kartı (karar 360/391): sağ altta kağıt kart, oyunu durdurmaz, 18 sn sonra kendiliğinden kapanır.
/// Metin anahtarları EVENT_&lt;ID&gt;_TITLE / EVENT_&lt;ID&gt;_TEXT; TEXT biçimi: {0} sistem, {1} mal, {2} istasyon/taraf, {3} miktar.
/// </summary>
public partial class EventCard : CanvasLayer
{
    private PanelContainer _panel = null!;
    private Label _title = null!, _text = null!;
    private TextureRect _icon = null!;
    private float _life;
    public const float Life = 18f;

    public override void _Ready()
    {
        Layer = 6;
        _panel = new PanelContainer
        {
            AnchorLeft = 1, AnchorRight = 1, AnchorTop = 1, AnchorBottom = 1,
            OffsetLeft = -440, OffsetRight = -20, OffsetTop = -20, OffsetBottom = -20, GrowVertical = Control.GrowDirection.Begin,
            Visible = false,
        };
        Paper.Apply(_panel);
        AddChild(_panel);
        var v = new VBoxContainer();
        _panel.AddChild(v);
        var head = new HBoxContainer();
        _icon = new TextureRect { CustomMinimumSize = new Vector2(36, 36), ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered };
        head.AddChild(_icon);
        _title = Paper.Title("", 20);
        _title.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        head.AddChild(_title);
        head.AddChild(Paper.Button("×", Hide, false));
        v.AddChild(head);
        _text = new Label { AutowrapMode = TextServer.AutowrapMode.WordSmart, CustomMinimumSize = new Vector2(400, 0) };
        _text.AddThemeColorOverride("font_color", Paper.Ink);
        v.AddChild(_text);
    }

    public static string Icon(EventRecord e) => e.Kind switch
    {
        "Shortage" or "Glut" or "Distress" => "goods_" + (e.Good ?? "food"),
        "PirateRaid" or "StationRaid" => "ui_danger",
        "Tax" => "ui_credits",
        "Crackdown" => "ui_danger",
        "GateClosure" => "ui_map",
        "RichVein" => "goods_iron_ore",
        "Contact" or "Ash" => "goods_void_shard",
        "Signal" => "ui_map",
        _ => "ui_cargo",
    };

    /// <summary>Kartın başlık ve metni (bildirim geçmişi de kullanır).</summary>
    public static (string Title, string Text) Describe(EventRecord e)
    {
        string id = e.Id.ToUpperInvariant();
        string station = e.StationKey is null ? "" : string.Format(TranslationServer.Translate(e.StationKey), e.StationArg ?? "");
        string good = e.Good is null ? "" : TranslationServer.Translate("GOOD_" + e.Good.ToUpperInvariant());
        return (TranslationServer.Translate("EVENT_" + id + "_TITLE"),
            string.Format(TranslationServer.Translate("EVENT_" + id + "_TEXT"), e.System, good, station, e.Amount));
    }

    public void Show(EventRecord e)
    {
        (_title.Text, _text.Text) = Describe(e);
        _icon.Texture = ShipArt.Icon(Icon(e));
        _panel.Visible = true;
        UiFx.In(_panel);
        _life = Life;
        AudioDirector.Ui("alert");
    }

    public new void Hide() => _panel.Visible = false;

    public override void _Process(double delta)
    {
        if (!_panel.Visible) return;
        _life -= (float)delta;
        _panel.Modulate = new Color(1, 1, 1, Mathf.Clamp(_life / 2f, 0, 1));
        if (_life <= 0) Hide();
    }
}
