/*
* Copyright (c) 2009-2011 Hazard (hazard_x@gmx.net / twitter.com/HazardX)
* (licence: LICENSE-ScriptHookDotNet)
*/
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace GTA {

public struct ScriptAction {
  public ScriptActionID ID;
  public Action Act;
  public ScriptAction(ScriptActionID id, Action a) {
    ID = id;
    Act = a;
  }
}

[Guid("4a37a67c-c639-4548-8ad5-72f021623f9f")]
public abstract class Script : IDisposable {
  readonly Dictionary<string, object> metadata = new();
  value.Resources resources;
  SettingsFile settings;
  readonly string path, filename, name;
  int interval;
  long nextTick;
  bool running, waiting;
  int failures;

  internal readonly List<Fiber> Fibers = new();
  internal string ModFolder;
  internal readonly Forms.FormHost FormHost;
  internal event EventHandler EachTick;

  static string Id(int item, string name) => item + "#" + name.ToLower();
  internal object GetMetaData(int item, string name) => metadata.GetValueOrDefault(Id(item, name));
  internal void SetMetaData(int item, string name, object value) => metadata[Id(item, name)] = value;
  internal bool HasMetaData(int item, string name) => metadata.ContainsKey(Id(item, name));

  internal bool CanWaitNow => Fiber.Current != null;
  internal int RenderID {
    get {
      var id = -1;
      Nat.GET_SCRIPT_RENDERTARGET_RENDER_ID(ref id);
      return id;
    }
  }

  protected Script() {
    path = Manager.StartingPath ?? GetType().Name;
    filename = Path.GetFileName(path);
    name = filename.EndsWith(".net.dll", StringComparison.OrdinalIgnoreCase) ? filename[..^8]
                                                                             : Path.GetFileNameWithoutExtension(filename);
    GUID = Guid.NewGuid();
    GeneralInfo = "";
    running = true;
    FormHost = new Forms.FormHost(this);
    Manager.Created(this);
  }

  // The script's .ini, which has the name of the script's file.
  public SettingsFile Settings {
    get {
      if (settings == null) {
        var beside = Path.Combine(Path.GetDirectoryName(path) ?? "", name + ".ini");
        settings = File.Exists(beside) ? new SettingsFile(beside) : SettingsFile.At(name + ".ini", beside);
        settings.Load();
      }
      return settings;
    }
  }
  public Player Player => Game.LocalPlayer;

  // Milliseconds between two Ticks; 0: every frame.
  public int Interval {
    get => interval;
    set {
      interval = Math.Max(value, 0);
      nextTick = Environment.TickCount64 + interval;
    }
  }

  public bool isKeyPressed(Keys Key) => Game.isKeyPressed(Key);
  public bool Exists(object Object) => Object is not null && (Object is not @base.Object o || o.Exists());
  public bool Exists(@base.Object GtaObject) => GtaObject is not null && GtaObject.Exists();

  static Keys With(Keys key, bool shift, bool ctrl, bool alt) => (key & Keys.KeyCode) | (shift ? Keys.Shift : 0) |
                                                                 (ctrl ? Keys.Control : 0) | (alt ? Keys.Alt : 0);
  public void BindKey(Keys Key, KeyPressDelegate MethodToBindTo) => BoundKeys.Add(new BoundKeyItem(Key, MethodToBindTo));
  public void BindKey(Keys Key, bool Shift, bool Ctrl, bool Alt, KeyPressDelegate MethodToBindTo) =>
      BindKey(With(Key, Shift, Ctrl, Alt), MethodToBindTo);
  public void UnbindKey(Keys Key) => BoundKeys.RemoveAll(k => k.Key == Key);
  public void UnbindKey(Keys Key, bool Shift, bool Ctrl, bool Alt) => UnbindKey(With(Key, Shift, Ctrl, Alt));
  public void BindConsoleCommand(string Command, ConsoleCommandDelegate MethodToBindTo) =>
      ConsoleCommands.Add(new BoundCommandItem(Command, MethodToBindTo));
  public void BindConsoleCommand(string Command, ConsoleCommandDelegate MethodToBindTo, string HelpText) =>
      BindConsoleCommand(Command, MethodToBindTo);
  public void UnbindConsoleCommand(string Command) => ConsoleCommands.RemoveAll(c => c.Command == Command.ToLower());
  public void BindScriptCommand(string Command, ScriptCommandDelegate MethodToBindTo) =>
      ScriptCommands.Add(new BoundScriptCommandItem(Command, MethodToBindTo));
  public void UnbindScriptCommand(string Command) => ScriptCommands.RemoveAll(c => c.Command == Command.ToLower());
  // The phone's numbers are not looked at: these do nothing.
  public void BindPhoneNumber(string PhoneNumber, PhoneDialDelegate MethodToBindTo) {
  }
  public void UnbindPhoneNumber(string PhoneNumber) {
  }

  public void SendScriptCommand(Guid TargetScriptGUID, string Command, params object[] Parameter) =>
      Manager.SendScriptCommand(this, TargetScriptGUID, Command, Parameter);
  public void SendScriptCommand(Script TargetScript, string Command, params object[] Parameter) {
    if (TargetScript != null) SendScriptCommand(TargetScript.GUID, Command, Parameter);
  }
  public void SendScriptCommand(string TargetScriptGUID, string Command, params object[] Parameter) {
    if (Guid.TryParse(TargetScriptGUID, out var id)) SendScriptCommand(id, Command, Parameter);
  }
  public bool isScriptRunning(Guid GUID) => Manager.IsScriptRunning(GUID);
  public bool isScriptRunning(string GUID) => Guid.TryParse(GUID, out var id) && isScriptRunning(id);

  protected internal void Wait(int ms) {
    waiting = true;
    try {
      Manager.WaitInScript(ms);
    } finally {
      waiting = false;
    }
  }

  protected internal value.Resources Resources => resources ??= new value.Resources(this);

  public event EventHandler Tick;
  public event KeyEventHandler KeyDown;
  public event KeyEventHandler KeyUp;
  public event MouseEventHandler MouseDown;
  public event MouseEventHandler MouseUp;
  public event ConsoleEventHandler ConsoleCommand;
  public event ScriptCommandEventHandler ScriptCommand;
#pragma warning disable 67  // never raised (BindPhoneNumber)
  public event PhoneDialEventHandler PhoneNumberDialed;
#pragma warning restore 67
  // Every frame, for drawing only.
  public event GraphicsEventHandler PerFrameDrawing;

  public Guid GUID { get; protected set; }
  public string GeneralInfo { get; protected set; }
  public bool isRunning => running;
  public bool isWaiting => waiting;
  public string Name => name;
  public string Filename => filename;
  public string FullName => filename + ":" + name;
  public override string ToString() => name;

  public List<BoundKeyItem> BoundKeys = new();
  public List<BoundScriptCommandItem> ScriptCommands = new();
  public List<BoundCommandItem> ConsoleCommands = new();
  public Graphics GFX;

  public void Abort(bool calledFromManager) => running = false;
  public void Abort() => Manager.AbortScript(this);
  public void Dispose() => GC.SuppressFinalize(this);

  // --- One frame, on the main thread.
  internal void Frame(List<Keys> down, List<Keys> up) {
    Manager.Running = this;
    foreach (var k in down) KeyEvent(k, true);
    foreach (var k in up) KeyEvent(k, false);
    var now = Stopwatch.GetTimestamp();
    for (var i = 0; i < Fibers.Count && running; i++) {
      var f = Fibers[i];
      if (!f.Busy || f.WakeAt > now) continue;
      f.Resume();
      Check(f);
    }
    // While any of the script's code waits, no new Tick.
    if (running && (Tick != null || EachTick != null) && !Fibers.Exists(f => f.Busy)) DoTick();
    if (!running) {
      // What still waits unwinds (Manager.WaitInScript).
      foreach (var f in Fibers)
        if (f.Busy) f.Resume();
      return;
    }
    if (PerFrameDrawing != null || FormHost.Any) Manager.As(this, Draw);
    Manager.Running = null;
  }

  void DoTick() {
    var due = Environment.TickCount64 >= nextTick;
    if (!due && EachTick == null) return;
    if (due) nextTick = Environment.TickCount64 + interval;
    Do(() => {
      EachTick?.Invoke(this, EventArgs.Empty);
      if (due) Tick?.Invoke(this, EventArgs.Empty);
    });
  }

  void KeyEvent(Keys key, bool down) {
    if (!running) return;
    var e = new KeyEventArgs(key);
    if (e.isMouseButton) {
      var at = Bridge.Mouse;
      var m = new MouseEventArgs(Game.Mouse.Enabled,
                                 new System.Drawing.PointF(Graphics.ConvertPixelToUnitsX(at.X),
                                                           Graphics.ConvertPixelToUnitsY(at.Y)),
                                 e.MouseButton);
      if (FormHost.Any) Do(() => FormHost.Mouse(m, down));
      if ((down ? MouseDown : MouseUp) != null) Do(() => (down ? MouseDown : MouseUp)?.Invoke(this, m));
      // And on: they are keys as well (Keys.RButton).
    } else if (FormHost.Any) {
      Do(() => FormHost.Key(e, down));
    }
    if (down && BoundKeys.Count > 0) {
      var plain = Helper.RemoveRedundantKeyModifiers(key);
      foreach (var b in BoundKeys.ToArray())
        if (b.Key == key || b.Key == plain) Do(() => b.Delegate?.Invoke());
    }
    if ((down ? KeyDown : KeyUp) != null) Do(() => (down ? KeyDown : KeyUp)?.Invoke(this, e));
  }

  // Runs the script's code on a thread of its that does not wait.
  void Do(Action a) {
    var f = Fibers.Find(x => !x.Busy);
    if (f == null) {
      if (Fibers.Count >= 16) return;
      Fibers.Add(f = new Fiber(name));
    }
    f.Start(() => Manager.As(this, a));
    Check(f);
  }

  void Check(Fiber f) {
    if (f.Failed is not { } e) return;
    f.Failed = null;
    Failure(e);
  }

  void Failure(Exception e) {
    if (++failures <= 5) Log.Line($"{filename}: error in {GetType().FullName}: {e}");
    if (failures == 1) Manager.Say($"Mod {filename}: {e.GetType().Name}: {e.Message}");
    if (failures < 50) return;
    Log.Line($"{filename}: stopped {GetType().FullName}, too many errors");
    Manager.Say($"Mod {filename} was stopped: too many errors. See ScriptHookDotNet.log.");
    Manager.AbortScript(this);
  }

  void Draw() {
    try {
      GFX ??= new Graphics();
      GFX.InitFrame();
      if (FormHost.Any) FormHost.Draw(GFX);
      PerFrameDrawing?.Invoke(this, new GraphicsEventArgs(GFX));
    } catch (Exception e) {
      Failure(e);
    }
  }

  internal void ScriptCommandReceived(ScriptCommandEventArgs args) {
    if (!running) return;
    foreach (var c in ScriptCommands.ToArray())
      if (c.Command == args.Command.ToLower()) c.Delegate?.Invoke(args.sender, args.Parameters);
    ScriptCommand?.Invoke(args.sender, args);
  }
  internal void ConsoleCommandReceived(string cmd, string[] args) {
    if (!running) return;
    foreach (var c in ConsoleCommands.ToArray())
      if (c.Command == cmd) c.Delegate?.Invoke(new ParameterCollection(args));
    ConsoleCommand?.Invoke(null, new ConsoleEventArgs(cmd, args));
  }
}

}  // namespace GTA
