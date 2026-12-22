// The few things of System.Windows.Forms that script mods use without
// opening a window of Windows' own: key names, mouse buttons, the program's
// path.
using System;
using System.Drawing;
using System.Reflection;
using System.Runtime.CompilerServices;

[assembly: AssemblyVersion("10.0.0.0")]
[assembly: InternalsVisibleTo("ScriptHookDotNet")]
[assembly: InternalsVisibleTo("ScriptHost")]

namespace System.Windows.Forms {

[Flags]
public enum Keys {
  KeyCode = 0xFFFF, Modifiers = -65536, None = 0, LButton = 1, RButton = 2, Cancel = 3, MButton = 4, XButton1 = 5,
  XButton2 = 6, Back = 8, Tab = 9, LineFeed = 10, Clear = 12, Return = 13, Enter = 13, ShiftKey = 16, ControlKey = 17,
  Menu = 18, Pause = 19, Capital = 20, CapsLock = 20, KanaMode = 21, HanguelMode = 21, HangulMode = 21, JunjaMode = 23,
  FinalMode = 24, HanjaMode = 25, KanjiMode = 25, Escape = 27, IMEConvert = 28, IMENonconvert = 29, IMEAccept = 30,
  IMEAceept = 30, IMEModeChange = 31, Space = 32, Prior = 33, PageUp = 33, Next = 34, PageDown = 34, End = 35, Home = 36,
  Left = 37, Up = 38, Right = 39, Down = 40, Select = 41, Print = 42, Execute = 43, Snapshot = 44, PrintScreen = 44,
  Insert = 45, Delete = 46, Help = 47, D0 = 48, D1, D2, D3, D4, D5, D6, D7, D8, D9, A = 65, B, C, D, E, F, G, H, I, J, K,
  L, M, N, O, P, Q, R, S, T, U, V, W, X, Y, Z, LWin = 91, RWin = 92, Apps = 93, Sleep = 95, NumPad0 = 96, NumPad1,
  NumPad2, NumPad3, NumPad4, NumPad5, NumPad6, NumPad7, NumPad8, NumPad9, Multiply = 106, Add = 107, Separator = 108,
  Subtract = 109, Decimal = 110, Divide = 111, F1 = 112, F2, F3, F4, F5, F6, F7, F8, F9, F10, F11, F12, F13, F14, F15,
  F16, F17, F18, F19, F20, F21, F22, F23, F24, NumLock = 144, Scroll = 145, LShiftKey = 160, RShiftKey = 161,
  LControlKey = 162, RControlKey = 163, LMenu = 164, RMenu = 165, BrowserBack = 166, BrowserForward = 167,
  BrowserRefresh = 168, BrowserStop = 169, BrowserSearch = 170, BrowserFavorites = 171, BrowserHome = 172,
  VolumeMute = 173, VolumeDown = 174, VolumeUp = 175, MediaNextTrack = 176, MediaPreviousTrack = 177, MediaStop = 178,
  MediaPlayPause = 179, LaunchMail = 180, SelectMedia = 181, LaunchApplication1 = 182, LaunchApplication2 = 183,
  OemSemicolon = 186, Oem1 = 186, Oemplus = 187, Oemcomma = 188, OemMinus = 189, OemPeriod = 190, OemQuestion = 191,
  Oem2 = 191, Oemtilde = 192, Oem3 = 192, OemOpenBrackets = 219, Oem4 = 219, OemPipe = 220, Oem5 = 220,
  OemCloseBrackets = 221, Oem6 = 221, OemQuotes = 222, Oem7 = 222, Oem8 = 223, OemBackslash = 226, Oem102 = 226,
  ProcessKey = 229, Packet = 231, Attn = 246, Crsel = 247, Exsel = 248, EraseEof = 249, Play = 250, Zoom = 251,
  NoName = 252, Pa1 = 253, OemClear = 254, Shift = 65536, Control = 131072, Alt = 262144
}

[Flags]
public enum MouseButtons { None = 0, Left = 0x100000, Right = 0x200000, Middle = 0x400000, XButton1 = 0x800000, XButton2 = 0x1000000 }
public enum DialogResult { None, OK, Cancel, Abort, Retry, Ignore, Yes, No, TryAgain = 10, Continue = 11 }
public enum MessageBoxButtons { OK, OKCancel, AbortRetryIgnore, YesNoCancel, YesNo, RetryCancel }
public enum MessageBoxIcon { None = 0, Hand = 16, Stop = 16, Error = 16, Question = 32, Exclamation = 48, Warning = 48, Asterisk = 64, Information = 64 }

public class KeyEventArgs : EventArgs {
  public KeyEventArgs(Keys keyData) => KeyData = keyData;
  public Keys KeyData { get; }
  public Keys KeyCode => KeyData & Keys.KeyCode;
  public int KeyValue => (int)KeyCode;
  public Keys Modifiers => KeyData & Keys.Modifiers;
  public bool Shift => (KeyData & Keys.Shift) != 0;
  public bool Control => (KeyData & Keys.Control) != 0;
  public bool Alt => (KeyData & Keys.Alt) != 0;
  public bool Handled { get; set; }
  public bool SuppressKeyPress { get; set; }
}
public delegate void KeyEventHandler(object sender, KeyEventArgs e);

public class MouseEventArgs : EventArgs {
  public MouseEventArgs(MouseButtons button, int clicks, int x, int y, int delta) =>
      (Button, Clicks, X, Y, Delta) = (button, clicks, x, y, delta);
  public MouseButtons Button { get; }
  public int Clicks { get; }
  public int X { get; }
  public int Y { get; }
  public int Delta { get; }
  public Point Location => new(X, Y);
}
public delegate void MouseEventHandler(object sender, MouseEventArgs e);

public class KeysConverter {
  public object ConvertFromString(string text) => Enum.Parse(typeof(Keys), text, true);
  public string ConvertToString(object value) => value?.ToString();
}

// What ScriptHookDotNet fills in.
static class Host {
  internal static string Folder = "";
  internal static Action<string> Say = _ => {};
  internal static Func<int, bool> KeyDown = _ => false;
  internal static Func<Size> Screen = () => new Size(1920, 1080);
  internal static Func<Point> Mouse = () => default;
}

public sealed class Application {
  // The mods' folder is in the game folder's place.
  public static string StartupPath => Host.Folder;
  public static string ExecutablePath => IO.Path.Combine(Host.Folder, "GTAIV.exe");
  public static string ProductVersion => "1.0.8.0";
  public static void DoEvents() {
  }
  public static void EnableVisualStyles() {
  }
}
public class SystemInformation {
  public static Size PrimaryMonitorSize => Host.Screen();
  public static Rectangle VirtualScreen => new(default, Host.Screen());
}
public class Screen {
  public static Screen PrimaryScreen { get; } = new();
  public static Screen[] AllScreens => new[] { PrimaryScreen };
  public Rectangle Bounds => new(default, Host.Screen());
  public Rectangle WorkingArea => Bounds;
}
public sealed class Cursor {
  public static Point Position {
    get => Host.Mouse();
    set {
    }
  }
  public static void Show() {
  }
  public static void Hide() {
  }
}
public class Control {
  public static Keys ModifierKeys => (Host.KeyDown(16) ? Keys.Shift : 0) | (Host.KeyDown(17) ? Keys.Control : 0) |
                                     (Host.KeyDown(18) ? Keys.Alt : 0);
  public static MouseButtons MouseButtons => (Host.KeyDown(1) ? MouseButtons.Left : 0) |
                                             (Host.KeyDown(2) ? MouseButtons.Right : 0) |
                                             (Host.KeyDown(4) ? MouseButtons.Middle : 0);
  public static Point MousePosition => Host.Mouse();
  public static bool IsKeyLocked(Keys keyVal) => false;
}

// A message goes on the game's screen; the answer is the harmless one.
public class MessageBox {
  static DialogResult Tell(string text, string caption, MessageBoxButtons b) {
    Host.Say(string.IsNullOrEmpty(caption) ? text : caption + ": " + text);
    return b switch {
      MessageBoxButtons.YesNo or MessageBoxButtons.YesNoCancel => DialogResult.No,
      MessageBoxButtons.OK => DialogResult.OK,
      _ => DialogResult.Cancel,
    };
  }
  public static DialogResult Show(string text) => Tell(text, null, 0);
  public static DialogResult Show(string text, string caption) => Tell(text, caption, 0);
  public static DialogResult Show(string text, string caption, MessageBoxButtons buttons) => Tell(text, caption, buttons);
  public static DialogResult Show(string text, string caption, MessageBoxButtons buttons, MessageBoxIcon icon) =>
      Tell(text, caption, buttons);
}

}  // namespace System.Windows.Forms
