extends Node
var n=0
func _ready():
 process_mode=Node.PROCESS_MODE_ALWAYS
func _process(_delta):
 n+=1
 if n==25:
  print("REQUEST_CLOSE")
  get_tree().root.propagate_notification(NOTIFICATION_WM_CLOSE_REQUEST)
 if n==5000:
  print("TIMEOUT")
  get_tree().quit(9)
