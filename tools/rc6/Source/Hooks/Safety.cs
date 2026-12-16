using Godot;
using System.Text.Json;
namespace SpaceNext;
public static partial class Hooks{
 static ulong closedId,drainAt;
 public static void Closing(Node audio){closedId=audio.GetInstanceId();drainAt=Time.GetTicksMsec()+145;}
 public static bool Closed(Node audio)=>closedId==audio.GetInstanceId();
 public static void StopAll(Node audio){
  Closing(audio);
  foreach(var child in audio.GetChildren()) if(child is AudioStreamPlayer p){p.Stop();p.Stream=null;}
 }
 public static void Drain(SceneTree tree,int code){
  // Fast simulation clocks can expire the menu timer before the mixer has drained.
  if(Time.GetTicksMsec()<drainAt){tree.CreateTimer(.03,true,false,true).Timeout+=()=>Drain(tree,code);return;}
  tree.Quit(code);
 }
 static string? error;
 // Protect a valid autosave if the latest manual slot failed at startup.
 static bool recovery;
 public static void Recovered(){recovery=false;}
 public static void ExplicitWorld(object? options){if(options!=null) recovery=false;}
 public static string ReadChecked(string path){
  error=null;
  var raw=Godot.FileAccess.GetFileAsString(path);
  try {
   using var doc=JsonDocument.Parse(raw);
   if(doc.RootElement.ValueKind!=JsonValueKind.Object||!doc.RootElement.TryGetProperty("version",out var version)||version.ValueKind!=JsonValueKind.Number||!version.TryGetInt32(out int v))throw new JsonException();
   if(v>2){protectedSlots.Add(path);error="Bu kayıt daha yeni bir oyun sürümü gerektiriyor. Başka bir kayıt seçin.";throw new InvalidDataException(error);}
   protectedSlots.Remove(path);return raw;
  }catch(JsonException){protectedSlots.Add(path);error="Kayıt eksik veya bozuk. Yedekler menüsünden sağlam bir kayıt seçin.";throw new InvalidDataException(error);}
 }
 public static string Friendly(string original){
  var message=error;error=null;
  return message!=null&&TranslationServer.GetLocale().StartsWith("tr")?message:original;
 }
}
public static partial class Hooks{
 static readonly HashSet<string> protectedSlots=new();
 public static bool CanWrite(string slot){
  var path="user://saves/"+slot+".json";
  if(slot=="auto"&&recovery)return false;
  return !protectedSlots.Contains(path)||!Godot.FileAccess.FileExists(path);
 }
 public static void StartupWarning(Node root,string message){
  recovery=true;
  if(TranslationServer.GetLocale().StartsWith("tr")) message+="\nOtomatik kayıt korumaya alındı. Bir kayıt yükleyin veya yeni oyun başlatın.";
  else message+="\nAutosave protected. Load a save or start a new game.";
  root.GetTree().ProcessFrame+=Show;
  void Show(){
   root.GetTree().ProcessFrame-=Show;
   var dialog=new AcceptDialog{Title="SpaceGame",DialogText=message};
   root.AddChild(dialog);dialog.Confirmed+=dialog.QueueFree;
   dialog.PopupCentered();
  }
 }
}
