extends Node
var n = 0
func _ready():
    process_mode = Node.PROCESS_MODE_ALWAYS
func _process(_dt):
    n += 1
    if n == 18:
        var toggle := get_tree().root.find_child("AdaptiveEffects",true,false) as CheckButton
        if not toggle:
            print("MISSING_SETTING")
            get_tree().quit(2)
            return
        print("SETTING ", toggle.text, " before=",toggle.button_pressed," visible=",toggle.is_visible_in_tree()," box=",toggle.get_global_rect())
        var mode := OS.get_environment("CHANGE")
        if mode != "":
            toggle.button_pressed = mode == "on"
            print("TOGGLE ",toggle.button_pressed)
        var parent=toggle.get_parent()
        while parent and not parent is TabContainer:
            parent=parent.get_parent()
        if parent: parent.current_tab=0
    if n == 35:
        var path=OS.get_environment("SHOT")
        if path != "":
            print("SHOT ",get_viewport().get_texture().get_image().save_png(path))
        set_process(false)
        get_tree().root.propagate_notification(NOTIFICATION_WM_CLOSE_REQUEST)
