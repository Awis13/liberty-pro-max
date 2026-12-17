// Now playing: the artist and song out of ZiT's text, in any of the game's
// languages. ZiT's line is "ZiT!", some words of the language, then the
// artist in capitals and ": Song":
//   ZiT! Spotted RUSLANA: Wild Dances
//   ZiT! Repérage de RUSLANA: Wild Dances
//   ZiT! ha identificado: RUSLANA: Wild Dances
//   ZiT! <three Russian words> - PAPOOSE: Stylin'
// The number of words before the artist differs, so the artist is found as
// the first word that has a capital Latin letter and no small one. Russian
// words are in the game's own bytes above 0x7F and have neither.
#pragma once

#include <string>

namespace now_playing {

inline bool ArtistWord(const std::string& s, size_t from, size_t to) {
  bool capital = false;
  for (size_t i = from; i < to; i++) {
    const char ch = s[i];
    if (ch >= 'a' && ch <= 'z') return false;
    if (ch >= 'A' && ch <= 'Z') capital = true;
  }
  return capital;
}

// "ARTIST: Song", or empty for a text that is not ZiT's or has no artist.
inline std::string Title(const std::string& zit) {
  if (zit.rfind("ZiT", 0) != 0) return {};
  size_t at = zit.find(' ');
  while (at != std::string::npos) {
    const size_t from = at + 1;
    size_t to = zit.find(' ', from);
    if (to == std::string::npos) to = zit.size();
    if (to > from && ArtistWord(zit, from, to)) return zit.substr(from);
    at = to < zit.size() ? to : std::string::npos;
  }
  return {};
}

}  // namespace now_playing
