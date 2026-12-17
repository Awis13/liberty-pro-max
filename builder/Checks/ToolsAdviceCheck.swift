// Verify which developer tools the Builder uses and what a player with an
// outdated compiler is told to do, with made-up developer directories.

import Foundation

@main
struct ToolsAdviceCheck {
  static func main() async throws {
    try checkDeveloperDirs()
    try checkCompilerVersions()
    try await checkSelection()
    try await checkAdvice()
    try checkState()
    try checkXcodeText()
    try checkReadyText()
    try checkRequiredCompilerHasAnXcode()
    print("PASS: new enough developer tools are chosen and outdated ones get their own advice")
  }

  private static let xcode = "/Applications/Xcode.app/Contents/Developer"
  private static let tools = ToolsAdvice.commandLineTools
  private static let xcodeDirs = [
    xcode,
    "/Applications/Xcode-16.1.app/Contents/Developer",
    "/Users/player/Old Tools/Xcode_beta.APP/Contents/Developer",
  ]
  // The last ones have ".app" in a folder's name, but no app bundle.
  private static let otherDirs = [
    tools,
    "/Volumes/tools.apps/CommandLineTools",
    "/opt/Xcode.app.old/Contents/Developer",
    "/opt/.app/Developer",
  ]

  private static func checkDeveloperDirs() throws {
    for dir in xcodeDirs {
      try require(ToolsAdvice.isXcode(developerDir: dir), "An app bundle is Xcode: \(dir)")
    }
    for dir in otherDirs + ["Xcode.app/Contents/Developer", ""] {
      try require(!ToolsAdvice.isXcode(developerDir: dir), "No app bundle at an absolute path, so not Xcode: \(dir)")
    }
    // A link is what it leads to.
    let fm = FileManager.default
    let root = fm.temporaryDirectory.appendingPathComponent(UUID().uuidString)
    defer { try? fm.removeItem(at: root) }
    let inApp = root.appendingPathComponent("Xcode.app/Contents/Developer")
    let plain = root.appendingPathComponent("plain/Developer")
    try fm.createDirectory(at: inApp, withIntermediateDirectories: true)
    try fm.createDirectory(at: plain, withIntermediateDirectories: true)
    let toApp = root.appendingPathComponent("selected")
    let toPlain = root.appendingPathComponent("Link.app")
    try fm.createSymbolicLink(at: toApp, withDestinationURL: inApp)
    try fm.createSymbolicLink(at: toPlain, withDestinationURL: plain)
    try require(ToolsAdvice.isXcode(developerDir: toApp.path), "A link into an app bundle is Xcode")
    try require(!ToolsAdvice.isXcode(developerDir: toPlain.path), "A link to a plain folder is not Xcode")
  }

  private static func checkCompilerVersions() throws {
    try require(ToolsAdvice.clangMajor("Apple clang version 16.0.0 (clang-1600.0.26.4)") == 16,
                "Apple's clang version is read")
    let printed = "Apple clang version 21.0.0 (clang-2100.3.34.2)\nTarget: arm64-apple-darwin25.6.0"
    try require(ToolsAdvice.clangMajor(printed) == 21, "The version is read from all that clang++ prints")
    try require(ToolsAdvice.clangMajor("Ubuntu version 24 clang version 18.1.3 (1ubuntu1)") == 18,
                "The version read is clang's")
    try require(ToolsAdvice.clangMajor("clang: error: no input files") == 0, "No version is 0")
  }

  /// Developer directories that exist, with their clang (nil: no compiler).
  private final class Mac {
    let dirs: [String: Int?]
    private(set) var existenceAsked: [String] = []
    private(set) var compilerAsked: [String] = []
    init(_ dirs: [String: Int?]) { self.dirs = dirs }

    func choose(selected: String?, want: Int = 17) async throws -> ToolsAdvice.Choice {
      existenceAsked = []
      compilerAsked = []
      let choice = await ToolsAdvice.choose(selected: selected, want: want, exists: { dir in
        self.existenceAsked.append(dir)
        return self.dirs[dir] != nil
      }, clang: { dir in
        self.compilerAsked.append(dir)
        return self.dirs[dir] ?? nil
      })
      for dir in compilerAsked {
        guard dirs[dir] != nil else { throw Failure("A tool was run in a folder that is not there: \(dir)") }
      }
      return choice
    }

    func expect(selected: String?, want: Int = 17, _ expected: ToolsAdvice.Choice, _ message: String) async throws {
      guard try await choose(selected: selected, want: want) == expected else { throw Failure(message) }
    }
  }

  private static let oldTools = ToolsAdvice.Choice.outdated(
    ToolsAdvice.outdatedCommandLineTools(have: 16, want: 17), offerInstall: false)
  private static let custom = "/opt/toolchains/developer"

  private static func checkSelection() async throws {
    var mac = Mac([xcode: 17, tools: 21])
    try await mac.expect(selected: xcode, .use(xcode, passedOld: false), "A new enough Xcode is used")
    try require(mac.compilerAsked == [xcode],
                "The Command Line Tools are not consulted when the selected Xcode will do")

    mac = Mac([xcode: 16, tools: 17])
    try await mac.expect(selected: xcode, .use(tools, passedOld: true),
                         "New enough Command Line Tools are used when the selected Xcode is too old")

    mac = Mac([tools: 17])
    try await mac.expect(selected: tools, .use(tools, passedOld: false),
                         "Selected, new enough Command Line Tools are used")
    try require(mac.compilerAsked == [tools], "The same folder is consulted once")

    // The selection is gone or was never made.
    try await mac.expect(selected: xcode, .use(tools, passedOld: false),
                         "The Command Line Tools are used when the selected Xcode is not there")
    try await mac.expect(selected: nil, .use(tools, passedOld: false),
                         "The Command Line Tools are used without a selection")

    // A compiler whose version cannot be read is accepted, and so is any without a recipe.
    mac = Mac([xcode: 0, tools: 21])
    try await mac.expect(selected: xcode, .use(xcode, passedOld: false), "An unknown version is used")
    mac = Mac([xcode: 16, tools: 0])
    try await mac.expect(selected: xcode, .use(tools, passedOld: true),
                         "Command Line Tools of an unknown version are used when the selected Xcode is too old")

    // A selection without a compiler is not one that was too old.
    mac = Mac([xcode: nil, tools: 17])
    try await mac.expect(selected: xcode, .use(tools, passedOld: false),
                         "The Command Line Tools are used when the selected Xcode has no compiler")

    // The Command Line Tools are told from the selection by name: a selected
    // link to them that has no compiler leaves their own folder to be tried.
    let fm = FileManager.default
    let root = fm.temporaryDirectory.appendingPathComponent(UUID().uuidString)
    defer { try? fm.removeItem(at: root) }
    try fm.createDirectory(at: root, withIntermediateDirectories: false)
    let link = root.appendingPathComponent("selected").path
    try fm.createSymbolicLink(atPath: link, withDestinationPath: tools)
    mac = Mac([link: nil, tools: 17])
    try await mac.expect(selected: link, .use(tools, passedOld: false),
                         "The Command Line Tools' own folder is tried after a selected link to it")
    try require(mac.compilerAsked == [link, tools], "Both names are consulted")
    mac = Mac([tools + "/": 17])
    try await mac.expect(selected: tools + "/", .use(tools + "/", passedOld: false),
                         "A trailing slash is the same folder")
    mac = Mac([tools + "/": 16, tools: 17])
    try await mac.expect(selected: tools + "/", oldTools, "A trailing slash is the same folder, also when too old")
    try require(mac.compilerAsked == [tools + "/"], "The same folder is consulted once, whatever its spelling")
    mac = Mac([xcode: 12])
    try await mac.expect(selected: xcode, want: 0, .use(xcode, passedOld: false), "No minimum, no refusal")
  }

  private static func checkAdvice() async throws {
    var mac = Mac([xcode: 15])
    guard case .outdated(let text, let offerInstall) = try await mac.choose(selected: xcode) else {
      throw Failure("An old Xcode alone is refused.")
    }
    try require(mac.compilerAsked == [xcode] && mac.existenceAsked.contains(tools),
                "Absent Command Line Tools are looked for and not run")
    try require(offerInstall, "Installing the Command Line Tools is offered when they are absent")
    try require(text == ToolsAdvice.outdatedXcode(have: 15, want: 17), "The Xcode advice, with Xcode's clang")

    mac = Mac([xcode: 15, tools: 16])
    try await mac.expect(selected: xcode, oldTools,
                         "Old Command Line Tools next to an old Xcode: their advice, their clang, no installer")

    mac = Mac([tools: 16])
    try await mac.expect(selected: tools, oldTools,
                         "Old selected Command Line Tools: their advice and no installer")
    try require(mac.compilerAsked == [tools], "The same folder is consulted once when it is too old")

    // A selection that is neither Xcode nor the Command Line Tools.
    mac = Mac([custom: 16])
    try await mac.expect(selected: custom,
                         .outdated(ToolsAdvice.outdatedOther(have: 16, want: 17), offerInstall: true),
                         "Other old tools alone: advice to install the Command Line Tools, and the installer")
    mac = Mac([custom: 15, tools: 16])
    try await mac.expect(selected: custom, oldTools, "Other old tools next to old Command Line Tools: their advice")
    mac = Mac([custom: 16, tools: 17])
    try await mac.expect(selected: custom, .use(tools, passedOld: true),
                         "New enough Command Line Tools are used when other selected tools are too old")

    // Folders without a compiler: the installer has not finished, or nothing is installed.
    mac = Mac([xcode: 15, tools: nil])
    try await mac.expect(selected: xcode,
                         .outdated(ToolsAdvice.outdatedXcode(have: 15, want: 17), offerInstall: true),
                         "The Xcode advice and the installer while the Command Line Tools have no compiler")
    mac = Mac([tools: nil])
    try await mac.expect(selected: tools, .missing, "No compiler: the tools are missing")
    try require(mac.compilerAsked == [tools], "The same folder is consulted once when it has no compiler")
    mac = Mac([:])
    try await mac.expect(selected: nil, .missing, "Nothing installed: the tools are missing")
    try await mac.expect(selected: xcode, .missing, "A selection that is gone: the tools are missing")
    try require(mac.compilerAsked.isEmpty, "Nothing is run when nothing is there")
  }

  /// What a check leaves on the engine: the build's developer directory,
  /// the Install button (shown unless `toolsOutdated`) and the card.
  private static func checkState() throws {
    let sdk = "/Library/Developer/CommandLineTools/SDKs/MacOSX.sdk"
    let needed = "Apple's Command Line Tools are needed"
    func isBad(_ card: Check, _ text: String) -> Bool {
      if case .bad(let message) = card { return message.contains(text) }
      return false
    }
    for installing in [false, true] {
      guard let used = ToolsAdvice.state(.use(tools, passedOld: true), sdk: sdk, selected: xcode,
                                         installing: installing) else {
        throw Failure("Usable tools end the wait for the installer.")
      }
      try require(used.developerDir == tools, "The build gets the chosen developer directory")
      try require(!used.toolsOutdated, "Usable tools are not outdated")
      try require(used.card == .ok(ToolsAdvice.ready(sdk: sdk, selected: xcode, passedOld: true)),
                  "The card says the tools are ready and which were passed over")
    }

    guard let noSDK = ToolsAdvice.state(.use(tools, passedOld: false), sdk: nil, selected: tools,
                                        installing: false) else {
      throw Failure("Tools without an SDK are refused.")
    }
    try require(noSDK.developerDir == nil, "No developer directory for the build without an SDK")
    try require(isBad(noSDK.card, needed) && !noSDK.toolsOutdated, "Without an SDK the tools are needed, with Install")

    let xcodeText = ToolsAdvice.outdatedXcode(have: 15, want: 17)
    try require(ToolsAdvice.state(.outdated(xcodeText, offerInstall: true), sdk: nil, selected: xcode,
                                  installing: false)
                  == ToolsAdvice.State(developerDir: nil, toolsOutdated: false, card: .bad(xcodeText)),
                "An old Xcode without the Command Line Tools: its advice, with Install")
    let toolsText = ToolsAdvice.outdatedCommandLineTools(have: 16, want: 17)
    let old = ToolsAdvice.State(developerDir: nil, toolsOutdated: true, card: .bad(toolsText))
    for installing in [false, true] {
      try require(ToolsAdvice.state(.outdated(toolsText, offerInstall: false), sdk: nil, selected: tools,
                                    installing: installing) == old,
                  "Old Command Line Tools: their advice, no Install, and no more waiting for the installer")
    }
    guard let missing = ToolsAdvice.state(.missing, sdk: nil, selected: nil, installing: false) else {
      throw Failure("Missing tools are reported when no installer is at work.")
    }
    try require(missing.developerDir == nil && !missing.toolsOutdated && isBad(missing.card, needed),
                "Missing tools are needed, with Install")

    // The installer is at work and can still help: nothing changes.
    try require(ToolsAdvice.state(.missing, sdk: nil, selected: nil, installing: true) == nil,
                "Missing tools wait for the installer")
    try require(ToolsAdvice.state(.outdated(xcodeText, offerInstall: true), sdk: nil, selected: xcode,
                                  installing: true) == nil,
                "An old Xcode waits for the installer of the Command Line Tools")
    try require(ToolsAdvice.state(.use(tools, passedOld: false), sdk: nil, selected: tools, installing: true) == nil,
                "Tools without an SDK yet wait for the installer")
  }

  private static func checkXcodeText() throws {
    let text = ToolsAdvice.outdatedXcode(have: 15, want: 17)
    try require(text.contains("This Xcode"), "Xcode is the product named")
    try require(text.contains("clang 15; 17 or newer"), "The compiler it has and the one needed, in that order")
    try require(text.contains("Update Xcode to 16.3"), "The Xcode to update to is named")
    try require(text.contains("install Apple's Command Line Tools"),
                "Installing the Command Line Tools is the other way")
    try require(!text.contains("Software Update"), "Xcode is not updated by Software Update")
    try require(!text.contains("sudo") && !text.contains("xcode-select"), "No Terminal command is asked for")
    try require(!text.contains("These Command Line Tools"), "Xcode is not called Command Line Tools")

    // A compiler with no Xcode listed: no Xcode version is made up.
    let unlisted = (ToolsAdvice.firstXcode.keys.max() ?? 0) + 1
    let other = ToolsAdvice.outdatedXcode(have: unlisted - 1, want: unlisted)
    try require(other.contains("This Xcode") && other.contains("clang \(unlisted)"),
                "An unlisted compiler is named by its clang")
    try require(other.range(of: #"Xcode to \d"#, options: .regularExpression) == nil,
                "No Xcode version for an unlisted compiler")
    try require(!other.contains("Software Update"), "Xcode is not updated by Software Update")

    let tools = ToolsAdvice.outdatedCommandLineTools(have: 16, want: 17)
    try require(tools.contains("Command Line Tools"), "The Command Line Tools are the product named")
    try require(tools.contains("clang 16; 17 or newer"), "The compiler they have and the one needed, in that order")
    try require(tools.contains("Software Update"), "The Command Line Tools come from Software Update")
    try require(!tools.contains("Xcode"), "Xcode is not mentioned without Xcode")

    let custom = ToolsAdvice.outdatedOther(have: 16, want: 17)
    try require(custom.contains("These developer tools"), "Other tools are not given a product's name")
    try require(custom.contains("clang 16; 17 or newer"), "The compiler they have and the one needed, in that order")
    try require(custom.contains("Install Apple's Command Line Tools"), "Installing the Command Line Tools is the way")
    try require(!custom.contains("Software Update") && !custom.contains("Xcode"),
                "Neither Software Update nor Xcode for custom tools")
  }

  private static func checkReadyText() throws {
    let sdk = "/Library/Developer/CommandLineTools/SDKs/MacOSX.sdk"
    let plain = ToolsAdvice.ready(sdk: sdk, selected: tools, passedOld: false)
    try require(plain.contains("MacOSX.sdk") && !plain.contains("not used"), "Nothing is passed over, nothing is said")
    try require(ToolsAdvice.ready(sdk: sdk, selected: xcode, passedOld: false) == plain,
                "A selected Xcode that is used is not reported as passed over")
    let passed = ToolsAdvice.ready(sdk: sdk, selected: xcode, passedOld: true)
    try require(passed.hasPrefix(plain) && passed.contains("Xcode") && passed.contains("not used"),
                "A selected Xcode that is too old is reported as not used")
    let passedOther = ToolsAdvice.ready(sdk: sdk, selected: custom, passedOld: true)
    try require(passedOther.hasPrefix(plain) && passedOther.contains("developer tools")
                  && passedOther.contains("not used") && !passedOther.contains("Xcode"),
                "Other selected tools that are too old are reported as not used, and not as Xcode")
  }

  /// The compiler the Builder asks for now has its first Xcode listed.
  private static func checkRequiredCompilerHasAnXcode() throws {
    let script = try String(contentsOfFile: "builder/make_recipe.py", encoding: .utf8)
    guard let line = script.range(of: #"(?m)^MIN_CLANG = \d+$"#, options: .regularExpression),
          let clang = Int(script[line].split(separator: " ").last ?? "") else {
      throw Failure("No MIN_CLANG in builder/make_recipe.py.")
    }
    try require(ToolsAdvice.firstXcode[clang] != nil, "The first Xcode with clang \(clang) is listed")
  }

  private static func require(_ condition: @autoclosure () throws -> Bool, _ message: String) throws {
    guard try condition() else { throw Failure(message) }
  }
}
