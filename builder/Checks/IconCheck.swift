// Compare the Swift app icon with tools/make_ios_icon.py --mac on the same game files.
// With no arguments: damaged texture dictionaries are refused with an error, never a trap.

import CoreGraphics
import Foundation
import ImageIO

@main
struct IconCheck {
  @MainActor
  static func main() async throws {
    let args = CommandLine.arguments
    if args.count == 1 {
      try checkDamaged()
      print("PASS: damaged texture dictionaries end in an error, not a crash")
      try checkFrame()
      print("PASS: the square on macOS 26 and later, the plate before")
      return
    }
    guard args.count == 3 || args.count == 4 else {
      throw Failure("Pass the game folder, the Python reference folder (out/icons), and optionally where to keep the Swift output.")
    }
    let game = URL(fileURLWithPath: args[1])
    let reference = URL(fileURLWithPath: args[2])
    let fm = FileManager.default
    let work = fm.temporaryDirectory.appendingPathComponent(UUID().uuidString)
    try fm.createDirectory(at: work, withIntermediateDirectories: true)
    defer { try? fm.removeItem(at: work) }

    let wtd = game.appendingPathComponent("pc/textures/loadingscreens.wtd")
    let logo = try AppIcon.texture(named: "gta.dds", in: wtd)
    let referenceLogo = try rgb(reference.appendingPathComponent("loadingscreens/006_gta.dds.png"))
    var failures: [String] = []
    let texture = compare(swift: rgbOf(logo), python: referenceLogo, width: logo.width, height: logo.height)
    report("gta.dds RGB", texture)
    if texture.mean > 0.5 { failures.append("gta.dds decodes differently from Pillow") }

    let icns = try await AppIcon.make(game: game, in: work)
    if args.count == 4 {
      let keep = URL(fileURLWithPath: args[3], isDirectory: true)
      try? fm.removeItem(at: keep)
      try fm.copyItem(at: work, to: keep)
      print("Wrote the Swift icon to \(keep.path)")
    }
    let iconset = work.appendingPathComponent("AppIcon.iconset")
    for name in try fm.contentsOfDirectory(atPath: iconset.path).sorted() {
      let ours = try rgba(iconset.appendingPathComponent(name))
      let theirs = try rgba(reference.appendingPathComponent("AppIcon.iconset/\(name)"))
      let stats = compare(swift: ours.pixels, python: theirs.pixels, width: ours.width, height: ours.height, alpha: true)
      report(name, stats)
      if stats.mean > 1 { failures.append("\(name) differs from the Python icon") }
    }

    // The .icns must read back as the same iconset.
    let back = work.appendingPathComponent("roundtrip.iconset")
    let unpacked = await Run.run("/usr/bin/iconutil", ["-c", "iconset", icns.path, "-o", back.path])
    guard unpacked.ok else { throw Failure("The .icns does not read back: " + unpacked.output) }
    print("iconutil round trip: ok")
    print("AppIcon.icns: \(try Data(contentsOf: icns).count) bytes")
    guard failures.isEmpty else { throw Failure(failures.joined(separator: "; ")) }
    print("PASS: the Swift icon matches tools/make_ios_icon.py --mac")
  }

  /// A .wtd with the given system part and one 4x4 DXT1 block of pixels: the RSC5 header,
  /// two bytes of zlib header, then raw deflate.
  static func wtd(system: [UInt8]) throws -> Data {
    precondition(system.count == 256)
    var file: [UInt8] = [0x52, 0x53, 0x43, 0x05, 8, 0, 0, 0, 0x01, 0, 0, 0, 0x78, 0xDA]  // 256-byte system part
    let pixels = [UInt8](repeating: 0, count: 8)
    file += [UInt8](try (Data(system + pixels) as NSData).compressed(using: .zlib) as Data)
    return Data(file)
  }

  /// A system part whose texture array, texture and name are where `layout` puts them.
  static func system(_ layout: (inout [UInt8]) -> Void) -> [UInt8] {
    var b = [UInt8](repeating: 0, count: 256)
    layout(&b)
    return b
  }

  static func put32(_ b: inout [UInt8], _ o: Int, _ v: UInt32) {
    for k in 0..<4 { b[o + k] = UInt8(v >> (8 * k) & 0xFF) }
  }

  static func put16(_ b: inout [UInt8], _ o: Int, _ v: UInt16) {
    b[o] = UInt8(v & 0xFF)
    b[o + 1] = UInt8(v >> 8)
  }

  /// The plate only before macOS 26; the square is the art untouched, the
  /// plate clear at its corners and margins and opaque in its middle.
  static func checkFrame() throws {
    guard AppIcon.usesPlate(major: 15), !AppIcon.usesPlate(major: 26), !AppIcon.usesPlate(major: 27) else {
      throw Failure("The plate is chosen for the wrong macOS versions.")
    }
    let size = 1024
    var art = AppIcon.Raster(width: size, height: size, pixels: [UInt8](repeating: 255, count: size * size * 4))
    for i in stride(from: 0, to: art.pixels.count, by: 4) { art.pixels[i] = UInt8(i / 4 % 251) }
    let square = AppIcon.framed(art, plate: false)
    guard square.pixels == art.pixels else { throw Failure("The square is not the art itself.") }
    let plate = AppIcon.framed(art, plate: true)
    let alpha = { (x: Int, y: Int) in plate.pixels[(y * size + x) * 4 + 3] }
    guard plate.width == size, plate.height == size else { throw Failure("The plate is not 1024 square.") }
    guard alpha(0, 0) == 0, alpha(size - 1, size - 1) == 0, alpha(size / 2, 50) == 0,
          alpha(110, 110) == 0 else { throw Failure("The plate is not clear outside its rounded square.") }
    guard alpha(size / 2, size / 2) == 255, alpha(size / 2, 110) == 255 else {
      throw Failure("The plate is not opaque inside.")
    }
  }

  static func checkDamaged() throws {
    let fm = FileManager.default
    let work = fm.temporaryDirectory.appendingPathComponent(UUID().uuidString)
    try fm.createDirectory(at: work, withIntermediateDirectories: true)
    defer { try? fm.removeItem(at: work) }

    // One texture: the array at 0x40, the texture at 0x60, its name at 0xC0.
    let good: (inout [UInt8]) -> Void = { b in
      put32(&b, 0x18, 0x5000_0040)
      put16(&b, 0x1C, 1)
      put32(&b, 0x40, 0x5000_0060)
      put32(&b, 0x60 + 0x14, 0x5000_00C0)
      for (i, ch) in "gta.dds".utf8.enumerated() { b[0xC0 + i] = ch }
      for (i, ch) in "DXT1".utf8.enumerated() { b[0x60 + 0x20 + i] = ch }
      put16(&b, 0x60 + 0x1C, 4)
      put16(&b, 0x60 + 0x1E, 4)
      put32(&b, 0x60 + 0x48, 0x6000_0000)
    }
    // The undamaged file reads, so each case below fails for its own damage.
    let goodURL = work.appendingPathComponent("good.wtd")
    try wtd(system: system(good)).write(to: goodURL)
    let read = try AppIcon.texture(named: "gta.dds", in: goodURL)
    guard read.width == 4, read.height == 4 else { throw Failure("The undamaged test file did not read.") }

    let cases: [(String, Data)] = [
      ("a file shorter than its header", Data([0x52, 0x53, 0x43, 0x05, 8, 0, 0, 0, 1, 0, 0, 0, 0x78])),
      ("the texture array past the end", try wtd(system: system { b in good(&b); put32(&b, 0x18, 0x5000_0FF0) })),
      ("more textures than the part holds", try wtd(system: system { b in good(&b); put16(&b, 0x1C, 0xFFFF); put32(&b, 0x18, 0x5000_00F8) })),
      ("the texture past the end", try wtd(system: system { b in good(&b); put32(&b, 0x40, 0x5000_00F0) })),
      ("the name past the end", try wtd(system: system { b in good(&b); put32(&b, 0x60 + 0x14, 0x5000_1000) })),
      ("the format past the end", try wtd(system: system { b in
        good(&b); put32(&b, 0x40, 0x5000_00E0); put32(&b, 0xE0 + 0x14, 0x5000_00C0) })),
      ("a texture too large to be real", try wtd(system: system { b in good(&b); put16(&b, 0x60 + 0x1C, 0xFFFF) })),
      ("pixels past the end of the file", try wtd(system: system { b in good(&b); put32(&b, 0x60 + 0x48, 0x6000_0100) })),
    ]
    for (what, data) in cases {
      let url = work.appendingPathComponent("loadingscreens.wtd")
      try data.write(to: url)
      do {
        _ = try AppIcon.texture(named: "gta.dds", in: url)
      } catch {
        continue
      }
      throw Failure("The Builder read \(what) without an error.")
    }
  }

  struct Pixels {
    var width: Int
    var height: Int
    var pixels: [UInt8]
  }

  static func rgba(_ url: URL) throws -> Pixels {
    guard let source = CGImageSourceCreateWithURL(url as CFURL, nil),
          let image = CGImageSourceCreateImageAtIndex(source, 0, nil) else {
      throw Failure("Could not read \(url.lastPathComponent).")
    }
    let w = image.width, h = image.height
    var bytes = [UInt8](repeating: 0, count: w * h * 4)
    let ctx = CGContext(data: &bytes, width: w, height: h, bitsPerComponent: 8, bytesPerRow: w * 4,
                        space: CGColorSpaceCreateDeviceRGB(),
                        bitmapInfo: CGImageAlphaInfo.premultipliedLast.rawValue)!
    ctx.draw(image, in: CGRect(x: 0, y: 0, width: w, height: h))
    return Pixels(width: w, height: h, pixels: bytes)
  }

  static func rgb(_ url: URL) throws -> [UInt8] {
    let p = try rgba(url)
    return stride(from: 0, to: p.pixels.count, by: 4).flatMap { p.pixels[$0..<($0 + 3)] }
  }

  /// RGB premultiplied by alpha, as a premultiplied bitmap context stores it.
  static func rgbOf(_ r: AppIcon.Raster) -> [UInt8] {
    stride(from: 0, to: r.pixels.count, by: 4).flatMap { i -> [UInt8] in
      let a = Int(r.pixels[i + 3])
      return (0..<3).map { UInt8((Int(r.pixels[i + $0]) * a + 127) / 255) }
    }
  }

  struct Stats {
    var mean: Double
    var max: Int
    var over16: Double
  }

  /// Compares premultiplied-equivalent RGB; `alpha` also compares the alpha channel.
  static func compare(swift: [UInt8], python: [UInt8], width: Int, height: Int, alpha: Bool = false) -> Stats {
    let stride = alpha ? 4 : 3
    var total = 0.0, worst = 0, over = 0
    let n = width * height
    for i in 0..<n {
      for c in 0..<stride {
        let d = abs(Int(swift[i * stride + c]) - Int(python[i * stride + c]))
        total += Double(d)
        worst = max(worst, d)
        if d > 16 { over += 1 }
      }
    }
    return Stats(mean: total / Double(n * stride), max: worst, over16: Double(over) / Double(n * stride))
  }

  static func report(_ label: String, _ s: Stats) {
    print(String(format: "%@: mean %.2f, max %d, %.2f%% over 16", label, s.mean, s.max, s.over16 * 100))
  }
}
