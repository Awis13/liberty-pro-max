// The weapon wheel's pictures and letters, read from the player's own game
// files: the weapons' HUD icons, the fists and the parachute, the radio
// stations' logos, the HUD's typeface and the weapons' data. Nothing of them is in this repository.
#pragma once

#include <array>
#include <cstdint>
#include <functional>
#include <map>
#include <memory>
#include <string>
#include <vector>

#include "weapon_wheel_logic.h"

namespace weapon_wheel {

struct Image {  // straight RGBA, top row first
  int w = 0, h = 0;
  std::vector<uint8_t> rgba;
  explicit operator bool() const { return w > 0; }
};

// The HUD's typeface (fonts.wtd's font1, laid out by fonts.dat).
struct Font {
  static constexpr int kCellW = 64, kCellH = 80, kColumns = 16;
  Image sheet;
  float fine = 1;  // the sheet's pixels to one of the game's own (a mod's may be finer)
  // Letters, and the digits of the money and ammo display: character to
  // {cell, width in the sheet's pixels}.
  std::map<uint32_t, std::array<int, 2>> letters, digits;
};

struct Files {
  std::map<int, Weapon> weapons;       // by the game's weapon number
  std::map<std::string, Image> icons;  // by model
  Image fists, thrown, parachute;
  Image rough;  // TLAD's: the scratched lines around its radar
  // The radio stations' logos by texture name (radiohud.dat has them), grey
  // and coloured, without their black background.
  std::map<std::string, Image> logos;
  Font font;
};

// Reads them for an episode (0 IV, 1 TLAD, 2 TBoGT), a mod's where one is
// installed. read_path: where the game would read a file named below its
// folder ("pc\\textures\\hud.wtd"); own_path: the game's own file, for what a
// mod's does not have. added: the archives that mods add to the game's, of
// two with the same file the later one's counts.
// game_key: the 32 bytes of the archives' key, from the game itself. Null,
// with `error` saying why, when the wheel cannot be drawn.
std::shared_ptr<const Files> ReadFiles(int episode, const std::function<std::string(const std::string&)>& read_path,
                                       const std::function<std::string(const std::string&)>& own_path,
                                       const std::vector<std::string>& added, const uint8_t game_key[32], std::string* error);

// Whether 32 bytes are the archives' key.
bool IsGameKey(const uint8_t key[32]);

}  // namespace weapon_wheel
