extends Node
var n := 0
var last := 0
var samples := []
var count := 250
var begun := Time.get_ticks_usec()
var warm := 35
func _ready():
    process_mode = Node.PROCESS_MODE_ALWAYS
    if OS.get_environment("COUNT") != "": count = int(OS.get_environment("COUNT"))
    if OS.get_environment("WARM") != "": warm = int(OS.get_environment("WARM"))
func _process(_dt):
    n += 1
    var now := Time.get_ticks_usec()
    if n == warm:
        print("READY_US ", now-begun, " GPU ",RenderingServer.get_video_adapter_name()," SIZE ",DisplayServer.window_get_size())
    if n > warm:
        samples.append([now-last, RenderingServer.get_rendering_info(RenderingServer.RENDERING_INFO_TOTAL_DRAW_CALLS_IN_FRAME), int(Performance.get_monitor(Performance.TIME_PHYSICS_PROCESS)*1000000), Performance.get_monitor(Performance.OBJECT_RESOURCE_COUNT), int(Performance.get_monitor(Performance.MEMORY_STATIC)/1024), Performance.get_monitor(Performance.OBJECT_NODE_COUNT)])
    last = now
    if samples.size() == count:
        print("DATA ", JSON.stringify(samples))
        set_process(false)
        var all_ships = get_node_or_null("/root/Main/Ships")
        if all_ships:
            print("STATUS ships=", all_ships.get_child_count(), " visible=", all_ships.get_children().filter(func(s): return s.visible).size(), " zoom=", get_viewport().get_camera_2d().zoom)
        get_tree().root.propagate_notification(NOTIFICATION_WM_CLOSE_REQUEST)
