// Running the tools: one process, its output collected (or sent to a
// file), awaited without blocking a thread; cancelling the task stops it
// and the processes it started.

import Foundation

struct RunResult {
  let status: Int32
  let output: String
  var ok: Bool { status == 0 }
}

enum Run {
  /// Runs `exe` with `args`: its stdout and stderr are returned (stdout
  /// first), or stdout goes to `stdoutFile` when given.
  static func run(_ exe: String, _ args: [String], cwd: String? = nil, env: [String: String] = [:],
                  stdoutFile: String? = nil) async -> RunResult {
    if Task.isCancelled { return RunResult(status: -1, output: "") }
    let p = Process()
    p.executableURL = URL(fileURLWithPath: exe)
    p.arguments = args
    if let cwd { p.currentDirectoryURL = URL(fileURLWithPath: cwd) }
    var e = ProcessInfo.processInfo.environment
    e["PYTHONDONTWRITEBYTECODE"] = "1"  // nothing written into the signed bundle
    for (k, v) in env { e[k] = v }
    p.environment = e

    let done = DispatchGroup()
    let err = Drain(done)
    p.standardError = err.pipe
    var out: Drain?
    var file: FileHandle?
    if let stdoutFile {
      guard FileManager.default.createFile(atPath: stdoutFile, contents: nil),
            let handle = FileHandle(forWritingAtPath: stdoutFile) else {
        err.close()
        return RunResult(status: -1, output: "Could not write \(stdoutFile).")
      }
      file = handle
      p.standardOutput = handle
    } else {
      out = Drain(done)
      p.standardOutput = out!.pipe
    }
    done.enter()
    p.terminationHandler = { _ in done.leave() }

    let child = Child(p)
    let status: Int32 = await withTaskCancellationHandler {
      await withCheckedContinuation { cont in
        var started = false
        do {
          started = try child.start()
        } catch {
          err.note("cannot start \(exe): \(error.localizedDescription)")
        }
        if !started {
          p.terminationHandler = nil
          done.leave()
          err.close()
          out?.close()
        }
        let ran = started
        done.notify(queue: .global()) { cont.resume(returning: ran ? p.terminationStatus : -1) }
      }
    } onCancel: {
      child.cancel()
    }
    try? file?.close()
    return RunResult(status: status, output: (out?.text ?? "") + err.text)
  }

  /// The first line a tool prints on stdout, or nil when it fails.
  static func line(_ exe: String, _ args: [String], env: [String: String] = [:]) async -> String? {
    let r = await run(exe, args, env: env)
    guard r.ok else { return nil }
    return r.output.split(separator: "\n").first.map(String.init)
  }
}

/// A process and its cancellation, which may come before, during or after
/// the launch.
private final class Child: @unchecked Sendable {
  private let process: Process
  private let lock = NSLock()
  private var cancelled = false

  init(_ process: Process) { self.process = process }

  /// Launches the process, or returns false when it was cancelled first.
  func start() throws -> Bool {
    lock.lock()
    defer { lock.unlock() }
    if cancelled { return false }
    try process.run()
    return true
  }

  func cancel() {
    lock.lock()
    defer { lock.unlock() }
    cancelled = true
    // Foundation signals the process's own group: what it started stops too
    // (the linker of the clang driver).
    if process.isRunning { process.terminate() }
  }
}

/// One pipe read to its end; the group is left at EOF.
final class Drain: @unchecked Sendable {
  let pipe = Pipe()
  private let lock = NSLock()
  private var data = Data()
  private var closed = false
  private let group: DispatchGroup

  init(_ group: DispatchGroup) {
    self.group = group
    group.enter()
    pipe.fileHandleForReading.readabilityHandler = { [weak self] h in
      let d = h.availableData
      if d.isEmpty { self?.close() } else { self?.append(d) }
    }
  }

  private func append(_ d: Data) {
    lock.lock()
    data.append(d)
    lock.unlock()
  }

  func note(_ s: String) { append(Data((s + "\n").utf8)) }

  /// At EOF (or when the process never started): stop reading, once.
  func close() {
    lock.lock()
    let first = !closed
    closed = true
    lock.unlock()
    guard first else { return }
    pipe.fileHandleForReading.readabilityHandler = nil
    group.leave()
  }

  var text: String {
    lock.lock()
    defer { lock.unlock() }
    return String(decoding: data, as: UTF8.self)
  }
}
