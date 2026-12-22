// Mods put into the folder as they were downloaded (.zip, .7z, .rar), script
// mods and those that replace the game's files alike: each is unpacked into
// a folder of its own, and the archive goes to the folder kDone. An archive
// with a newer version of a mod that is there updates it; a script mod's
// settings and saved data stay as they are. The same goes for a script mod
// put there unpacked beside its older version: both would run.
//
// macOS's own libarchive reads them, in this process, so in its sandbox.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using GTA;

public static class Archives {
  internal const string kDone = "Installed archives";
  const long kMostBytes = 4L << 30;
  const int kMostFiles = 50000;

  internal static bool Is(string path) {
    var n = Path.GetFileName(path).ToLower();
    return !n.StartsWith('.') && (n.EndsWith(".zip") || n.EndsWith(".7z") || n.EndsWith(".rar"));
  }

  // Unpacks what is new; returns the names of those that did not work.
  public static List<string> Install(string mods) {
    var bad = new List<string>();
    // What a launcher that was quit was still copying.
    foreach (var d in Directory.GetFileSystemEntries(mods, ".adding-*"))
      if (Directory.Exists(d)) Directory.Delete(d, true);
      else File.Delete(d);
    foreach (var a in Directory.GetFiles(mods).Where(Is).OrderBy(f => f, StringComparer.OrdinalIgnoreCase)) {
      var name = Path.GetFileName(a);
      // Hidden, so that nothing in it counts as a mod if this is cut short.
      var temp = Path.Combine(mods, ".unpacking");
      try {
        Check(Read(a, null));
        if (Directory.Exists(temp)) Directory.Delete(temp, true);
        Directory.CreateDirectory(temp);
        Read(a, temp);
        Log.Line($"{name}: {Place(mods, temp, ModName(name))}");
        var done = Directory.CreateDirectory(Path.Combine(mods, kDone)).FullName;
        File.Move(a, Path.Combine(done, name), true);
      } catch (Exception e) {
        Log.Line($"{name}: not unpacked: {e.Message}");
        bad.Add(name);
      } finally {
        try {
          if (Directory.Exists(temp)) Directory.Delete(temp, true);
        } catch (Exception) {
        }
      }
    }
    try {
      Merge(mods);
    } catch (Exception e) {
      Log.Line($"two versions of a mod: {e.Message}");
    }
    return bad;
  }

  static bool Same(string a, string b) => a.Equals(b, StringComparison.OrdinalIgnoreCase);

  // Two script files of the same mod: compiled ones of the same name, or
  // sources of the same name in folders of the same name.
  static bool SameMod(string a, string in_a, string b, string in_b) =>
      Same(Path.GetFileName(a), Path.GetFileName(b)) &&
      (a.EndsWith(".net.dll", StringComparison.OrdinalIgnoreCase) || Letters(in_a) == Letters(in_b));

  // When something was put into the folder it is in (Finder's Date Added),
  // or made, on a disk that does not keep that.
  static unsafe double Added(DirectoryInfo d) {
    var list = stackalloc uint[6] { 5, 0x10000000 /* ATTR_CMN_ADDEDTIME */, 0, 0, 0, 0 };
    var got = stackalloc byte[32];
    if (getattrlist(d.FullName, list, got, 32, 0) == 0 && *(uint*)got >= 20 && *(long*)(got + 4) > 0)
      return *(long*)(got + 4) + *(long*)(got + 12) / 1e9;
    return (d.CreationTimeUtc - DateTime.UnixEpoch).TotalSeconds;
  }

  // The folder put there last is the newer version: it updates the other
  // and goes where archives go.
  static void Merge(string mods) {
    var all = new DirectoryInfo(mods).GetDirectories()
                  .Where(d => !d.Name.StartsWith('.') && d.Name != kDone && d.LinkTarget == null)
                  .OrderBy(Added)
                  .Select(d => (d.FullName, Name: ModName(d.Name + ".zip"), Scripts: Scripts(d.FullName)))
                  .Where(d => d.Scripts.Count > 0).ToList();
    for (var i = 1; i < all.Count; i++)
      for (var j = 0; j < i; j++) {
        var (s, old) = (from x in all[i].Scripts from y in all[j].Scripts
                        where SameMod(x, all[i].Name, y, all[j].Name) select (x, y)).FirstOrDefault();
        if (s == null) continue;
        Update(Path.GetDirectoryName(s), Path.GetDirectoryName(old), false);
        var name = Path.GetFileName(all[i].FullName);
        var done = Path.Combine(Directory.CreateDirectory(Path.Combine(mods, kDone)).FullName, name);
        if (Directory.Exists(done)) Directory.Delete(done, true);
        Directory.Move(all[i].FullName, done);
        Log.Line($"{name}: updated {Path.GetFileName(all[j].FullName)}, its settings kept");
        all.RemoveAt(i--);
        break;
      }
  }

  // The mod's name from its archive's: Nexus adds the mod's number, version
  // and date ("Name-1568-1-3-0-1760635476", "Name 1568 1.3.0 2026-10-16T17-24Z Q4goOiMh"),
  // a browser " (1)".
  static string ModName(string file) {
    var n = Path.GetFileNameWithoutExtension(file);
    n = Regex.Replace(n, @"\s*\(\d+\)$", "");
    n = Regex.Replace(n, @"-\d+(-[0-9A-Za-z.]+)*-\d{9,}$", "");
    n = Regex.Replace(n, @" \d+ \S+ \d{4}-\d\d-\d\dT\S*( \S+)?$", "");
    n = n.Trim(' ', '.');
    return n == "" ? "Mod" : n;
  }

  static string Letters(string s) => new(s.ToLowerInvariant().Where(char.IsLetterOrDigit).ToArray());

  static List<string> Scripts(string dir) => ScriptHost.ScriptsOf(dir);

  // The folders mods.cpp and update_folder.cpp go by.
  static readonly string[] s_game = { "pc", "common", "tlad", "tbogt" };

  // Whether there is something in it that the game or the script mods' part
  // can use; throws if not.
  static void Check(List<string> files) {
    bool Ends(string f, string e) => f.EndsWith(e, StringComparison.OrdinalIgnoreCase);
    if (files.Any(f => ScriptHost.IsScript(f) || Ends(f, ".img") ||
                       f.Split('/').SkipLast(1).Any(d => s_game.Contains(d.ToLowerInvariant()))))
      return;
    throw new Exception(files.Any(f => Ends(f, ".asi") || Ends(f, ".dll") || Ends(f, ".exe"))
                            ? "a mod made of Windows code, which cannot run here"
                            : "no script mod in it, and no folder of the game's (pc, common) to tell where its files go");
  }

  // Moves the unpacked mod to its folder; says what was done.
  static string Place(string mods, string temp, string name) {
    var scripts = Scripts(temp);
    // A folder around everything is only the archive's.
    var from = temp;
    while (Directory.GetFileSystemEntries(from) is { Length: 1 } only && Directory.Exists(only[0]) &&
           !s_game.Concat(new[] { "scripts", "update" }).Contains(Path.GetFileName(only[0]).ToLowerInvariant()))
      from = only[0];

    // The same mod already there; of one without scripts, a folder of the
    // same name.
    foreach (var dir in Directory.GetDirectories(mods).Where(d => !Path.GetFileName(d).StartsWith('.') &&
                                                                    Path.GetFileName(d) != kDone)) {
      if (scripts.Count == 0 && Letters(Path.GetFileName(dir)) == Letters(name)) {
        Update(from, dir, true);
        return $"updated {Path.GetFileName(dir)}";
      }
      if (scripts.Count == 0) continue;
      foreach (var old in Scripts(dir))
        foreach (var s in scripts)
          if (SameMod(old, ModName(Path.GetFileName(dir) + ".zip"), s, name)) {
            Update(Path.GetDirectoryName(s), Path.GetDirectoryName(old), false);
            return $"updated {Path.GetFileName(dir)}, its settings kept";
          }
    }

    var to = Path.Combine(mods, name);
    for (var i = 2; Path.Exists(to); i++) to = Path.Combine(mods, $"{name} {i}");
    Directory.Move(from, to);
    return $"unpacked to {Path.GetFileName(to)}";
  }

  static void Update(string from, string to, bool all) {
    foreach (var f in Directory.EnumerateFiles(from, "*", SearchOption.AllDirectories)) {
      var at = Path.Combine(to, Path.GetRelativePath(from, f));
      var program = all || ScriptHost.IsScript(f) || f.EndsWith(".dll", StringComparison.OrdinalIgnoreCase);
      if (!program && File.Exists(at)) continue;
      Directory.CreateDirectory(Path.GetDirectoryName(at));
      File.Move(f, at, true);
    }
  }

  // Where a file of the archive goes in `to`; null for one to leave out.
  static string Target(string to, string entry) {
    var parts = entry.Replace('\\', '/').Split('/').Where(p => p != "" && p != ".").ToArray();
    if (parts.Length == 0 || parts[0] == "__MACOSX" || parts[^1].StartsWith("._") || parts[^1] == ".DS_Store") return null;
    if (parts.Contains("..") || entry.Contains('\0')) throw new Exception("a file in it points outside of it");
    return Path.Combine(to, Path.Combine(parts));
  }

  // Its files, unpacked to `to` unless that is null.
  static unsafe List<string> Read(string archive, string to) {
    var names = new List<string>();
    // Names that are not ASCII need a UTF-8 locale.
    var locale = newlocale(2 /* LC_CTYPE_MASK */, "en_US.UTF-8", 0);
    var before = locale != 0 ? uselocale(locale) : 0;
    var a = archive_read_new();
    try {
      archive_read_support_filter_all(a);
      archive_read_support_format_zip(a);
      archive_read_support_format_7zip(a);
      archive_read_support_format_rar(a);
      archive_read_support_format_rar5(a);
      if (archive_read_open_filename(a, archive, 1 << 16) != 0) throw Error(a);
      long bytes = 0;
      var buf = new byte[1 << 16];
      for (;;) {
        var r = archive_read_next_header(a, out var e);
        if (r == 1) break;  // the end
        if (r < -20) throw Error(a);  // worse than a warning
        if (archive_entry_filetype(e) != 0x8000) continue;  // files only: folders come with them
        var at = Target(to ?? "", Name(e));
        if (at == null) continue;
        if (names.Count == kMostFiles) throw new Exception("too many files in it");
        names.Add(at);
        if (to == null) continue;
        Directory.CreateDirectory(Path.GetDirectoryName(at));
        using var f = File.Create(at);
        fixed (byte* p = buf)
          for (;;) {
            var n = archive_read_data(a, p, (nuint)buf.Length);
            if (n == 0) break;
            if (n < 0) throw Error(a);
            if ((bytes += n) > kMostBytes) throw new Exception("too large unpacked");
            f.Write(buf, 0, (int)n);
          }
      }
      return names;
    } finally {
      archive_read_free(a);
      if (before != 0) uselocale(before);
      if (locale != 0) freelocale(locale);
    }
  }

  static string Name(nint entry) {
    var p = archive_entry_pathname_utf8(entry);
    if (p == 0) p = archive_entry_pathname(entry);
    if (p == 0) throw new Exception("a file in it has no readable name");
    var n = 0;
    while (Marshal.ReadByte(p, n) != 0) n++;
    var b = new byte[n];
    Marshal.Copy(p, b, 0, n);
    try {
      return new UTF8Encoding(false, true).GetString(b);
    } catch (DecoderFallbackException) {
      return Encoding.Latin1.GetString(b);
    }
  }

  static Exception Error(nint a) =>
      archive_read_has_encrypted_entries(a) > 0
          ? new Exception("it has a password")
          : new Exception(Marshal.PtrToStringUTF8(archive_error_string(a)) ?? "it cannot be read");

  const string Lib = "/usr/lib/libarchive.2.dylib", Sys = "/usr/lib/libSystem.B.dylib";
  [DllImport(Lib)] static extern nint archive_read_new();
  [DllImport(Lib)] static extern int archive_read_free(nint a);
  [DllImport(Lib)] static extern int archive_read_support_filter_all(nint a);
  [DllImport(Lib)] static extern int archive_read_support_format_zip(nint a);
  [DllImport(Lib)] static extern int archive_read_support_format_7zip(nint a);
  [DllImport(Lib)] static extern int archive_read_support_format_rar(nint a);
  [DllImport(Lib)] static extern int archive_read_support_format_rar5(nint a);
  [DllImport(Lib)] static extern int archive_read_open_filename(nint a, [MarshalAs(UnmanagedType.LPUTF8Str)] string path, nuint block);
  [DllImport(Lib)] static extern int archive_read_next_header(nint a, out nint entry);
  [DllImport(Lib)] static extern unsafe nint archive_read_data(nint a, byte* to, nuint size);
  [DllImport(Lib)] static extern int archive_read_has_encrypted_entries(nint a);
  [DllImport(Lib)] static extern nint archive_error_string(nint a);
  [DllImport(Lib)] static extern ushort archive_entry_filetype(nint e);
  [DllImport(Lib)] static extern nint archive_entry_pathname_utf8(nint e);
  [DllImport(Lib)] static extern nint archive_entry_pathname(nint e);
  [DllImport(Sys)] static extern unsafe int getattrlist([MarshalAs(UnmanagedType.LPUTF8Str)] string path, void* list, void* buf, nuint size, uint options);
  [DllImport(Sys)] static extern nint newlocale(int mask, [MarshalAs(UnmanagedType.LPUTF8Str)] string name, nint from);
  [DllImport(Sys)] static extern nint uselocale(nint l);
  [DllImport(Sys)] static extern int freelocale(nint l);
}
