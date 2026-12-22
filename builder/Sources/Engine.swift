// What the Builder does: checks the game and the developer tools, then
// translates the player's GTAIV.exe, compiles and links it with the kit and
// puts Liberty Pro Max.app in Applications.

import AppKit
import Foundation

enum Check: Equatable {
  case none, busy(String), ok(String), bad(String)
  var isBusy: Bool { if case .busy = self { return true } else { return false } }
}

struct Failure: LocalizedError {
  let errorDescription: String?
  init(_ s: String) { errorDescription = s }
}

/// Which developer tools the build uses, and what to tell a player who has
/// none that are new enough.
enum ToolsAdvice {
  static let commandLineTools = "/Library/Developer/CommandLineTools"

  /// The first Xcode with each Apple clang major version, as Apple's release
  /// notes give the compiler of every Xcode (https://xcodereleases.com lists
  /// them). A clang that is not listed here is named without an Xcode version.
  static let firstXcode = [17: "16.3"]

  enum Choice: Equatable {
    /// Build with this developer directory; `passedOld`: the selected one
    /// was too old and is another.
    case use(String, passedOld: Bool)
    /// No developer directory has a compiler.
    case missing
    /// None is new enough; `offerInstall`: the Command Line Tools are not
    /// there, so installing them can help.
    case outdated(String, offerInstall: Bool)
  }

  /// What a check of the tools leaves behind: the developer directory of
  /// the build, whether the installer cannot help, and the card.
  struct State: Equatable {
    let developerDir: String?
    let toolsOutdated: Bool
    let card: Check
  }

  /// Whether a developer directory is inside an app bundle: Xcode, under
  /// any name. The Command Line Tools are not.
  static func isXcode(developerDir: String) -> Bool {
    guard developerDir.hasPrefix("/") else { return false }
    return URL(fileURLWithPath: developerDir).resolvingSymlinksInPath().pathComponents.contains {
      $0.count > 4 && $0.lowercased().hasSuffix(".app")
    }
  }

  /// The major version in what `clang++ --version` prints, or 0.
  static func clangMajor(_ version: String) -> Int {
    guard let found = version.range(of: #"clang version \d+"#, options: .regularExpression) else { return 0 }
    return Int(version[found].split(separator: " ").last ?? "") ?? 0
  }

  /// The selected developer directory (`xcode-select -p`) when its compiler
  /// is new enough, or else the Command Line Tools when theirs is. `clang`
  /// gives a directory's clang major version (0: not known, nil: it has no
  /// compiler) and is asked only about directories that exist: running a
  /// tool without its developer directory opens Apple's installer.
  static func choose(selected: String?, want: Int, exists: (String) -> Bool,
                     clang: (String) async -> Int?) async -> Choice {
    // By name, not by where a link leads: a selected link that has no
    // compiler does not rule the Command Line Tools' own folder out.
    func name(_ dir: String) -> String { URL(fileURLWithPath: dir).standardized.path }
    func tooOld(_ have: Int) -> Bool { want > 0 && have > 0 && have < want }

    var selectedClang: Int?
    if let selected, exists(selected) {
      selectedClang = await clang(selected)
      if let have = selectedClang, !tooOld(have) { return .use(selected, passedOld: false) }
    }
    var toolsClang = selectedClang
    if selected.map({ name($0) != name(commandLineTools) }) ?? true {
      toolsClang = exists(commandLineTools) ? await clang(commandLineTools) : nil
      if let have = toolsClang, !tooOld(have) { return .use(commandLineTools, passedOld: selectedClang != nil) }
    }
    if let have = toolsClang {
      return .outdated(outdatedCommandLineTools(have: have, want: want), offerInstall: false)
    }
    guard let selected, let have = selectedClang else { return .missing }
    return .outdated(isXcode(developerDir: selected) ? outdatedXcode(have: have, want: want)
                       : outdatedOther(have: have, want: want), offerInstall: true)
  }

  /// What the build does after a check. `sdk`: the chosen directory's SDK;
  /// `installing`: Apple's installer was opened not long ago. Nil: it is
  /// still at work and can help, so nothing changes.
  static func state(_ choice: Choice, sdk: String?, selected: String?, installing: Bool) -> State? {
    var message = "Apple's Command Line Tools are needed to build the game (free, about 1 GB)."
    var installCanHelp = true
    switch choice {
    case .use(let dir, let passedOld):
      if let sdk {
        return State(developerDir: dir, toolsOutdated: false,
                     card: .ok(ready(sdk: sdk, selected: selected, passedOld: passedOld)))
      }
    case .outdated(let text, let offerInstall):
      message = text
      installCanHelp = offerInstall
    case .missing:
      break
    }
    if installCanHelp && installing { return nil }
    return State(developerDir: nil, toolsOutdated: !installCanHelp, card: .bad(message))
  }

  private static func tooOld(_ what: String, have: Int, want: Int) -> String {
    "\(what) too old (clang \(have); \(want) or newer is needed). "
  }

  static func outdatedCommandLineTools(have: Int, want: Int) -> String {
    tooOld("These Command Line Tools are", have: have, want: want)
      + "Update them in System Settings › General › Software Update (macOS 15 or newer has them)."
  }

  /// A selected directory that is neither Xcode nor the Command Line Tools,
  /// and no Command Line Tools.
  static func outdatedOther(have: Int, want: Int) -> String {
    tooOld("These developer tools are", have: have, want: want) + "Install Apple's Command Line Tools."
  }

  /// Xcode comes from the App Store or Apple's developer site, not from
  /// Software Update; the Command Line Tools next to it are enough.
  static func outdatedXcode(have: Int, want: Int) -> String {
    let update = firstXcode[want].map { "Update Xcode to \($0) or newer" }
      ?? "Update Xcode to a version with clang \(want) or newer"
    return tooOld("This Xcode is", have: have, want: want) + "\(update), or install Apple's Command Line Tools."
  }

  static func ready(sdk: String, selected: String?, passedOld: Bool) -> String {
    let ready = "Command Line Tools ready (\(URL(fileURLWithPath: sdk).lastPathComponent))"
    guard passedOld, let selected else { return ready }
    return ready + (isXcode(developerDir: selected) ? "; the selected Xcode is too old and is not used"
                      : "; the selected developer tools are too old and are not used")
  }
}

@MainActor
final class Engine: ObservableObject {
  // The game.
  private var gameInput: GameInput?
  @Published private(set) var needsPatch = false
  @Published private(set) var patch: URL?
  @Published var game: Check = .none
  // A game found in Steam's folders that is not usable yet, and its
  // episodes' folder: shown in Finder from the card.
  @Published private(set) var foundGame: URL?
  @Published private(set) var foundEpisodes: URL?
  private var selection = UUID()
  /// Remembers the player's game folder for the next start.
  private let remember: (String) -> Void
  @Published var restoreRadio = false
  @Published var radioOptions = RadioOptions()
  @Published private(set) var radioInput: RadioInput?
  @Published private(set) var radioCheck: Check = .none
  @Published private(set) var radioInstalled = false
  @Published var fusionFixArchive: URL?
  // The Command Line Tools (clang, the macOS SDK, objdump, python3).
  @Published var tools: Check = .none
  @Published var toolsOutdated = false  // too old, and the installer cannot help
  /// The developer directory every tool of the build runs with.
  private var developerDir: String?
  // The build.
  @Published var building = false
  @Published private(set) var cancelling = false
  /// The app is being copied into place: too late to cancel.
  @Published private(set) var installing = false
  @Published var step = ""
  @Published var progress: Double = 0  // 0...1; negative: a step without a count
  @Published var built: URL?
  /// What the work folder keeps for the next build, and its removal.
  @Published private(set) var cacheBytes: Int64 = 0
  @Published private(set) var clearing = false
  @Published var failure: String? {
    didSet { if failure == nil { existingRadioMod = nil } }
  }
  // The Radio Restoration folder that stopped the build, to show in Finder.
  @Published private(set) var existingRadioMod: URL?
  @Published var log: [String] = []

  // BUILDER_WORK, BUILDER_DEST: another work folder and destination (tests).
  nonisolated static let cacheFolder: URL = ProcessInfo.processInfo.environment["BUILDER_WORK"].map { URL(fileURLWithPath: $0) }
    ?? FileManager.default.urls(for: .cachesDirectory, in: .userDomainMask)[0]
      .appendingPathComponent("Liberty Pro Max Builder")
  nonisolated static let destination: String = ProcessInfo.processInfo.environment["BUILDER_DEST"] ?? "/Applications"
  // BUILDER_STEAM: another Steam folder to look for the game in (tests).
  nonisolated static let steamRoot: URL = ProcessInfo.processInfo.environment["BUILDER_STEAM"]
    .map { URL(fileURLWithPath: $0, isDirectory: true) } ?? SteamLibrary.defaultRoot
  private var toolsTimer: Timer?
  private var toolsSince: Date?
  private var buildTask: Task<Void, Never>?

  var canBuild: Bool {
    if building || clearing || (needsPatch && (patch == nil || GameInput.extractor == nil))
      || (restoreRadio && radioInput == nil) {
      return false
    }
    if case .ok = game, case .ok = tools { return true }
    return false
  }

  init(loadSavedGame: Bool = true,
       remember: @escaping (String) -> Void = { UserDefaults.standard.set($0, forKey: "GameFolder") }) {
    self.remember = remember
    if loadSavedGame {
      let saved = UserDefaults.standard.string(forKey: "GameFolder").map { URL(fileURLWithPath: $0) }
      Task { await self.startGame(saved: saved) }
    }
    if loadSavedGame { Task { await checkTools() } }
    if loadSavedGame { Task { await refreshCacheSize() } }
    // Tools updated or installed outside the Builder are seen on return to it.
    if loadSavedGame {
      NotificationCenter.default.addObserver(forName: NSApplication.didBecomeActiveNotification, object: nil,
                                             queue: .main) { [weak self] _ in
        MainActor.assumeIsolated {
          guard let self, !self.building, self.toolsTimer == nil, self.tools != .none else { return }
          Task { await self.checkTools() }
        }
      }
    }
    // Quitting stops the compilers too.
    NotificationCenter.default.addObserver(forName: NSApplication.willTerminateNotification, object: nil,
                                           queue: .main) { [weak self] _ in
      MainActor.assumeIsolated { self?.buildTask?.cancel() }
    }
  }

  private var echo = false

  /// The build without the window: checks, builds, prints the log.
  static func headless(game: URL, patch: URL?, radio: URL?, options: RadioOptions,
                       fusionFix: URL? = nil) async -> Int32 {
    let e = Engine(loadSavedGame: false)
    e.echo = true
    e.fusionFixArchive = fusionFix
    await e.setGame(game)
    if let patch { e.setPatch(patch) }
    if let radio {
      e.restoreRadio = true
      e.radioOptions = options
      e.setRadio(radio)
    }
    await e.checkTools()
    guard e.canBuild else {
      if e.needsPatch && e.patch == nil { print("Supply --patch PATCH_8_INSTALLER.") }
      if e.needsPatch && GameInput.extractor == nil { print(GameInput.missingExtractorMessage) }
      if case .bad(let message) = e.radioCheck { print(message) }
      print("not ready: game \(e.game), tools \(e.tools)")
      return 2
    }
    var last = ""
    e.build()
    while e.building {
      if e.step != last { last = e.step; print("step: \(last)") }
      try? await Task.sleep(nanoseconds: 2_000_000_000)
    }
    if let f = e.failure { print("FAILED: \(f)"); return 1 }
    print("installed: \(e.built?.path ?? "?")")
    return 0
  }

  func say(_ line: String) {
    if echo { print(line) }
    log.append(line)
    if log.count > 400 { log.removeFirst(log.count - 400) }
  }

  // MARK: The game

  /// The folder the player chose before, used even when it is gone (Steam's
  /// folders are not searched then); else GTA IV found in Steam's folders.
  func startGame(saved: URL?, steamRoot: URL = Engine.steamRoot) async {
    if let saved {
      await setGame(saved)
      return
    }
    await findGame { GamePick.pick(SteamLibrary.candidates(root: steamRoot), inspect: GamePick.verdict) }
  }

  /// Runs `search` off the main thread; a folder dropped or chosen meanwhile wins.
  func findGame(_ search: @escaping @Sendable () -> GamePick) async {
    guard !building else { return }
    let current = UUID()
    selection = current
    clearGame()
    game = .busy("Looking for GTA IV in Steam…")
    let pick = await Task.detached(operation: search).value
    guard selection == current, !building else { return }
    switch pick {
    case .found(let candidate, let input):
      use(input, card: GamePick.foundText(candidate, version: Self.version(input), folder: input.folder))
    case .episodesApart(_, let folder, let episodes):
      game = .bad(GamePick.episodesApartText(folder: folder, episodes: episodes))
      foundGame = folder
      foundEpisodes = episodes
    case .missingEpisodes(let candidate, let missing):
      game = .bad(GamePick.missingEpisodesText(candidate, missing))
      foundGame = missing.folder
    case .none:
      game = .none
    }
  }

  /// A dropped or chosen folder, or GTAIV.exe itself: the player's choice,
  /// remembered for the next start.
  func setGame(_ url: URL) async {
    guard !building else { return }
    let current = UUID()
    selection = current
    clearGame()
    game = .busy("Checking GTA IV…")
    let result = await Task.detached { Result { try GameInput.inspect(url) } }.value
    guard selection == current else { return }
    switch result {
    case .success(let input):
      use(input, card: "\(Self.version(input)) at \(input.folder.path)")
      if !echo { remember(input.folder.path) }
    case .failure(let error):
      game = .bad(error.localizedDescription)
    }
  }

  private func clearGame() {
    gameInput = nil
    needsPatch = false
    failure = nil
    foundGame = nil
    foundEpisodes = nil
  }

  private func use(_ input: GameInput, card: String) {
    gameInput = input
    needsPatch = input.needsPatch
    game = .ok(card)
  }

  private static func version(_ input: GameInput) -> String {
    input.needsPatch ? "Complete Edition" : "GTAIV.exe 1.0.8.0"
  }

  func setPatch(_ url: URL) {
    guard !building else { return }
    patch = url
    failure = nil
  }

  func setRadio(_ url: URL) {
    guard !building else { return }
    failure = nil
    do {
      radioInput = try RadioInput(url)
      radioCheck = .none
    } catch {
      radioInput = nil
      radioCheck = .bad(error.localizedDescription)
    }
  }

  // MARK: The developer tools

  func checkTools() async {
    // The recipe's sources need at least this compiler.
    let want = (try? Recipe.load().clang) ?? 0
    // Nothing that could open Apple's installer on its own until the tools
    // are there: xcrun would, xcode-select -p does not.
    let selected = await Run.line("/usr/bin/xcode-select", ["-p"])
    let choice = await ToolsAdvice.choose(selected: selected, want: want,
                                          exists: { FileManager.default.fileExists(atPath: $0) }) { dir in
      let env = ["DEVELOPER_DIR": dir]
      guard await Run.line("/usr/bin/xcrun", ["--find", "clang++"], env: env) != nil else { return nil }
      return ToolsAdvice.clangMajor(await Run.line("/usr/bin/xcrun", ["clang++", "--version"], env: env) ?? "")
    }
    var sdk: String?
    if case .use(let dir, _) = choice {
      sdk = await Run.line("/usr/bin/xcrun", ["--show-sdk-path"], env: ["DEVELOPER_DIR": dir])
    }
    let installing = tools.isBusy && toolsSince.map { Date().timeIntervalSince($0) < 1800 } ?? false
    guard let state = ToolsAdvice.state(choice, sdk: sdk, selected: selected, installing: installing) else { return }
    stopWaitingForTools()
    developerDir = state.developerDir
    toolsOutdated = state.toolsOutdated
    tools = state.card
  }

  private func stopWaitingForTools() {
    toolsTimer?.invalidate()
    toolsTimer = nil
    toolsSince = nil
  }

  /// Opens Apple's installer of the Command Line Tools and waits for it
  /// (the button stays, in case its window was closed).
  func installTools() {
    tools = .busy("Installing Apple's Command Line Tools: follow the window that opened…")
    toolsSince = Date()
    Task { _ = await Run.run("/usr/bin/xcode-select", ["--install"]) }
    toolsTimer?.invalidate()
    toolsTimer = Timer.scheduledTimer(withTimeInterval: 5, repeats: true) { [weak self] _ in
      Task { @MainActor in await self?.checkTools() }
    }
  }

  // MARK: The build

  func build() {
    guard canBuild, let input = gameInput else { return }
    let installer = patch
    let fusionFix = fusionFixArchive
    let request = restoreRadio ? radioInput.map { RadioRequest(input: $0, options: radioOptions) } : nil
    building = true
    failure = nil
    built = nil
    radioInstalled = false
    log.removeAll()
    buildTask = Task {
      do {
        let app = try await runBuild(input: input, patch: installer, radio: request, fusionFix: fusionFix)
        built = app
        step = "Done"
        progress = 1
      } catch {
        // A step whose process was stopped fails in its own words.
        if Task.isCancelled {
          step = "Cancelled"
          say("== build cancelled")
        } else {
          stopped(by: error)
        }
      }
      cancelling = false
      installing = false
      building = false
      await refreshCacheSize()
    }
  }

  private func refreshCacheSize() async {
    cacheBytes = await Task.detached { BuildCache(root: Engine.cacheFolder).bytes() }.value
  }

  /// Not during a build, and no build starts until it is done.
  func clearCache() {
    guard !building, !clearing else { return }
    clearing = true
    failure = nil
    Task {
      do {
        try await Task.detached { try BuildCache(root: Engine.cacheFolder).clear() }.value
      } catch {
        failure = "Could not clear the cache. " + error.localizedDescription
      }
      await refreshCacheSize()
      clearing = false
    }
  }

  /// Stops the build and the tools it runs.
  func cancelBuild() {
    guard building, !cancelling, !installing else { return }
    cancelling = true
    step = "Cancelling…"
    progress = -1
    buildTask?.cancel()
  }

  /// A build that did not finish: its message, and the folder in its way.
  func stopped(by error: Error) {
    failure = error.localizedDescription
    existingRadioMod = (error as? ExistingRadioMod)?.folder
    step = "Stopped"
  }

  func again() { built = nil }

  private func runBuild(input: GameInput, patch: URL?, radio: RadioRequest?, fusionFix: URL?) async throws -> URL {
    let cache = BuildCache(root: Engine.cacheFolder)
    let work = cache.work
    let gen = work.appendingPathComponent("generated")
    // Until the build ends: no other Builder writes or clears the work folder.
    let held = try cache.lock()
    defer { withExtendedLifetime(held) {} }
    try cache.removeLeftovers()
    try FileManager.default.createDirectory(at: work, withIntermediateDirectories: true)

    // Room: the translated code, its objects and the app take about 3 GB;
    // what is cached has its room already, but the app is copied anew.
    let gbNeeded: Int64 = radio == nil ? 4 : 7
    let cached = await Task.detached { cache.bytes() }.value
    if let free = try? work.resourceValues(forKeys: [.volumeAvailableCapacityForImportantUsageKey])
      .volumeAvailableCapacityForImportantUsage,
      free + cached < gbNeeded * 1_000_000_000 || free < 1_000_000_000 {
      throw Failure("The build needs about \(gbNeeded) GB. \(free / 1_000_000_000) GB is free.")
    }
    // One developer directory for the SDK lookup, the compiler, the linker,
    // objdump and python3 (an SDKROOT set outside the Builder is left alone).
    // Not run when it has gone since the check: xcrun would open Apple's installer.
    guard let developerDir, FileManager.default.fileExists(atPath: developerDir) else {
      throw Failure("Apple's Command Line Tools are not ready.")
    }
    let toolchain = ["DEVELOPER_DIR": developerDir]
    guard let sdk = await Run.line("/usr/bin/xcrun", ["--show-sdk-path"], env: toolchain),
          let objdump = await Run.line("/usr/bin/xcrun", ["--find", "objdump"], env: toolchain) else {
      throw Failure("Apple's Command Line Tools are not ready.")
    }
    // What the cache is keyed by. Not the SDK's name: an update of the tools
    // keeps MacOSX.sdk.
    let clang = await Run.line("/usr/bin/xcrun", ["clang++", "--version"], env: toolchain)
    let sdkBuild = await Run.line("/usr/bin/xcrun", ["--show-sdk-build-version"], env: toolchain)
    try Task.checkCancellation()
    guard let clang, let sdkBuild else { throw Failure("Apple's Command Line Tools are not ready.") }
    let sdkPath = URL(fileURLWithPath: sdk).resolvingSymlinksInPath().path
    let keys = try await Task.detached {
      try BuildCache.keys(kit: Kit.root, exeSHA256: Kit.exeSHA256, toolchain: clang, sdk: [sdkPath, sdkBuild])
    }.value

    let fm = FileManager.default
    let staging = work.appendingPathComponent(UUID().uuidString, isDirectory: true)
    if input.needsPatch || fusionFix != nil {
      try fm.createDirectory(at: staging, withIntermediateDirectories: false,
                             attributes: [.posixPermissions: 0o700])
    }
    defer { try? fm.removeItem(at: staging) }
    let fusionData: URL?
    if let fusionFix {
      step = "Checking FusionFix archive"
      progress = -1
      fusionData = try await FusionFixArchive.extract(fusionFix, in: staging)
      say("== verified local FusionFix \(FusionFixArchive.version) archive")
    } else {
      fusionData = nil
    }
    if input.needsPatch {
      step = "Extracting GTAIV.exe from Patch 8"
      progress = -1
    }
    let executable = try await input.executable(patch: patch, staging: staging)
    try Task.checkCancellation()
    let game = input.folder
    let restored = try await prepareRadio(radio)
    defer { restored?.discard() }
    try Task.checkCancellation()

    // 1. The game's code, translated from its x86 to C++.
    let recipe = try Recipe.load()
    func expanded(_ path: String) -> URL { URL(fileURLWithPath: path.expanded(work: work.path, sdk: sdk)) }
    let lifted = recipe.compile.filter { $0.src.hasPrefix("@WORK@/generated/") }.map { expanded($0.src) }
    if cache.isCurrent(.lift, keys[.lift]!, outputs: lifted) {
      say("== using the cached translation of the game's code")
    } else {
      try cache.discard(from: .lift)
      try fm.createDirectory(at: gen, withIntermediateDirectories: true)
      step = "Translating the game's code"
      progress = -1
      say("== translating GTAIV.exe")
      let lift = await Run.run(Kit.path("bin/recomp_lift"),
                               ["--exe", executable.path, "--symbols", Kit.path("symbols/gtaiv"),
                                "--manifest", Kit.path("manifest/gtaiv.manifest"), "--out", gen.path],
                               cwd: game.path)
      lift.output.split(separator: "\n").suffix(20).forEach { say(String($0)) }
      try Task.checkCancellation()
      guard lift.ok else { throw Failure("Translating the game's code failed:\n" + lift.output.suffix(2000)) }
      try cache.record(.lift, keys[.lift]!)
    }

    // 2. Its hottest functions, as plain C++.
    let natives = try String(contentsOfFile: Kit.path("manifest/native.list"), encoding: .utf8)
      .split(separator: "\n").map { $0.split(separator: " ").map(String.init) }.filter { $0.count >= 3 }
    let included = natives.map { gen.appendingPathComponent("native/\($0[0]).inc") }
    if cache.isCurrent(.native, keys[.native]!, outputs: included) {
      say("== using \(natives.count) cached hot functions")
    } else {
      try cache.discard(from: .native)
      try fm.createDirectory(at: gen.appendingPathComponent("native"), withIntermediateDirectories: true)
      say("== \(natives.count) hot functions")
      let exe = executable.path
      try await parallel(natives, label: "Translating the hottest functions") { n in
        let end = String(format: "%08X", (UInt32(n[1], radix: 16) ?? 0) + 1)
        let r = await Run.run("/usr/bin/python3", [Kit.path("tools/x86n.py"), n[0], end, n[2]],
                              env: toolchain.merging(["GTAIV_EXE": exe, "OBJDUMP": objdump]) { $1 },
                              stdoutFile: gen.appendingPathComponent("native/\(n[0]).inc").path)
        return r.ok ? nil : "\(n[2]): \(r.output.suffix(800))"
      }
      try cache.record(.native, keys[.native]!)
    }

    // A compile or a link that fails takes the translation with it (a cancel
    // does not).
    var linked = false
    defer { if !linked { cache.discardAfterFailure() } }

    // 3. Compiled with the Mac's own compiler. The compiler puts an object in
    // place only when it is whole, so those of a stopped build are kept.
    if !cache.isCurrent(.compile, keys[.compile]!) {
      try cache.discard(from: .compile)
      try cache.record(.compile, keys[.compile]!)
    }
    let pending = recipe.compile.filter { !BuildCache.isPresent(expanded($0.out)) }
    say("== compiling \(pending.count) files (\(recipe.compile.count - pending.count) cached)")
    if !pending.isEmpty {
      try cache.discard(from: .link)
      // Made anew whenever a file needs it: clang refuses one whose headers
      // have moved or changed date, as in a Builder downloaded again.
      var header: String?
      if let pch = recipe.pch, pending.contains(where: { $0.pch == true }) {
        step = "Precompiling the runtime header"
        progress = -1
        say("== precompiling runtime/lifted.h")
        let out = expanded(pch.out)
        try fm.createDirectory(at: out.deletingLastPathComponent(), withIntermediateDirectories: true)
        let r = await Run.run("/usr/bin/xcrun",
                              ["clang++"] + pch.args.map { $0.expanded(work: work.path, sdk: sdk) },
                              env: toolchain)
        try Task.checkCancellation()
        if r.ok {
          header = out.path
        } else {
          say("== compiling without it: " + r.output.suffix(800))
        }
      }
      defer { if let header { try? fm.removeItem(atPath: header) } }
      try await parallel(pending, label: "Compiling") { [header] u in
        let out = u.out.expanded(work: work.path, sdk: sdk)
        try? FileManager.default.createDirectory(atPath: (out as NSString).deletingLastPathComponent,
                                                 withIntermediateDirectories: true)
        var args = u.args.map { $0.expanded(work: work.path, sdk: sdk) }
        if u.pch == true, let header { args = ["-include-pch", header] + args }
        let r = await Run.run("/usr/bin/xcrun", ["clang++"] + args, env: toolchain)
        return r.ok ? nil : "\(u.src):\n\(r.output.suffix(1500))"
      }
    }

    // 4. Linked against the kit's runtime.
    if cache.isCurrent(.link, keys[.link]!, outputs: [work.appendingPathComponent("gtaiv")]) {
      say("== using the cached executable")
    } else {
      try cache.discard(from: .link)
      step = "Linking"
      progress = -1
      say("== linking")
      let link = await Run.run("/usr/bin/xcrun", ["clang++"] + recipe.link.map { $0.expanded(work: work.path, sdk: sdk) },
                               env: toolchain)
      try Task.checkCancellation()
      guard link.ok else { throw Failure("Linking failed:\n" + link.output.suffix(2000)) }
      try cache.record(.link, keys[.link]!)
    }
    linked = true

    // 5. The app: the kit's bundle with this executable, signed for this Mac
    // and without the quarantine a downloaded Builder passes on to its files.
    step = "Putting the app together"
    let staged = work.appendingPathComponent(Kit.appName)
    let iconWork = work.appendingPathComponent("icon", isDirectory: true)
    defer {
      try? fm.removeItem(at: staged)
      try? fm.removeItem(at: iconWork)
    }
    try await Task.detached {
      try Engine.assembleApp(at: staged, template: Kit.root.appendingPathComponent("app/\(Kit.appName)"),
                             binary: work.appendingPathComponent("gtaiv"), fusionData: fusionData,
                             input: input, executable: executable)
    }.value
    // The game's own logo as the app icon, made here from the player's files
    // (so none ships). A failure keeps the default icon and doesn't stop the build.
    let iconNote = await Task.detached {
      do {
        let logo = try await AppIcon.make(game: game, in: iconWork)
        let resources = staged.appendingPathComponent("Contents/Resources", isDirectory: true)
        try FileManager.default.createDirectory(at: resources, withIntermediateDirectories: true)
        let target = resources.appendingPathComponent("AppIcon.icns")
        try? FileManager.default.removeItem(at: target)
        try FileManager.default.copyItem(at: logo, to: target)
        return "== app icon: the game's logo"
      } catch {
        return "== app icon: the default (\(error.localizedDescription))"
      }
    }.value
    try Task.checkCancellation()
    say(iconNote)
    // AppleDouble "._" files (a Builder zip opened with an unzipper other than
    // Archive Utility, or an older release) are unsealed contents to codesign,
    // and extended attributes go too, quarantine with them.
    _ = await Run.run("/usr/bin/find", [staged.path, "-name", "._*", "-delete"])
    _ = await Run.run("/usr/bin/xattr", ["-cr", staged.path])
    let fw = staged.appendingPathComponent("Contents/Frameworks")
    for d in (try? FileManager.default.contentsOfDirectory(atPath: fw.path)) ?? [] where d.hasSuffix(".dylib") {
      _ = await Run.run("/usr/bin/codesign", ["--force", "--sign", "-", fw.appendingPathComponent(d).path])
    }
    let sign = await Run.run("/usr/bin/codesign", ["--force", "--sign", "-", staged.path])
    // Before the result: a cancelled codesign has not failed, and a cancelled
    // build installs nothing.
    try Task.checkCancellation()
    guard sign.ok else { throw Failure("Signing the app failed:\n" + sign.output) }

    // 6. Into Applications (the user's own when the shared one is closed). The
    // work folder keeps about 3 GB for the next build.
    installing = true
    let dest = try await Task.detached { () -> URL in
      let fm = FileManager.default
      var dest = URL(fileURLWithPath: Engine.destination).appendingPathComponent(Kit.appName)
      if !fm.isWritableFile(atPath: Engine.destination) {
        let mine = fm.homeDirectoryForCurrentUser.appendingPathComponent("Applications")
        try fm.createDirectory(at: mine, withIntermediateDirectories: true)
        dest = mine.appendingPathComponent(Kit.appName)
      }
      if fm.fileExists(atPath: dest.path) { try fm.removeItem(at: dest) }
      try fm.copyItem(at: staged, to: dest)
      return dest
    }.value
    say("== installed: \(dest.path)")

    // The game folder, so the launcher does not ask for it.
    CFPreferencesSetAppValue("GameFolder" as CFString, game.path as CFString, Kit.gameDomain)
    if let restored, let radio {
      do {
        let destination = try restored.install()
        let own = radio.options.split ? kCFBooleanTrue : kCFBooleanFalse
        CFPreferencesSetAppValue("EpisodeRadioOwn" as CFString, own, Kit.gameDomain)
        radioInstalled = true
        say("== radio restored: \(destination.path)")
      } catch {
        failure = "The game was installed. Radio Restoration failed. " + error.localizedDescription
      }
    }
    CFPreferencesAppSynchronize(Kit.gameDomain)
    return dest
  }

  /// The app at `staged`, made anew: the kit's bundle with the linked game,
  /// the FusionFix data when given and, for a Complete Edition folder, the
  /// executable the game was translated from.
  nonisolated static func assembleApp(at staged: URL, template: URL, binary: URL, fusionData: URL?,
                                      input: GameInput, executable: URL) throws {
    let fm = FileManager.default
    try? fm.removeItem(at: staged)
    try fm.copyItem(at: template, to: staged)
    let exe = staged.appendingPathComponent("Contents/MacOS/gtaiv")
    try? fm.removeItem(at: exe)
    try fm.copyItem(at: binary, to: exe)
    if let fusionData {
      let resources = staged.appendingPathComponent("Contents/Resources", isDirectory: true)
      try fm.createDirectory(at: resources, withIntermediateDirectories: true)
      try fm.moveItem(at: fusionData, to: resources.appendingPathComponent("fusionfix", isDirectory: true))
    }
    try input.bundleExecutable(executable, into: staged)
  }

  private func prepareRadio(_ radio: RadioRequest?) async throws -> PreparedRadio? {
    guard let radio else { return nil }
    step = "Preparing Radio Restoration"
    progress = -1
    say("== verifying Radio Restoration files")
    return try await PreparedRadio.prepare(
      radio, in: PreparedRadio.modsFolder, catalog: Kit.root.appendingPathComponent("radio/Catalog.json"))
  }

  /// Runs `body` over `items`, as many at once as the Mac has cores; a
  /// non-nil result is a failure, which stops the rest (their processes too).
  private func parallel<T: Sendable>(_ items: [T], label: String,
                                     _ body: @escaping @Sendable (T) async -> String?) async throws {
    let width = max(2, ProcessInfo.processInfo.activeProcessorCount)
    var done = 0
    var failed: String?
    step = label
    progress = 0
    await withTaskGroup(of: String?.self) { group in
      var next = 0
      func add() {
        guard next < items.count else { return }
        let item = items[next]
        next += 1
        group.addTask { await body(item) }
      }
      for _ in 0..<min(width, items.count) { add() }
      for await result in group {
        done += 1
        if !Task.isCancelled {
          progress = Double(done) / Double(max(items.count, 1))
          step = "\(label) (\(done) of \(items.count))"
        }
        if let result, failed == nil {
          failed = result
          group.cancelAll()
        }
        if failed == nil, !Task.isCancelled { add() }
      }
    }
    try Task.checkCancellation()
    if let failed { throw Failure("\(label) failed:\n\(failed)") }
  }
}
