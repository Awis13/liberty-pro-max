// Draws the weapon wheel into pictures, in software: plain C++, so that it
// can be looked at without the game (tools/weapon_wheel_preview.cpp).
#pragma once

#include <cstdint>
#include <map>
#include <string>
#include <vector>

#include "weapon_wheel_files.h"

namespace weapon_wheel {

// What the wheel shows.
struct View {
  int episode = 0;
  bool german = false;
  int part = kHandPart;  // the chosen one
  int weapon[kParts] = {-1, -1, -1, -1, 0, -1, -1, -1};  // weapon numbers, -1: an empty part
  Ammo ammo[kParts];
  int hand_at = 1, hand_of = 1;  // fists, melee weapon, parachute: which of how many
  bool parachute = false;        // on the player's back
  bool operator==(const View& o) const;
};

// What the radio wheel shows.
struct RadioView {
  struct Place {
    std::string grey, colour;  // its logos' names (Files::logos)
    bool operator==(const Place&) const = default;
  };
  int episode = 0;
  std::vector<Place> places;  // the first is "Radio Off"
  int place = 0;              // the chosen one
  std::string name, artist, song;
  bool operator==(const RadioView&) const = default;
};

struct Picture {
  int w = 0, h = 0, x = 0, y = 0;  // where it goes in the whole picture
  std::vector<uint8_t> rgba;       // premultiplied
};

// What does not change from one picture to the next (texts, icons, the ring
// without a chosen part), kept so that pointing at another part draws little
// more than that part. For one set of files, and one thread at a time.
struct Memo {
  int w = 0, h = 0;
  Picture ring;
  std::map<std::string, Picture> stamps;
};

// The wheel, and the chosen weapon's rounds and bars at the top right
// (empty for a weapon without), for a picture of `w` x `h`.
Picture DrawWheel(const Files& files, const View& view, int w, int h, Memo* memo = nullptr);
Picture DrawStats(const Files& files, const View& view, int w, int h, Memo* memo = nullptr);

// The radio wheel.
Picture DrawRadio(const Files& files, const RadioView& view, int w, int h, Memo* memo = nullptr);

}  // namespace weapon_wheel
