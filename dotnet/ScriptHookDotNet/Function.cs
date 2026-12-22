// Calls of the game's natives by name (GTA.Native).
using System;
using System.Collections.Generic;
using System.IO;

namespace GTA.Native {

public enum vtype {
  var_void, var_int, var_uint, var_float, var_bool, var_string, var_ped, var_vehicle, var_model, var_player, var_group,
  var_object, var_pickup, var_blip, var_camera, var_vector3, xvar_parameter, xvar_pointer
}

public class Parameter {
  public object Value { get; set; }
  public vtype TargetType { get; set; }
  public Type OriginalType { get; internal set; }
  internal virtual bool isPointer => false;

  protected Parameter() {
  }
  public Parameter(vtype type, object value) {
    TargetType = type;
    Value = value;
  }
  public Parameter(object value) => SetValue(value);
  public Parameter(Parameter value) => Set(value.TargetType, value.Value);

  internal static vtype GetType(Type t) {
    if (t == null) return vtype.var_void;
    if (t.IsEnum) t = Enum.GetUnderlyingType(t);
    if (t == typeof(int) || t == typeof(short) || t == typeof(sbyte) || t == typeof(long)) return vtype.var_int;
    if (t == typeof(uint) || t == typeof(ushort) || t == typeof(byte) || t == typeof(ulong)) return vtype.var_uint;
    if (t == typeof(float) || t == typeof(double)) return vtype.var_float;
    if (t == typeof(bool)) return vtype.var_bool;
    if (t == typeof(string)) return vtype.var_string;
    if (t == typeof(Ped)) return vtype.var_ped;
    if (t == typeof(Vehicle)) return vtype.var_vehicle;
    if (t == typeof(Model)) return vtype.var_model;
    if (t == typeof(Player)) return vtype.var_player;
    if (t == typeof(Group)) return vtype.var_group;
    if (t == typeof(GTA.Object)) return vtype.var_object;
    if (t == typeof(Pickup)) return vtype.var_pickup;
    if (t == typeof(Blip)) return vtype.var_blip;
    if (t == typeof(Camera)) return vtype.var_camera;
    if (t == typeof(Vector3)) return vtype.var_vector3;
    return vtype.var_void;
  }

  public void Set(vtype type, object value) {
    TargetType = type;
    Value = value;
  }
  public void SetTargetType(vtype type) => TargetType = type;
  public void SetTargetValue(object value) => Value = value;
  public void SetValue(object value) {
    if (value is double d) value = (float)d;
    Set(GetType(value?.GetType()), value);
  }

  public static implicit operator Parameter(int source) => new((object)source);
  public static implicit operator Parameter(uint source) => new((object)source);
  public static implicit operator Parameter(float source) => new((object)source);
  public static implicit operator Parameter(double source) => new((object)source);
  public static implicit operator Parameter(bool source) => new((object)source);
  public static implicit operator Parameter(string source) => new((object)source ?? "");
  public static implicit operator Parameter(Ped source) => new(vtype.var_ped, source);
  public static implicit operator Parameter(Vehicle source) => new(vtype.var_vehicle, source);
  public static implicit operator Parameter(Model source) => new((object)source);
  public static implicit operator Parameter(Player source) => new(vtype.var_player, source);
  public static implicit operator Parameter(Group source) => new(vtype.var_group, source);
  public static implicit operator Parameter(GTA.Object source) => new(vtype.var_object, source);
  public static implicit operator Parameter(Pickup source) => new(vtype.var_pickup, source);
  public static implicit operator Parameter(Blip source) => new(vtype.var_blip, source);
  public static implicit operator Parameter(Camera source) => new(vtype.var_camera, source);
  public static implicit operator Parameter(Vector3 source) => new((object)source);
  public override string ToString() => Value?.ToString() ?? "";

  // The 32 bits a native gets for the value.
  internal In Raw() => Value switch {
    null => 0,
    string s => s,
    bool b => b,
    float f => f,
    double d => (float)d,
    uint u => u,
    Player p => p.ID,
    Model m => m.Hash,
    @base.HandleObject o => o.Handle,
    Enum e => unchecked((int)Convert.ToInt64(e)),
    IConvertible c => unchecked((int)Convert.ToInt64(c)),
    _ => 0,
  };
}

public class Pointer : Parameter {
  internal Pointer() {
  }
  internal override bool isPointer => true;
  public Pointer(Type type) {
    OriginalType = type;
    TargetType = GetType(type);
  }
  static Pointer Of(object v) {
    var p = new Pointer();
    p.SetValue(v);
    p.OriginalType = v?.GetType();
    return p;
  }
  public static implicit operator Pointer(int source) => Of(source);
  public static implicit operator Pointer(uint source) => Of(source);
  public static implicit operator Pointer(float source) => Of(source);
  public static implicit operator Pointer(double source) => Of(source);
  public static implicit operator Pointer(bool source) => Of(source);
  public static implicit operator Pointer(string source) => Of(source);
  public static implicit operator Pointer(Ped source) => Of(source);
  public static implicit operator Pointer(Vehicle source) => Of(source);
  public static implicit operator Pointer(Model source) => Of(source);
  public static implicit operator Pointer(Player source) => Of(source);
  public static implicit operator Pointer(Group source) => Of(source);
  public static implicit operator Pointer(GTA.Object source) => Of(source);
  public static implicit operator Pointer(Pickup source) => Of(source);
  public static implicit operator Pointer(Blip source) => Of(source);
  public static implicit operator Pointer(Camera source) => Of(source);
  public static implicit operator Pointer(Vector3 source) => Of(source);
  public static implicit operator Pointer(Type type) => new(type);

  static T To<T>(Pointer p) => p.Value switch {
    null => default,
    T t => t,
    _ => (T)Function.Convert(p.Raw().V, typeof(T)),
  };
  static float Number(Pointer p) =>
      p.Value is IConvertible c and not string ? System.Convert.ToSingle(c) : 0;
  static long Whole(Pointer p) => p.Value switch {
    float f => (long)f,
    IConvertible c and not string => System.Convert.ToInt64(c),
    _ => unchecked((int)p.Raw().V),
  };
  public static implicit operator int(Pointer source) => unchecked((int)Whole(source));
  public static implicit operator uint(Pointer source) => unchecked((uint)Whole(source));
  public static implicit operator float(Pointer source) => Number(source);
  public static implicit operator double(Pointer source) => Number(source);
  public static implicit operator bool(Pointer source) => Whole(source) != 0;
  public static implicit operator string(Pointer source) => source.ToString();
  public static implicit operator Ped(Pointer source) => To<Ped>(source);
  public static implicit operator Vehicle(Pointer source) => To<Vehicle>(source);
  public static implicit operator Model(Pointer source) => To<Model>(source);
  public static implicit operator Group(Pointer source) => To<Group>(source);
  public static implicit operator GTA.Object(Pointer source) => To<GTA.Object>(source);
  public static implicit operator Pickup(Pointer source) => To<Pickup>(source);
  public static implicit operator Blip(Pointer source) => To<Blip>(source);
  public static implicit operator Camera(Pointer source) => To<Camera>(source);
  public static implicit operator Vector3(Pointer source) => To<Vector3>(source);
  public Parameter ToInputParameter() => new(TargetType, Value);
}

public sealed class Function {
  readonly record struct Known(uint Hash, string Args);
  // natives.txt: a line for each, "NAME HASH arguments", an argument being
  // p (a pointer) or v (a value).
  static readonly Dictionary<string, Known> s_natives = Read();
  static readonly HashSet<string> s_told = new();

  static Dictionary<string, Known> Read() {
    var all = new Dictionary<string, Known>(3000, StringComparer.OrdinalIgnoreCase);
    using var r = new StreamReader(typeof(Function).Assembly.GetManifestResourceStream("natives.txt"));
    while (r.ReadLine() is { } l) {
      var w = l.Split(' ');
      all[w[0]] = new Known(System.Convert.ToUInt32(w[1], 16), w[2]);
    }
    return all;
  }

  static void Tell(string name, string what) {
    lock (s_told)
      if (s_told.Add(name)) Log.Line($"{Manager.CurrentScript}: {name} {what}");
  }

  // The script engine's arithmetic, which the PC game has as opcodes only.
  static bool Arithmetic(string name, Parameter[] a, out uint result) {
    float F(int i) => i < a.Length ? BitConverter.UInt32BitsToSingle(a[i].Raw().V) : 0;
    int I(int i) => i < a.Length ? unchecked((int)a[i].Raw().V) : 0;
    const double Degrees = Math.PI / 180;
    double? f = null;
    int? n = null;
    switch (name.ToUpperInvariant()) {
      case "SIN": f = Math.Sin(F(0) * Degrees); break;
      case "COS": f = Math.Cos(F(0) * Degrees); break;
      case "TAN": f = Math.Tan(F(0) * Degrees); break;
      case "ASIN": f = Math.Asin(F(0)) / Degrees; break;
      case "ACOS": f = Math.Acos(F(0)) / Degrees; break;
      case "ATAN": f = Math.Atan(F(0)) / Degrees; break;
      case "ATAN2": f = Math.Atan2(F(0), F(1)) / Degrees; break;
      case "SQRT": f = Math.Sqrt(F(0)); break;
      case "POW": f = Math.Pow(F(0), F(1)); break;
      case "EXP": f = Math.Exp(F(0)); break;
      case "ABSF": f = Math.Abs(F(0)); break;
      case "ABSI": n = Math.Abs(I(0)); break;
      case "FLOOR": n = (int)Math.Floor(F(0)); break;
      case "CEIL": n = (int)Math.Ceiling(F(0)); break;
      case "ROUND": n = (int)Math.Floor(F(0) + 0.5); break;
      case "TO_FLOAT": f = I(0); break;
      case "SHIFT_LEFT": n = I(0) << I(1); break;
      case "SHIFT_RIGHT": n = I(0) >> I(1); break;
      case "VMAG": f = Math.Sqrt(F(0) * F(0) + F(1) * F(1) + F(2) * F(2)); break;
      case "VMAG2": f = F(0) * F(0) + F(1) * F(1) + F(2) * F(2); break;
      case "VDIST" or "VDIST2":
        var d = (F(0) - F(3)) * (F(0) - F(3)) + (F(1) - F(4)) * (F(1) - F(4)) + (F(2) - F(5)) * (F(2) - F(5));
        f = name.EndsWith('2') ? d : Math.Sqrt(d);
        break;
    }
    result = f is { } x ? BitConverter.SingleToUInt32Bits((float)x) : unchecked((uint)(n ?? 0));
    return f != null || n != null;
  }

  internal static object Convert(uint v, Type t) {
    var i = unchecked((int)v);
    if (t.IsEnum) return Enum.ToObject(t, i);
    if (t == typeof(int) || t == typeof(object)) return i;
    if (t == typeof(uint)) return v;
    if (t == typeof(float)) return BitConverter.UInt32BitsToSingle(v);
    if (t == typeof(double)) return (double)BitConverter.UInt32BitsToSingle(v);
    if (t == typeof(bool)) return (v & 0xFF) != 0;
    if (t == typeof(Ped)) return ContentCache.GetPed(i, false);
    if (t == typeof(Vehicle)) return ContentCache.GetVehicle(i, false);
    if (t == typeof(GTA.Object)) return ContentCache.GetObject(i, false);
    if (t == typeof(Pickup)) return ContentCache.GetPickup(i, false);
    if (t == typeof(Group)) return ContentCache.GetGroup(i, false);
    if (t == typeof(Blip)) return ContentCache.GetBlip(i, false);
    if (t == typeof(Camera)) return ContentCache.GetCamera(i, false);
    if (t == typeof(Player)) return ContentCache.GetPlayer(i);
    if (t == typeof(Model)) return new Model(i);
    if (t.IsPrimitive) return unchecked(System.Convert.ChangeType(t == typeof(byte) ? v & 0xFF : v, t));
    return t.IsValueType ? Activator.CreateInstance(t) : null;
  }

  static object Invoke(string name, Type type, Parameter[] args) {
    args ??= Array.Empty<Parameter>();
    if (Arithmetic(name, args, out var value)) return Convert(value, type);
    if (!s_natives.TryGetValue(name, out var native)) {
      Tell(name, "is not a function of this game");
      return Convert(0, type);
    }
    // Some mods leave the last argument away.
    if (args.Length == 1 && name.ToUpperInvariant() is "SET_CAM_ACTIVE" or "SET_CAM_PROPAGATE")
      args = new[] { args[0], true };

    // What each argument is on the native's side: a vector handed over by
    // value is its three numbers.
    var refs = new Vector3[args.Length];
    var at = new int[args.Length];
    var n = 0;
    Bridge.Begin(native.Hash);
    try {
      for (var i = 0; i < args.Length; i++) {
        var p = args[i] ?? new Parameter(vtype.var_int, 0);
        at[i] = n;
        var pointer = p.isPointer || (n < native.Args.Length && native.Args[n] == 'p' && p.Value is not string);
        if (p.Value is Vector3 v) {
          if (pointer) {
            Bridge.Ref(ref v);
            n++;
          } else {
            Bridge.Value(v.X);
            Bridge.Value(v.Y);
            Bridge.Value(v.Z);
            n += 3;
          }
          continue;
        }
        var raw = p.Raw();
        if (pointer) {
          var u = raw.V;
          Bridge.Ref(ref u);
        } else {
          Bridge.Value(raw);
        }
        n++;
      }
      if (n > Bridge.MaxArgs) throw new ArgumentException(name + ": too many arguments");
      var text = type == typeof(string);
      if (!Bridge.Go(text)) {
        Tell(name, "is not in this version of the game");
        return Convert(0, type);
      }
      var result = Bridge.R;
      object answer = text ? Bridge.RS : null;
      var raws = new uint[args.Length];
      for (var i = 0; i < args.Length; i++) {
        if (args[i] is not Pointer p) continue;
        if (p.TargetType == vtype.var_vector3) refs[i] = Bridge.Back<Vector3>(at[i]);
        else raws[i] = Bridge.Back<uint>(at[i]);
      }
      for (var i = 0; i < args.Length; i++)
        if (args[i] is Pointer p)
          p.Value = p.TargetType == vtype.var_vector3 ? refs[i] : Convert(raws[i], TypeOf(p));
      return answer ?? Convert(result, type);
    } finally {
      Bridge.End();
    }
  }

  static Type TypeOf(Pointer p) => p.TargetType switch {
    vtype.var_uint => typeof(uint),
    vtype.var_float => typeof(float),
    vtype.var_bool => typeof(bool),
    vtype.var_ped => typeof(Ped),
    vtype.var_vehicle => typeof(Vehicle),
    vtype.var_model => typeof(Model),
    vtype.var_player => typeof(Player),
    vtype.var_group => typeof(Group),
    vtype.var_object => typeof(GTA.Object),
    vtype.var_pickup => typeof(Pickup),
    vtype.var_blip => typeof(Blip),
    vtype.var_camera => typeof(Camera),
    _ => typeof(int),
  };

  public static T Call<T>(string Name, params Parameter[] Arguments) =>
      Invoke(Name, typeof(T), Arguments) is T t ? t : default;
  public static void Call(string Name, params Parameter[] Arguments) => Invoke(Name, typeof(int), Arguments);
  internal static object Call(string name, Type type, Parameter[] args) => Invoke(name, type ?? typeof(int), args);
}

[Serializable]
public sealed class Template {
  readonly Parameter[] arguments;
  readonly Type type;
  public Template(string Name, params Parameter[] Arguments) : this(Name, null, Arguments) {
  }
  public Template(string Name, Type ReturnType, params Parameter[] Arguments) {
    this.Name = Name;
    type = ReturnType;
    arguments = Arguments;
  }
  public string Name { get; }
  public object ReturnValue { get; private set; }
  public bool wasInvoked { get; private set; }
  public int ArgumentCount => arguments.Length;
  public Parameter Argument(int index) => arguments[index];
  public object Invoke() {
    var r = Function.Call(Name, type, arguments);
    ReturnValue = type == null ? null : r;
    wasInvoked = true;
    return ReturnValue;
  }
}

}  // namespace GTA.Native
