// Verify that the Builder builds the game folder's code mods in, as
// tools/lift.sh and cmake/code_mods.cmake do: with a kit holding the
// repository's tools/code_mods.py and a lifter that writes down its
// arguments, a recipe made by builder/make_recipe.py from a build laid out
// as CMake's, and game folders holding DLLs made by tests/pe_fixture.py.
// The build's own steps (Engine.makeApp) run with the compiler and linker
// stood in for. Run from the repository (builder/check_builder.sh).

import Foundation

@main
struct CodeModsCheck {
  static let python = "/usr/bin/python3"
  static let fm = FileManager.default

  static func main() async throws {
    let repo = URL(fileURLWithPath: fm.currentDirectoryPath, isDirectory: true)
    guard fm.fileExists(atPath: repo.appendingPathComponent("tools/code_mods.py").path) else {
      throw Failure("Run from the repository.")
    }
    // Without links (/var is one): make_recipe.py compares paths resolved
    // with what CMake wrote.
    guard let temp = realpath(fm.temporaryDirectory.path, nil) else { throw Failure("No temporary folder") }
    defer { free(temp) }
    let root = URL(fileURLWithPath: String(cString: temp), isDirectory: true)
      .appendingPathComponent(UUID().uuidString, isDirectory: true)
    try fm.createDirectory(at: root, withIntermediateDirectories: false)
    defer { try? fm.removeItem(at: root) }
    let kit = try await makeKit(root.appendingPathComponent("kit", isDirectory: true), repo: repo)
    let recipe = try await makeRecipe(in: root, kit: kit, repo: repo)
    setenv("BUILDER_KIT", kit.path, 1)  // Kit.root, which Engine.makeApp builds from

    // Mods taken and left out.
    let game = try await makeGame(root.appendingPathComponent("game", isDirectory: true), repo: repo, files: [
      "scripts/Trainer.asi": "plain_asi(imports=[('Helper.dll', ['Go'])])",
      "scripts/helper.dll": "plain_asi(exports=[('Go', TEXT)])",
      "plugins/Managed.asi": "plain_asi(clr=True)",
      "Packed.asi": "plain_asi(text_name='UPX0')",
    ])
    let gen = root.appendingPathComponent("generated", isDirectory: true)
    // A mods folder left by an earlier build, and a file the recipe does
    // not compile.
    try fm.createDirectory(at: gen.appendingPathComponent("mods/old"), withIntermediateDirectories: true)
    try Data("old".utf8).write(to: gen.appendingPathComponent("mods/old/old.asi"))
    guard let mods = try await CodeMods.prepare(game: game, generated: gen, kit: kit) else {
      throw Failure("FAIL: a game folder with .asi files has its mods prepared")
    }
    let manifest = try readManifest(gen.appendingPathComponent("mods/manifest.json"))
    let taken = manifest.modules.map(\.name), leftOut = manifest.leftOut.map(\.name)
    try require(Set(taken) == ["scripts\\Trainer.asi", "scripts\\helper.dll"]
                  && Set(leftOut) == ["plugins\\Managed.asi", "Packed.asi"],
                "The fixture's mods are taken and left out as code_mods.py decides")
    try require(mods.prepared && mods.manifest.modules.map(\.name) == taken
                  && mods.manifest.leftOut.map(\.name) == leftOut,
                "The Builder reads code_mods.py's manifest")
    try require(!fm.fileExists(atPath: gen.appendingPathComponent("mods/old").path),
                "An earlier build's mods folder goes before the mods are prepared")
    try checkLift(mods: mods, manifest: manifest, kit: kit, game: game, gen: gen)
    try await runLifter(mods: mods, kit: kit, game: game, gen: gen)
    try checkRecipe(recipe, mods: mods, manifest: manifest, gen: gen)
    try checkApp(mods: mods, manifest: manifest, game: game, in: root)
    try checkCard(mods.cardLines, manifest: manifest, output: mods.output)
    try await checkBuild(game: game, kit: kit, recipe: recipe, in: root, mods: true)
    print("PASS: the Builder's build steps prepare the code mods, lift them with GTAIV.exe, compile and link "
          + "them and put them into the app, and the card names them as code_mods.py does")

    // None taken: nothing changes, the card names only those left out.
    let leftOnly = try await makeGame(root.appendingPathComponent("left-only", isDirectory: true), repo: repo,
                                      files: ["FusionFix.asi": "plain_asi()", "scripts/x.asi": "plain_asi(clr=True)"])
    let none = try await makeGame(root.appendingPathComponent("none", isDirectory: true), repo: repo, files: [:])
    let leftOnlyMods = try await CodeMods.prepare(game: leftOnly, generated: gen, kit: kit)
    guard let nothing = leftOnlyMods else { throw Failure("FAIL: .asi files left out are still named") }
    try require(!nothing.prepared && nothing.lifterArguments.isEmpty, "Only mods left out: none prepared")
    try require(!fm.fileExists(atPath: gen.appendingPathComponent("mods").path),
                "Only mods left out: no mods folder stays, as with tools/lift.sh")
    let lines = nothing.cardLines
    try require(lines.count == 2 && nothing.manifest.leftOut.count == 2
                  && zip(lines, nothing.manifest.leftOut).allSatisfy { line, left in
                    line.contains(left.name.replacingOccurrences(of: "\\", with: "/")) && line.contains(left.why)
                  }, "Only mods left out: the card has a line per mod left out, with why, and no other")
    try require(nothing.manifest.leftOut.map(\.code) == ["engine_mod", "dotnet"],
                "The Builder reads why each is left out: \(nothing.manifest.leftOut.map(\.code))")
    let noneMods = try await CodeMods.prepare(game: none, generated: gen, kit: kit)
    try require(noneMods == nil, "No .asi: nothing is prepared, nothing is said")
    for (folder, what, mods) in [(leftOnly, "only mods left out", leftOnlyMods), (none, "no .asi", nil)] {
      try checkUnchanged(recipe, mods: mods, kit: kit, gen: gen, what: what)
      try checkAppUnchanged(mods: mods, game: folder, in: root, what: what)
    }
    try await checkBuild(game: leftOnly, kit: kit, recipe: recipe, in: root, mods: false)
    try await checkBuild(game: none, kit: kit, recipe: recipe, in: root, mods: false)
    print("PASS: without code mods the lift's command line, the recipe and the app are as before")
  }

  // MARK: The kit, the recipe and the game folders

  /// tools/code_mods.py, the provided DLLs as builder/make_builder.sh lists
  /// them, and a lifter that writes its arguments to bin/recomp_lift.args
  /// and, into --out, gen_000.cpp, table.cpp and gen_<module>_000.cpp per
  /// --module (the lifter names a module after its file).
  static func makeKit(_ kit: URL, repo: URL) async throws -> URL {
    for d in ["bin", "tools", "manifest", "symbols/gtaiv"] {
      try fm.createDirectory(at: kit.appendingPathComponent(d), withIntermediateDirectories: true)
    }
    try fm.copyItem(at: repo.appendingPathComponent("tools/code_mods.py"),
                    to: kit.appendingPathComponent("tools/code_mods.py"))
    try Data().write(to: kit.appendingPathComponent("manifest/gtaiv.manifest"))
    try Data().write(to: kit.appendingPathComponent("manifest/native.list"))  // no hot functions
    let list = await Run.run(python, ["-I", "-B", "tools/code_mods.py", "--list-provided"])
    try require(list.ok && list.output.split(separator: "\n").contains("kernel32.dll"),
                "code_mods.py lists the DLLs the runtime provides: \(list.output)")
    try Data(list.output.utf8).write(to: kit.appendingPathComponent("manifest/provided_dlls.txt"))
    let lifter = kit.appendingPathComponent("bin/recomp_lift")
    try Data("""
      #!/bin/sh
      printf '%s\\n' "$@" > "$0.args"
      out= mods= prev=
      for a in "$@"; do
        case $prev in
          --out) out=$a ;;
          --module) mods="$mods $(basename "$a")" ;;
        esac
        prev=$a
      done
      : > "$out/gen_000.cpp"
      : > "$out/table.cpp"
      for m in $mods; do : > "$out/gen_${m%.*}_000.cpp"; done

      """.utf8).write(to: lifter)
    try fm.setAttributes([.posixPermissions: 0o755], ofItemAtPath: lifter.path)
    return kit
  }

  /// builder/make_recipe.py on a build laid out as CMake's with Ninja: the
  /// game's units, two lifted files, the runtime's table, and a link
  /// (from a `ninja` on PATH) followed by a POST_BUILD step.
  static func makeRecipe(in root: URL, kit: URL, repo: URL) async throws -> Recipe {
    let src = root.appendingPathComponent("source", isDirectory: true)
    let deps = root.appendingPathComponent("deps", isDirectory: true)
    let build = root.appendingPathComponent("build", isDirectory: true)
    let bin = root.appendingPathComponent("fake-bin", isDirectory: true)
    for d in [src.appendingPathComponent("src"), src.appendingPathComponent("generated"),
              src.appendingPathComponent("vendor/x86recomp/src/runtime"), deps.appendingPathComponent("include"),
              deps.appendingPathComponent("lib"), build, bin, kit.appendingPathComponent("src"),
              kit.appendingPathComponent("include/runtime/runtime"), kit.appendingPathComponent("include/deps"),
              kit.appendingPathComponent("app/Liberty Pro Max.app/Contents/Frameworks"),
              kit.appendingPathComponent("app/Liberty Pro Max.app/Contents/MacOS")] {
      try fm.createDirectory(at: d, withIntermediateDirectories: true)
    }
    for f in ["src/main.cpp", "src/code_mods.cpp"] {
      try Data().write(to: kit.appendingPathComponent(f))
    }
    try Data().write(to: kit.appendingPathComponent("include/runtime/runtime/lifted_table.cpp"))
    try Data().write(to: kit.appendingPathComponent(
      "app/Liberty Pro Max.app/Contents/Frameworks/librecomp_runtime.dylib"))
    let s = src.path, b = build.path
    func game(_ file: String) -> [String: String] {
      let obj = "CMakeFiles/gtaiv.dir/src/\(file).o"
      return ["directory": b, "file": "\(s)/src/\(file)", "output": obj,
              "command": "/usr/bin/clang++ -Dgtaiv_EXPORTS -I\(s)/generated -I\(s)/vendor/x86recomp/src "
                + "-I\(deps.path)/include -O2 -g -DNDEBUG -std=gnu++20 -arch arm64 -o \(obj) -c \(s)/src/\(file)"]
    }
    func lifted(_ path: String) -> [String: String] {
      let obj = "CMakeFiles/gtaiv_lifted.dir/\(path).o"
      return ["directory": b, "file": "\(s)/\(path)", "output": obj,
              "command": "/usr/bin/clang++ -DRECOMP_SSE_HOST -I\(s)/vendor/x86recomp/src -O2 -g -DNDEBUG "
                + "-std=gnu++20 -arch arm64 -O2 -g0 -fno-strict-aliasing -flto=thin -o \(obj) -c \(s)/\(path)"]
    }
    let commands = [game("main.cpp"), game("code_mods.cpp"), lifted("generated/gen_000.cpp"),
                    lifted("generated/gen_001.cpp"), lifted("generated/table.cpp"),
                    lifted("vendor/x86recomp/src/runtime/lifted_table.cpp"),
                    ["directory": b, "file": "\(s)/vendor/x86recomp/tools/lifter/main.cpp",
                     "output": "x86recomp/tools/lifter/CMakeFiles/recomp_lift.dir/main.cpp.o",
                     "command": "/usr/bin/clang++ -O2 -o x86recomp/tools/lifter/CMakeFiles/recomp_lift.dir/main.cpp.o "
                       + "-c \(s)/vendor/x86recomp/tools/lifter/main.cpp"]]
    try JSONSerialization.data(withJSONObject: commands)
      .write(to: build.appendingPathComponent("compile_commands.json"))
    let objects = ["gtaiv.dir/src/main.cpp.o", "gtaiv.dir/src/code_mods.cpp.o",
                   "gtaiv_lifted.dir/generated/gen_000.cpp.o", "gtaiv_lifted.dir/generated/gen_001.cpp.o",
                   "gtaiv_lifted.dir/generated/table.cpp.o",
                   "gtaiv_lifted.dir/vendor/x86recomp/src/runtime/lifted_table.cpp.o"].map { "CMakeFiles/" + $0 }
    let link = ": && /usr/bin/clang++ -O2 -g -DNDEBUG -arch arm64 -Wl,-search_paths_first "
      + objects.joined(separator: " ") + " -o gtaiv -Wl,-rpath,\(b)/x86recomp x86recomp/librecomp_runtime.dylib "
      + "-framework CoreFoundation && cd \(b) && /usr/bin/true -E rm -rf mods"
    let ninja = bin.appendingPathComponent("ninja")
    try Data("#!/bin/sh\necho '\(link)'\n".utf8).write(to: ninja)
    try fm.setAttributes([.posixPermissions: 0o755], ofItemAtPath: ninja.path)
    let made = await Run.run(python, ["-I", "-B", repo.appendingPathComponent("builder/make_recipe.py").path,
                                      b, s, deps.path, kit.path],
                             env: ["PATH": "\(bin.path):/usr/bin:/bin"])
    try require(made.ok, "make_recipe.py makes the recipe: \(made.output)")
    let recipe = try JSONDecoder().decode(Recipe.self,
                                          from: Data(contentsOf: kit.appendingPathComponent("recipe.json")))
    try require(recipe.compile.count == 6, "The recipe has the game's and the lifted units")
    return recipe
  }

  /// A game folder: GTAIV.exe (any bytes), and each file made by the
  /// Python expression, over tests/pe_fixture.py's names.
  static func makeGame(_ game: URL, repo: URL, files: [String: String]) async throws -> URL {
    try fm.createDirectory(at: game, withIntermediateDirectories: true)
    try Data("not the game".utf8).write(to: game.appendingPathComponent("GTAIV.exe"))
    let script = """
      import importlib.util, sys
      from pathlib import Path
      spec = importlib.util.spec_from_file_location('pe_fixture', Path(sys.argv[1]) / 'tests/pe_fixture.py')
      fixture = importlib.util.module_from_spec(spec)
      spec.loader.exec_module(fixture)
      game = Path(sys.argv[2])
      for rel, expression in zip(sys.argv[3::2], sys.argv[4::2]):
          (game / rel).parent.mkdir(parents=True, exist_ok=True)
          (game / rel).write_bytes(eval(expression, vars(fixture)))
      """
    let pairs = files.sorted(by: { $0.key < $1.key }).flatMap { [$0.key, $0.value] }
    let made = await Run.run(python, ["-I", "-B", "-c", script, repo.path, game.path] + pairs)
    try require(made.ok, "The fixture's DLLs are made: \(made.output)")
    return game
  }

  struct Module { let name, file, symbols: String; let base: Int; let sha256: String }
  struct LeftOut { let name, why: String }

  /// manifest.json, read here on its own.
  static func readManifest(_ url: URL) throws -> (modules: [Module], leftOut: [LeftOut]) {
    guard let json = try JSONSerialization.jsonObject(with: Data(contentsOf: url)) as? [String: Any],
          let modules = json["modules"] as? [[String: Any]], let left = json["left_out"] as? [[String: Any]] else {
      throw Failure("manifest.json is not as code_mods.py writes it")
    }
    return (modules.map { Module(name: $0["name"] as? String ?? "", file: $0["file"] as? String ?? "",
                                 symbols: $0["symbols"] as? String ?? "", base: $0["base"] as? Int ?? -1,
                                 sha256: $0["sha256"] as? String ?? "") },
            left.map { LeftOut(name: $0["name"] as? String ?? "", why: $0["why"] as? String ?? "") })
  }

  // MARK: The steps

  /// GTAIV.exe's arguments as the Builder gave them before code mods.
  static func exeAlone(kit: URL, game: URL, gen: URL) -> [String] {
    ["--exe", game.appendingPathComponent("GTAIV.exe").path,
     "--symbols", kit.appendingPathComponent("symbols/gtaiv").path,
     "--manifest", kit.appendingPathComponent("manifest/gtaiv.manifest").path, "--out", gen.path]
  }

  static func checkLift(mods: CodeMods, manifest: (modules: [Module], leftOut: [LeftOut]),
                        kit: URL, game: URL, gen: URL) throws {
    let args = CodeMods.liftArguments(executable: game.appendingPathComponent("GTAIV.exe"), generated: gen,
                                      kit: kit, mods: mods)
    let folder = gen.appendingPathComponent("mods").path
    var want = Array(exeAlone(kit: kit, game: game, gen: gen).prefix(6))
    for m in manifest.modules {
      want += ["--module", "\(folder)/\(m.file)", "--symbols", "\(folder)/\(m.symbols)",
               "--base", String(format: "%08X", m.base)]
    }
    want += ["--out", gen.path]
    try require(args == want,
                "Each prepared module follows GTAIV.exe's own inputs with its file, inputs and base, "
                  + "as tools/lift.sh gives them: \(args)")
    for m in manifest.modules {
      try require(fm.fileExists(atPath: "\(folder)/\(m.file)")
                    && fm.fileExists(atPath: "\(folder)/\(m.symbols)/functions.tsv"),
                  "The lifter is given files that are there: \(m.file)")
    }
    let named = manifest.leftOut.map { URL(fileURLWithPath: $0.name.replacingOccurrences(of: "\\", with: "/"))
      .deletingPathExtension().lastPathComponent.lowercased() }
    try require(!args.contains { a in named.contains { a.lowercased().contains($0) } },
                "A mod left out is not lifted")
  }

  static func runLifter(mods: CodeMods, kit: URL, game: URL, gen: URL) async throws {
    let args = CodeMods.liftArguments(executable: game.appendingPathComponent("GTAIV.exe"), generated: gen,
                                      kit: kit, mods: mods)
    let lift = await Run.run(kit.appendingPathComponent("bin/recomp_lift").path, args, cwd: game.path)
    try require(lift.ok, "The lifter runs: \(lift.output)")
    let recorded = try String(contentsOf: kit.appendingPathComponent("bin/recomp_lift.args"), encoding: .utf8)
    try require(recorded == args.map { $0 + "\n" }.joined(), "The lifter gets the arguments, one by one")
  }

  static func checkRecipe(_ recipe: Recipe, mods: CodeMods, manifest: (modules: [Module], leftOut: [LeftOut]),
                          gen: URL) throws {
    // As the stand-in lifter wrote them: not gen_001.cpp, which the recipe
    // has, and a file per module, which it has not.
    let written = try fm.contentsOfDirectory(atPath: gen.path).filter { $0.hasSuffix(".cpp") }.sorted()
    let modFiles = manifest.modules.map { "gen_\($0.symbols)_000.cpp" }
    try require(written == (["gen_000.cpp", "table.cpp"] + modFiles).sorted(),
                "The lifter wrote GTAIV.exe's files and one per module: \(written)")
    let got = try recipe.forLift(in: gen, mods: mods)
    let template = try unit(recipe, "@WORK@/generated/gen_000.cpp")
    let objects = "@WORK@/obj/gtaiv_lifted.dir/generated/"
    for name in written {
      let src = "@WORK@/generated/" + name
      let units = got.compile.filter { $0.src == src }
      try require(units.count == 1, "\(name) is compiled once")
      let out = objects + name + ".o"
      let args = template.args.map { $0 == template.src ? src : $0 == template.out ? out : $0 }
      try require(units[0].out == out && units[0].args == args,
                  "\(name) is compiled as CMake compiles the lifted code, into its own object")
      try require(got.link.filter { $0 == out }.count == 1, "\(name)'s object is linked once")
    }
    for m in modFiles {
      let u = try unit(got, "@WORK@/generated/" + m)
      try require(!u.args.contains(template.src) && !u.args.contains(template.out),
                  "\(m) is not compiled from, or into, gen_000.cpp's files")
    }
    let gone = "@WORK@/generated/gen_001.cpp"
    try require(recipe.compile.contains { $0.src == gone } && !got.compile.contains { $0.src == gone }
                  && !got.link.contains(objects + "gen_001.cpp.o"),
                "A lifted file the lifter did not write is neither compiled nor linked")
    let list = try unit(got, Recipe.codeModsSource)
    try require(!(try unit(recipe, Recipe.codeModsSource)).args.contains(Recipe.codeModsDefine)
                  && list.args.filter({ $0 == Recipe.codeModsDefine }).count == 1,
                "src/code_mods.cpp is compiled with the list")
    try require(got.compile.filter { $0.args.contains(Recipe.codeModsDefine) }.count == 1,
                "Only src/code_mods.cpp gets the list")
    try require(list.args.filter { $0 != Recipe.codeModsDefine }
                  == (try unit(recipe, Recipe.codeModsSource)).args,
                "src/code_mods.cpp is otherwise compiled as before")
    for src in ["@KIT@/src/main.cpp", "@WORK@/generated/gen_000.cpp", "@WORK@/generated/table.cpp",
                "@KIT@/include/runtime/runtime/lifted_table.cpp"] {
      try require(try unit(got, src) == (try unit(recipe, src)), "\(src) is compiled as before")
    }
    try require(got.clang == recipe.clang
                  && got.link.filter({ !$0.hasPrefix(objects) }) == recipe.link.filter({ !$0.hasPrefix(objects) }),
                "The link is the same but for the lifted objects")
    try require(got.compile.count == recipe.compile.count - 1 + modFiles.count,
                "The recipe gains a unit per module's file and loses the one not written")
  }

  static func unit(_ recipe: Recipe, _ src: String) throws -> Recipe.Unit {
    guard let u = recipe.compile.first(where: { $0.src == src }) else { throw Failure("No unit for \(src)") }
    return u
  }

  static func checkApp(mods: CodeMods, manifest: (modules: [Module], leftOut: [LeftOut]),
                       game: URL, in root: URL) throws {
    let template = root.appendingPathComponent("Template.app")
    try fm.createDirectory(at: template.appendingPathComponent("Contents/MacOS"), withIntermediateDirectories: true)
    try Data("template".utf8).write(to: template.appendingPathComponent("Contents/Info.plist"))
    // One from another build: not what this one carries.
    try fm.createDirectory(at: template.appendingPathComponent("Contents/Resources/mods/old"),
                           withIntermediateDirectories: true)
    try Data("old".utf8).write(to: template.appendingPathComponent("Contents/Resources/mods/old/old.asi"))
    let binary = root.appendingPathComponent("linked-game")
    try Data("linked game".utf8).write(to: binary)
    let app = root.appendingPathComponent("Built.app")
    let input = GameInput(folder: game, needsPatch: false)
    let exe = game.appendingPathComponent("GTAIV.exe")
    try Engine.assembleApp(at: app, template: template, binary: binary, fusionData: nil, input: input,
                           executable: exe, codeMods: mods)
    let dest = app.appendingPathComponent("Contents/Resources/mods")
    try require(Set(files(below: dest)) == Set(manifest.modules.map(\.file)),
                "The app's Resources/mods holds the prepared files, in their folders, and nothing else: "
                  + "\(files(below: dest))")
    for m in manifest.modules {
      let copy = dest.appendingPathComponent(m.file)
      let size = try fm.attributesOfItem(atPath: copy.path)[.size] as? Int ?? 0
      try require(try FileDigest.sha256(copy, size: size) == m.sha256
                    && Data(contentsOf: copy) == Data(contentsOf: mods.folder.appendingPathComponent(m.file)),
                  "\(m.file) is the prepared file, byte for byte, with the checksum the game checks")
    }
    try require(Data(contentsOf: app.appendingPathComponent("Contents/MacOS/gtaiv")) == Data("linked game".utf8),
                "The app has the linked game")
    try Engine.assembleApp(at: app, template: template, binary: binary, fusionData: nil, input: input,
                           executable: exe, codeMods: nil)
    try require(!fm.fileExists(atPath: dest.path), "Built without code mods, the app has no mods folder")
  }

  /// No mods prepared: the app is the kit's bundle with the linked game, as before code mods.
  static func checkAppUnchanged(mods: CodeMods?, game: URL, in root: URL, what: String) throws {
    let template = root.appendingPathComponent("Plain.app")
    try? fm.removeItem(at: template)
    try fm.createDirectory(at: template.appendingPathComponent("Contents/MacOS"), withIntermediateDirectories: true)
    try Data("template".utf8).write(to: template.appendingPathComponent("Contents/Info.plist"))
    let binary = root.appendingPathComponent("linked-game")
    try Data("linked game".utf8).write(to: binary)
    let app = root.appendingPathComponent("Unchanged.app")
    try Engine.assembleApp(at: app, template: template, binary: binary, fusionData: nil,
                           input: GameInput(folder: game, needsPatch: false),
                           executable: game.appendingPathComponent("GTAIV.exe"), codeMods: mods)
    try require(files(below: app).sorted() == ["Contents/Info.plist", "Contents/MacOS/gtaiv"],
                "\(what): the app holds the kit's bundle and the linked game, nothing more: \(files(below: app))")
  }

  /// The regular files below a folder, relative to it.
  static func files(below folder: URL) -> [String] {
    let base = folder.resolvingSymlinksInPath().path + "/"
    return (fm.enumerator(at: folder, includingPropertiesForKeys: [.isRegularFileKey])?.allObjects ?? [])
      .compactMap { $0 as? URL }
      .filter { (try? $0.resourceValues(forKeys: [.isRegularFileKey]).isRegularFile) == true }
      .map { String($0.resolvingSymlinksInPath().path.dropFirst(base.count)) }
  }

  static func checkCard(_ lines: [String], manifest: (modules: [Module], leftOut: [LeftOut]),
                        output: String) throws {
    func shown(_ name: String) -> String { name.replacingOccurrences(of: "\\", with: "/") }
    let printed = output.split(separator: "\n").map(String.init)
      .filter { $0.hasPrefix("Code mods: ") || $0.hasPrefix("Left out: ") }
    try require(printed == lines, "The card's lines are those code_mods.py prints for ./install.sh: \(printed)")
    try require(lines.count == 1 + manifest.leftOut.count, "A line for the mods taken, one per mod left out: \(lines)")
    try require(manifest.modules.allSatisfy { lines[0].contains(shown($0.name)) }
                  && !manifest.leftOut.contains { lines[0].contains(shown($0.name)) },
                "The first line names every mod taken and none left out: \(lines[0])")
    for (line, left) in zip(lines.dropFirst(), manifest.leftOut) {
      try require(line.contains(shown(left.name)) && line.contains(left.why)
                    && !manifest.modules.contains { line.contains(shown($0.name)) },
                  "A mod left out is named with why, and no mod taken with it: \(line)")
    }
    try require(!lines.joined().contains("\\"), "Folders are shown as on the Mac")
  }

  /// What the build's steps ran, the compiler and linker stood in for.
  final class Tools: @unchecked Sendable {
    struct Call { let exe: String; let args: [String]; let cwd: String? }
    private let lock = NSLock()
    private var calls: [Call] = []
    func add(_ call: Call) { lock.lock(); calls.append(call); lock.unlock() }
    var all: [Call] { lock.lock(); defer { lock.unlock() }; return calls }
  }

  /// The Builder's own build steps (Engine.makeApp) on `game`, with a
  /// runner that records every tool: code_mods.py and the kit's lifter run,
  /// the compiler and linker are stood in for (the link writes the game's
  /// binary). What reaches the lifter, the compiler and the linker, the app
  /// and the card are checked against code_mods.py's manifest and output;
  /// `mods`: whether the folder has mods to build in.
  @MainActor
  static func checkBuild(game: URL, kit: URL, recipe: Recipe, in root: URL, mods expected: Bool) async throws {
    let what = game.lastPathComponent
    let work = root.appendingPathComponent("work-" + what, isDirectory: true)
    let tools = Tools()
    let engine = Engine(loadSavedGame: false, runner: { exe, args, cwd, env, stdoutFile in
      tools.add(Tools.Call(exe: exe, args: args, cwd: cwd))
      guard exe == "/usr/bin/xcrun" else { return await Run.run(exe, args, cwd: cwd, env: env, stdoutFile: stdoutFile) }
      if !args.contains("-c"), let o = args.firstIndex(of: "-o"), o + 1 < args.count {
        _ = FileManager.default.createFile(atPath: args[o + 1], contents: Data("linked game".utf8))
      }
      return RunResult(status: 0, output: "")
    })
    let app = try await engine.makeApp(input: GameInput(folder: game, needsPatch: false),
                                       executable: game.appendingPathComponent("GTAIV.exe"), fusionData: nil,
                                       work: work, toolchain: [:], sdk: "/SDK", objdump: "/usr/bin/objdump")
    let gen = work.appendingPathComponent("generated")
    let manifest = expected ? try readManifest(gen.appendingPathComponent("mods/manifest.json")) : nil
    let folder = gen.appendingPathComponent("mods").path
    func expand(_ s: String) -> String { s.expanded(work: work.path, sdk: "/SDK") }

    var lift = Array(exeAlone(kit: kit, game: game, gen: gen).prefix(6))
    for m in manifest?.modules ?? [] {
      lift += ["--module", "\(folder)/\(m.file)", "--symbols", "\(folder)/\(m.symbols)",
               "--base", String(format: "%08X", m.base)]
    }
    lift += ["--out", gen.path]
    let lifts = tools.all.filter { $0.exe == kit.appendingPathComponent("bin/recomp_lift").path }
    try require(lifts.map(\.args) == [lift] && lifts.allSatisfy { $0.cwd == game.path },
                "\(what): the build lifts GTAIV.exe with the prepared mods, from the game folder: \(lifts.map(\.args))")
    try require(expected == fm.fileExists(atPath: folder), "\(what): generated/mods is there only with mods")

    let compiled = tools.all.filter { $0.exe == "/usr/bin/xcrun" && $0.args.contains("-c") }
    func source(_ call: Tools.Call) -> String { call.args[call.args.firstIndex(of: "-c")! + 1] }
    let modUnits = (manifest?.modules ?? []).map { "gen_\($0.symbols)_000.cpp" }
    var sources = Set(recipe.compile.map { expand($0.src) })
    if expected {
      sources.remove(expand("@WORK@/generated/gen_001.cpp"))
      sources.formUnion(modUnits.map { gen.appendingPathComponent($0).path })
    }
    try require(Set(compiled.map(source)) == sources && compiled.count == sources.count,
                "\(what): the compiler gets every unit once, the mods' with them: \(compiled.map(source).sorted())")
    let list = compiled.filter { source($0) == expand(Recipe.codeModsSource) }
    try require(list.count == 1 && list[0].args.contains(Recipe.codeModsDefine) == expected,
                "\(what): src/code_mods.cpp is compiled with the list only with mods built in")
    let links = tools.all.filter { $0.exe == "/usr/bin/xcrun" && !$0.args.contains("-c") }
    let objects = "@WORK@/obj/gtaiv_lifted.dir/generated/"
    try require(links.count == 1 && modUnits.allSatisfy { links[0].args.contains(expand(objects + $0 + ".o")) }
                  && links[0].args.contains(expand(objects + "gen_001.cpp.o")) != expected,
                "\(what): the linker gets the mods' objects")

    let dest = app.appendingPathComponent("Contents/Resources/mods")
    try require(Set(files(below: dest)) == Set(manifest?.modules.map(\.file) ?? [])
                  && expected == fm.fileExists(atPath: dest.path),
                "\(what): the app's Resources/mods holds the prepared files, and is there only with mods: "
                  + "\(files(below: dest))")
    for m in manifest?.modules ?? [] {
      try require(Data(contentsOf: dest.appendingPathComponent(m.file))
                    == Data(contentsOf: URL(fileURLWithPath: folder).appendingPathComponent(m.file)),
                  "\(what): \(m.file) in the app is the prepared file")
    }
    try require(Data(contentsOf: app.appendingPathComponent("Contents/MacOS/gtaiv")) == Data("linked game".utf8),
                "\(what): the app has the linked game")

    let printed = engine.log.filter { $0.hasPrefix("Code mods: ") || $0.hasPrefix("Left out: ") }
    let asi = CodeMods.hasAsi(in: game)
    try require(engine.codeMods == printed && asi == !printed.isEmpty
                  && expected == (printed.first?.hasPrefix("Code mods: ") ?? false),
                "\(what): the card has code_mods.py's lines, and none without .asi: \(engine.codeMods)")
    try require(engine.log.contains("== code mods") == asi,
                "\(what): the step of the code mods is shown only with .asi files")
  }

  /// No mods prepared: the command line and the recipe as before code mods.
  static func checkUnchanged(_ recipe: Recipe, mods: CodeMods?, kit: URL, gen: URL, what: String) throws {
    let exe = URL(fileURLWithPath: "/game/GTAIV.exe")
    try require(CodeMods.liftArguments(executable: exe, generated: gen, kit: kit, mods: mods)
                  == exeAlone(kit: kit, game: exe.deletingLastPathComponent(), gen: gen),
                "\(what): GTAIV.exe is lifted alone, with the arguments as before")
    // Even with lifted files there that the recipe does not have.
    let stray = gen.appendingPathComponent("gen_stray_000.cpp")
    try Data().write(to: stray)
    defer { try? fm.removeItem(at: stray) }
    try require(try recipe.forLift(in: gen, mods: mods) == recipe, "\(what): the recipe is as it is")
  }

  private static func require(_ condition: @autoclosure () throws -> Bool, _ message: String) throws {
    guard try condition() else { throw Failure("FAIL: \(message)") }
  }
}
