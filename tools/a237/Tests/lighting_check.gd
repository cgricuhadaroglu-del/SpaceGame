extends SceneTree

# GPU test. Run with a rendering display and pass the absolute Grid path.
var failures := 0
var count := 0
var vp: SubViewport
var mat: ShaderMaterial
var plate: Sprite2D

func check(ok: bool, reason: String):
    count += 1
    if not ok:
        push_error(reason)
        failures += 1

func _init():
    run.call_deferred()

func frame() -> Image:
    await process_frame
    await RenderingServer.frame_post_draw
    return vp.get_texture().get_image()

func pose(angle: float):
    plate.rotation = angle
    var inverse := plate.transform.affine_inverse()
    mat.set_shader_parameter("world_origin", plate.transform * Vector2(-192,-64))
    mat.set_shader_parameter("local_basis", Vector4(inverse.x.x,inverse.y.x,inverse.x.y,inverse.y.y)/128.0)

# Match the two stacked RGBA planes supplied by GatherSurfaces.
func pack_heights(img: Image) -> Image:
    var w := img.get_width()
    var h := img.get_height()
    var packed := Image.create(w, h*2, false, Image.FORMAT_RGBA8)
    packed.fill(Color(0,0,0,0))
    packed.blit_rect(img,Rect2i(0,0,w,h),Vector2i.ZERO)
    for y in range(1,h-1):
        for x in range(1,w-1):
            var levels := Color(0,0,0,0)
            for k in range(4):
                var offset: Vector2i = [Vector2i.LEFT, Vector2i.UP, Vector2i.RIGHT, Vector2i.DOWN][k]
                var neighbour := img.get_pixel(x+offset.x,y+offset.y)
                levels[k] = neighbour.r if neighbour.a>0 else 0
            packed.set_pixel(x,h+y,levels)
    return packed

func run():
    var grid := OS.get_cmdline_user_args()[0]
    vp = SubViewport.new()
    vp.size = Vector2i(160,160)
    vp.transparent_bg = true
    vp.render_target_update_mode = SubViewport.UPDATE_ALWAYS
    root.add_child(vp)
    plate = Sprite2D.new()
    var img := Image.new()
    check(img.load_svg_from_string(FileAccess.get_file_as_string(grid.path_join("pr_skin.svg"))) == OK, "Missing plate")
    plate.texture = ImageTexture.create_from_image(img)
    plate.texture_filter = CanvasItem.TEXTURE_FILTER_NEAREST
    plate.position = Vector2(80,80)
    vp.add_child(plate)
    mat = ShaderMaterial.new()
    var code := Shader.new()
    code.code = FileAccess.get_file_as_string(grid.path_join("hull_light.gdshader"))
    mat.shader = code
    plate.material = mat
    var props := Image.create(5,3,false,Image.FORMAT_RGBA8)
    props.fill(Color.TRANSPARENT)
    props.set_pixel(1,1,Color(0.45,0.58,0.45))
    props.set_pixel(2,1,Color(0.45,0.58,0.45))
    props.set_pixel(3,1,Color(0.45,0.58,0.45))
    var field := ImageTexture.create_from_image(pack_heights(props))
    mat.set_shader_parameter("relief",field)
    mat.set_shader_parameter("span",Vector2(3,1))
    mat.set_shader_parameter("enabled_surface",true)
    mat.set_shader_parameter("cover",1.0)
    mat.set_shader_parameter("detailed",true)
    mat.set_shader_parameter("light_dir",Vector2.LEFT)
    pose(0)
    var normal := await frame()
    props.set_pixel(1,1,Color(0.92,0.28,0.71))
    field.update(pack_heights(props))
    var raised := await frame()
    check(normal.get_pixel(28,80).r-raised.get_pixel(28,80).r>0.1,"High plate should shadow neighbour")
    check(normal.get_pixel(100,80)==raised.get_pixel(100,80),"Shadow leaked past its reach")
    var sources := PackedVector4Array()
    sources.resize(10)
    sources[0] = Vector4(1.5,0.5,0.77,4)
    mat.set_shader_parameter("sources",sources)
    mat.set_shader_parameter("source_count",1)
    mat.set_shader_parameter("energy",Vector4(1,1,0,0))
    var hot := await frame()
    check(hot.get_pixel(67,79).r > raised.get_pixel(67,79).r+0.06,"Thrust did not reflect on metal")
    check(hot.get_pixel(0,0).a==0.0,"Lighting filled empty space")
    mat.set_shader_parameter("source_count",0)
    var off := await frame()
    check(off.get_data()==raised.get_data(),"A removed engine kept shining")
    for i in range(1,4):
        pose(PI*i/2.0)
        var turned := await frame()
        for j in range(i): turned.rotate_90(COUNTERCLOCKWISE)
        var different := 0
        for y in range(16,144):
            for x in range(16,144):
                if absf(turned.get_pixel(x,y).r-raised.get_pixel(x,y).r)>0.025: different+=1
        check(different<4,"Lighting left the rotating local frame (%d pixels)"%different)
    pose(0)
    # Fit two glints to a single test plate so we can probe their falloff and
    # interference without depending on a specific ship layout.
    var pulses := PackedVector4Array()
    pulses.resize(12)
    pulses[0] = Vector4(1.24,0.50,4.6,1.0)
    pulses[1] = Vector4(1,0.41,0.08,0)
    pulses[2] = Vector4(1.74,0.50,4.6,1.0)
    pulses[3] = Vector4(0.09,0.6,1,0)
    mat.set_shader_parameter("pulses",pulses)
    mat.set_shader_parameter("pulse_count",2)
    var both := await frame()
    var warm := both.get_pixel(46,80)-off.get_pixel(46,80)
    var cool := both.get_pixel(110,80)-off.get_pixel(110,80)
    check(warm.r > warm.b+0.065,"Kinetic flash lost its warm highlight")
    check(cool.b > cool.r+0.065,"Shield impact lost its cool highlight")
    check(both.get_pixel(80,80)==off.get_pixel(80,80),"Remote armour lit by local hit")
    check(both.get_pixel(0,0).a==0,"A flash lit space outside the ship")
    pose(PI/2.0)
    var rotated := await frame()
    rotated.rotate_90(COUNTERCLOCKWISE)
    check(absf(rotated.get_pixel(46,80).r-both.get_pixel(46,80).r)<0.015,"Hit left the rotating hull")
    pose(0)
    mat.set_shader_parameter("pulse_count",1)
    pulses[0] = Vector4(1.24,0.50,4.6,0.23)
    mat.set_shader_parameter("pulses",pulses)
    var gentle := await frame()
    var dim := gentle.get_pixel(46,80).r-off.get_pixel(46,80).r
    check(dim>0.005 && dim<warm.r*0.5,"Reduced flash intensity was not respected")
    check(gentle.get_pixel(110,80)==off.get_pixel(110,80),"Expired impact persisted")
    mat.set_shader_parameter("pulse_count",0)
    var cold := await frame()
    check(cold.get_data()==off.get_data(),"A cooled plate retained light")
    mat.set_shader_parameter("pulse_count",2)
    props.set_pixel(2,1,Color.TRANSPARENT)
    field.update(pack_heights(props))
    var detached := await frame()
    mat.set_shader_parameter("pulse_count",0)
    var clear := await frame()
    check(detached.get_data()==clear.get_data(),"Detached cells still reflect flashes")
    # The material samples are from the actual shipping table. Keep the same
    # sprite, cell and sun for every comparison to isolate the finish.
    var table: Dictionary = JSON.parse_string(FileAccess.get_file_as_string(grid.path_join("surfaces.json")))
    var metal: Array = table["titan_plate"]
    var ceramic: Array = table["armor_ceramic"]
    var fired: Array = table["fired_plate"]
    props.set_pixel(1,1,Color.TRANSPARENT)
    props.set_pixel(3,1,Color.TRANSPARENT)
    props.set_pixel(2,1,Color(metal[0],metal[1],metal[2]))
    field.update(pack_heights(props))
    var titanium := await frame()
    props.set_pixel(2,1,Color(ceramic[0],ceramic[1],ceramic[2]))
    field.update(pack_heights(props))
    var enamel := await frame()
    props.set_pixel(2,1,Color(fired[0],fired[1],fired[2]))
    field.update(pack_heights(props))
    var fired_plate := await frame()
    var peak := titanium.get_pixel(46,80).b
    check(peak > enamel.get_pixel(46,80).b+0.04,"Ceramic and titanium highlights merged")
    check(peak > fired_plate.get_pixel(46,80).b+0.04,"Fired hull lost its matte response")
    props.set_pixel(2,1,Color(metal[0],metal[1],metal[2]))
    field.update(pack_heights(props))
    mat.set_shader_parameter("gentle_gloss",true)
    var satin := await frame()
    check(peak > satin.get_pixel(46,80).b+0.02,"Gentle mode retained the sharp glint")
    mat.set_shader_parameter("gentle_gloss",false)
    props.set_pixel(2,1,Color(metal[0],metal[1],metal[2],87.0/255))
    field.update(pack_heights(props))
    var burnt := await frame()
    check(peak > burnt.get_pixel(46,80).b+0.1,"Burnt alloy still reflects like fresh titanium")
    check(burnt.get_pixel(46,80).a==titanium.get_pixel(46,80).a,"Burn changed hull coverage")
    props.set_pixel(2,1,Color(metal[0],metal[1],metal[2]))
    field.update(pack_heights(props))
    var repaired := await frame()
    check(repaired.get_data()==titanium.get_data(),"A repaired plate retained soot")
    mat.set_shader_parameter("light_dir",Vector2.RIGHT)
    var reversed := await frame()
    check(titanium.get_pixel(20,80).r > reversed.get_pixel(20,80).r+0.15,"West lip did not turn away from the sun")
    check(titanium.get_pixel(139,80).r < reversed.get_pixel(139,80).r-0.15,"East lip did not face the sun")
    var glint := titanium.get_pixel(26,80)
    var shade := reversed.get_pixel(26,80)
    check(glint.r < 0.999 and glint.b < 0.999,"Polished shoulder saturated to white")
    check(glint.b > satin.get_pixel(26,80).b+0.015,"Reduced gloss did not soften the shoulder")
    check(shade.b > shade.r+0.2,"Cool return missing from the unlit flange")
    check(glint.a == shade.a,"Changing light changed the plate silhouette")
    mat.set_shader_parameter("detailed",false)
    var compact := await frame()
    check(compact.get_pixel(139,80).r>compact.get_pixel(20,80).r,"Compact hull lost directional lighting")
    # Check every new fitting through the real SVG loader at its native aspect.
    # A light change may alter colour but never close an opening or erase a bolt.
    mat.set_shader_parameter("detailed",true)
    for art in ["pr_cowl_service","pr_cowl_intake","pr_cowl_spar","pr_cowl_rim"]:
        var hardware := Image.new()
        var loaded := hardware.load_svg_from_string(FileAccess.get_file_as_string(grid.path_join(art+".svg")))
        check(loaded==OK and hardware.get_used_rect().has_area(),art+" has no visible surface")
        if loaded!=OK: continue
        plate.texture=ImageTexture.create_from_image(hardware)
        plate.scale=Vector2.ONE*(128.0/hardware.get_width())
        pose(0)
        mat.set_shader_parameter("light_dir",Vector2.LEFT)
        var from_port := await frame()
        mat.set_shader_parameter("light_dir",Vector2.RIGHT)
        var from_starboard := await frame()
        var changed := 0
        var occupied := 0
        var same_coverage := true
        for y in range(160):
            for x in range(160):
                var left := from_port.get_pixel(x,y)
                var right := from_starboard.get_pixel(x,y)
                if left.a!=right.a: same_coverage=false
                if left.a>0.5:
                    occupied+=1
                    if absf(left.r-right.r)>0.025: changed+=1
        check(same_coverage,art+" changed silhouette under reverse lighting")
        check(occupied>750 and changed>occupied*0.1,art+" did not pick up the new light direction")
    print("Lighting tests ",count," failures ",failures)
    quit(0 if failures==0 else 1)
