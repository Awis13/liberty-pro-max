// Cancelling a tool stops it and what it started; a cancelled task starts none.

import Foundation

@main
struct RunCheck {
  static func main() async throws {
    try await checkRunningTree()
    try await checkCancelledBeforeStart()
    print("PASS: cancellation stops a tool and its children, and starts nothing afterwards")
  }

  private static func require(_ ok: Bool, _ message: String) throws {
    if !ok { throw Failure(message) }
  }

  /// A shell waiting for a child that holds the output pipe, as the clang
  /// driver does for the linker.
  private static func checkRunningTree() async throws {
    let started = Date()
    let task = Task { await Run.run("/bin/sh", ["-c", "sleep 20 & wait"]) }
    try await Task.sleep(nanoseconds: 500_000_000)
    task.cancel()
    let result = await task.value
    try require(!result.ok, "A cancelled tool does not succeed")
    let took = Date().timeIntervalSince(started)
    try require(took < 5, "A cancelled tool and its child stop at once (took \(took) s)")
  }

  private static func checkCancelledBeforeStart() async throws {
    let mark = FileManager.default.temporaryDirectory.appendingPathComponent("run-check-\(UUID().uuidString)")
    let task = Task { () -> RunResult in
      while !Task.isCancelled { await Task.yield() }
      return await Run.run("/usr/bin/touch", [mark.path])
    }
    task.cancel()
    let result = await task.value
    try require(!result.ok, "A cancelled task's tool does not succeed")
    try require(!FileManager.default.fileExists(atPath: mark.path), "A cancelled task starts no tool")
  }
}
