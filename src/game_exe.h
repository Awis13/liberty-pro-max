// The game's executable: which file the game starts from, and whether it is
// the one the port supports. Plain C++: tests/game_exe_test.cpp checks it.
//
// The game's code is translated from GTAIV.exe 1.0.8.0 as Rockstar signed
// it, and at run time that file is mapped as the game's image: its data,
// its resources, its entry point. The translated code fits no other
// version (its entry point need not even be code of this one), so the file
// is checked before it is mapped (main.cpp) and before Play is offered
// (launcher_mac.mm).
//
// A Complete Edition folder has a newer GTAIV.exe that stays as it is. An
// app built from one carries the 1.0.8.0 executable it was translated from
// (the Builder puts it in the app's resources), and that copy is used in
// place of the folder's.
#pragma once

#include <sys/stat.h>

#include <cstdint>
#include <cstdio>
#include <cstring>
#include <string>

#if defined(__APPLE__)
#include <CommonCrypto/CommonDigest.h>
#include <CoreFoundation/CoreFoundation.h>
#endif

namespace game_exe {

constexpr const char kName[] = "GTAIV.exe";
// Below the app's resources: the executable an app built from a Complete
// Edition folder carries.
constexpr const char kBundled[] = "game/GTAIV.exe";
// GTAIV.exe 1.0.8.0: the same file install.sh, tools/lift.sh and the
// Builder take.
constexpr uint64_t kSize = 15628696;
constexpr const char kSha256[] = "3d90e7c516fa450ca002e5031e62c0f66b404590f33e6cc9793b0da4fffbfd0f";

// SHA-256 (FIPS 180-4), for the systems without CommonCrypto.
class PortableSha256 {
 public:
  void Update(const void* data, size_t n) {
    const auto* p = static_cast<const uint8_t*>(data);
    bits_ += uint64_t(n) * 8;
    while (n) {
      const size_t take = n < sizeof block_ - fill_ ? n : sizeof block_ - fill_;
      std::memcpy(block_ + fill_, p, take);
      fill_ += take;
      p += take;
      n -= take;
      if (fill_ == sizeof block_) {
        Compress();
        fill_ = 0;
      }
    }
  }
  void Final(uint8_t out[32]) {
    const uint64_t bits = bits_;
    const uint8_t one = 0x80, zero = 0;
    Update(&one, 1);
    while (fill_ != 56) Update(&zero, 1);
    uint8_t length[8];
    for (int i = 0; i < 8; i++) length[i] = uint8_t(bits >> (56 - 8 * i));
    Update(length, 8);
    for (int i = 0; i < 32; i++) out[i] = uint8_t(h_[i / 4] >> (24 - 8 * (i % 4)));
  }

 private:
  static uint32_t Ror(uint32_t x, int n) { return x >> n | x << (32 - n); }
  void Compress() {
    static constexpr uint32_t k[64] = {
        0x428a2f98, 0x71374491, 0xb5c0fbcf, 0xe9b5dba5, 0x3956c25b, 0x59f111f1, 0x923f82a4, 0xab1c5ed5,
        0xd807aa98, 0x12835b01, 0x243185be, 0x550c7dc3, 0x72be5d74, 0x80deb1fe, 0x9bdc06a7, 0xc19bf174,
        0xe49b69c1, 0xefbe4786, 0x0fc19dc6, 0x240ca1cc, 0x2de92c6f, 0x4a7484aa, 0x5cb0a9dc, 0x76f988da,
        0x983e5152, 0xa831c66d, 0xb00327c8, 0xbf597fc7, 0xc6e00bf3, 0xd5a79147, 0x06ca6351, 0x14292967,
        0x27b70a85, 0x2e1b2138, 0x4d2c6dfc, 0x53380d13, 0x650a7354, 0x766a0abb, 0x81c2c92e, 0x92722c85,
        0xa2bfe8a1, 0xa81a664b, 0xc24b8b70, 0xc76c51a3, 0xd192e819, 0xd6990624, 0xf40e3585, 0x106aa070,
        0x19a4c116, 0x1e376c08, 0x2748774c, 0x34b0bcb5, 0x391c0cb3, 0x4ed8aa4a, 0x5b9cca4f, 0x682e6ff3,
        0x748f82ee, 0x78a5636f, 0x84c87814, 0x8cc70208, 0x90befffa, 0xa4506ceb, 0xbef9a3f7, 0xc67178f2};
    uint32_t w[64];
    for (int i = 0; i < 16; i++)
      w[i] = uint32_t(block_[4 * i]) << 24 | uint32_t(block_[4 * i + 1]) << 16 | uint32_t(block_[4 * i + 2]) << 8 |
             uint32_t(block_[4 * i + 3]);
    for (int i = 16; i < 64; i++) {
      const uint32_t s0 = Ror(w[i - 15], 7) ^ Ror(w[i - 15], 18) ^ w[i - 15] >> 3;
      const uint32_t s1 = Ror(w[i - 2], 17) ^ Ror(w[i - 2], 19) ^ w[i - 2] >> 10;
      w[i] = w[i - 16] + s0 + w[i - 7] + s1;
    }
    uint32_t v[8];
    std::memcpy(v, h_, sizeof v);
    for (int i = 0; i < 64; i++) {
      const uint32_t s1 = Ror(v[4], 6) ^ Ror(v[4], 11) ^ Ror(v[4], 25);
      const uint32_t t1 = v[7] + s1 + ((v[4] & v[5]) ^ (~v[4] & v[6])) + k[i] + w[i];
      const uint32_t s0 = Ror(v[0], 2) ^ Ror(v[0], 13) ^ Ror(v[0], 22);
      const uint32_t t2 = s0 + ((v[0] & v[1]) ^ (v[0] & v[2]) ^ (v[1] & v[2]));
      std::memmove(v + 1, v, 7 * sizeof v[0]);
      v[4] += t1;
      v[0] = t1 + t2;
    }
    for (int i = 0; i < 8; i++) h_[i] += v[i];
  }

  uint32_t h_[8] = {0x6a09e667, 0xbb67ae85, 0x3c6ef372, 0xa54ff53a, 0x510e527f, 0x9b05688c, 0x1f83d9ab, 0x5be0cd19};
  uint8_t block_[64];
  size_t fill_ = 0;
  uint64_t bits_ = 0;
};

// The system's SHA-256 where there is one.
class Sha256 {
 public:
#if defined(__APPLE__)
  Sha256() { CC_SHA256_Init(&c_); }
  void Update(const void* data, size_t n) { CC_SHA256_Update(&c_, data, CC_LONG(n)); }
  void Final(uint8_t out[32]) { CC_SHA256_Final(out, &c_); }

 private:
  CC_SHA256_CTX c_;
#else
  void Update(const void* data, size_t n) { c_.Update(data, n); }
  void Final(uint8_t out[32]) { c_.Final(out); }

 private:
  PortableSha256 c_;
#endif
};

inline std::string Hex(const uint8_t digest[32]) {
  static constexpr char digits[] = "0123456789abcdef";
  std::string s;
  for (int i = 0; i < 32; i++) {
    s += digits[digest[i] >> 4];
    s += digits[digest[i] & 15];
  }
  return s;
}

inline bool IsFile(const std::string& path, uint64_t* size = nullptr) {
  struct stat st;
  if (stat(path.c_str(), &st) != 0 || !S_ISREG(st.st_mode)) return false;
  if (size) *size = uint64_t(st.st_size);
  return true;
}

// The executable the game is started from: the app's own copy when it has
// one (`resources`, the app's resources folder, empty for none), else the
// game folder's.
inline std::string Path(const std::string& resources, const std::string& game_dir) {
  if (!resources.empty()) {
    const std::string bundled = resources + "/" + kBundled;
    if (IsFile(bundled)) return bundled;
  }
  return game_dir + "/" + kName;
}

// Whether the file at `path` is the executable of that size and SHA-256
// (lower-case hex): the one supported, by default. A file of another size
// is not read; `hashed`, when given, is how many bytes were.
inline bool Supported(const std::string& path, uint64_t size = kSize, const char* sha256 = kSha256,
                      uint64_t* hashed = nullptr) {
  if (hashed) *hashed = 0;
  uint64_t have = 0;
  if (!IsFile(path, &have) || have != size) return false;
  std::FILE* f = std::fopen(path.c_str(), "rb");
  if (!f) return false;
  Sha256 sum;
  static constexpr size_t kChunk = 1 << 20;
  std::string buf(kChunk, '\0');
  uint64_t done = 0;
  while (done < size) {
    const size_t want = size - done < kChunk ? size_t(size - done) : kChunk;
    const size_t n = std::fread(buf.data(), 1, want, f);
    if (!n) break;
    sum.Update(buf.data(), n);
    done += n;
  }
  std::fclose(f);
  if (hashed) *hashed = done;
  uint8_t digest[32];
  sum.Final(digest);
  return done == size && Hex(digest) == sha256;
}

// A folder chosen as the game's, as the launcher tells the player.
enum class Folder {
  kReady,        // the game can start from it
  kNoGame,       // no GTAIV.exe in it: not the game's folder
  kUnsupported,  // the executable the game would start from is not the one supported
};

inline Folder Check(const std::string& resources, const std::string& game_dir, uint64_t size = kSize,
                    const char* sha256 = kSha256) {
  struct stat st;
  if (game_dir.empty() || stat((game_dir + "/" + kName).c_str(), &st) != 0) return Folder::kNoGame;
  return Supported(Path(resources, game_dir), size, sha256) ? Folder::kReady : Folder::kUnsupported;
}

// What the game says of a folder it does not start from for its executable
// (Folder::kUnsupported): the file it would start from, by its path, and
// the one it takes.
inline std::string Refusal(const std::string& resources, const std::string& game_dir) {
  return Path(resources, game_dir) + " is not Rockstar's GTAIV.exe 1.0.8.0, the only version supported";
}

// The resources folder of the app at `bundle`, `resources` as the system
// gives it; empty when `bundle` is no app (its name does not end in .app):
// a plain executable's "bundle" is the folder it is in, and a game folder
// next to it is not an app's copy.
inline std::string ResourcesOf(std::string bundle, const std::string& resources) {
  while (bundle.size() > 1 && bundle.back() == '/') bundle.pop_back();
  static constexpr char kApp[] = ".app";
  const size_t n = sizeof kApp - 1;
  if (bundle.size() <= n || bundle.compare(bundle.size() - n, n, kApp) != 0) return {};
  return resources;
}

// The running app's resources folder: Contents/Resources of the Mac's app,
// the app's own folder on iPad, iPhone and Apple TV (their bundle is flat,
// and nothing puts a copy there: the game folder's file is used); empty
// when the executable runs outside an app, and off Apple's systems.
inline std::string Resources() {
#if defined(__APPLE__)
  const CFBundleRef bundle = CFBundleGetMainBundle();
  if (!bundle) return {};
  auto path = [](CFURLRef url) {
    UInt8 buf[4096];
    const bool ok = url && CFURLGetFileSystemRepresentation(url, true, buf, sizeof buf);
    if (url) CFRelease(url);
    return ok ? std::string(reinterpret_cast<const char*>(buf)) : std::string();
  };
  return ResourcesOf(path(CFBundleCopyBundleURL(bundle)), path(CFBundleCopyResourcesDirectoryURL(bundle)));
#else
  return {};
#endif
}

}  // namespace game_exe
