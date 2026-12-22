// What else ScriptHookDotNet has that needs the Mac's own version.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Forms;

namespace GTA {

// A .ini file, whose order and comments stay.
internal sealed class IniFile {
  internal readonly string FilePath;
  readonly List<string> lines = new();
  internal IniFile(string path) => FilePath = path;

  internal void Clear() => lines.Clear();
  internal void Load() {
    lines.Clear();
    if (File.Exists(FilePath)) lines.AddRange(TextFile.Read(FilePath).Replace("\r", "").Split('\n'));
  }
  internal bool Save() {
    try {
      File.WriteAllText(FilePath, ToString());
      return true;
    } catch (Exception e) {
      Log.Line($"{FilePath} could not be written: {e.Message}");
      return false;
    }
  }
  public override string ToString() => string.Join("\r\n", lines);

  static string Section(string line) {
    line = line.Trim();
    var end = line.IndexOf(']');
    return line.StartsWith('[') && end > 0 ? line[1..end].Trim() : null;
  }
  static (string name, string value)? Entry(string line) {
    var t = line.Trim();
    if (t.Length == 0 || t[0] is ';' or '#' or '[' || t.StartsWith("//")) return null;
    var eq = t.IndexOf('=');
    return eq <= 0 ? null : (t[..eq].Trim(), t[(eq + 1)..].Trim());
  }
  IEnumerable<(int line, string section, string name, string value)> Entries() {
    var section = "";
    for (var i = 0; i < lines.Count; i++) {
      if (Section(lines[i]) is { } s) section = s;
      else if (Entry(lines[i]) is { } e) yield return (i, section, e.name, e.value);
    }
  }
  static bool Same(string a, string b) => string.Equals(a, b ?? "", StringComparison.OrdinalIgnoreCase);

  internal string[] GetSectionNames() => lines.Select(Section).Where(s => s != null).Distinct().ToArray();
  internal string[] GetValueNames(string section) =>
      Entries().Where(e => Same(e.section, section)).Select(e => e.name).ToArray();
  internal string GetValue(string section, string name, string otherwise) {
    string any = null;
    foreach (var e in Entries()) {
      if (!Same(e.name, name)) continue;
      if (Same(e.section, section)) return e.value;
      any ??= e.value;
    }
    // Asked for without a section, wherever it is.
    return string.IsNullOrEmpty(section) && any != null ? any : otherwise;
  }
  internal void SetValue(string section, string name, string value) {
    foreach (var e in Entries())
      if (Same(e.section, section) && Same(e.name, name)) {
        lines[e.line] = $"{e.name}={value}";
        return;
      }
    var at = string.IsNullOrEmpty(section) ? 0 : lines.FindIndex(l => Same(Section(l) ?? "", section)) + 1;
    if (at == 0 && !string.IsNullOrEmpty(section)) {
      lines.Add($"[{section}]");
      at = lines.Count;
    }
    while (at < lines.Count && Entry(lines[at]) != null) at++;
    lines.Insert(at, $"{name}={value}");
  }
}

// Text as Windows programs save it: UTF-8, or the old Western code page.
internal static class TextFile {
  internal static string Read(string path) {
    var b = File.ReadAllBytes(path);
    if (b.Length >= 2 && (b[0], b[1]) is (0xFF, 0xFE) or (0xFE, 0xFF)) return File.ReadAllText(path);
    try {
      var at = b.Length >= 3 && b[0] == 0xEF && b[1] == 0xBB && b[2] == 0xBF ? 3 : 0;
      return new UTF8Encoding(false, true).GetString(b, at, b.Length - at);
    } catch (DecoderFallbackException) {
      return Encoding.Latin1.GetString(b);
    }
  }
}

public sealed partial class SettingsFile {
  // The file as given, or where a new one is to go.
  internal static SettingsFile At(string name, string otherwise) {
    foreach (var p in new[] { name, Path.Combine("scripts", name) })
      if (File.Exists(p)) return new SettingsFile(p);
    return new SettingsFile(otherwise);
  }
}

internal static class NetHook {
  internal static readonly @base.Mouse Mouse = new Forms.Mouse();
  internal static void Log(string text) => GTA.Log.Line(text);
}

// The console: what mods print goes to the log; there is none to type in.
public sealed class RemoteConsole : @base.Console {
  internal static readonly RemoteConsole Instance = new();
  public override bool isActive => false;
  public override void Open(string DefaultInput) {
  }
  public override void Open() {
  }
  public override void Close() {
  }
  public override void SendCommand(string CommandLine) => Manager.SendConsoleCommand(CommandLine);
  public override void Print(string Text) => Log.Line($"{Manager.CurrentScript}: {Text}");
}

// The game's memory is not a mod's to change here: what it wrote would hit
// something else than on Windows.
public class MemoryStream : Stream {
  static Exception No() => new NotSupportedException("Direct access to the game's memory does not work on the Mac.");
  public MemoryStream() => throw No();
  public long BaseAddress => 0;
  public override bool CanRead => false;
  public override bool CanSeek => false;
  public override bool CanWrite => false;
  public override long Length => throw No();
  public override long Position {
    get => throw No();
    set => throw No();
  }
  public override void Flush() {
  }
  public override void SetLength(long value) => throw No();
  public override long Seek(long offset, SeekOrigin origin) => throw No();
  public override int Read(byte[] buffer, int offset, int count) => throw No();
  public override void Write(byte[] buffer, int offset, int count) => throw No();
  public byte ReadByte(long offset) => throw No();
  public void WriteByte(byte value, long offset) => throw No();
  public short ReadInt16(long offset) => throw No();
  public void WriteInt16(short value, long offset) => throw No();
  public int ReadInt32(long offset) => throw No();
  public void WriteInt32(int value, long offset) => throw No();
  public long ReadInt64(long offset) => throw No();
  public void WriteInt64(long value, long offset) => throw No();
  public float ReadFloat(long offset) => throw No();
  public void WriteFloat(float value, long offset) => throw No();
  public double ReadDouble(long offset) => throw No();
  public void WriteDouble(double value, long offset) => throw No();
  public byte[] ReadBytes(int Length, long offset) => throw No();
  public void ReadBytes(int Length, long offset, byte[] Target, int TargetOffset) => throw No();
  public void WriteBytes(byte[] Source, int SourceOffset, int Length, long offset) => throw No();
  public void WriteBytes(long offset, params byte[] Bytes) => throw No();
  public long FindByte(byte value, long offset) => throw No();
  public long FindInteger(int value, long offset) => throw No();
  public long FindFloat(float value, long offset) => throw No();
  public long FindBytes(byte[] value, long offset) => throw No();
}

}  // namespace GTA

namespace GTA.value {

// The game's scripts' global variables: not reachable yet, and said so.
public sealed class Globals {
  internal Globals() {
  }
  public bool AreGlobalsSupported => false;
  public int ReadInteger(int index) => 0;
  public float ReadFloat(int index) => 0;
  public string ReadString(int index) => "";
  public void Write(int index, int value) {
  }
  public void Write(int index, float value) {
  }
  public void Write(int index, string value, int MaxLength) {
  }
}

}  // namespace GTA.value

namespace GTA.Forms {

internal sealed class Mouse : @base.Mouse {
  bool enabled;
  // While on, the player stands still and the mouse is a pointer.
  public override bool Enabled {
    get => enabled;
    set {
      if (enabled == value) return;
      enabled = value;
      Game.LocalPlayer.CanControlCharacter = !value;
    }
  }
  // The game keeps the real pointer in the middle and only tells how far it
  // was moved: the pointer of the mods' windows is moved along here.
  internal static void Follow() {
    var size = Bridge.Screen;
    if (Game.Mouse is not { Enabled: true }) {
      Bridge.Mouse = new(size.Width / 2, size.Height / 2);
      return;
    }
    int x = 0, y = 0;
    Nat.GET_MOUSE_INPUT(ref x, ref y);
    var p = Bridge.Mouse;
    Bridge.Mouse = new(Math.Clamp(p.X + x, 0, Math.Max(size.Width - 1, 0)),
                       Math.Clamp(p.Y + y, 0, Math.Max(size.Height - 1, 0)));
  }
  public override PointF Position => new(Graphics.ConvertPixelToUnitsX(Bridge.Mouse.X),
                                         Graphics.ConvertPixelToUnitsY(Bridge.Mouse.Y));
  public override PointF Movement {
    get {
      int x = 0, y = 0;
      Nat.GET_MOUSE_INPUT(ref x, ref y);
      var s = Nat.GET_MOUSE_SENSITIVITY() * 0.0025f;
      return new(x * s, y * s * Game.Resolution.Width / Math.Max(Game.Resolution.Height, 1));
    }
  }
  public override MouseButtons PressedButtons {
    get {
      MouseButtons b = 0;
      foreach (var x in new[] { MouseButtons.Left, MouseButtons.Right, MouseButtons.Middle, MouseButtons.XButton1,
                                MouseButtons.XButton2 })
        if (isButtonDown(x)) b |= x;
      return b;
    }
  }
  public override bool isButtonDown(MouseButtons Button) => Bridge.KeyDown(Button switch {
    MouseButtons.Left => 1,
    MouseButtons.Right => 2,
    MouseButtons.Middle => 4,
    MouseButtons.XButton1 => 5,
    MouseButtons.XButton2 => 6,
    _ => 0,
  });
}

// A script's windows: the last one shown is on top and gets the input.
internal sealed class FormHost {
  readonly List<Form> forms = new();
  Control down;
  internal readonly Script Script;
  internal FormHost(Script s) => Script = s;
  internal bool Any => forms.Count > 0;

  internal void Add(Form f) {
    forms.Remove(f);
    forms.Add(f);
    Game.Mouse.Enabled = true;
  }
  internal void Remove(Form f) {
    if (forms.Remove(f) && forms.Count == 0) Game.Mouse.Enabled = false;
    down = null;
  }

  internal void Draw(Graphics g) {
    g.Scaling = FontScaling.Pixel;
    var e = new GraphicsEventArgs(g);
    foreach (var f in forms.ToArray()) {
      if (down != null && f == forms[^1])
        f.Dragging(down, new MouseEventArgs(true, NetHook.Mouse.Position, MouseButtons.Left));
      f.PaintAll(e);
    }
    var p = Bridge.Mouse;
    g.DrawLine(p.X, p.Y, p.X + 14, p.Y + 14, 5, Color.Black);
    g.DrawLine(p.X, p.Y, p.X, p.Y + 19, 5, Color.Black);
    g.DrawLine(p.X, p.Y, p.X + 14, p.Y + 14, 2, Color.White);
    g.DrawLine(p.X, p.Y, p.X, p.Y + 19, 2, Color.White);
  }

  internal void Mouse(MouseEventArgs e, bool pressed) {
    if (forms.Count == 0) return;
    var f = forms[^1];
    if (pressed) {
      // A click on another window brings it forward.
      var hit = forms.FindLast(x => x.Inside(e.PixelLocation));
      if (hit == null) return;
      if (hit != f) {
        forms.Remove(hit);
        forms.Add(f = hit);
      }
      down = f.Under(e.PixelLocation);
      f.Focus(down, down == f ? null : down);
      down.OnMouseDown(e);
      return;
    }
    var was = down;
    down = null;
    if (was == null) return;
    was.OnMouseUp(e);
    was.OnDragRelease(e);
    if (was.Visible && (was == f || was.Inside(e.PixelLocation))) was.OnClick(e);
  }

  internal void Key(KeyEventArgs e, bool pressed) {
    if (forms.Count > 0) forms[^1].KeyInput(e, pressed);
  }
}

}  // namespace GTA.Forms
