// The redirects' in-place path work (src/redirect_path.h) against the
// copying code it replaced, on written and random paths, on several threads.

#include <algorithm>
#include <atomic>
#include <cctype>
#include <cstdint>
#include <cstdio>
#include <optional>
#include <random>
#include <string>
#include <thread>
#include <vector>

#include "redirect_path.h"

namespace {

char AsciiLower(char c) { return c >= 'A' && c <= 'Z' ? char(c - 'A' + 'a') : c; }
char CLower(char c) { return char(std::tolower(uint8_t(c))); }

std::string Folded(std::string s, char (*fold)(char)) {
  for (char& c : s) c = fold(c);
  return s;
}

// mods.cpp before: the lookup key and the episode check's path.
struct Names {
  std::string key, rel;
  bool operator==(const Names&) const = default;
};
std::optional<Names> OldMods(const std::string& path, const std::string& install) {
  const std::string lg = Folded(path, AsciiLower), li = Folded(install, AsciiLower);
  if (lg.size() <= li.size() || lg.compare(0, li.size(), li) != 0 || path[li.size()] != '\\') return {};
  const std::string rel = Folded(path.substr(li.size() + 1), AsciiLower);
  std::string key = rel;
  for (char& ch : key)
    if (ch == '\\') ch = '/';
  return Names{key, rel};
}
std::optional<Names> NewMods(const std::string& path, const std::string& install) {
  if (!redirect_path::Below(path, install, AsciiLower)) return {};
  thread_local std::string key;  // reused, as in the redirect
  redirect_path::Tail(path, install.size() + 1, AsciiLower, '\\', '/', key);
  return Names{key, Folded(path.substr(install.size() + 1), AsciiLower)};
}

// update_folder.cpp before.
std::optional<std::string> OldUpdate(const std::string& path, const std::string& dir) {
  if (path.size() <= dir.size() + 1 || Folded(path.substr(0, dir.size()), CLower) != Folded(dir, CLower) ||
      path[dir.size()] != '\\')
    return {};
  std::string rel = Folded(path.substr(dir.size() + 1), CLower);
  std::replace(rel.begin(), rel.end(), '/', '\\');
  if (rel.rfind("update\\", 0) == 0) return {};
  return rel;
}
std::optional<std::string> NewUpdate(const std::string& path, const std::string& dir) {
  if (path.size() <= dir.size() + 1 || !redirect_path::Below(path, dir, CLower)) return {};
  if (redirect_path::TailStartsWith(path, dir.size() + 1, "update\\", CLower)) return {};
  thread_local std::string rel;
  redirect_path::Tail(path, dir.size() + 1, CLower, '/', '\\', rel);
  return rel;
}

std::atomic<size_t> g_cases{0}, g_below{0}, g_failed{0};

void Check(const std::string& path, const std::string& dir) {
  g_cases++;
  const auto mods = OldMods(path, dir);
  const auto update = OldUpdate(path, dir);
  if (mods || update) g_below++;
  if (mods == NewMods(path, dir) && update == NewUpdate(path, dir)) return;
  if (g_failed++ < 10) std::fprintf(stderr, "differs: path '%s' dir '%s'\n", path.c_str(), dir.c_str());
}

void Written(const std::string& dir) {
  std::string upper = dir;
  for (char& c : upper) c = char(std::toupper(uint8_t(c)));
  const std::string tails[] = {
      "", "a", "common\\data\\x.dat", "PC\\Models\\CdImages\\VEHICLES.IMG", "pc/data/maps/a.ipl",
      "update", "update\\", "UPDATE\\a", "UpDaTe/a", "update/", "updates\\a", "update.img", "upda",
      "a\\update\\b", "tlad\\x", "\\x", "/x", "x\\", std::string("a\0b", 3), "\xC0\xDE\\\xE9.txt",
      "name with spaces\\.hidden", std::string(5000, 'Q') + "\\" + std::string(5000, 'q'),
  };
  for (const std::string& d : {dir, upper, Folded(dir, AsciiLower)}) {
    for (const std::string& t : tails) {
      Check(d + "\\" + t, dir);
      Check(d + "/" + t, dir);
      Check(d + t, dir);
    }
    Check(d, dir);
    Check(d.substr(0, d.size() - 1), dir);
    Check(d + "x\\a", dir);
  }
  Check("", dir);
  Check("D:\\elsewhere\\a", dir);
}

void Random(const std::string& dir, uint32_t seed, int count) {
  std::mt19937 rng(seed);
  const std::string alphabet = std::string("aAzZ019 ._-@[`{\\\\\\//:updateUPDATE\xC0\xE0\xFF") + std::string(1, '\0');
  const auto ch = [&] { return alphabet[rng() % alphabet.size()]; };
  for (int i = 0; i < count; i++) {
    std::string path;
    if (rng() % 8) {
      path = dir;
      for (char& c : path)
        if (rng() % 2) c = char(std::toupper(uint8_t(c)));
      if (rng() % 16 == 0 && !path.empty()) path[rng() % path.size()] = ch();
      if (rng() % 8) path += '\\';
      if (rng() % 4 == 0) path += rng() % 2 ? "uPdate\\" : "update/";
    }
    for (uint32_t n = rng() % (rng() % 16 ? 40 : 600); n; n--) path += ch();
    Check(path, dir);
  }
}

}  // namespace

int main() {
  const std::string dirs[] = {"C:\\Program Files\\Rockstar Games\\Grand Theft Auto IV", "C:\\GTAIV", "C:\\"};
  for (const std::string& dir : dirs) Written(dir);
  std::vector<std::thread> threads;
  for (uint32_t t = 0; t < 8; t++)
    threads.emplace_back([&, t] { Random(dirs[t % 3], 1 + t, 50000); });
  for (std::thread& t : threads) t.join();
  std::printf("redirect_path: %zu paths, %zu below the folder, %zu differ\n", g_cases.load(), g_below.load(),
              g_failed.load());
  return g_failed || !g_below;
}
