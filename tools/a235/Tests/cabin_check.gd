extends SceneTree

# Check the actual rasterized mounts at all four orientations. The 64 x 64
# local plan is rendered at 3x. Only the floor hatch may cover the room centre.
const LAYERS = ["tread", "sill", "console", "conduit", "locker", "readout", "guides"]
var failures := 0

func check(ok: bool, label: String) -> void:
    if not ok:
        failures += 1
        printerr(label)

func _initialize() -> void:
    var args := OS.get_cmdline_user_args()
    if args.size() != 1:
        printerr("Expected a compiled Grid directory")
        quit(2)
        return
    var images := {}
    for id in LAYERS:
        var path := args[0].path_join("pr_deck_" + id + ".svg")
        var img := Image.new()
        var error := img.load_svg_from_string(FileAccess.get_file_as_string(path))
        if error != OK or img.get_size() != Vector2i(192, 192):
            printerr("Invalid cabin layer ", path)
            quit(1)
            return
        images[id] = img
        var rect := img.get_used_rect()
        check(rect.has_area(), "Missing " + id)
        if id != "tread":
            check(rect.end.y <= 60, "Socket beyond inside edge " + id)
        for side in range(4):
            if id != "tread":
                check(not img.get_used_rect().intersects(Rect2i(60, 60, 72, 72)), "Blocked lane " + id)
            check(not img.get_used_rect().intersects(Rect2i(84, 0, 24, 8)), "Outside socket " + id)
            img.rotate_90(CLOCKWISE)
    for id in ["readout", "guides"]:
        var lighting: Image = images[id]
        var metal: Image = images["console" if id == "readout" else "sill"]
        var lit := 0
        for y in range(60):
            for x in range(192):
                if lighting.get_pixel(x, y).a > 0.55:
                    lit += 1
                    check(metal.get_pixel(x, y).a > 0, "Floating lamp " + id)
        check(lit > 24, "No controls illuminated " + id)
    print("Room mounts ", LAYERS.size(), " rotations ", 4 * LAYERS.size(), " failures ", failures)
    quit(0 if failures == 0 else 1)
