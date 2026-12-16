extends Node
var n := 0
var last := 0
var modes=["base","Lamps","Rooms","RoomLife","Guns","Live","Emit","Marks","CachedExterior","Ships","multi","point","StarLight","BackgroundLayer","WorldDecor","ShipFx","CombatFx","SmokeFx","Gfx/PostFx","Hud","Canvas","Grade","empty","base"]
var group=[]
var change=[]
var begin=75
var stride=12
var status=[]
var main
func _ready():
    process_mode = Node.PROCESS_MODE_ALWAYS
    process_priority = 3000
func turn(obj, prop, val):
    if obj==null:return
    change.append([obj,prop,obj.get(prop)])
    obj.set(prop,val)
func select(mode):
    for a in change:a[0].set(a[1],a[2])
    change=[]
    if mode=="base":return
    if mode=="point" or mode=="multi":
        for node in main.find_children("*","PointLight2D",true,false):turn(node,"enabled",false)
        if mode=="multi":turn(main.get_node("StarLight"),"enabled",false)
    elif mode=="Grade":turn(main.get_node("Gfx/Env").environment,"adjustment_enabled",false)
    elif mode=="Canvas":
        for node in main.get_children():
            if node is CanvasLayer and node.name!="BackgroundLayer":turn(node,"visible",false)
    elif mode=="empty":
        for node in main.get_children():
            if node is CanvasLayer or node is CanvasItem:turn(node,"visible",false)
    elif mode=="StarLight":turn(main.get_node("StarLight"),"enabled",false)
    elif main.has_node(mode):turn(main.get_node(mode),"visible",false)
    else:
        for v in main.get_node("Ships").get_children():
            turn(v.get_node_or_null(mode),"visible",false)
func _process(_dt):
    n+=1
    var now=Time.get_ticks_usec()
    if n==begin-1:
        main=get_node("/root/Main")
        main.process_mode=Node.PROCESS_MODE_DISABLED
    if n>=begin:
        var g=int((n-begin)/float(stride))
        var m=(n-begin)%stride
        if g>=modes.size():
            print("LAYERS ",JSON.stringify(status))
            select("base")
            main.process_mode=Node.PROCESS_MODE_INHERIT
            set_process(false)
            get_tree().root.propagate_notification(NOTIFICATION_WM_CLOSE_REQUEST)
            return
        if m==0:
            group=[]
            select(modes[g])
        if m>=3:
            group.append([now-last,RenderingServer.get_rendering_info(RenderingServer.RENDERING_INFO_TOTAL_DRAW_CALLS_IN_FRAME)])
            if m==stride-1:status.append([modes[g],group])
    last=now
