using System;
using Godot;

namespace Uzay.Game;

/// <summary>
/// Atlama sekansı (karar 265-266, 436): kapıya giriş parlaması → tünel → çıkış. Toplam ~2,5 sn,
/// Boşluk/Esc/J ile atlanır. Sistem değişimi tünelin ortasında (ekran kapalıyken) yapılır.
/// </summary>
public partial class JumpSequence : CanvasLayer
{
    // 14.12 eleştiri 2: giriş ve çıkış bir bütün. Zaman çizelgesi (sn):
    // 0-ChargeEnd yükleme (dünya görünür; gemi kapıya çekilir, gerilir, kapı alevlenir) → beyaz parlama →
    // tünel (gölgelendirici; dünya ortada değişir) → beyaz parlama → varış (dünya görünür; gemi dalgayla belirir).
    public const float Duration = 3.1f;
    public const float ChargeEnd = 0.85f;
    public const float FlashIn = 0.93f;
    public const float SwitchAt = 1.55f;
    public const float FlashOut = 2.2f;
    public const float ArriveStart = 2.25f;
    private Control _canvas = null!;
    private float _t = -1;
    private Action? _switch;
    private Action? _done;
    private bool _switched;
    private readonly RandomNumberGenerator _rng = new() { Seed = 5 };
    private (float ang, float speed, float len, float w)[] _streaks = Array.Empty<(float, float, float, float)>();

    public bool Running => _t >= 0;
    /// <summary>Sekansın geçen süresi (çalışmıyorsa -1). Main dünya içi giriş/çıkış efektlerini buna göre çizer.</summary>
    public float T => _t;
    public bool Switched => _switched;
    private ColorRect _tunnel = null!;
    public string Destination { get; private set; } = "";
    /// <summary>Yükleme ipuçları (karar 397): her atlamada sıradaki LOAD_TIP_n.</summary>
    public const int TipCount = 89;
    private int _tip = -1;
    public string Tip { get; private set; } = "";

    public override void _Ready()
    {
        Layer = 40;
        _tunnel = new ColorRect { AnchorRight = 1, AnchorBottom = 1, MouseFilter = Control.MouseFilterEnum.Ignore, Visible = false,
            Material = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/jump_tunnel.gdshader") } };
        AddChild(_tunnel);
        _canvas = new Control { AnchorRight = 1, AnchorBottom = 1, MouseFilter = Control.MouseFilterEnum.Ignore };
        _canvas.Draw += DrawTunnel;
        AddChild(_canvas);
        _streaks = new (float, float, float, float)[140];
        for (int i = 0; i < _streaks.Length; i++)
            _streaks[i] = (_rng.RandfRange(0, Mathf.Tau), _rng.RandfRange(0.4f, 1.6f), _rng.RandfRange(0.05f, 0.25f), _rng.RandfRange(1f, 3.5f));
    }

    public void Play(string destination, Action switchWorld, Action? done = null)
    {
        Destination = destination;
        _tip = _tip < 0 ? _rng.RandiRange(0, TipCount - 1) : (_tip + 1) % TipCount;
        Tip = TranslationServer.Translate($"LOAD_TIP_{_tip + 1}");
        _switch = switchWorld;
        _done = done;
        _switched = false;
        _t = 0;
    }

    /// <summary>Sekansı atla: dünya hemen değişir, ekran açılır.</summary>
    public void Skip()
    {
        if (!Running) return;
        DoSwitch();
        Finish();
    }

    private void DoSwitch()
    {
        if (_switched) return;
        _switched = true;
        _switch?.Invoke();
    }

    private void Finish()
    {
        _t = -1;
        _canvas.QueueRedraw();
        _done?.Invoke();
    }

    public override void _Process(double delta)
    {
        if (!Running) return;
        _t += (float)delta;
        if (_t >= SwitchAt) DoSwitch();
        if (_t >= Duration) { Finish(); return; }
        _canvas.QueueRedraw();
    }

    private void DrawTunnel()
    {
        if (!Running) { _tunnel.Visible = false; return; }
        var size = _canvas.Size;
        var c = size / 2;
        float diag = size.Length() / 2;
        // tünel örtüsü: parlamalar arasında tam, giriş/çıkışta beyazın arkasında açılıp kapanır
        float cover = _t < FlashIn - 0.05f ? 0f : _t < FlashIn + 0.12f ? (_t - FlashIn + 0.05f) / 0.17f
                    : _t < FlashOut - 0.1f ? 1f : _t < FlashOut + 0.05f ? (FlashOut + 0.05f - _t) / 0.15f : 0f;
        cover = Mathf.Clamp(cover, 0, 1);
        bool shader = Gfx.Q >= 1;
        _tunnel.Visible = shader && cover > 0.001f;
        if (_tunnel.Material is ShaderMaterial sm)
        {
            sm.SetShaderParameter("cover", cover);
            sm.SetShaderParameter("aspect", new Vector2(size.X / Mathf.Max(1, size.Y), 1f));
            // tünelde hız önce artar, çıkışa doğru yavaşlar
            float mid = Mathf.Clamp((_t - FlashIn) / (FlashOut - FlashIn), 0, 1);
            sm.SetShaderParameter("speed", 0.6f + 1.4f * Mathf.Sin(mid * Mathf.Pi));
        }

        // yükleme: kenarlar kararır, ışık çizgileri merkeze doğru toplanır (dünya hâlâ görünür)
        if (_t < FlashIn)
        {
            float k = Mathf.Clamp(_t / ChargeEnd, 0, 1);
            float vig = k * k;
            for (int i = 0; i < 6; i++)
            {
                float rr = diag * (1.05f - i * 0.07f);
                _canvas.DrawArc(c, rr, 0, Mathf.Tau, 64, new Color(0.02f, 0.03f, 0.08f, 0.22f * vig), diag * 0.08f, true);
            }
            foreach (var (ang, sp, len, w) in _streaks)
            {
                float d = 1f - Mathf.PosMod(_t * sp * 1.8f + ang, 1f); // dışarıdan içeri
                float r0 = (0.25f + d) * diag * 0.9f;
                var dir = Vector2.FromAngle(ang);
                var col = new Color(0.6f, 0.9f, 1f, 0.55f * vig * d);
                _canvas.DrawLine(c + dir * r0, c + dir * (r0 + len * diag * k), col, w * 0.8f);
            }
        }
        if (!shader && cover > 0)
        {
            // düşük kalite yedeği: eski çizgi tüneli
            _canvas.DrawRect(new Rect2(Vector2.Zero, size), new Color(0.02f, 0.03f, 0.08f, 0.92f * cover));
            float phase = _t * 1.4f;
            foreach (var (ang, speed, len, w) in _streaks)
            {
                float d = Mathf.PosMod(phase * speed, 1f);
                float r0 = Mathf.Pow(d, 2.2f) * diag * 1.2f;
                float r1 = r0 + len * diag * (0.3f + d);
                var dir = Vector2.FromAngle(ang);
                _canvas.DrawLine(c + dir * r0, c + dir * r1, new Color(0.55f, 0.85f, 1f, cover * Mathf.Clamp(d * 1.5f, 0, 1)), w * (0.5f + d));
            }
        }
        // giriş ve çıkış parlaması: kısa beyaz patlama; varışta beyaz yavaşça açılır
        float fin = Mathf.Max(0, 1 - Mathf.Abs(_t - FlashIn) / 0.12f);
        float fout = _t < FlashOut ? Mathf.Max(0, 1 - (FlashOut - _t) / 0.12f) : Mathf.Max(0, 1 - (_t - FlashOut) / 0.3f);
        float flash = Mathf.Max(fin, fout);
        if (flash > 0) _canvas.DrawRect(new Rect2(Vector2.Zero, size), new Color(0.9f, 0.97f, 1f, flash * flash * 0.9f));

        var font = ThemeDB.FallbackFont;
        string text = Destination;
        var ts = font.GetStringSize(text, HorizontalAlignment.Left, -1, 40);
        _canvas.DrawString(font, c + new Vector2(-ts.X / 2, size.Y * 0.32f), text, HorizontalAlignment.Left, -1, 40, new Color(0.85f, 0.95f, 1f, cover));
        string hint = TranslationServer.Translate("JUMP_SKIP");
        var hs = font.GetStringSize(hint, HorizontalAlignment.Left, -1, 18);
        _canvas.DrawString(font, c + new Vector2(-hs.X / 2, size.Y * 0.32f + 34), hint, HorizontalAlignment.Left, -1, 18, new Color(0.7f, 0.8f, 0.9f, cover * 0.8f));
        if (Tip.Length > 0)
        {
            // ipucu kartı: alt ortada koyu şerit + başlık + metin
            float w = Mathf.Min(760, size.X - 80);
            var box = new Rect2(c.X - w / 2, Mathf.Min(c.Y + size.Y * 0.32f + 50, size.Y - 90), w, 80);
            _canvas.DrawRect(box, new Color(0.03f, 0.05f, 0.1f, 0.85f * cover));
            _canvas.DrawRect(box, new Color(0.6f, 0.9f, 1f, 0.35f * cover), false, 1.5f);
            _canvas.DrawString(font, box.Position + new Vector2(16, 26), TranslationServer.Translate("TIP_TITLE"), HorizontalAlignment.Left, -1, 18, new Color(1f, 0.85f, 0.45f, cover));
            _canvas.DrawMultilineString(font, box.Position + new Vector2(16, 52), Tip, HorizontalAlignment.Left, w - 32, 18, 2, new Color(0.88f, 0.94f, 1f, cover));
        }
    }
}
