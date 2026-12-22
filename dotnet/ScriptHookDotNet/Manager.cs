// Runs the scripts: each has threads of its own, of which one at a time goes
// on while the others wait, so that Wait() can stop in the middle of a
// script's code until a later frame.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Threading;
using System.Windows.Forms;

namespace GTA {

internal static class Log {
  static readonly object s_lock = new();
  static StreamWriter s_to;
  internal static void Open(string path) {
    try {
      s_to = new StreamWriter(path, false) { AutoFlush = true };
    } catch (Exception) {
    }
  }
  internal static void Line(string text) {
    lock (s_lock) {
      try {
        s_to?.WriteLine($"{DateTime.Now:HH:mm:ss} {text}");
      } catch (Exception) {
      }
    }
    Console.WriteLine("lpm-mods: " + text);
  }
}

// Unwinds a script's thread that was stopped while it waited.
internal sealed class ScriptStopped : Exception {
}

// A thread that runs a script's code when told to, and hands back when the
// code ends or waits.
internal sealed class Fiber {
  [ThreadStatic] internal static Fiber Current;
  readonly SemaphoreSlim go = new(0), back = new(0);
  Action job;
  internal bool Busy;
  internal bool IsTick;
  internal long WakeAt;
  internal Exception Failed;

  internal Fiber(string name) {
    var t = new Thread(Loop, 16 << 20) { IsBackground = true, Name = name };
    t.Start();
  }

  void Loop() {
    Current = this;
    Bridge.HasTurn = true;
    Helper.EnforceCulture();
    for (;;) {
      go.Wait();
      try {
        job();
      } catch (ScriptStopped) {
      } catch (Exception e) {
        Failed = e;
      }
      Busy = false;
      back.Release();
    }
  }

  internal void Start(Action a) {
    job = a;
    Busy = true;
    Resume();
  }

  internal void Resume() {
    go.Release();
    if (back.Wait(5000)) return;
    Log.Line($"{Manager.Running?.ToString() ?? "a script"} has been busy for 5 seconds; the other mods wait for it");
    back.Wait();
    Log.Line("it goes on");
  }

  // On the fiber's own thread.
  internal void Wait(int ms) {
    WakeAt = ms <= 0 ? 0 : Stopwatch.GetTimestamp() + ms * Stopwatch.Frequency / 1000;
    back.Release();
    go.Wait();
  }
}

internal static class Manager {
  // Whose code runs on this thread (and on threads that code started).
  static readonly AsyncLocal<Script> s_current = new();
  // The folder that script's mod is in, for its relative paths (host/bridge.c).
  static readonly AsyncLocal<string> s_folder = new(change => Bridge.lpm_mod_folder(change.CurrentValue));
  static string ModFolder(string file) {
    var parts = System.IO.Path.GetRelativePath(Root, file ?? Root).Split('/');
    return parts.Length > 1 && parts[0] != ".." ? parts[0] : null;
  }
  internal static Script CurrentScript => s_current.Value;
  internal static Script Running;  // for the log
  internal static readonly List<Script> Scripts = new();
  static readonly Queue<(Type type, string path)> s_toStart = new();
  // The type and file a script's constructor learns its name from.
  internal static string StartingPath;

  static string s_message;
  static long s_messageUntil;

  internal static string Root = "";
  internal static string Path(params string[] p) => System.IO.Path.Combine(Root, System.IO.Path.Combine(p));

  internal static void Add(Type type, string path) => s_toStart.Enqueue((type, path));
  internal static void Say(string text) {
    s_message = text;
    s_messageUntil = Environment.TickCount64 + 10000;
  }

  internal static void As(Script s, Action a) {
    var (was, folder) = (s_current.Value, s_folder.Value);
    (s_current.Value, s_folder.Value) = (s, s?.ModFolder);
    try {
      a();
    } finally {
      (s_current.Value, s_folder.Value) = (was, folder);
    }
  }

  // The scripts' part of every frame, for ever.
  internal static void Run() {
    Bridge.HasTurn = true;
    var keys = new bool[256];
    var down = new List<Keys>();
    var up = new List<Keys>();
    for (;;) {
      Bridge.lpm_wait_turn();
      try {
        Bridge.StartDrawing();
        down.Clear();
        up.Clear();
        for (var i = 1; i < 256; i++) {
          var d = Bridge.KeyDown(i);
          if (d == keys[i]) continue;
          keys[i] = d;
          // Left and right of these come as the plain key, as in Windows.
          if (i is >= 0xA0 and <= 0xA5) continue;
          (d ? down : up).Add((Keys)i | Modifiers());
        }
        Forms.Mouse.Follow();
        // One new script a frame: starting some takes long.
        if (s_toStart.TryDequeue(out var next)) StartScript(next.type, next.path);
        foreach (var s in Scripts.ToArray()) s.Frame(down, up);
        if (s_message != null) ShowMessage();
        Bridge.ServeOthers();
        Bridge.FinishDrawing();
      } catch (Exception e) {
        Log.Line("internal error: " + e);
      }
      Bridge.lpm_give_turn(Bridge.OpDone);
    }
  }

  static Keys Modifiers() => (Bridge.KeyDown(0x10) ? Keys.Shift : 0) | (Bridge.KeyDown(0x11) ? Keys.Control : 0) |
                             (Bridge.KeyDown(0x12) ? Keys.Alt : 0);

  static void ShowMessage() {
    if (Environment.TickCount64 > s_messageUntil) {
      s_message = null;
      return;
    }
    Graphics.Text(s_message, 20, 20, Bridge.Screen.Width - 40, 200, TextAlignment.WordBreak, System.Drawing.Color.White,
                  "Arial", Math.Max(14, Bridge.Screen.Height / 45f), true, false, FontEffect.Edge, 1.5f,
                  System.Drawing.Color.Black);
  }

  static void StartScript(Type type, string path) {
    var f = new Fiber(type.Name);
    Script made = null;
    f.Start(() => {
      StartingPath = path;
      s_folder.Value = ModFolder(path);
      made = (Script)Activator.CreateInstance(type, true);
    });
    // The constructor may have waited: the script itself knows its fibers.
    var s = made ?? Constructing;
    Constructing = null;
    if (f.Failed != null) {
      var e = f.Failed is System.Reflection.TargetInvocationException t ? t.InnerException : f.Failed;
      Log.Line($"{System.IO.Path.GetFileName(path)}: {type.FullName} could not be started: {e}");
      Say($"Mod {System.IO.Path.GetFileName(path)}: {type.Name} could not be started ({e.GetType().Name}). " +
          "See ScriptHookDotNet.log in the mods folder.");
      if (s != null) Scripts.Remove(s);
      return;
    }
    if (s == null) return;
    s.Fibers.Add(f);
    Log.Line($"started {type.FullName} ({System.IO.Path.GetFileName(path)})");
  }

  // Set by Script's constructor.
  internal static Script Constructing;
  internal static void Created(Script s) {
    Constructing = s;
    s_current.Value = s;
    s.ModFolder = s_folder.Value;
    Scripts.Add(s);
  }

  // --- What the classes of ScriptHookDotNet ask for.
  internal static void ThrowNonExisting(@base.Object o) => throw new NonExistingObjectException(
      NonExistingObjectException.DEFAULT_MESSAGE + " (" + o.GetType().Name + " " + o.UID + ")");

  internal static void WaitInScript(int ms) {
    var f = Fiber.Current;
    if (f == null) {  // drawing, or a thread of the mod's own
      if (!Bridge.HasTurn) Thread.Sleep(Math.Max(ms, 1));
      return;
    }
    var s = CurrentScript;
    if (s != null && !s.isRunning) throw new ScriptStopped();
    f.Wait(ms);
    if (s != null && !s.isRunning) throw new ScriptStopped();
  }

  internal static Script Find(Guid id) => Scripts.Find(s => s.GUID == id);
  internal static bool IsScriptRunning(Guid id) => Find(id)?.isRunning ?? false;
  internal static void AbortScript(Script s) {
    s.Abort(true);
    Scripts.Remove(s);
  }

  internal static void SendScriptCommand(Script from, Guid to, string command, object[] args) {
    var s = Find(to);
    if (s != null) As(s, () => s.ScriptCommandReceived(new ScriptCommandEventArgs(from, command, args)));
  }

  internal static void SendConsoleCommand(string line) {
    var words = line.Split(' ', StringSplitOptions.RemoveEmptyEntries);
    if (words.Length == 0) return;
    foreach (var s in Scripts.ToArray()) As(s, () => s.ConsoleCommandReceived(words[0].ToLower(), words[1..]));
  }

  internal static void ShowMessage(string text, int ms) =>
      Nat.PRINT_STRING_WITH_LITERAL_STRING_NOW("STRING", text, ms, true);

  internal static void GetPlayerAndCurrentVehicleHandle(out int ped, out int vehicle) {
    ped = vehicle = 0;
    Nat.GET_PLAYER_CHAR(Nat.CONVERT_INT_TO_PLAYERINDEX((uint)Nat.GET_PLAYER_ID()), ref ped);
    if (ped != 0 && Nat.IS_CHAR_IN_ANY_CAR(ped)) Nat.GET_CAR_CHAR_IS_USING(ped, ref vehicle);
  }
}

}  // namespace GTA
