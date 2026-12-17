// game_exe (src/game_exe.h): which GTAIV.exe the game starts from (the
// app's own copy before the game folder's), which file is taken as the
// supported one (its size, then its SHA-256), what the launcher makes of a
// chosen folder, that the supported file is the one the builds take, and
// that the app's copy is looked for where the Builder puts it.
//
//   gtaiv_game_exe_test REPO      the checks, on files made here
//   gtaiv_game_exe_test --real    the GTAIV.exe of GTAIV_GAME_DIR (the
//                                 install) is the supported one; 77
//                                 (skipped) without that folder or file

#include "game_exe.h"

#include <algorithm>
#include <cctype>
#include <cstdio>
#include <cstdlib>
#include <cstring>
#include <filesystem>
#include <fstream>
#include <sstream>
#include <string>
#include <vector>

namespace {

namespace fs = std::filesystem;

int g_failures = 0;

void Expect(bool ok, const char* what, int line) {
  if (ok) return;
  std::fprintf(stderr, "game_exe_test.cpp:%d: FAILED: %s\n", line, what);
  g_failures++;
}
#define EXPECT(x) Expect((x), #x, __LINE__)

using game_exe::Check;
using game_exe::Folder;
using game_exe::Path;
using game_exe::Supported;

template <class Sum>
std::string HexOf(const std::string& data, size_t piece) {
  Sum sum;
  for (size_t at = 0; at < data.size(); at += piece) sum.Update(data.data() + at, std::min(piece, data.size() - at));
  uint8_t digest[32];
  sum.Final(digest);
  return game_exe::Hex(digest);
}

// Bytes that differ from seed to seed and do not repeat by the block.
std::string Bytes(size_t n, uint32_t seed) {
  std::string s(n, '\0');
  uint32_t x = seed * 2654435761u + 1;
  for (char& c : s) {
    x = x * 1664525u + 1013904223u;
    c = char(x >> 24);
  }
  return s;
}

// A throwaway folder in the current directory (the build directory under
// ctest), emptied first.
struct Scratch {
  fs::path root = fs::current_path() / "game_exe_test.tmp";
  Scratch() {
    fs::remove_all(root);
    fs::create_directories(root);
  }
  ~Scratch() { fs::remove_all(root); }
  std::string File(const std::string& rel, const std::string& bytes) const {
    const fs::path path = root / rel;
    fs::create_directories(path.parent_path());
    std::ofstream(path, std::ios::binary) << bytes;
    return path.string();
  }
  std::string Dir(const std::string& rel) const {
    fs::create_directories(root / rel);
    return (root / rel).string();
  }
};

// FIPS 180-4's examples, and a long input in uneven pieces: both sums, so
// that a system without CommonCrypto checks the file as the Mac does.
void TestSha256() {
  const char kEmpty[] = "e3b0c44298fc1c149afbf4c8996fb92427ae41e4649b934ca495991b7852b855";
  const char kAbc[] = "ba7816bf8f01cfea414140de5dae2223b00361a396177a9cb410ff61f20015ad";
  const char kTwoBlocks[] = "248d6a61d20638b8e5c026930c3e6039a33ce45964ff2167f6ecedd419db06c1";
  const char kMillionA[] = "cdc76e5c9914fb9281a1c7e284d73e67f1809a48a497200e046d39ccc7112cd0";
  const std::string two_blocks = "abcdbcdecdefdefgefghfghighijhijkijkljklmklmnlmnomnopnopq";
  const std::string million(1000000, 'a');
  EXPECT(HexOf<game_exe::PortableSha256>("", 1) == kEmpty);
  EXPECT(HexOf<game_exe::PortableSha256>("abc", 1) == kAbc);
  EXPECT(HexOf<game_exe::PortableSha256>(two_blocks, 7) == kTwoBlocks);
  EXPECT(HexOf<game_exe::PortableSha256>(million, 4097) == kMillionA);
  EXPECT(HexOf<game_exe::Sha256>("", 1) == kEmpty);
  EXPECT(HexOf<game_exe::Sha256>("abc", 3) == kAbc);
  EXPECT(HexOf<game_exe::Sha256>(two_blocks, 64) == kTwoBlocks);
  EXPECT(HexOf<game_exe::Sha256>(million, 65536) == kMillionA);
  // The padding's edges: the longest input whose padding fits its block,
  // the first that needs another, a whole block.
  const char kA55[] = "9f4390f8d30c2dd92ec9f095b65e2b9ae9b0a925a5258e241c9f1e910f734318";
  const char kA56[] = "b35439a4ac6f0948b6d6f9e3c6af0f5f590ce20f1bde7090ef7970686ec6738a";
  const char kA64[] = "ffe054fe7ae0cb6dc65c3af9b61d5209f439851db43d0ba5997337df154668eb";
  EXPECT(HexOf<game_exe::PortableSha256>(std::string(55, 'a'), 55) == kA55);
  EXPECT(HexOf<game_exe::PortableSha256>(std::string(56, 'a'), 56) == kA56);
  EXPECT(HexOf<game_exe::PortableSha256>(std::string(64, 'a'), 64) == kA64);
  EXPECT(HexOf<game_exe::Sha256>(std::string(55, 'a'), 55) == kA55);
  EXPECT(HexOf<game_exe::Sha256>(std::string(56, 'a'), 56) == kA56);
  EXPECT(HexOf<game_exe::Sha256>(std::string(64, 'a'), 64) == kA64);
  // Every length around them, one sum against the other.
  for (size_t n = 50; n <= 130; n++) {
    const std::string data = Bytes(n, uint32_t(n));
    EXPECT(HexOf<game_exe::PortableSha256>(data, 13) == HexOf<game_exe::Sha256>(data, n));
  }
}

// The file of the expected size and sum is taken, read whole (longer than
// one read of Supported's); the same size with one byte changed is not,
// though read whole too: the size alone does not pass.
void TestSizeAndSum() {
  const Scratch s;
  const std::string good = Bytes(2 * 1048576 + 12345, 1);
  const uint64_t size = good.size();
  const std::string sum = HexOf<game_exe::PortableSha256>(good, good.size());
  uint64_t hashed = 0;
  EXPECT(Supported(s.File("good.exe", good), size, sum.c_str(), &hashed));
  EXPECT(hashed == size);

  for (size_t at : {size_t(0), size_t(1048576), size_t(size - 1)}) {
    std::string changed = good;
    changed[at] ^= 1;
    hashed = 0;
    EXPECT(!Supported(s.File("changed.exe", changed), size, sum.c_str(), &hashed));
    EXPECT(hashed == size);
  }
}

// A file of another size is not the one, and is not read: a byte more
// (the expected bytes first), a byte less, none.
void TestOtherSizes() {
  const Scratch s;
  const std::string good = Bytes(300000, 2);
  const std::string sum = HexOf<game_exe::PortableSha256>(good, good.size());
  for (const std::string& other : {good + "x", good.substr(0, good.size() - 1), std::string()}) {
    uint64_t hashed = 1;
    EXPECT(!Supported(s.File("other.exe", other), good.size(), sum.c_str(), &hashed));
    EXPECT(hashed == 0);
  }
  // The expected size of the longer file, the sum of its first bytes: it
  // is the whole file that counts.
  EXPECT(!Supported(s.File("other.exe", good + "x"), good.size() + 1, sum.c_str()));
  uint64_t hashed = 1;
  EXPECT(!Supported((s.root / "none.exe").string(), good.size(), sum.c_str(), &hashed));
  EXPECT(hashed == 0);
  EXPECT(!Supported(s.Dir("folder.exe"), good.size(), sum.c_str()));
  // Made here, none of them is the game's.
  EXPECT(!Supported(s.File("good.exe", good)));
}

// The app's own copy before the game folder's; the folder's when the app
// has none, has a folder of that name, or is no app.
void TestWhichFile() {
  const Scratch s;
  const std::string app = s.Dir("app"), game = s.Dir("game folder");
  const std::string own = game + "/GTAIV.exe", bundled = app + "/game/GTAIV.exe";
  EXPECT(Path(app, game) == own);  // neither is there yet: the folder's name
  s.File("game folder/GTAIV.exe", "folder");
  EXPECT(Path(app, game) == own);
  EXPECT(Path("", game) == own);
  s.Dir("app/game/GTAIV.exe");
  EXPECT(Path(app, game) == own);
  fs::remove_all(bundled);
  s.File("app/game/GTAIV.exe", "bundled");
  EXPECT(Path(app, game) == bundled);
  EXPECT(Path("", game) == own);
  // Still the app's without one in the folder.
  fs::remove(own);
  EXPECT(Path(app, game) == bundled);
  // Not a file of that name elsewhere in the app.
  fs::remove_all(app);
  s.File("app/GTAIV.exe", "elsewhere");
  EXPECT(Path(app, game) == own);
}

// A chosen folder: the game's by its GTAIV.exe, and ready when the file
// the game would start from is the supported one. A Complete Edition
// folder (another executable in it) is ready only with the app's copy; a
// wrong copy in the app is not made up for by a right file in the folder.
void TestFolder() {
  const Scratch s;
  const std::string good = Bytes(70000, 3), newer = Bytes(90000, 4), same_size = Bytes(70000, 5);
  const std::string sum = HexOf<game_exe::PortableSha256>(good, good.size());
  const std::string app = s.Dir("app"), game = s.Dir("game");
  auto check = [&](const std::string& resources) { return Check(resources, game, good.size(), sum.c_str()); };

  EXPECT(check(app) == Folder::kNoGame);
  EXPECT(Check(app, "", good.size(), sum.c_str()) == Folder::kNoGame);
  s.File("game/GTAIV.exe", good);
  EXPECT(check(app) == Folder::kReady);
  EXPECT(check("") == Folder::kReady);
  EXPECT(Check(app, game) == Folder::kUnsupported);  // not the game's own file

  s.File("game/GTAIV.exe", newer);
  EXPECT(check(app) == Folder::kUnsupported);
  s.File("game/GTAIV.exe", same_size);
  EXPECT(check(app) == Folder::kUnsupported);

  s.File("game/GTAIV.exe", newer);
  s.File("app/game/GTAIV.exe", good);
  EXPECT(check(app) == Folder::kReady);
  EXPECT(check("") == Folder::kUnsupported);  // another app, without the copy

  s.File("game/GTAIV.exe", good);
  s.File("app/game/GTAIV.exe", newer);
  EXPECT(check(app) == Folder::kUnsupported);
  EXPECT(check("") == Folder::kReady);

  // The app's copy does not make a folder the game's.
  s.File("app/game/GTAIV.exe", good);
  fs::remove(game + "/GTAIV.exe");
  EXPECT(check(app) == Folder::kNoGame);
}

// What the game says of an executable it does not take names the file it
// would have started from: the app's copy when there is one, though the
// folder has a file too; the folder's otherwise. And the version it takes.
void TestRefusal() {
  using game_exe::Refusal;
  const Scratch s;
  const std::string app = s.Dir("app"), game = s.Dir("game");
  const std::string own = game + "/GTAIV.exe", bundled = app + "/game/GTAIV.exe";
  auto names = [](const std::string& text, const std::string& path) { return text.find(path) != std::string::npos; };
  s.File("game/GTAIV.exe", "folder");
  EXPECT(names(Refusal(app, game), own));
  EXPECT(names(Refusal("", game), own));
  EXPECT(names(Refusal("", game), "GTAIV.exe 1.0.8.0"));
  s.File("app/game/GTAIV.exe", "bundled");
  EXPECT(Path(app, game) == bundled);
  EXPECT(names(Refusal(app, game), bundled));
  EXPECT(!names(Refusal(app, game), own));
  EXPECT(names(Refusal("", game), own));  // another app, without the copy
  EXPECT(!names(Refusal("", game), bundled));
}

// An app's resources folder only for an app: a plain executable's folder
// (what the system calls its bundle) has none, whatever lies next to it.
void TestAppsOnly() {
  using game_exe::ResourcesOf;
  EXPECT(ResourcesOf("/Applications/Liberty Pro Max.app", "/Applications/Liberty Pro Max.app/Contents/Resources") ==
         "/Applications/Liberty Pro Max.app/Contents/Resources");
  EXPECT(ResourcesOf("/Applications/Liberty Pro Max.app/", "/r") == "/r");
  EXPECT(ResourcesOf("/private/var/containers/Bundle/Application/X/gtaiv.app", "/flat") == "/flat");
  EXPECT(ResourcesOf("/repo/out/build/release", "/repo/out/build/release").empty());
  EXPECT(ResourcesOf("/repo/out/build/release/", "/repo/out/build/release").empty());
  EXPECT(ResourcesOf("/some.app/Contents/MacOS", "/some.app/Contents/Resources").empty());
  EXPECT(ResourcesOf("/builds/app", "/builds/app").empty());
  EXPECT(ResourcesOf(".app", "/r").empty());
  EXPECT(ResourcesOf("", "/r").empty());
  // This test is a plain executable: no app's copy for it, even with a
  // game folder beside it.
  EXPECT(game_exe::Resources().empty());
}

std::string Read(const fs::path& path) {
  std::ifstream in(path, std::ios::binary);
  std::ostringstream text;
  text << in.rdbuf();
  return text.str();
}

// Every run of exactly 64 hex digits in a text.
std::vector<std::string> Sums(const std::string& text) {
  std::vector<std::string> sums;
  for (size_t at = 0; at < text.size();) {
    size_t end = at;
    while (end < text.size() && std::isxdigit(static_cast<unsigned char>(text[end]))) end++;
    if (end - at == 64) sums.push_back(text.substr(at, 64));
    at = end > at ? end : at + 1;
  }
  return sums;
}

// The Builder puts the copy where the game looks for it: its path in the
// app, read from the Builder's source, is the game's below Contents/Resources.
void TestTheBuildersPlace(const fs::path& repo) {
  const std::string source = Read(repo / "builder/Sources/GameInput.swift");
  const std::string name = "static let bundledExecutablePath = \"";
  const size_t at = source.find(name);
  EXPECT(at != std::string::npos);
  if (at == std::string::npos) return;
  const size_t from = at + name.size();
  EXPECT(source.substr(from, source.find('"', from) - from) == std::string("Contents/Resources/") + game_exe::kBundled);
}

// The file the game takes is the file the builds take: the SHA-256 that
// install.sh and tools/lift.sh ask of GTAIV.exe before translating it, the
// Builder's (its size too), the lifter's manifest's, and the one the
// player is told (README.md, docs/install-mac.md), read from those files
// as they are now.
void TestTheBuildsFile(const fs::path& repo) {
  for (const char* rel : {"install.sh", "tools/lift.sh", "builder/Sources/Kit.swift", "manifest/gtaiv.manifest",
                          "README.md", "docs/install-mac.md"}) {
    const std::vector<std::string> sums = Sums(Read(repo / rel));
    if (sums.size() != 1) std::fprintf(stderr, "game_exe_test: %s: %zu SHA-256 sums\n", rel, sums.size());
    EXPECT(sums.size() == 1);
    for (const std::string& sum : sums) EXPECT(sum == game_exe::kSha256);
  }
  const std::string kit = Read(repo / "builder/Sources/Kit.swift");
  const std::string name = "static let exeSize = ";
  const size_t at = kit.find(name);
  EXPECT(at != std::string::npos);
  if (at == std::string::npos) return;
  uint64_t size = 0;
  int digits = 0;
  for (size_t i = at + name.size(); i < kit.size(); i++) {
    if (kit[i] == '_') continue;
    if (!std::isdigit(static_cast<unsigned char>(kit[i]))) break;
    size = size * 10 + uint64_t(kit[i] - '0');
    digits++;
  }
  EXPECT(digits > 0 && size == game_exe::kSize);
}

// The player's own GTAIV.exe 1.0.8.0, where the install is given.
int RealExe() {
  const char* game = std::getenv("GTAIV_GAME_DIR");
  const std::string path = std::string(game ? game : "") + "/" + game_exe::kName;
  if (!game || !*game || !game_exe::IsFile(path)) {
    std::puts("game_exe_test: skipped the game's own GTAIV.exe: no GTAIV_GAME_DIR with one");
    return 77;
  }
  uint64_t hashed = 0;
  EXPECT(Supported(path, game_exe::kSize, game_exe::kSha256, &hashed));
  EXPECT(hashed == game_exe::kSize);
  EXPECT(Supported(path));
  EXPECT(Check("", game) == Folder::kReady);
  if (g_failures) return 1;
  std::puts("game_exe_test: ok (the game's own GTAIV.exe)");
  return 0;
}

}  // namespace

int main(int argc, char** argv) {
  if (argc == 2 && !std::strcmp(argv[1], "--real")) return RealExe();
  if (argc != 2 || !fs::is_regular_file(fs::path(argv[1]) / "install.sh")) {
    std::fprintf(stderr, "usage: %s REPO | --real\n", argv[0]);
    return 2;
  }
  TestSha256();
  TestSizeAndSum();
  TestOtherSizes();
  TestWhichFile();
  TestFolder();
  TestRefusal();
  TestAppsOnly();
  TestTheBuildsFile(argv[1]);
  TestTheBuildersPlace(argv[1]);
  if (g_failures) return 1;
  std::puts("game_exe_test: ok");
  return 0;
}
