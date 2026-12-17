using Godot;
using Uzay.Game;
using System.Runtime.CompilerServices;

namespace SpaceNext;

public static partial class Hooks
{
    // Keep the career in Session.Sim. Only the standalone editor sees unlimited
    // parts. Never pass the studio blueprint to the paid refit / autosave path.
    static bool studioActive,studioChecked;
    static void OpenStudio199(Control title)
    {
        if(studioActive)return;
        var tree=title.GetTree();
        Session.EditBlueprint=Session.Sim?.PlayerShip?.Design.Blueprint;
        studioActive=true;
        if(tree.ChangeSceneToFile("res://scenes/Editor.tscn")!=Error.Ok)
        {
            Session.EditBlueprint=null;
            studioActive=false;
        }
    }
    public static bool Free199(bool sandbox)=>sandbox||studioActive;
    public static void ResetStudio199()=>studioActive=false;

    [UnsafeAccessor(UnsafeAccessorKind.Method,Name="TestFight")]
    static extern void Test199(EditorScreen e);
    [UnsafeAccessor(UnsafeAccessorKind.Method,Name="FlyTest")]
    static extern void Fly199(EditorScreen e);
    [UnsafeAccessor(UnsafeAccessorKind.Field,Name="_flyBtn")]
    static extern ref Button FlyButton199(EditorScreen e);
    [UnsafeAccessor(UnsafeAccessorKind.Field,Name="_career")]
    static extern ref bool Career199(EditorScreen e);
    public static void StudioButton199(Button? fly)
    {
        if(!studioActive || fly==null)return;
        fly.Text=L("STUDIO_TRY");
        fly.TooltipText=L("STUDIO_INFO");
    }
    public static bool TryStudio199(EditorScreen editor)
    {
        if(!studioActive)return false;
        Test199(editor);
        return true;
    }
    public static bool BackStudio199(EditorScreen editor)
    {
        if(!studioActive)return false;
        studioActive=false;
        Session.TestFight=null;
        Session.TitleShown=false;
        editor.GetTree().ChangeSceneToFile("res://scenes/Main.tscn");
        return true;
    }
    [UnsafeAccessor(UnsafeAccessorKind.Method,Name="OpenWorkshop")]
    static extern void Workshop199(Main game);
    [UnsafeAccessor(UnsafeAccessorKind.Field,Name="_testFight")]
    static extern ref bool Fight199(Main game);
    public static void CheckStudio199(Main game)
    {
        if(!studioChecked || !Args().Contains("--autopilot"))return;
        GD.Print($"STUDIO flight={Fight199(game)} active={studioActive} clean={Session.FlyBlueprint==null}");
        if(Fight199(game) && Args().Contains("--studio-loop"))
            Callable.From(()=>Workshop199(game)).CallDeferred();
    }
    static void StudioTrial199(EditorScreen editor)
    {
        bool ok=!Career199(editor)&&Session.FlyBlueprint==null&&Build199(editor).IsValid;
        GD.Print($"STUDIO ready={ok} test={Session.TestFight!=null}");
        if(!ok)throw new InvalidDataException("Studio state");
        if(studioChecked)
        {
            GD.Print($"STUDIO returned parts={Take199(editor).parts.Count} career={Career199(editor)} clean={Session.FlyBlueprint==null}");
            return;
        }
        studioChecked=true;
        if(Args().Contains("--studio-plan"))Trial199(editor);
        if(Args().Contains("--studio-fly"))Fly199(editor);
        else if(Args().Contains("--studio-return"))BackStudio199(editor);
    }
}
