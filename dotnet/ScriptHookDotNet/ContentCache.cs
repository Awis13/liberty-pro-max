// The object that stands for each handle, so that a mod gets the same one
// again, and the data mods attach to handles.
using System.Collections.Generic;

namespace GTA {

public sealed class ContentCache {
  public const int MAX_FIRES = 100;
  public static Dictionary<string, object> metadata = new();
  static readonly Dictionary<(HandleType, int), @base.HandleObject> s_things = new();
  static readonly Dictionary<int, Player> s_players = new();
  static readonly object s_lock = new();

  static T Get<T>(HandleType type, int handle, System.Func<int, T> make) where T : @base.HandleObject {
    if (handle == 0) return null;
    lock (s_lock) {
      if (s_things.TryGetValue((type, handle), out var o)) {
        o.ResetExists();
        return (T)o;
      }
      if (s_things.Count > 8192) s_things.Clear();
      var made = make(handle);
      s_things[(type, handle)] = made;
      return made;
    }
  }
  static void Put(@base.HandleObject o) {
    lock (s_lock) s_things[(o.Type, o.Handle)] = o;
  }
  static void Drop(@base.HandleObject o) {
    lock (s_lock) s_things.Remove((o.Type, o.Handle));
  }

  public static Player GetPlayer(int id) {
    lock (s_lock) {
      if (!s_players.TryGetValue(id, out var p)) s_players[id] = p = new Player(id);
      return p;
    }
  }
  public static Ped GetPed(int handle, bool wasCreatedByScript) => Get(HandleType.Ped, handle, h => new Ped(h));
  public static Vehicle GetVehicle(int handle, bool wasCreatedByScript) =>
      Get(HandleType.Vehicle, handle, h => new Vehicle(h));
  public static Object GetObject(int handle, bool wasCreatedByScript) => Get(HandleType.Object, handle, h => new Object(h));
  public static Pickup GetPickup(int handle, bool wasCreatedByScript) => Get(HandleType.Pickup, handle, h => new Pickup(h));
  public static Group GetGroup(int handle, bool wasCreatedByScript) => Get(HandleType.Group, handle, h => new Group(h));
  public static Blip GetBlip(int handle, bool wasCreatedByScript) => Get(HandleType.Blip, handle, h => new Blip(h));
  public static Camera GetCamera(int handle, bool wasCreatedByScript) => Get(HandleType.Camera, handle, h => new Camera(h));
  public static ScriptedFire GetFire(int handle, bool wasCreatedByScript) =>
      Get(HandleType.ScriptedFire, handle, h => new ScriptedFire(h));

  public static void AddPed(Ped p) => Put(p);
  public static void RemovePed(Ped p) => Drop(p);
  public static void AddVehicle(Vehicle v) => Put(v);
  public static void AddObject(Object o) => Put(o);
  public static void AddPickup(Pickup p) => Put(p);
  public static void AddGroup(Group g, bool wasCreatedByScript) => Put(g);
  public static void RemoveGroup(Group g) => Drop(g);
  public static void AddBlip(Blip b, bool wasCreatedByScript) => Put(b);
  public static void AddCamera(Camera c, bool wasCreatedByScript) => Put(c);
  public static void AddFire(ScriptedFire f, bool wasCreatedByScript) => Put(f);

  static string Id(int item, string name) => item + "#" + name.ToLower();
  public static object GetMetaData(int item, string name) => metadata.GetValueOrDefault(Id(item, name));
  public static void SetMetaData(int item, string name, object value) => metadata[Id(item, name)] = value;
  public static bool HasMetaData(int item, string name) => metadata.ContainsKey(Id(item, name));
}

}  // namespace GTA
