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
    var field := ImageTexture.create_from_image(props)
    mat.set_shader_parameter("relief",field)
    mat.set_shader_parameter("span",Vector2(3,1))
    mat.set_shader_parameter("enabled_surface",true)
    mat.set_shader_parameter("cover",1.0)
    mat.set_shader_parameter("detailed",true)
    mat.set_shader_parameter("light_dir",Vector2.LEFT)
    pose(0)
    var normal := await frame()
    props.set_pixel(1,1,Color(0.92,0.28,0.71))
    field.update(props)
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
    print("Lighting tests ",count," failures ",failures)
    quit(0 if failures==0 else 1)
