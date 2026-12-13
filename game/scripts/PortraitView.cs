using Uzay.Game;
using System;
using Godot;
using Uzay.Sim.World;

/// <summary>
/// Subay portresi (görev 38, yer tutucu): koddan çizilen yarım boy çizgi roman portresi (karar 430'un geçici hâli).
/// Portre numarası ten, saç biçimi/rengi, göz ve aksesuar seçer; rol üniforma rengini, tür (orun) bütün biçimi belirler.
/// Dış sanatçının portreleri gelince aynı numaralarla PNG'ye geçilir (art/portraits/officer_NN.png).
/// </summary>
public partial class PortraitView : Control
{
    private Officer? _officer;
    public Officer? Officer { get => _officer; set { _officer = value; QueueRedraw(); } }

    private static readonly Color Ink = new(0.13f, 0.11f, 0.1f);
    private static readonly Color[] Skins = { new(0.96f, 0.82f, 0.68f), new(0.87f, 0.68f, 0.5f), new(0.72f, 0.52f, 0.36f), new(0.52f, 0.36f, 0.24f), new(0.93f, 0.76f, 0.62f), new(0.62f, 0.44f, 0.3f) };
    private static readonly Color[] Hairs = { new(0.15f, 0.12f, 0.1f), new(0.42f, 0.26f, 0.14f), new(0.78f, 0.6f, 0.32f), new(0.6f, 0.2f, 0.12f), new(0.75f, 0.75f, 0.78f), new(0.25f, 0.22f, 0.3f) };

    public static Color RoleColor(OfficerRole r) => r switch
    {
        OfficerRole.Pilot => new Color(0.86f, 0.62f, 0.22f),
        OfficerRole.Gunner => new Color(0.78f, 0.3f, 0.26f),
        OfficerRole.Commander => new Color(0.55f, 0.45f, 0.8f),
        _ => new Color(0.32f, 0.6f, 0.72f),
    };

    public override void _Draw()
    {
        var s = Size; float w = s.X, h = s.Y;
        var bg = new Rect2(Vector2.Zero, s);
        DrawRect(bg, new Color(0.18f, 0.17f, 0.2f));
        if (_officer is not { } o)
        {
            DrawCircle(new Vector2(w / 2, h * 0.42f), w * 0.18f, new Color(1, 1, 1, 0.12f));
            DrawRect(new Rect2(w * 0.22f, h * 0.68f, w * 0.56f, h * 0.32f), new Color(1, 1, 1, 0.12f));
            DrawRect(bg, Ink, false, 2);
            return;
        }
        var rng = new Random(o.Portrait * 7919 + o.Name.Length);
        var uni = RoleColor(o.Role);
        // arka plan: rol renginde yumuşak ışık
        DrawCircle(new Vector2(w * 0.5f, h * 0.45f), w * 0.48f, uni.Darkened(0.55f));
        if (o.Species == "orun") DrawOrun(o, w, h, uni);
        else
        {
            int n = o.Portrait;
            PortraitArt.Bust(this, s, new PortraitArt.Look
            {
                Bg = uni.Darkened(0.35f), Skin = Skins[n % Skins.Length], HairCol = Hairs[(n / 2) % Hairs.Length], Coat = uni, Trim = uni.Lightened(0.35f),
                Eye = new[] { new Color(0.35f, 0.25f, 0.15f), new Color(0.25f, 0.45f, 0.6f), new Color(0.3f, 0.5f, 0.3f), new Color(0.45f, 0.4f, 0.35f) }[(n / 3) % 4],
                Style = (PortraitArt.Hair)(n % 7), Jaw = 0.66f + 0.06f * (n % 5),
                Mood = (n % 6) switch { 0 => PortraitArt.Mood.Happy, 1 => PortraitArt.Mood.Cold, 2 => PortraitArt.Mood.Smug, _ => PortraitArt.Mood.Calm },
                Beard = n % 9 == 4, Moustache = n % 11 == 3, Scar = n % 7 == 5, Old = n % 8 == 6,
                Visor = o.Role == OfficerRole.Pilot, Earpiece = o.Role == OfficerRole.Engineer, Collar = o.Role == OfficerRole.Commander || o.Role == OfficerRole.Gunner,
                Rank = Mathf.Clamp(o.Level, 0, 5),
            });
            return;
        }
        DrawRect(bg, Ink, false, 2);
    }

    private void DrawHuman(Officer o, float w, float h, Color uni, Random rng)
    {
        var skin = Skins[o.Portrait % Skins.Length];
        var hair = Hairs[(o.Portrait / 2) % Hairs.Length];
        int style = o.Portrait % 4;
        var c = new Vector2(w * 0.5f, h * 0.42f); float r = w * 0.2f;
        // omuzlar + üniforma
        var body = new[] { new Vector2(w * 0.12f, h), new Vector2(w * 0.2f, h * 0.74f), new Vector2(w * 0.8f, h * 0.74f), new Vector2(w * 0.88f, h) };
        DrawColoredPolygon(body, uni);
        DrawPolyline(new[] { body[0], body[1], body[2], body[3] }, Ink, 2);
        DrawLine(new Vector2(w * 0.5f, h * 0.76f), new Vector2(w * 0.5f, h), uni.Darkened(0.35f), 2);
        // rütbe: seviye kadar şerit
        for (int i = 0; i < o.Level; i++) DrawRect(new Rect2(w * 0.24f + i * w * 0.07f, h * 0.82f, w * 0.05f, h * 0.05f), new Color(1f, 0.84f, 0.45f));
        // boyun + kafa
        DrawRect(new Rect2(c.X - r * 0.35f, c.Y + r * 0.7f, r * 0.7f, r * 0.7f), skin.Darkened(0.12f));
        if (style == 2) DrawCircle(c + new Vector2(0, r * 0.25f), r * 1.18f, hair); // uzun saç arkası
        DrawCircle(c, r, skin);
        DrawArc(c, r, 0, Mathf.Tau, 24, Ink, 2);
        // saç
        switch (style)
        {
            case 0: DrawArc(c, r * 0.9f, Mathf.Pi * 1.05f, Mathf.Pi * 1.95f, 12, hair, r * 0.45f); break;
            case 1: DrawRect(new Rect2(c.X - r, c.Y - r * 1.05f, r * 2, r * 0.55f), hair); break;
            case 2: DrawArc(c, r * 0.92f, Mathf.Pi * 1.0f, Mathf.Pi * 2.0f, 12, hair, r * 0.4f); break;
            default: DrawCircle(c + new Vector2(r * 0.2f, -r * 0.75f), r * 0.45f, hair); break; // topuz
        }
        // gözler + ağız
        float ey = c.Y + r * 0.05f;
        DrawCircle(new Vector2(c.X - r * 0.38f, ey), r * 0.1f, Ink);
        DrawCircle(new Vector2(c.X + r * 0.38f, ey), r * 0.1f, Ink);
        DrawLine(new Vector2(c.X - r * 0.25f, c.Y + r * 0.5f), new Vector2(c.X + r * 0.25f, c.Y + r * (rng.Next(2) == 0 ? 0.5f : 0.42f)), Ink, 1.6f);
        // aksesuar: rol
        if (o.Role == OfficerRole.Pilot) DrawLine(new Vector2(c.X - r, ey - r * 0.1f), new Vector2(c.X + r, ey - r * 0.1f), new Color(0.3f, 0.7f, 0.9f, 0.55f), r * 0.28f);
        else if (o.Role == OfficerRole.Engineer) DrawCircle(new Vector2(c.X + r * 0.95f, ey), r * 0.22f, new Color(0.5f, 0.5f, 0.55f));
        else DrawRect(new Rect2(c.X - r * 0.5f, c.Y + r * 0.95f, r, r * 0.12f), new Color(0.2f, 0.2f, 0.22f));
    }

    private void DrawOrun(Officer o, float w, float h, Color uni)
    {
        // Orun: uzun eğri kafa, üç göz, yelpaze yüzgeç (karar 433: tamamen yabancı biçim)
        var skin = new Color(0.55f, 0.48f, 0.78f);
        var body = new[] { new Vector2(w * 0.18f, h), new Vector2(w * 0.32f, h * 0.7f), new Vector2(w * 0.68f, h * 0.7f), new Vector2(w * 0.82f, h) };
        DrawColoredPolygon(body, uni.Lerp(skin, 0.4f));
        var head = new[] { new Vector2(w * 0.5f, h * 0.08f), new Vector2(w * 0.7f, h * 0.3f), new Vector2(w * 0.64f, h * 0.66f), new Vector2(w * 0.36f, h * 0.66f), new Vector2(w * 0.3f, h * 0.3f) };
        for (int i = -2; i <= 2; i++) DrawLine(new Vector2(w * 0.5f, h * 0.2f), new Vector2(w * (0.5f + i * 0.14f), h * 0.02f), skin.Darkened(0.3f), 2);
        DrawColoredPolygon(head, skin);
        DrawPolyline(new[] { head[0], head[1], head[2], head[3], head[4], head[0] }, Ink, 2);
        foreach (var (x, y) in new[] { (0.42f, 0.36f), (0.58f, 0.36f), (0.5f, 0.27f) })
        {
            DrawCircle(new Vector2(w * x, h * y), w * 0.045f, new Color(0.95f, 0.9f, 0.5f));
            DrawCircle(new Vector2(w * x, h * y), w * 0.02f, Ink);
        }
        for (int i = 0; i < o.Level; i++) DrawCircle(new Vector2(w * (0.4f + i * 0.1f), h * 0.86f), w * 0.03f, new Color(1f, 0.84f, 0.45f));
    }
}
