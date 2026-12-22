// Finds the mods in their folder, builds those that are source code, and
// runs their scripts.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using GTA;
using Microsoft.CodeAnalysis;
using CS = Microsoft.CodeAnalysis.CSharp;
using VB = Microsoft.CodeAnalysis.VisualBasic;

public static class ScriptHost {
  static string s_own;
  static Func<string, Assembly> s_open;

  public static void Run(string mods, string own, Func<string, Assembly> open) {
    (s_own, s_open) = (own, open);
    Log.Open(Path.Combine(mods, "ScriptHookDotNet.log"));
    Manager.Root = mods;
    System.Windows.Forms.Host.Folder = mods;
    System.Windows.Forms.Host.Say = Manager.Say;
    System.Windows.Forms.Host.KeyDown = Bridge.KeyDown;
    System.Windows.Forms.Host.Screen = () => Bridge.Screen;
    System.Windows.Forms.Host.Mouse = () => Bridge.Mouse;
    // An error on a thread a mod started would end them all: at least say so.
    AppDomain.CurrentDomain.UnhandledException += (_, e) => Log.Line("the mods end: " + e.ExceptionObject);
    Helper.EnforceCulture();

    var problems = Archives.Install(mods);
    var left = new List<string>();
    var files = Directory.EnumerateDirectories(mods, "*", new EnumerationOptions())
                    .Where(d => Path.GetFileName(d) is var n && !n.StartsWith('.') && n != Archives.kDone)
                    .SelectMany(d => ScriptsOf(d, left))
                    .Concat(Directory.EnumerateFiles(mods, "*", new EnumerationOptions()).Where(IsScript))
                    .OrderBy(f => f, StringComparer.OrdinalIgnoreCase).ToList();
    Log.Line($"{files.Count} script mod(s) in {mods}");
    foreach (var f in left) Log.Line($"{Path.GetRelativePath(mods, f)}: left out, the same mod has it already or built");
    var scripts = 0;
    foreach (var f in files) {
      var name = Path.GetRelativePath(mods, f);
      try {
        var types = Types(Path.GetExtension(f).ToLower() is ".cs" or ".vb" ? Build(f) : s_open(f), name);
        foreach (var t in types) {
          Manager.Add(t, f);
          scripts++;
        }
        Log.Line($"{name}: {types.Count} script(s)");
      } catch (Exception e) {
        Log.Line($"{name}: not usable: {e.Message}");
        problems.Add(Path.GetFileName(f));
      }
    }
    if (problems.Count > 0)
      Manager.Say("Not usable: " + string.Join(", ", problems) +
                  ". See ScriptHookDotNet.log in the mods folder.");
    Bridge.lpm_ready((uint)scripts);
    Manager.Run();
  }

  internal static bool IsScript(string path) {
    var n = Path.GetFileName(path).ToLower();
    return !n.StartsWith('.') && (n.EndsWith(".net.dll") || n.EndsWith(".net") || n.EndsWith(".cs") || n.EndsWith(".vb"));
  }

  // The scripts to run in a mod's folder. Many mods come with the project
  // they were built from: that is left out if there is something else to run,
  // or the mod would run twice. Of two files of the same name with the same
  // script (for two versions of the game, or for two ways to install it) the
  // one in "scripts" counts, else the first. `left` gets those left out.
  internal static List<string> ScriptsOf(string dir, List<string> left = null) {
    var all = Directory.EnumerateFiles(dir, "*", new EnumerationOptions { RecurseSubdirectories = true })
                  .Where(IsScript)
                  .OrderBy(f => Path.GetFileName(Path.GetDirectoryName(f)).ToLower() == "scripts" ? 0 : 1)
                  .ThenBy(f => f.Count(c => c == '/')).ThenBy(f => f, StringComparer.OrdinalIgnoreCase).ToList();
    var run = all.Where(f => !InProject(f, dir)).ToList();
    if (run.Count == 0) run = all;
    var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
    run = run.Where(f => seen.Add(Path.GetFileName(f) + "/" + FirstScript(f))).ToList();
    left?.AddRange(all.Except(run));
    return run;
  }

  // The first script a source file has; two mods in one folder may both have
  // a Main.cs.
  static string FirstScript(string file) {
    if (Path.GetExtension(file).ToLower() is not (".cs" or ".vb")) return "";
    try {
      return Regex.Match(TextFile.Read(file), @"\bclass\s+(\w+)\s*(:|\n?\s*inherits)\s*(GTA\s*\.\s*)?Script\b",
                         RegexOptions.IgnoreCase).Groups[1].Value;
    } catch (IOException) {
      return "";
    }
  }

  static bool InProject(string file, string mod) {
    var source = Path.GetExtension(file).ToLower() is ".cs" or ".vb";
    for (var d = Path.GetDirectoryName(file); d.Length >= mod.Length; d = Path.GetDirectoryName(d)) {
      if (d.Length > mod.Length && Path.GetFileName(d).ToLower() is var n &&
          (n == "obj" || source && n is "source" or "src" or "source code" or "sourcecode")) return true;
      if (source && Directory.EnumerateFiles(d).Any(f => Path.GetExtension(f).ToLower() is ".csproj" or ".vbproj" or ".sln"))
        return true;
    }
    return false;
  }

  static List<Type> Types(Assembly a, string name) {
    Type[] all;
    try {
      all = a.GetTypes();
    } catch (ReflectionTypeLoadException e) {
      foreach (var m in e.LoaderExceptions.Select(x => x?.Message).Distinct()) Log.Line($"{name}: missing here: {m}");
      all = e.Types.Where(t => t != null).ToArray();
    }
    return all.Where(t => t.IsSubclassOf(typeof(Script)) && !t.IsAbstract).ToList();
  }

  // --- Source code.
  static MetadataReference[] s_references;
  static MetadataReference[] References() {
    if (s_references != null) return s_references;
    var ours = new[] { "ScriptHookDotNet", "System.Windows.Forms", "System.Drawing" };
    return s_references = ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")).Split(':')
                              .Where(p => p.EndsWith(".dll") && Path.GetDirectoryName(p) != Path.TrimEndingDirectorySeparator(s_own) &&
                                          !ours.Contains(Path.GetFileNameWithoutExtension(p)))
                              .Concat(ours.Select(n => Path.Combine(s_own, n + ".dll")))
                              .Select(p => (MetadataReference)MetadataReference.CreateFromFile(p)).ToArray();
  }

  static Assembly Build(string path) {
    var text = TextFile.Read(path);
    var name = Path.GetFileNameWithoutExtension(path) + "-" + Guid.NewGuid().ToString("N")[..8];
    Compilation c;
    if (path.EndsWith(".vb", StringComparison.OrdinalIgnoreCase)) {
      var usual = new[] { "Microsoft.VisualBasic", "System", "System.Collections", "System.Collections.Generic",
                          "System.Drawing", "System.Windows.Forms", "GTA" };
      c = VB.VisualBasicCompilation.Create(
          name, new[] { VB.VisualBasicSyntaxTree.ParseText(text, path: path) }, References(),
          new VB.VisualBasicCompilationOptions(OutputKind.DynamicallyLinkedLibrary,
                                               globalImports: VB.GlobalImport.Parse(usual), optionExplicit: true,
                                               optimizationLevel: OptimizationLevel.Release));
    } else {
      // The words C# has gained since could be names in an old script.
      var options = new CS.CSharpParseOptions(CS.LanguageVersion.CSharp8);
      c = CS.CSharpCompilation.Create(
          name, new[] { CS.CSharpSyntaxTree.ParseText(text, options, path) }, References(),
          new CS.CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary, allowUnsafe: true,
                                          optimizationLevel: OptimizationLevel.Release));
    }
    using var to = new System.IO.MemoryStream();
    var r = c.Emit(to);
    if (!r.Success)
      throw new Exception("errors in the source code:\n" +
                          string.Join("\n", r.Diagnostics.Where(d => d.Severity == DiagnosticSeverity.Error).Take(20)
                                                .Select(d => "    " + d.ToString())));
    to.Position = 0;
    return System.Runtime.Loader.AssemblyLoadContext.GetLoadContext(typeof(ScriptHost).Assembly).LoadFromStream(to);
  }
}
