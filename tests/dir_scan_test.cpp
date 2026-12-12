// dir_scan (src/dir_scan.h): a cyclic directory symlink in mod content
// must not loop the startup walk, files below one are not visited, and
// deep nesting is bounded — while ordinary files (and a symlink to a
// file) are still found.

#include "dir_scan.h"

#include <filesystem>
#include <fstream>
#include <set>
#include <string>

namespace fs = std::filesystem;

namespace {

int g_failures = 0;

void Expect(bool ok, const char* what, int line) {
  if (ok) return;
  std::fprintf(stderr, "dir_scan_test.cpp:%d: FAILED: %s\n", line, what);
  g_failures++;
}
#define EXPECT(x) Expect((x), #x, __LINE__)

void Touch(const fs::path& p) {
  fs::create_directories(p.parent_path());
  std::ofstream(p) << "x";
}

void Test() {
  std::error_code ec;
  const fs::path root = fs::temp_directory_path(ec) / "gtaiv_dir_scan_test";
  fs::remove_all(root, ec);
  Touch(root / "pc/file.txt");
  Touch(root / "pc/deep/inner.txt");
  fs::create_directory_symlink(root / "pc", root / "cycle", ec);       // pc -> .. cycle
  fs::create_directory_symlink(root, root / "pc/self", ec);            // and a self loop
  fs::create_symlink(root / "pc/file.txt", root / "file_link", ec);    // file link: kept
  fs::create_symlink(root / "nowhere", root / "dangling", ec);         // dangling: skipped
  fs::path deep = root;
  for (int i = 0; i < dir_scan::kMaxDepth + 10; i++) deep /= "d";
  Touch(deep / "too_deep.txt");
  Touch(root / "shallow.txt");

  std::set<std::string> found;
  dir_scan::Walk(root, [&](const fs::path& p) { found.insert(p.lexically_relative(root).generic_string()); });

  EXPECT(found.count("pc/file.txt") == 1);
  EXPECT(found.count("pc/deep/inner.txt") == 1);
  EXPECT(found.count("shallow.txt") == 1);
  EXPECT(found.count("file_link") == 1);
  EXPECT(found.size() == 4);  // nothing through the cycles, nothing dangling, bounded depth
  fs::remove_all(root, ec);
}

}  // namespace

int main() {
  Test();
  if (g_failures) {
    std::fprintf(stderr, "dir_scan_test: %d failed\n", g_failures);
    return 1;
  }
  std::printf("dir_scan_test: all passed\n");
  return 0;
}
