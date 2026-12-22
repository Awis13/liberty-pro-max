// Started by lpm-mods with the mods' folder (and --unpack: only to unpack the
// archives there, before the game reads the folder). Mods were built against
// Windows' .NET Framework, so what they load is looked for here first:
// ScriptHookDotNet and the stand-ins for Windows' own libraries, in lib,
// then the libraries that came with the mods.
using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Runtime.Loader;

static class Loader {
  sealed class Context : AssemblyLoadContext {
    readonly string own, mods;
    readonly IntPtr bridge = NativeLibrary.Load("@executable_path/liblpm-bridge.dylib");
    public Context(string own, string mods) : base("mods") => (this.own, this.mods) = (own, mods);

    protected override Assembly Load(AssemblyName name) {
      foreach (var dir in new[] { own, Path.Combine(own, "roslyn") }) {
        var p = Path.Combine(dir, name.Name + ".dll");
        if (File.Exists(p)) return LoadFromAssemblyPath(p);
      }
      // .NET's own, whatever version was asked for.
      try {
        return Default.LoadFromAssemblyName(new AssemblyName(name.Name) { CultureName = name.CultureName });
      } catch (Exception) {
      }
      foreach (var p in Directory.EnumerateFiles(mods, name.Name + ".dll", new EnumerationOptions {
                 RecurseSubdirectories = true, MatchCasing = MatchCasing.CaseInsensitive })) {
        try {
          return OpenMod(p);
        } catch (Exception e) {
          Console.WriteLine($"lpm-mods: {p}: {e.Message}");
        }
      }
      return null;
    }

    // The few Windows functions there are stand-ins for (host/bridge.c).
    protected override IntPtr LoadUnmanagedDll(string name) => Path.GetFileNameWithoutExtension(name).ToLower() switch {
      "lpm-bridge" or "user32" or "kernel32" or "winmm" => bridge,
      _ => IntPtr.Zero,
    };

    readonly Dictionary<string, Assembly> opened = new(StringComparer.OrdinalIgnoreCase);
    public Assembly OpenMod(string path) {
      if (opened.TryGetValue(path, out var a)) return a;
      var bytes = File.ReadAllBytes(path);
      return opened[path] = Unmark(bytes) ? LoadFromStream(new MemoryStream(bytes)) : LoadFromAssemblyPath(path);
    }

    // Mods built "for x86" hold no x86 code, only a mark that asks for it:
    // takes it out. False: there is no such mark.
    static bool Unmark(byte[] b) {
      int I(int at) => BitConverter.ToInt32(b, at);
      if (b.Length < 512 || b[0] != 'M' || b[1] != 'Z') throw new BadImageFormatException("not a library");
      var pe = I(0x3C);
      var optional = pe + 24;
      var plus = BitConverter.ToUInt16(b, optional) == 0x20B;
      var cli = I(optional + (plus ? 112 : 96) + 14 * 8);
      if (cli == 0) throw new BadImageFormatException("a Windows library, not .NET");
      var sections = optional + BitConverter.ToUInt16(b, pe + 20);
      for (var i = 0; i < BitConverter.ToUInt16(b, pe + 6); i++) {
        var s = sections + 40 * i;
        if (cli < I(s + 12) || cli >= I(s + 12) + Math.Max(I(s + 8), I(s + 16))) continue;
        var flags = cli - I(s + 12) + I(s + 20) + 16;
        if ((I(flags) & 1) == 0) throw new BadImageFormatException("contains Windows (x86) code, which cannot run here");
        if ((I(flags) & 0x20002) == 0) return false;
        BitConverter.GetBytes(I(flags) & ~0x20002).CopyTo(b, flags);
        return true;
      }
      return false;
    }
  }

  static int Main(string[] args) {
    // (Beside this file, .NET would take them for its own.)
    var own = Path.Combine(AppContext.BaseDirectory, "lib");
    var context = new Context(own, args[0]);
    var host = context.LoadFromAssemblyPath(Path.Combine(own, "ScriptHost.dll"));
    if (args.Length > 1 && args[1] == "--unpack") {
      host.GetType("Archives").GetMethod("Install").Invoke(null, new object[] { args[0] });
      return 0;
    }
    host.GetType("ScriptHost").GetMethod("Run").Invoke(null, new object[] { args[0], own,
                                                                             (Func<string, Assembly>)context.OpenMod });
    return 0;
  }
}
