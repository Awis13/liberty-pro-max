// The build cache on a made-up kit: which changes drop which stages, and what
// is never taken for a finished output.

import Foundation

@main
struct BuildCacheCheck {
  typealias Stage = BuildCache.Stage
  static let fm = FileManager.default
  static let frameworks = "app/\(Kit.appName)/Contents/Frameworks"

  static func main() async throws {
    let root = fm.temporaryDirectory.appendingPathComponent("cache-check-\(UUID().uuidString)")
    defer { try? fm.removeItem(at: root) }
    try checkKeys(root.appendingPathComponent("kit"))
    try checkOutputs(root.appendingPathComponent("work"))
    try checkLeftovers(root.appendingPathComponent("old"))
    try checkLock(root.appendingPathComponent("locked"))
    try await checkFailure(root.appendingPathComponent("failed"))
    print("PASS: cache keys follow every input; stale, partial and purged outputs are not reused")
  }

  private static func require(_ ok: Bool, _ message: String) throws {
    if !ok { throw Failure(message) }
  }

  private static func write(_ text: String, _ url: URL) throws {
    try fm.createDirectory(at: url.deletingLastPathComponent(), withIntermediateDirectories: true)
    try text.write(to: url, atomically: true, encoding: .utf8)
  }

  private static func checkKeys(_ kit: URL) throws {
    // Each input and the first stage that must run again when it changes.
    let inputs: [(String, Stage)] = [
      ("bin/recomp_lift", .lift), ("\(frameworks)/librecomp_image.dylib", .lift),
      ("manifest/gtaiv.manifest", .lift), ("symbols/gtaiv/functions.tsv", .lift),
      ("tools/x86n.py", .native), ("manifest/native.list", .native),
      ("recipe.json", .compile), ("src/a.cpp", .compile), ("include/runtime/runtime/lifted.h", .compile),
      ("lib/a.a", .link), ("\(frameworks)/librecomp_gfx.dylib", .link),
    ]
    for (path, _) in inputs { try write(path, kit.appendingPathComponent(path)) }
    func keys(exe: String = "exe", toolchain: String = "clang 1", sdk: [String] = ["/sdk", "24A1"]) throws
      -> [Stage: String] {
      try BuildCache.keys(kit: kit, exeSHA256: exe, toolchain: toolchain, sdk: sdk)
    }
    let base = try keys()
    try require(try keys() == base, "The same inputs give the same keys")
    func expect(_ changed: [Stage: String], from first: Stage, _ what: String) throws {
      for stage in Stage.allCases {
        try require((changed[stage] != base[stage]) == (stage.rawValue >= first.rawValue), "\(what): \(stage)")
      }
    }
    for (path, first) in inputs {
      let file = kit.appendingPathComponent(path)
      try write("changed", file)
      try expect(try keys(), from: first, path)
      try write(path, file)
    }
    let added = kit.appendingPathComponent("src/new.h")
    try write("new", added)
    try expect(try keys(), from: .compile, "A new source file")
    try fm.removeItem(at: added)
    try expect(try keys(exe: "other"), from: .lift, "Another executable")
    try expect(try keys(toolchain: "clang 2"), from: .native, "Another compiler")
    try expect(try keys(sdk: ["/sdk", "24B2"]), from: .compile, "Another build of the SDK")
    try expect(try keys(sdk: ["/sdk2", "24A1"]), from: .compile, "Another SDK folder")
    try fm.removeItem(at: kit.appendingPathComponent("\(frameworks)/librecomp_image.dylib"))
    try require((try? keys()) == nil, "A missing input is an error")
  }

  /// A second holder is refused; flock does that between descriptors of one
  /// process as between processes.
  private static func checkLock(_ work: URL) throws {
    let cache = BuildCache(root: work)
    let work = cache.work
    let object = work.appendingPathComponent("obj/a.o")
    try write("output", object)
    var held: BuildCache.Lock? = try cache.lock()
    var refusal = ""
    do { try cache.clear() } catch { refusal = error.localizedDescription }
    try require(refusal.hasPrefix("Another build is running"), "Clearing during a build is refused: \(refusal)")
    try require(fm.fileExists(atPath: object.path), "and removes nothing")
    try require((try? cache.lock()) == nil, "A second build is refused")
    withExtendedLifetime(held) {}
    held = nil
    try cache.clear()
    try require(!fm.fileExists(atPath: object.path), "Once it is free, the cache clears")
  }

  private static func checkFailure(_ work: URL) async throws {
    let cache = BuildCache(root: work)
    let work = cache.work
    let source = work.appendingPathComponent("generated/gen_000.cpp")
    func fill() throws {
      try write("cut short", source)
      try cache.record(.lift, "key")
    }
    try fill()
    let cancelled = Task {
      while !Task.isCancelled { await Task.yield() }
      cache.discardAfterFailure()
    }
    cancelled.cancel()
    await cancelled.value
    try require(cache.isCurrent(.lift, "key", outputs: [source]), "A cancelled build keeps its translation")
    cache.discardAfterFailure()
    try require(!cache.isCurrent(.lift, "key") && !fm.fileExists(atPath: source.path),
                "After a failed compile the translation is made again")
  }

  private static func checkOutputs(_ work: URL) throws {
    let cache = BuildCache(root: work)
    let work = cache.work
    let files = ["generated/gen_000.cpp", "generated/native/a.inc", "obj/a.o", "lto-cache/x", "gtaiv"]
      .map { work.appendingPathComponent($0) }
    func fill() throws {
      for file in files { try write("output", file) }
      for stage in Stage.allCases { try cache.record(stage, "key") }
    }
    func left() -> [Bool] { files.map { fm.fileExists(atPath: $0.path) } }

    try fill()
    try require(cache.isCurrent(.lift, "key", outputs: [files[0]]), "A recorded stage is reused")
    try require(!cache.isCurrent(.lift, "other", outputs: [files[0]]), "Not under another key")
    try write("", files[0])
    try require(!cache.isCurrent(.lift, "key", outputs: [files[0]]), "Not with an empty output")
    try fm.removeItem(at: files[0])
    try require(!cache.isCurrent(.lift, "key", outputs: [files[0]]), "Not with a purged output")

    try fill()
    try cache.discard(from: .link)
    try require(left() == [true, true, true, true, false], "Linking again keeps the rest")
    try require(cache.isCurrent(.compile, "key") && !cache.isCurrent(.link, "key"), "and its markers")
    try fill()
    try cache.discard(from: .compile)
    try require(left() == [true, true, false, false, false], "Compiling again keeps the translation")
    try fill()
    try cache.discard(from: .native)
    try require(left() == [true, false, false, false, false], "Hot functions again drop what follows")
    try fill()
    try require(cache.bytes() == 30, "The size counts the reusable output")
    try cache.discard(from: .lift)
    try require(left() == [false, false, false, false, false], "Translating again drops everything")
    try require(Stage.allCases.allSatisfy { !cache.isCurrent($0, "key") }, "with every marker")

    try cache.clear()
  }

  /// An earlier Builder's work beside the versioned folder, and what a build
  /// that was quit leaves in it.
  private static func checkLeftovers(_ root: URL) throws {
    let cache = BuildCache(root: root)
    var leftovers: [URL] = []
    for path in ["generated/gen_000.cpp", "obj/a.o", "lto-cache/x", "gtaiv", "icon/i.png",
                 "\(Kit.appName)/Contents/x", "\(UUID().uuidString)/GTAIV.exe"] {
      leftovers.append(root.appendingPathComponent(path))
    }
    for path in ["icon/i.png", "\(Kit.appName)/Contents/x", "\(UUID().uuidString)/GTAIV.exe"] {
      leftovers.append(cache.work.appendingPathComponent(path))
    }
    let other = root.appendingPathComponent("not-the-builders")
    let object = cache.work.appendingPathComponent("obj/kept.o")
    func fill() throws {
      for url in leftovers + [other, object] { try write("12345", url) }
    }
    func gone() -> Bool { leftovers.allSatisfy { !fm.fileExists(atPath: $0.path) } }

    try fill()
    try require(!cache.isCurrent(.lift, "key", outputs: [root.appendingPathComponent("generated/gen_000.cpp")]),
                "An earlier Builder's files are not reused")
    try require(cache.bytes() == Int64(5 * (leftovers.count + 1)), "Leftovers are counted: \(cache.bytes())")
    try cache.removeLeftovers()
    try require(gone() && fm.fileExists(atPath: object.path), "A build drops the leftovers, not the cache")
    try fill()
    try cache.clear()
    try require(gone() && cache.bytes() == 0, "Clearing drops the leftovers too")
    try require(fm.fileExists(atPath: other.path), "Clearing leaves other files")
  }
}
