// Draws the weapon wheel without the game, from the player's game files:
//   weapon_wheel_preview <game folder> <episode 0-2> <width> <height> <out.ppm> [part] [picture.rgb]
// (on a grey picture, or on one of that size, 8 bits a channel). Build:
//   clang++ -std=c++20 -O2 -Isrc tools/weapon_wheel_preview.cpp src/weapon_wheel_files.cpp
//     src/weapon_wheel_draw.cpp -lz -o weapon_wheel_preview
#include <chrono>
#include <cstdio>
#include <cstdlib>
#include <filesystem>
#include <fstream>

#include "weapon_wheel_draw.h"

using namespace weapon_wheel;

int main(int argc, char** argv) {
  if (argc < 6) return 2;
  const std::string dir = argv[1];
  const int episode = std::atoi(argv[2]), w = std::atoi(argv[3]), h = std::atoi(argv[4]);
  uint8_t key[32] = {};
  std::ifstream exe(dir + "/GTAIV.exe", std::ios::binary);
  exe.seekg(0xC95FD8);  // (GTAIV.exe 1.0.8.0)
  exe.read(reinterpret_cast<char*>(key), 32);
  if (!IsGameKey(key)) return std::puts("not GTAIV.exe 1.0.8.0"), 1;
  std::string error;
  using Clock = std::chrono::steady_clock;
  auto ms = [](Clock::time_point from) { return std::chrono::duration<double, std::milli>(Clock::now() - from).count(); };
  auto t = Clock::now();
  auto own = [&](std::string p) {
    for (char& c : p) if (c == '\\') c = '/';
    return dir + "/" + p;
  };
  // WHEEL_MOD: a mod's folder, laid out as the game's; its .img files at the
  // top are added to the game's.
  const char* mod = std::getenv("WHEEL_MOD");
  std::vector<std::string> added;
  if (mod)
    for (const auto& f : std::filesystem::directory_iterator(mod))
      if (f.path().extension() == ".img") added.push_back(f.path().string());
  const auto files = ReadFiles(episode, [&](const std::string& p) {
    const std::string game = own(p), modded = mod ? mod + game.substr(dir.size()) : "";
    return mod && std::filesystem::exists(modded) ? modded : game;
  }, own, added, key, &error);
  if (!files) return std::puts(error.c_str()), 1;
  std::printf("read in %.0f ms: %zu weapons, %zu icons, %zu letters, %zu digits\n", ms(t), files->weapons.size(),
              files->icons.size(), files->font.letters.size(), files->font.digits.size());
  for (const auto& [n, weapon] : files->weapons) {
    const Bars b = BarsOf(weapon);
    const char* name = NameOf(weapon.model, false);
    std::printf("%2d slot %2d %-16s icon %d clip %3d  %5.2f %5.2f %5.2f  %s\n", n, weapon.slot, weapon.model.c_str(),
                int(files->icons.count(weapon.model)), weapon.clip, b.v[0], b.v[1], b.v[2], name ? name : "-");
  }
  static constexpr int kGuns[3][kParts] = {{7, 13, 15, 17, 3, 11, 18, 4}, {27, 12, 14, 17, 24, 26, 21, 28}, {29, 33, 34, 35, 0, 31, 21, 36}};
  View v;
  v.episode = episode;
  v.german = false;
  v.part = argc > 6 ? std::atoi(argv[6]) : 2;
  for (int i = 0; i < kParts; i++) {
    v.weapon[i] = kGuns[episode][i];
    const Weapon& weapon = files->weapons.at(v.weapon[i]);
    v.ammo[i] = AmmoOf(170 - 20 * i, weapon.clip, -1, weapon.slot);
  }
  v.hand_of = episode < 2 ? 2 : 1;
  v.hand_at = v.hand_of;
  // WHEEL_HAND: what the hand part has and how many there are ("41 2 2": the
  // parachute, the second of two); WHEEL_WORN: the parachute is on the back;
  // WHEEL_EMPTY: nothing else is carried.
  if (const char* hand = std::getenv("WHEEL_HAND"))
    std::sscanf(hand, "%d %d %d", &v.weapon[kHandPart], &v.hand_at, &v.hand_of);
  v.parachute = std::getenv("WHEEL_WORN") != nullptr;
  if (std::getenv("WHEEL_EMPTY"))
    for (int i = 0; i < kParts; i++)
      if (i != kHandPart) v.weapon[i] = -1;
  std::vector<uint8_t> out(size_t(w) * size_t(h) * 3, 110);
  if (argc > 7) std::ifstream(argv[7], std::ios::binary).read(reinterpret_cast<char*>(out.data()), std::streamsize(out.size()));
  auto lay = [&](const Picture& p) {
    for (int y = 0; y < p.h; y++)
      for (int x = 0; x < p.w; x++) {
        if (x + p.x < 0 || y + p.y < 0 || x + p.x >= w || y + p.y >= h) continue;
        const uint8_t* from = &p.rgba[(size_t(y) * size_t(p.w) + size_t(x)) * 4];
        uint8_t* to = &out[(size_t(y + p.y) * size_t(w) + size_t(x + p.x)) * 3];
        for (int k = 0; k < 3; k++) to[k] = uint8_t(from[k] + to[k] * (255 - from[3]) / 255);
      }
  };
  auto save = [&] {
    std::FILE* f = std::fopen(argv[5], "wb");
    if (!f) return 1;
    std::fprintf(f, "P6\n%d %d\n255\n", w, h);
    std::fwrite(out.data(), 1, out.size(), f);
    std::fclose(f);
    return 0;
  };
  // WHEEL_RADIO: the radio wheel, with this station chosen (0: off);
  // WHEEL_NAME: its name.
  if (const char* radio = std::getenv("WHEEL_RADIO")) {
    static constexpr const char* kLogos[] = {"beat", "vladivostok", "wktt", "fusion", "k109", "tuffgong", "theclassics",
                                             "thevibe", "plr", "electrochoc", "if99", "jnr", "lchc", "lrr", "massiveb",
                                             "radiobroker", "thejourney", "sanjuan", "integrity", "independence", "vicecityfm",
                                             "selfactualizationfm", "ramjamfm"};
    RadioView r;
    r.episode = episode;
    r.places.resize(1);
    auto add = [&](const std::string& logo) { r.places.push_back({logo + "_bw", logo + "_col"}); };
    for (const char* logo : kLogos) add(logo);
    r.place = std::atoi(radio);
    const char* name = std::getenv("WHEEL_NAME");
    r.name = !r.place ? "Radio Off" : name ? name : "Station";
    std::printf("%zu logos\n", files->logos.size());
    t = Clock::now();
    const Picture wheel = DrawRadio(*files, r, w, h);
    std::printf("radio wheel %dx%d in %.1f ms\n", wheel.w, wheel.h, ms(t));
    lay(wheel);
    return save();
  }
  t = Clock::now();
  const Picture wheel = DrawWheel(*files, v, w, h);
  std::printf("wheel %dx%d in %.1f ms\n", wheel.w, wheel.h, ms(t));
  t = Clock::now();
  const Picture stats = DrawStats(*files, v, w, h);
  std::printf("bars %dx%d in %.1f ms\n", stats.w, stats.h, ms(t));
  lay(wheel);
  lay(stats);
  return save();
}
