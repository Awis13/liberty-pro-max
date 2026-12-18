// The player's code mods (the game folder's .asi files and the DLLs they
// need), built in the way tools/lift.sh and cmake/code_mods.cmake build them:
// prepared by the kit's tools/code_mods.py into generated/mods, lifted with
// GTAIV.exe in the same recomp_lift run, compiled with the game and copied
// into the app's Contents/Resources/mods, where the game looks for them.

import Foundation

struct CodeMods: Equatable {
  /// manifest.json, as tools/code_mods.py writes it.
  struct Manifest: Decodable, Equatable {
    struct Module: Decodable, Equatable {
      let name: String  // where the game sees it, below its folder ('\' separators)
      let file: String  // the prepared DLL, below the mods folder
    }
    struct LeftOut: Decodable, Equatable {
      let name: String
      let code: String  // a short reason (code_mods.py's WHY)
      let why: String   // the reason, for the player
    }
    let modules: [Module]
    let leftOut: [LeftOut]

    enum CodingKeys: String, CodingKey {
      case modules
      case leftOut = "left_out"
    }
  }

  /// generated/mods (gone again when none was prepared).
  let folder: URL
  let manifest: Manifest
  /// recomp_lift's --module, --symbols and --base for each prepared module,
  /// from modules.tsv, as tools/lift.sh reads it.
  let lifterArguments: [String]
  /// What code_mods.py printed: a line per mod.
  let output: String

  /// Whether any was prepared: only then do the lift, the recipe and the
  /// app change.
  var prepared: Bool { !manifest.modules.isEmpty }

  /// Whether `game` has .asi files where code_mods.py takes them: the
  /// folder itself, scripts/ and plugins/, names in any case.
  static func hasAsi(in game: URL) -> Bool {
    let fm = FileManager.default
    func asi(_ folder: URL) -> Bool {
      ((try? fm.contentsOfDirectory(atPath: folder.path)) ?? []).contains { name in
        var isDirectory: ObjCBool = false
        return name.lowercased().hasSuffix(".asi")
          && fm.fileExists(atPath: folder.appendingPathComponent(name).path, isDirectory: &isDirectory)
          && !isDirectory.boolValue
      }
    }
    let folders = ((try? fm.contentsOfDirectory(atPath: game.path)) ?? [])
      .filter { ["scripts", "plugins"].contains($0.lowercased()) }
      .map { game.appendingPathComponent($0, isDirectory: true) }
    return ([game] + folders).contains(where: asi)
  }

  /// Prepares the mods of `game` into `generated`/mods with the kit's
  /// code_mods.py (Python 3 of the developer tools, `env`, run by `run`).
  /// As tools/lift.sh: a mods folder of an earlier build goes first, and
  /// with none prepared there is no mods folder. Without any .asi
  /// (hasAsi), nil: nothing is run.
  static func prepare(game: URL, generated: URL, kit: URL = Kit.root, env: [String: String] = [:],
                      run: Runner = Run.tool) async throws -> CodeMods? {
    let fm = FileManager.default
    let folder = generated.appendingPathComponent("mods", isDirectory: true)
    try? fm.removeItem(at: folder)
    guard hasAsi(in: game) else { return nil }
    let result = await run("/usr/bin/python3",
                           ["-I", "-B", kit.appendingPathComponent("tools/code_mods.py").path,
                            game.path, folder.path,
                            "--provided", kit.appendingPathComponent("manifest/provided_dlls.txt").path],
                           nil, env, nil)
    try Task.checkCancellation()
    guard result.ok else { throw Failure("Preparing the code mods failed:\n" + result.output.suffix(2000)) }
    // What code_mods.py wrote is not what it writes: the kit is not whole.
    let damaged = Failure("Preparing the code mods failed: the Builder's files are damaged. "
                          + "Download a fresh copy of the Builder.")
    guard let json = try? Data(contentsOf: folder.appendingPathComponent("manifest.json")),
          let manifest = try? JSONDecoder().decode(Manifest.self, from: json),
          let tsv = try? String(contentsOf: folder.appendingPathComponent("modules.tsv"), encoding: .utf8)
    else { throw damaged }
    var arguments: [String] = []
    for line in tsv.split(separator: "\n") {
      let field = line.split(separator: "\t", omittingEmptySubsequences: false).map(String.init)
      guard field.count == 3 else { throw damaged }
      arguments += ["--module", folder.appendingPathComponent(field[0]).path,
                    "--symbols", folder.appendingPathComponent(field[1]).path, "--base", field[2]]
    }
    guard arguments.count == 6 * manifest.modules.count else { throw damaged }
    if manifest.modules.isEmpty { try? fm.removeItem(at: folder) }
    return CodeMods(folder: folder, manifest: manifest, lifterArguments: arguments, output: result.output)
  }

  /// recomp_lift's arguments: GTAIV.exe, with the prepared mods when there
  /// are some (none prepared: no lifter arguments).
  static func liftArguments(executable: URL, generated: URL, kit: URL = Kit.root, mods: CodeMods?) -> [String] {
    ["--exe", executable.path, "--symbols", kit.appendingPathComponent("symbols/gtaiv").path,
     "--manifest", kit.appendingPathComponent("manifest/gtaiv.manifest").path]
      + (mods?.lifterArguments ?? [])
      + ["--out", generated.path]
  }

  /// The prepared files (manifest.json's `file`s) in the app's
  /// Contents/Resources/mods, in their folders, as cmake/code_mods.cmake copies
  /// them; without any, the app has no such folder.
  static func install(_ mods: CodeMods?, into app: URL) throws {
    let fm = FileManager.default
    let dest = app.appendingPathComponent("Contents/Resources/mods", isDirectory: true)
    try? fm.removeItem(at: dest)
    guard let mods, mods.prepared else { return }
    for module in mods.manifest.modules {
      let to = dest.appendingPathComponent(module.file)
      try fm.createDirectory(at: to.deletingLastPathComponent(), withIntermediateDirectories: true)
      try fm.copyItem(at: mods.folder.appendingPathComponent(module.file), to: to)
    }
  }

  /// The game card's lines: the mods built in, then each one left out with
  /// why, the lines code_mods.py prints first (its report(), which
  /// ./install.sh shows). No .asi at all: no line.
  var cardLines: [String] {
    func shown(_ name: String) -> String { name.replacingOccurrences(of: "\\", with: "/") }
    var lines: [String] = []
    if prepared {
      lines.append("Code mods: " + manifest.modules.map { shown($0.name) }.joined(separator: ", "))
    }
    for left in manifest.leftOut {
      lines.append("Left out: \(shown(left.name)) — \(left.why)")
    }
    return lines
  }
}

extension Recipe {
  static let codeModsSource = "@KIT@/src/code_mods.cpp"
  static let codeModsDefine = "-DGTAIV_CODE_MODS"
  private static let generatedPrefix = "@WORK@/generated/"

  /// The recipe for the lift in `generated`. With code mods prepared: every
  /// .cpp the lifter wrote there is compiled as the lifted code in the
  /// recipe is (CMake's recomp_add_lifted compiles them all; the mods'
  /// functions are in gen_<module>_NNN.cpp) and linked, one it did not
  /// write is left out, and src/code_mods.cpp is compiled with the list
  /// (GTAIV_CODE_MODS, as cmake/code_mods.cmake defines it). Without: this recipe.
  func forLift(in generated: URL, mods: CodeMods?) throws -> Recipe {
    guard let mods, mods.prepared else { return self }
    let fm = FileManager.default
    let written = Set(try fm.contentsOfDirectory(atPath: generated.path).filter { name in
      var isDirectory: ObjCBool = false
      return name.hasSuffix(".cpp")
        && fm.fileExists(atPath: generated.appendingPathComponent(name).path, isDirectory: &isDirectory)
        && !isDirectory.boolValue
    })
    func lifted(_ unit: Unit) -> String? {
      guard unit.src.hasPrefix(Self.generatedPrefix) else { return nil }
      let name = String(unit.src.dropFirst(Self.generatedPrefix.count))
      return name.contains("/") ? nil : name
    }
    let broken = Failure("This Builder's recipe cannot take code mods. Download a fresh copy of the Builder.")
    guard let template = compile.first(where: { lifted($0) != nil }), let templateName = lifted(template),
          template.out.hasSuffix("/" + templateName + ".o"),
          template.args.filter({ $0 == template.src }).count == 1,
          template.args.filter({ $0 == template.out }).count == 1 else { throw broken }
    let objects = String(template.out.dropLast(("/" + templateName + ".o").count))

    var units: [Unit] = []
    var known: Set<String> = []
    var dropped: Set<String> = []
    var listed = false
    for unit in compile {
      if let name = lifted(unit) {
        if written.contains(name) {
          known.insert(name)
          units.append(unit)
        } else {
          dropped.insert(unit.out)
        }
      } else if unit.src == Self.codeModsSource, let o = unit.args.firstIndex(of: "-o") {
        var args = unit.args
        args.insert(Self.codeModsDefine, at: o)
        units.append(Unit(src: unit.src, out: unit.out, args: args))
        listed = true
      } else {
        units.append(unit)
      }
    }
    guard listed else { throw broken }
    let added = written.subtracting(known).sorted().map { name -> Unit in
      let src = Self.generatedPrefix + name
      let out = objects + "/" + name + ".o"
      return Unit(src: src, out: out,
                  args: template.args.map { $0 == template.src ? src : $0 == template.out ? out : $0 })
    }
    var link = self.link.filter { !dropped.contains($0) }
    let liftedObjects = Set(units.compactMap { lifted($0) != nil ? $0.out : nil })
    guard let last = link.lastIndex(where: { liftedObjects.contains($0) }) else { throw broken }
    link.insert(contentsOf: added.map(\.out), at: last + 1)
    return Recipe(clang: clang, compile: units + added, link: link)
  }
}
