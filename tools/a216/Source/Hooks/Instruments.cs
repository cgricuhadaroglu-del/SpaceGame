using Godot;
using Uzay.Game;
using Uzay.Sim;

namespace SpaceNext;

public static partial class Hooks
{
    public static void DockTip216(PanelContainer panel, Label text) => FlightConsole.DockTip(panel,text);

    public static void Cockpit216(Label info, Label stats, HudBar bar, HFlowContainer actions,
                                  HBoxContainer speed, Label toast, PanelContainer nearby)
        => FlightConsole.Attach(info, stats, bar, actions, speed, toast, nearby);

    public static void Readouts216(Control screen, Simulation sim, float bottom, (string Label,string Key)? prompt)
        => FlightConsole.Draw(screen,sim,bottom,prompt);
}
