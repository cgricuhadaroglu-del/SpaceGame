extends Node
var frames := 0
func _ready():
    process_mode = Node.PROCESS_MODE_ALWAYS
    process_priority = 750
func _process(_dt):
    frames += 1
    var dir = OS.get_environment("IMAGES")
    var scenario = OS.get_environment("SCENE")
    if frames == 35 and scenario=="ui":
        var toggle=get_tree().root.find_child("AdaptiveEffects",true,false)
        if not toggle or not toggle.is_visible_in_tree() or not toggle.button_pressed:
            print("MISSING_SETTING")
            get_tree().quit(2)
            return
        print("TOGGLE ",toggle.text," ",toggle.button_pressed)
    var target=35 if scenario=="ui" else 43
    if frames==target:
        var shot=get_viewport().get_texture().get_image()
        print("SHOT ",scenario," ",shot.get_size()," ",shot.save_png(dir+"/"+scenario+".png"))
        set_process(false)
        get_tree().root.propagate_notification(NOTIFICATION_WM_CLOSE_REQUEST)
