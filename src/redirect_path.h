// The path work of the read redirects (mods.cpp, update_folder.cpp), which
// run on every file the game opens, on whichever game thread opens it:
// compared and folded in place, so that a path no file stands for costs no
// allocation. Paths arrive with backslashes (the runtime's AbsGuest).

#pragma once

#include <cstddef>
#include <string>
#include <string_view>

namespace redirect_path {

// Whether `path` is `dir`, a backslash and the rest (which may be empty),
// `dir` compared by `fold`.
template <class Fold>
bool Below(const std::string& path, const std::string& dir, Fold fold) {
  if (path.size() <= dir.size() || path[dir.size()] != '\\') return false;
  for (size_t i = 0; i < dir.size(); i++)
    if (fold(path[i]) != fold(dir[i])) return false;
  return true;
}

// Whether what follows path's first `start` characters begins with `prefix`
// (folded, backslashes), '/' in the path standing for '\'.
template <class Fold>
bool TailStartsWith(const std::string& path, size_t start, std::string_view prefix, Fold fold) {
  if (path.size() < start + prefix.size()) return false;
  for (size_t i = 0; i < prefix.size(); i++) {
    const char ch = fold(path[start + i]);
    if ((ch == '/' ? '\\' : ch) != prefix[i]) return false;
  }
  return true;
}

// What follows path's first `start` characters, folded, each `from` written
// as `to`, into `out` (its storage is kept between calls).
template <class Fold>
void Tail(const std::string& path, size_t start, Fold fold, char from, char to, std::string& out) {
  out.resize(path.size() - start);
  for (size_t i = 0; i < out.size(); i++) {
    const char ch = fold(path[start + i]);
    out[i] = ch == from ? to : ch;
  }
}

}  // namespace redirect_path
