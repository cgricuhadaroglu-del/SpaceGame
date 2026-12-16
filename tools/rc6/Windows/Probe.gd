extends Node

const WARM := 35
var frame := 0
var last := 0
var initial := 0
var inactive := 0
var samples := 310
var times := []
var draws := []
var output := ""

func _ready():
    process_mode = Node.PROCESS_MODE_ALWAYS
    var args := OS.get_cmdline_user_args()
    if args.has("--bigbattle-demo"):
        samples = 140
    for arg in args:
        if arg.begins_with("--bench-samples="):
            samples = clampi(int(arg.get_slice("=", 1)), 100, 3000)
    if args.has("--bench-write"):
        output = OS.get_executable_path().get_base_dir().path_join("samples.json")
    times.resize(samples)
    draws.resize(samples)

func _process(_dt):
    frame += 1
    var now := Time.get_ticks_usec()
    if frame == 3:
        var initial_group := get_node_or_null("/root/Main/Ships")
        if initial_group != null:
            initial = initial_group.get_child_count()
    if frame > WARM:
        var index := frame - WARM - 1
        times[index] = now - last
        draws[index] = RenderingServer.get_rendering_info(RenderingServer.RENDERING_INFO_TOTAL_DRAW_CALLS_IN_FRAME)
        if not get_window().has_focus():
            inactive += 1
    last = now
    if frame != WARM + samples:
        return
    set_process(false)
    var ending := 0
    var visible_end := 0
    var group := get_node_or_null("/root/Main/Ships")
    if group != null:
        ending = group.get_child_count()
        for ship in group.get_children():
            if ship is CanvasItem and ship.visible:
                visible_end += 1
    var result := {
        "gpu":RenderingServer.get_video_adapter_name(), "platform":OS.get_name(),
        "us":times, "draws":draws, "size":str(DisplayServer.window_get_size()),
        "initial":initial, "ending":ending, "visible_end":visible_end,
        "inactive":inactive, "warm":WARM
    }
    var encoded := JSON.stringify(result)
    if output == "":
        print("FPS_DATA ", encoded)
    else:
        var f := FileAccess.open(output, FileAccess.WRITE)
        if f == null:
            push_error("FPS results could not be saved")
        else:
            f.store_string(encoded)
            f.close()
            print("FPS_COMPLETE ", samples)
    get_tree().root.propagate_notification(NOTIFICATION_WM_CLOSE_REQUEST)
