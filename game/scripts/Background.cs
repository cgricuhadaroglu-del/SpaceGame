using Godot;
using Uzay.Sim;

namespace Uzay.Game;

/// <summary>Flight sky in viewport space. The camera centre is in world pixels.</summary>
public partial class Background : Node2D
{
    public Vector2 CameraPosition { get; set; }
    public float CameraZoom { get; set; } = 1f;
    [Export] public Color StarTint = new(1f, .92f, .8f);
    public int SystemSeed { get; set; }
    public string Mood { get; set; } = "";

    public override void _Ready() => TextureFilter = TextureFilterEnum.LinearWithMipmaps;
    public override void _Process(double delta) => QueueRedraw();
    public override void _Draw()
    {
        var clock = Session.Sim?.Clock;
        float time = clock == null ? 0 : (float)(clock.SimSeconds + clock.Alpha * SimClock.StepSeconds);
        DeepSky.Draw(this, GetViewportRect().Size, CameraPosition, CameraZoom, SystemSeed, StarTint,
                     time, Settings.VfxScale < .45f, Settings.VfxScale < .3f, retain: DisplayServer.GetName() != "headless");
    }
}
