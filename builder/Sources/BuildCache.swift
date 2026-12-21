// What a build leaves in the work folder for the next one. The stages form a
// chain: translating the game, translating its hottest functions, compiling,
// linking. A stage's key covers everything it reads and the key of the stage
// before it; its output is reused only under the same key. Running a stage
// again first drops its output and that of every later one.

import CryptoKit
import Foundation

struct BuildCache {
  enum Stage: Int, CaseIterable {
    case lift, native, compile, link

    var outputs: [String] {
      switch self {
      case .lift: return ["generated"]
      case .native: return ["generated/native"]
      case .compile: return ["obj", "lto-cache"]
      case .link: return ["gtaiv"]
      }
    }

    var marker: String { ".\(self)-key" }
  }

  /// Raise when the Builder itself changes what a stage does (the lifter's
  /// arguments, for one): the keys see only the kit and the tools.
  static let format = "1"

  /// The Builder's cache folder. Builders that kept no cache wrote straight
  /// into it, and what one of those left is nobody's: it is never reused.
  let root: URL
  /// Where this Builder writes. Another layout gets another folder, so that
  /// no marker ever stands for files another version wrote.
  var work: URL { root.appendingPathComponent("v1", isDirectory: true) }

  /// The work folder held by one process: a build and Clear cache each need it
  /// to themselves. Held until this is released, or the process ends.
  final class Lock {
    private let file: Int32

    fileprivate init(_ folder: URL) throws {
      try FileManager.default.createDirectory(at: folder, withIntermediateDirectories: true)
      // Not handed to the tools: one that outlives the Builder must not hold it.
      file = open(folder.appendingPathComponent(".lock").path, O_RDWR | O_CREAT | O_CLOEXEC, 0o600)
      guard file >= 0 else { throw Failure("Could not lock the work folder. " + String(cString: strerror(errno))) }
      guard flock(file, LOCK_EX | LOCK_NB) == 0 else {
        let code = errno
        close(file)
        throw Failure(code == EWOULDBLOCK ? "Another build is running. Wait for it to finish."
                        : "Could not lock the work folder. " + String(cString: strerror(code)))
      }
    }

    deinit { close(file) }
  }

  func lock() throws -> Lock { try Lock(root) }

  /// `toolchain`: the lines that tell one compiler from another; `sdk`: the
  /// same for the SDK.
  static func keys(kit: URL, exeSHA256: String, toolchain: String, sdk: [String]) throws -> [Stage: String] {
    let frameworks = "app/\(Kit.appName)/Contents/Frameworks"
    // The lifter loads librecomp_image.dylib from the app's Frameworks
    // (make_builder.sh makes sure it loads no other library of the kit).
    let lift = try key([format, exeSHA256], kit,
                       ["bin/recomp_lift", "\(frameworks)/librecomp_image.dylib",
                        "manifest/gtaiv.manifest", "symbols"])
    // x86n.py reads the toolchain's objdump output and runs on its python3.
    let native = try key([lift, toolchain], kit, ["tools/x86n.py", "manifest/native.list", "symbols"])
    let compile = try key([native, toolchain] + sdk, kit, ["recipe.json", "src", "include"])
    let link = try key([compile], kit, ["lib", frameworks])
    return [.lift: lift, .native: native, .compile: compile, .link: link]
  }

  /// SHA-256 of `tags` and of the names and contents of the kit's `inputs`
  /// (files, or folders with all that is in them). A missing input throws.
  private static func key(_ tags: [String], _ kit: URL, _ inputs: [String]) throws -> String {
    var hash = SHA256()
    // Each part with its length: no two sets of parts hash the same bytes.
    func add(_ data: Data) {
      withUnsafeBytes(of: UInt64(data.count).littleEndian) { hash.update(bufferPointer: $0) }
      hash.update(data: data)
    }
    let fm = FileManager.default
    tags.forEach { add(Data($0.utf8)) }
    for input in inputs {
      let path = kit.appendingPathComponent(input).path
      var folder: ObjCBool = false
      guard fm.fileExists(atPath: path, isDirectory: &folder) else {
        throw Failure("The Builder is incomplete: \(input) is missing.")
      }
      for name in folder.boolValue ? try fm.subpathsOfDirectory(atPath: path).sorted() : [""] {
        let file = name.isEmpty ? path : path + "/" + name
        let type = try fm.attributesOfItem(atPath: file)[.type] as? FileAttributeType
        if type == .typeDirectory { continue }
        add(Data((name.isEmpty ? input : input + "/" + name).utf8))
        // Follows a link to the contents that would be read.
        add(try Data(contentsOf: URL(fileURLWithPath: file), options: .mappedIfSafe))
      }
    }
    return hash.finalize().map { String(format: "%02x", $0) }.joined()
  }

  /// Whether `stage` was recorded with `key` and `outputs` are all there (the
  /// system may purge single files of a cache).
  func isCurrent(_ stage: Stage, _ key: String, outputs: [URL] = []) -> Bool {
    let marker = try? String(contentsOf: work.appendingPathComponent(stage.marker), encoding: .utf8)
    return marker == key && outputs.allSatisfy(Self.isPresent)
  }

  static func isPresent(_ file: URL) -> Bool {
    let size = try? FileManager.default.attributesOfItem(atPath: file.path)[.size] as? Int
    return (size ?? 0) > 0
  }

  /// A finished stage; for compiling, the objects about to be made.
  func record(_ stage: Stage, _ key: String) throws {
    try key.write(to: work.appendingPathComponent(stage.marker), atomically: true, encoding: .utf8)
  }

  /// Drops what `first` and every later stage left, the markers first. Throws
  /// when something stays: it would be taken for the new build's.
  func discard(from first: Stage) throws {
    let stages = Stage.allCases.filter { $0.rawValue >= first.rawValue }
    for name in stages.map(\.marker) + stages.flatMap(\.outputs) { try remove(work.appendingPathComponent(name)) }
  }

  /// After a compile or a link that failed: a translation can be cut short
  /// and still pass for whole (the lifter does not see its last write fail),
  /// so the next build makes everything again. A cancel keeps it all.
  func discardAfterFailure() {
    // Markers go first: what cannot be removed is not reused.
    if !Task.isCancelled { try? discard(from: .lift) }
  }

  /// The Clear cache button: everything a build leaves, finished or not.
  func clear() throws {
    let held = try lock()
    defer { withExtendedLifetime(held) {} }
    try discard(from: .lift)
    try removeLeftovers()
  }

  /// What no build reuses: the staging folders, the app and the icon of a
  /// build that was quit, and all of an earlier Builder's work.
  private func leftovers() -> [URL] {
    let fm = FileManager.default
    var found: [URL] = []
    for (folder, names) in [(root, ["generated", "obj", "lto-cache", "gtaiv"]), (work, [])] {
      for name in (try? fm.contentsOfDirectory(atPath: folder.path)) ?? []
      where names.contains(name) || name == Kit.appName || name == "icon" || UUID(uuidString: name) != nil {
        found.append(folder.appendingPathComponent(name))
      }
    }
    return found
  }

  /// Only with the lock held: a running build's staging looks the same.
  func removeLeftovers() throws {
    for url in leftovers() { try remove(url) }
  }

  /// The size of what Clear cache removes.
  func bytes() -> Int64 {
    var total: Int64 = 0
    let outputs = ["generated", "obj", "lto-cache", "gtaiv"].map { work.appendingPathComponent($0) }
    for url in outputs + leftovers() {
      let below = FileManager.default.enumerator(at: url, includingPropertiesForKeys: [.fileSizeKey])
      for case let file as URL in [url] + (below?.allObjects ?? []) {
        let values = try? file.resourceValues(forKeys: [.fileSizeKey, .isRegularFileKey])
        if values?.isRegularFile == true { total += Int64(values?.fileSize ?? 0) }
      }
    }
    return total
  }

  private func remove(_ url: URL) throws {
    do {
      try FileManager.default.removeItem(at: url)
    } catch CocoaError.fileNoSuchFile {}
  }
}
