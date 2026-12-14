using System.Threading.Tasks;
using Godot;
using Uzay.Sim.Flight;
using Uzay.Sim.Ships;

namespace Uzay.Game;

/// <summary>
/// Paylaşılabilir gemi kartı (karar 396): kağıt zemin, solda gemi çizimi, sağda ad ve değerler. Ekran dışı bir
/// SubViewport'ta bir kez çizilir ve PNG olarak kaydedilir.
/// </summary>
public static class ShipCard
{
    public static readonly Vector2I Size = new(1200, 640);

    public static async Task<Error> Render(Node host, ShipDesign design, FlightSettings flight, string title, string subtitle, string stats, string path)
    {
        var vp = new SubViewport { Size = Size, TransparentBg = false, RenderTargetUpdateMode = SubViewport.UpdateMode.Always, Disable3D = true };
        host.AddChild(vp);
        var paper = new Color(0.93f, 0.89f, 0.8f);
        // zemin ve yazılar ayrı katmanda: 2B ışık yalnız gemiyi aydınlatsın
        var back = new CanvasLayer { Layer = -1 };
        var front = new CanvasLayer { Layer = 1 };
        vp.AddChild(back);
        vp.AddChild(front);
        back.AddChild(new ColorRect { Color = paper, Size = Size });
        // çizim alanı: koyu "masa" + ızgara
        var area = new ColorRect { Color = new Color(0.1f, 0.11f, 0.14f), Position = new Vector2(30, 30), Size = new Vector2(700, 580) };
        back.AddChild(area);
        vp.AddChild(new DirectionalLight2D { Rotation = 0.785f, Color = new Color(1f, 0.92f, 0.8f), Energy = 0.55f, Height = 0.35f });

        var holder = new Node2D { Position = area.Position + area.Size / 2 };
        vp.AddChild(holder);
        float r = Mathf.Max(design.Radius * Units.PixelsPerUnit, 1f);
        float scale = Mathf.Clamp(250f / r, 0.5f, 6f);
        holder.Scale = new Vector2(scale, scale);
        var view = new ShipView();
        holder.AddChild(view);
        view.Bind(new Ship(0, design, flight));
        view.Position = -Units.ToPixels(design.Stats.CenterOfMass);
        view.SetZoom(scale);

        var titleLabel = new Label { Text = title, Position = new Vector2(760, 40), Size = new Vector2(410, 60) };
        titleLabel.AddThemeFontSizeOverride("font_size", 40);
        titleLabel.AddThemeColorOverride("font_color", Paper.InkDark);
        front.AddChild(titleLabel);
        var sub = new Label { Text = subtitle, Position = new Vector2(762, 100), Size = new Vector2(410, 30) };
        sub.AddThemeFontSizeOverride("font_size", 20);
        sub.AddThemeColorOverride("font_color", new Color(Paper.InkDark, 0.7f));
        front.AddChild(sub);
        var body = new Label { Text = stats, Position = new Vector2(762, 150), Size = new Vector2(410, 420), AutowrapMode = TextServer.AutowrapMode.WordSmart };
        body.AddThemeFontSizeOverride("font_size", 22);
        body.AddThemeColorOverride("font_color", Paper.InkDark);
        front.AddChild(body);
        var foot = new Label { Text = "UZAY", Position = new Vector2(762, 580), Size = new Vector2(410, 30), HorizontalAlignment = HorizontalAlignment.Right };
        foot.AddThemeFontSizeOverride("font_size", 18);
        foot.AddThemeColorOverride("font_color", new Color(Paper.InkDark, 0.5f));
        front.AddChild(foot);

        await host.ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
        await host.ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
        var img = vp.GetTexture().GetImage();
        var err = img.SavePng(path);
        vp.QueueFree();
        return err;
    }
}
