// The weapon wheel's rules (GTAIV_WEAPON_WHEEL), without the game or a
// pad: when a held button opens it, which part a stick or the mouse points
// at, and what the weapons' data says about them. weapon_wheel.cpp reads
// the game and the input into these; tests/weapon_wheel_test.cpp checks them.
#pragma once

#include <algorithm>
#include <cctype>
#include <cmath>
#include <cstdint>
#include <cstdlib>
#include <map>
#include <string>
#include <string_view>

namespace weapon_wheel {

// ---- the button

// A button that opens the wheel while it is held and keeps its own job when
// it is only pressed: that press reaches the game when the button is let go
// (kPulseMs long), as only then is it known to be one.
class HoldButton {
 public:
  static constexpr uint32_t kHoldMs = 180, kPulseMs = 90;

  // Once per reading of the button. can_open: whether the wheel may open or
  // stay open now. Returns what the game is to see of the button.
  bool Update(bool down, bool can_open, uint32_t now) {
    switch (state_) {
      case State::kIdle:
        if (now - pulse_from_ < kPulseMs && pulsing_) {
          if (!down) return true;
        } else {
          pulsing_ = false;
        }
        if (!down) return false;
        if (!can_open) {
          state_ = State::kThrough;
          return true;
        }
        state_ = State::kPending;
        since_ = now;
        return false;
      case State::kPending:
        if (!down) {
          state_ = State::kIdle;
          pulsing_ = true;
          pulse_from_ = now;
          return true;
        }
        if (!can_open) {  // (a cutscene began, say): the game's again
          state_ = State::kThrough;
          return true;
        }
        if (now - since_ >= kHoldMs) state_ = State::kOpen;
        return false;
      case State::kOpen:
        if (!down) state_ = State::kIdle;
        else if (!can_open) state_ = State::kSpent;
        return false;
      case State::kSpent:  // the wheel was shut under it: not a new press
        if (!down) state_ = State::kIdle;
        return false;
      case State::kThrough:
        if (!down) state_ = State::kIdle;
        return down;
    }
    return down;
  }
  // The game's after all, until it is let go: it is held for something of
  // the game's own (the d-pad's quick swap). Not once the wheel is open.
  // Returns whether the game sees it down.
  bool GiveBack() {
    if (state_ == State::kPending) state_ = State::kThrough;
    return state_ == State::kThrough;
  }
  bool open() const { return state_ == State::kOpen; }
  // The last Update ended a short press.
  bool tapped(uint32_t now) const { return pulsing_ && pulse_from_ == now; }
  void Reset() { *this = {}; }

 private:
  enum class State { kIdle, kPending, kOpen, kSpent, kThrough };
  State state_ = State::kIdle;
  uint32_t since_ = 0, pulse_from_ = 0;
  bool pulsing_ = false;
};

// Whether a hint on screen (the game's text, 16 bits a character, at most
// `most` of them) asks for the pad's button the wheel is on: LB by its own
// name or by its job on foot.
template <typename Read>
bool HintNamesButton(Read&& character, int most) {
  std::string text;
  for (int i = 0; i < most; i++) {
    const uint32_t ch = character(i);
    if (!ch) break;
    text += ch < 0x80 ? char(ch) : '?';
  }
  return text.find("~PAD_LB~") != text.npos || text.find("~INPUT_PICKUP~") != text.npos;
}

// ---- the parts

// The game's weapon slots (GET_WEAPONTYPE_SLOT; their names are at 00F3ED98).
enum Slot { kUnarmed, kMelee, kHandgun, kShotgun, kSmg, kRifle, kSniper, kHeavy, kThrown, kSpecial, kParachute };

// The wheel's eight parts, clockwise from the top.
constexpr int kParts = 8;
constexpr int kPartSlot[kParts] = {kHandgun, kSmg, kRifle, kSniper, kMelee, kShotgun, kHeavy, kThrown};
constexpr int kHandPart = 4;  // shared by all without rounds:
constexpr int kHands = 3, kHandSlot[kHands] = {kUnarmed, kMelee, kParachute};

// The part of a slot, -1 for one that has none.
constexpr int PartOfSlot(int slot) {
  for (int hand : kHandSlot)
    if (hand == slot) return kHandPart;
  for (int i = 0; i < kParts; i++)
    if (kPartSlot[i] == slot) return i;
  return -1;
}

// The next of the hand part's (weapon numbers, below 0: not carried) after
// `hand`, to the right or, with `way` below 0, to the left. The fists are
// always there.
constexpr int NextHand(const int (&carried)[kHands], int hand, int way) {
  do hand = (hand + (way < 0 ? kHands - 1 : 1)) % kHands;
  while (carried[hand] < 0);
  return hand;
}

// The part a direction points at (x right, y up), -1 when it is too short.
inline int PartAt(float x, float y, float least) {
  if (x * x + y * y < least * least) return -1;
  const float turn = std::atan2(x, y) / (2 * 3.14159265f);  // 0 up, clockwise
  return int(std::floor(turn * kParts + kParts + 0.5f)) % kParts;
}

// The same with `now` chosen: a little past its edge it stays, so that a
// shaking hand between two parts does not go back and forth.
inline int PartAt(float x, float y, float least, int now) {
  const int part = PartAt(x, y, least);
  if (part < 0 || now < 0 || part == now) return part;
  float past = std::atan2(x, y) / (2 * 3.14159265f) * kParts - float(now);
  past -= kParts * std::round(past / kParts);  // from the middle of `now`, in parts
  return std::fabs(past) < 0.5f + 0.08f ? now : part;
}

// The radio wheel's places: `count` of them, the first ("Radio Off") at the
// bottom, the stations on from it clockwise. The one a direction points at,
// `now` kept a little past its edge as above; -1 when it is too short.
inline int PlaceAt(float x, float y, float least, int count, int now) {
  if (count <= 0 || x * x + y * y < least * least) return -1;
  const float at = (std::atan2(x, y) / (2 * 3.14159265f) + 0.5f) * float(count);  // 0..count
  if (now >= 0 && now < count) {
    float past = at - float(now);
    past -= float(count) * std::round(past / float(count));
    if (std::fabs(past) < 0.5f + 0.08f) return now;
  }
  return int(std::floor(at + 0.5f)) % count;
}

// The mouse as a stick: its motion adds up, held within a circle, so that
// turning back takes effect at once.
struct MouseStick {
  static constexpr float kRadius = 90, kLeast = 30;  // units of motion
  float x = 0, y = 0;
  void Move(float dx, float dy) {  // dy down, as the mouse gives it
    x += dx;
    y -= dy;
    const float d = std::hypot(x, y);
    if (d > kRadius) {
      x *= kRadius / d;
      y *= kRadius / d;
    }
  }
};

// What a short press of Tab takes in hand: the weapon away, or the last one
// out again, if it is still carried. -1: nothing changes.
constexpr int TapTakes(int in_hand, int last, bool last_carried) {
  if (in_hand > 0) return 0;
  return last > 0 && last_carried ? last : -1;
}

// ---- the weapons (WeaponInfo.xml)

struct Weapon {
  int slot = -1;
  std::string model;  // its pictures' file
  float damage = 0, range = 0;
  float stray = -1;  // how far a shot can stray, below 0 if not given
  int pellets = 0;   // of a shotgun, 0 if not given
  int clip = 0;      // rounds in a magazine, 0 if it has none
};

// The game's number for a weapon's name in WeaponInfo.xml, -1 for others.
inline int WeaponNumber(std::string_view name) {
  static constexpr const char* kNames[] = {"UNARMED", "BASEBALLBAT", "POOLCUE", "KNIFE", "GRENADE", "MOLOTOV", "ROCKET",
                                           "PISTOL", nullptr, "DEAGLE", "SHOTGUN", "BARETTA", "MICRO_UZI", "MP5", "AK47",
                                           "M4", "SNIPERRIFLE", "M40A1", "RLAUNCHER", "FTHROWER", "MINIGUN"};
  std::string up(name);
  for (char& c : up) c = char(std::toupper(static_cast<unsigned char>(c)));
  for (int i = 0; i < int(sizeof kNames / sizeof *kNames); i++)
    if (kNames[i] && up == kNames[i]) return i;
  if (up.rfind("EPISODIC_", 0) == 0) {
    const int n = std::atoi(up.c_str() + 9);
    if (n >= 1 && n <= 24) return 20 + n;
  }
  return -1;
}

// `name="value"` inside a tag.
inline std::string Attribute(std::string_view tag, std::string_view name) {
  for (size_t at = tag.find(name); at != tag.npos; at = tag.find(name, at + 1)) {
    if (at && !std::isspace(static_cast<unsigned char>(tag[at - 1]))) continue;
    size_t i = at + name.size();
    if (i + 1 < tag.size() && tag[i] == '=' && tag[i + 1] == '"') {
      const size_t end = tag.find('"', i + 2);
      if (end != tag.npos) return std::string(tag.substr(i + 2, end - i - 2));
    }
  }
  return {};
}

// Reads a WeaponInfo.xml over what `weapons` has (an episode's file changes
// and adds to the game's own).
inline void ReadWeaponInfo(std::string_view xml, std::map<int, Weapon>* weapons) {
  static constexpr const char* kSlots[] = {"UNARMED", "MELEE", "HANDGUN", "SHOTGUN", "SMG", "RIFLE", "SNIPER",
                                           "HEAVY", "THROWN", "SPECIAL", "PARACHUTE"};
  int number = -1;
  bool explosive = false;  // most of its damage is the explosion's
  Weapon w;
  auto done = [&] {
    if (number >= 0 && w.slot >= 0) (*weapons)[number] = w;
    number = -1;
    w = {};
  };
  for (size_t i = xml.find('<'); i != xml.npos; i = xml.find('<', i + 1)) {
    if (xml.substr(i, 4) == "<!--") {
      i = xml.find("-->", i);
      if (i == xml.npos) break;
      continue;
    }
    const size_t end = xml.find('>', i);
    if (end == xml.npos) break;
    const std::string_view tag = xml.substr(i, end - i);
    auto is = [&](std::string_view name) {
      return tag.size() > name.size() && tag.substr(1, name.size()) == name &&
             (tag.size() == name.size() + 1 || std::isspace(static_cast<unsigned char>(tag[name.size() + 1])) ||
              tag[name.size() + 1] == '/');
    };
    auto number_of = [&](std::string_view name) { return float(std::atof(Attribute(tag, name).c_str())); };
    if (is("weapon")) {
      done();
      number = WeaponNumber(Attribute(tag, "type"));
    } else if (is("/weapon")) {
      done();
    } else if (number < 0) {
      continue;
    } else if (is("data")) {
      const std::string slot = Attribute(tag, "slot");
      for (int s = 0; s < int(sizeof kSlots / sizeof *kSlots); s++)
        if (slot == kSlots[s]) w.slot = s;
      w.range = number_of("weaponrange");
      w.clip = int(number_of("clipsize"));
      explosive = Attribute(tag, "damagetype") == "EXPLOSIVE";
    } else if (is("damage")) {
      // (fps: through a sniper rifle's scope.)
      if (!explosive) w.damage = std::max(number_of("base"), number_of("fps"));
    } else if (is("aiming")) {
      const bool scope = !Attribute(tag, "accuracyfps").empty();
      if (scope || !Attribute(tag, "accuracy").empty()) w.stray = number_of(scope ? "accuracyfps" : "accuracy");
      w.pellets = int(number_of("pellets"));
    } else if (is("assets")) {
      w.model = Attribute(tag, "model");
      for (char& c : w.model) c = char(std::tolower(static_cast<unsigned char>(c)));
    }
    i = end;
  }
  done();
}

// The bars (0..1): damage, accuracy, range; below 0 where the game's data has
// no such value. All from WeaponInfo.xml, as the game itself uses it; only
// their scales are chosen, so that its weapons spread over the bars. There is
// none for the fire rate: the data's timebetweenshots is for shots from
// vehicles, on foot the weapon's animation sets the pace.
struct Bars {
  float v[3] = {-1, -1, -1};
};
inline Bars BarsOf(const Weapon& w) {
  auto unit = [](float x) { return std::clamp(x, 0.04f, 1.0f); };
  Bars b;
  // A player's shotgun fires 16 pellets, or as many as the data says, each
  // with the damage given (009D5AB5).
  const int pellets = w.slot != kShotgun ? 1 : w.pellets > 0 ? w.pellets : 16;
  if (w.damage > 0) b.v[0] = unit(std::sqrt(w.damage * float(pellets) / 400.0f));
  // "accuracy" is how far a shot can stray (009CEAB0): 0 is dead on. With
  // several pellets it is the width of their spray, not to be compared.
  if (pellets == 1 && w.stray >= 0) b.v[1] = unit(1 / (1 + w.stray));
  if (w.range > 0) b.v[2] = unit(std::sqrt(w.range / 200.0f));
  return b;
}
// Weapons with a damage in the data: a launcher's is its explosion's, which
// is not there.
inline bool HasBars(const Weapon& w) { return w.slot >= kHandgun && w.slot <= kHeavy && w.damage > 0; }

// The rounds as the game's own display has them: those outside the
// magazine, and those in it. in_clip: -1 where the game does not say (a
// weapon not in hand): a full one.
struct Ammo {
  int rest = 0, clip = -1;  // clip -1: only one number (thrown weapons)
};
constexpr Ammo AmmoOf(int total, int clip_size, int in_clip, int slot) {
  if (slot == kThrown || clip_size <= 0) return {total, -1};
  const int clip = in_clip >= 0 && in_clip <= total ? in_clip : (total < clip_size ? total : clip_size);
  return {total - clip, clip};
}

// ---- the names

// A weapon's name by its model, in German for the German game, else in
// English. Null for a model that is not the game's.
inline const char* NameOf(std::string_view model, bool german) {
  struct Name {
    const char *model, *en, *de;
  };
  static constexpr Name kNames[] = {
      {"", "Unarmed", "Unbewaffnet"},
      {"w_bat", "Baseball Bat", "Baseballschläger"},
      {"w_cue", "Pool Cue", "Billardstock"},
      {"w_knife", "Knife", "Messer"},
      {"w_grenade", "Grenades", "Granaten"},
      {"w_molotov", "Molotovs", "Molotow-Cocktails"},
      {"w_glock", "Pistol", "Pistole"},
      {"w_eagle", "Combat Pistol", "Combat-Pistole"},
      {"w_shotgun", "Pump Shotgun", "Schrotflinte"},
      {"w_pumpshot", "Combat Shotgun", "Combat-Schrotflinte"},
      {"w_uzi", "Micro SMG", "Micro SMG"},
      {"w_mp5", "SMG", "SMG"},
      {"w_ak47", "Assault Rifle", "Sturmgewehr"},
      {"w_m4", "Carbine Rifle", "Karabiner"},
      {"w_psg1", "Combat Sniper", "Combat-Präzisionsgewehr"},
      {"w_rifle", "Sniper Rifle", "Präzisionsgewehr"},
      {"rpg", "RPG", "Raketenwerfer"},
      {"w_e1_cuehalf", "Pool Cue", "Billardstock"},
      {"w_e1_cue", "Pool Cue", "Billardstock"},
      {"w_e1_glauncher", "Grenade Launcher", "Granatwerfer"},
      {"w_e1_sweeper", "Assault Shotgun", "Sturm-Schrotflinte"},
      {"w_e1_sawnoff", "Sawn-Off Shotgun", "Abgesägte Schrotflinte"},
      {"w_e1_cz75", "Automatic 9mm", "9mm Automatik"},
      {"w_e1_pipebomb", "Pipe Bombs", "Rohrbomben"},
      {"w_e2_glauncher", "Grenade Launcher", "Granatwerfer"},
      {"w_e2_44amag", "Pistol .44", "Pistole .44"},
      {"w_e2_eagle", "Combat Pistol", "Combat-Pistole"},
      {"w_e2_aa12_exp", "Explosive Shotgun", "Explosiv-Schrotflinte"},
      {"w_e2_aa12", "Automatic Shotgun", "Automatik-Schrotflinte"},
      {"w_e2_p90", "Assault SMG", "Sturm-SMG"},
      {"w_e2_uzi", "Gold SMG", "Goldene SMG"},
      {"w_e2_m249", "Advanced MG", "Schweres MG"},
      {"w_e2_dsr1", "Advanced Sniper", "Schweres Präzisionsgewehr"},
      {"w_e2_stickybomb", "Sticky Bombs", "Haftbomben"},
  };
  for (const Name& n : kNames)
    if (model == n.model) return german ? n.de : n.en;
  return nullptr;
}

// The world's sound under a wheel that is `open` (0..1): its volume in dB, its
// pitch in cents and its low-pass filter in Hz (from 23900, none).
inline float WorldVolume(float open) { return -10.0f * open; }
inline int WorldPitch(float open) { return int(std::lround(-1200.0f * open)); }
inline uint16_t WorldLowPass(float open) {
  return uint16_t(std::lround(23900.0f * std::pow(1500.0f / 23900.0f, std::clamp(open, 0.0f, 1.0f))));
}

// How far the world's sound is down (0..1). A quick pick leaves it alone: it
// goes down only under a wheel held a moment, and comes and goes slower than
// the picture, so that one pick after the other does not make it pump.
class SoundFade {
 public:
  static constexpr float kWait = 0.2f, kDown = 0.3f, kUp = 0.3f;  // seconds
  void Update(bool open, float seconds) {
    held_ = open ? held_ + seconds : 0;
    if (!open) at_ = std::max(0.0f, at_ - seconds / kUp);
    else if (at_ > 0 || held_ >= kWait) at_ = std::min(1.0f, at_ + seconds / kDown);
  }
  void Reset() { at_ = held_ = 0; }
  float now() const { return at_ * at_ * (3 - 2 * at_); }

 private:
  float at_ = 0, held_ = 0;
};

// How fast the animations of a weapon change run (1: as the game has them),
// asked for `rate`. `step`: a frame's seconds. The weapon leaves or comes to
// the hand at a mark, 6 of the animation's frames (30 a second) or more before
// its end. The game misses a mark in the very frame the animation ends and
// plays it all again: so at low frame rates no more than half of the 6 go by
// in a frame.
inline float SwapRate(float rate, float step) {
  return step > 0 ? std::clamp(rate, 1.0f, std::max(1.0f, 3 / (30 * step))) : rate;
}

}  // namespace weapon_wheel
