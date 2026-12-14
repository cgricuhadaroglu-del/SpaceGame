using System.Linq;
using Godot;

namespace Uzay.Game;

/// <summary>
/// Bulutta arayüz denetimi (14.12 arayüz yenilemesi): "-- --autopilot --ui-demo=fleet" eylem tuşuna basar,
/// "--ui-demo=menu" Esc menüsünü açar, "--ui-demo=trade:2" istasyon panelini 3. sekmede açar.
/// </summary>
public partial class Main
{
    private void SetupUiDemo()
    {
        // bulutta çözünürlük denetimi: "--win=1366x768" pencereyi o boya getirir (1366x768 / 2560x1080 kontrolü)
        if (OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith("--win=")) is { } win && DisplayServer.GetName() != "headless")
        {
            var wh = win.Split('=')[1].Split('x');
            DisplayServer.WindowSetSize(new Vector2I(int.Parse(wh[0]), int.Parse(wh[1])));
            DisplayServer.WindowSetPosition(Vector2I.Zero);
        }
        if (OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith("--ui-demo=")) is not { } arg) return;
        string what = arg.Split('=')[1];
        GetTree().CreateTimer(1.2).Timeout += () =>
        {
            var parts = what.Split(':');
            switch (parts[0])
            {
                case "none": break;
                case "menu": OpenMenu(); break;
                case "newgame": OpenMenu(); _menu.OpenNewGame(); break;
                case "trade":
                    PressAction("trade");
                    if (parts.Length > 1) _trade.ShowTab(int.Parse(parts[1]));
                    break;
                default: PressAction(parts[0]); break;
            }
        };
    }
}
