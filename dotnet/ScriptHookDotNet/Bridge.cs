// The managed end of the memory shared with the game (src/dotnet_mods_shm.h,
// whose offsets these are). One thread at a time has the scripts' turn and
// may ask the game for things; threads a mod started itself queue for it.
using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;

namespace GTA {

// What a native takes: any 32-bit value, or text.
internal readonly struct In {
  public readonly uint V;
  public readonly string S;
  In(uint v, string s = null) { V = v; S = s; }
  public static implicit operator In(int v) => new(unchecked((uint)v));
  public static implicit operator In(uint v) => new(v);
  public static implicit operator In(byte v) => new(v);
  public static implicit operator In(bool v) => new(v ? 1u : 0u);
  public static implicit operator In(float v) => new(BitConverter.SingleToUInt32Bits(v));
  public static implicit operator In(string v) => new(0, v ?? "");
}

internal static unsafe class Bridge {
  const string Lib = "lpm-bridge";
  [DllImport(Lib)] static extern byte* lpm_shared();
  [DllImport(Lib)] internal static extern void lpm_wait_turn();
  [DllImport(Lib)] internal static extern void lpm_give_turn(uint op);
  [DllImport(Lib)] static extern void lpm_ask(uint op);
  [DllImport(Lib)] internal static extern void lpm_ready(uint scripts);
  [DllImport(Lib)] internal static extern void lpm_mod_folder([MarshalAs(UnmanagedType.LPUTF8Str)] string name);

  internal const uint OpCall = 1, OpDone = 2, OpPool = 3;
  const int ScreenW = 28, ScreenH = 32, MouseX = 36, MouseY = 40, Keys = 64, Hash = 320, Argc = 324, WantString = 328,
            Status = 332, Result = 336, Args = 352, Slots = 608, Strings = 2656, PoolKind = 19040, PoolCount = 19044,
            Pool = 19048, DrawBytes = 35432, DrawData = 35440;
  internal const int MaxArgs = 32, StringRoom = 16384, DrawRoom = 1 << 18, SlotBytes = 64;

  static readonly byte* M = lpm_shared();
  static ref uint U(int at) => ref *(uint*)(M + at);

  // --- The turn.
  sealed class Waiting {
    public readonly SemaphoreSlim Go = new(0), Back = new(0);
  }
  [ThreadStatic] internal static bool HasTurn;
  [ThreadStatic] static Waiting t_waiting;
  static readonly Queue<Waiting> s_queue = new();

  // Lets threads that mods started have the turn, for a few milliseconds.
  internal static void ServeOthers() {
    var until = Environment.TickCount64 + 4;
    while (Environment.TickCount64 < until) {
      Waiting w;
      lock (s_queue)
        if (!s_queue.TryDequeue(out w)) return;
      w.Go.Release();
      w.Back.Wait();
    }
  }

  static int s_used;  // of the strings' room

  internal static void Begin(uint hash) {
    if (!HasTurn) {
      var w = t_waiting ??= new Waiting();
      lock (s_queue) s_queue.Enqueue(w);
      w.Go.Wait();
    }
    U(Hash) = hash;
    U(Argc) = 0;
    U(WantString) = 0;
    s_used = 0;
  }

  internal static void End() {
    if (!HasTurn) t_waiting.Back.Release();
  }

  static void Add(uint kind, uint value) {
    var i = (int)U(Argc);
    if (i >= MaxArgs) return;
    U(Args + 8 * i) = kind;
    U(Args + 8 * i + 4) = value;
    U(Argc) = (uint)i + 1;
  }

  internal static void Value(In a) {
    if (a.S == null) {
      Add(0, a.V);
      return;
    }
    // The game's own fonts are close to Latin-1.
    var n = Math.Min(a.S.Length, StringRoom - s_used - 1);
    if (n < 0) {
      Add(0, 0);
      return;
    }
    var to = new Span<byte>(M + Strings + s_used, n + 1);
    Encoding.Latin1.GetBytes(a.S.AsSpan(0, n), to);
    to[n] = 0;
    Add(1, (uint)s_used);
    s_used += n + 1;
  }

  static byte* Slot(int i) => M + Slots + SlotBytes * i;

  // A value the native reads or writes through a pointer.
  internal static void Ref<T>(ref T v) where T : unmanaged {
    var i = (int)U(Argc);
    if (i >= MaxArgs) return;
    new Span<byte>(Slot(i), SlotBytes).Clear();
    if (typeof(T) == typeof(bool)) *(uint*)Slot(i) = Unsafe.As<T, byte>(ref v);
    else Unsafe.WriteUnaligned(Slot(i), v);
    Add(2, 0);
  }

  internal static T Back<T>(int i) where T : unmanaged {
    if (typeof(T) == typeof(bool)) {
      var b = *(uint*)Slot(i) != 0;
      return Unsafe.As<bool, T>(ref b);
    }
    return Unsafe.ReadUnaligned<T>(Slot(i));
  }

  internal static bool Go(bool wantString = false) {
    U(WantString) = wantString ? 1u : 0u;
    lpm_ask(OpCall);
    return U(Status) != 0;
  }

  internal static uint R => U(Result);
  internal static float RF => BitConverter.UInt32BitsToSingle(U(Result));
  internal static bool RB => (U(Result) & 0xFF) != 0;
  internal static string RS => U(Result) == 0 ? "" : Text(new ReadOnlySpan<byte>(M + Strings, StringRoom));
  static string Text(ReadOnlySpan<byte> s) {
    var n = s.IndexOf((byte)0);
    return Encoding.Latin1.GetString(n < 0 ? s : s[..n]);
  }

  // The game's peds (0), vehicles (1) or objects (2) there are now.
  internal static int[] List(int kind) {
    Begin(0);
    U(PoolKind) = (uint)kind;
    lpm_ask(OpPool);
    var r = new ReadOnlySpan<int>(M + Pool, (int)U(PoolCount)).ToArray();
    End();
    return r;
  }

  internal static bool KeyDown(int vk) => vk is >= 0 and < 256 && M[Keys + vk] != 0;
  internal static System.Drawing.Size Screen => new((int)U(ScreenW), (int)U(ScreenH));
  // (Windows' GetCursorPos in dotnet/host/bridge.c reads it there too.)
  internal static System.Drawing.Point Mouse {
    get => new((int)U(MouseX), (int)U(MouseY));
    set => (U(MouseX), U(MouseY)) = ((uint)value.X, (uint)value.Y);
  }

  // --- What the scripts draw this frame (src/dotnet_mods_draw.mm).
  static int s_draw;
  internal static void StartDrawing() => s_draw = 0;
  internal static void FinishDrawing() => U(DrawBytes) = (uint)s_draw;

  internal static void Draw(uint kind, ReadOnlySpan<uint> words, ReadOnlySpan<byte> a = default,
                            ReadOnlySpan<byte> b = default) {
    static int Up(int n) => (n + 3) & ~3;
    var bytes = 4 * words.Length + Up(a.Length) + Up(b.Length);
    if (!HasTurn || s_draw + 8 + bytes > DrawRoom) return;
    var to = new Span<byte>(M + DrawData + s_draw, 8 + bytes);
    to.Clear();
    MemoryMarshal.Write(to, kind);
    MemoryMarshal.Write(to[4..], (uint)bytes);
    MemoryMarshal.AsBytes(words).CopyTo(to[8..]);
    a.CopyTo(to[(8 + 4 * words.Length)..]);
    b.CopyTo(to[(8 + 4 * words.Length + Up(a.Length))..]);
    s_draw += 8 + bytes;
  }
  internal static uint F(float v) => BitConverter.SingleToUInt32Bits(v);
}

}  // namespace GTA
