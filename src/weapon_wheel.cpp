// The weapon and the radio wheel (GTAIV_WEAPON_WHEEL, off by default). The
// weapon wheel: on foot, holding
// LB / L1 or Tab slows the game and shows the player's weapons in a ring;
// the right stick or the mouse points at one, letting go takes it in hand.
// D-pad left and right, or the mouse's wheel, go between the fists and the
// melee weapon. A short press of LB / L1 stays the game's own; one of Tab,
// which has no job there, puts the weapon away and takes it out again. (In
// TLAD it has one, the list of the club's members, and keeps it.)
//
// Once a frame, from the main loop, the game is asked through its own
// script commands whether the wheel may open and what the player carries.
// While it is open the pad's and the mouse's input for it is kept from the
// game (SetPadFilter, SetPointerFilter), the scene is dimmed under the HUD
// (SetPresentDim), and the wheel is drawn on the finished frame
// (SetPresentLayers) from the player's own game files (weapon_wheel_files.h).
//
// The radio wheel is its like in a
// vehicle with a radio: holding d-pad left or Q shows the stations in a
// ring, with the game's own logos. The one rested on for a second is tuned
// in, the one chosen when it is let go too; the first place turns the radio
// off. A short press stays the game's own (d-pad left the station before,
// Q the next weapon); the d-pad held long, the game's own way to turn the
// radio off, opens the wheel instead. Driving and shooting go on under it.
// The game silences the radio in slow motion: not in this one
// (GtaivRadioWheelShown, now_playing.cpp).
//
// With the wheel on, the player also changes weapons faster, however the
// weapon was chosen: the game's own animations take 1.4 to 2.1 seconds to put
// one away and draw the next. They run faster, and the next is drawn as soon
// as the hand is free, from where it is (SwapFaster, hook_00CB9B97).
//
//   GTAIV_WEAPON_WHEEL_SLOW=<percent>  the game's speed under them (20)
//   GTAIV_WEAPON_SWAP_SPEED=<percent>  how fast they run (225; 100: as the game has them)

#include <algorithm>
#include <atomic>
#include <cctype>
#include <chrono>
#include <cmath>
#include <cstdint>
#include <cstdlib>
#include <cstring>
#include <fstream>
#include <future>
#include <initializer_list>
#include <memory>
#include <mutex>
#include <string>
#include <vector>

#include "hook_util.h"
#include "option.h"
#include "runtime/hle/input_state.h"
#include "runtime/hle/kernel32_state.h"
#include "runtime/hle/xinput.h"
#include "runtime/lifted.h"
#include "runtime/log.h"
#include "runtime/present_layers.h"
#include "runtime/runtime.h"
#include "script_natives.h"
#include "weapon_wheel_draw.h"

namespace recomp::gen {

std::vector<std::string> UpdateFolderArchives(uint32_t episode);  // update_folder.cpp
uint32_t GtaivTextKey(const std::string& label);  // now_playing.cpp
std::string GtaivGuestText(uint32_t at, uint32_t max);
std::string GtaivSongPlaying(Ctx& c, uint32_t base);

using namespace hook;
using namespace weapon_wheel;

namespace {

using natives::kOut;

enum Command : uint32_t {
  GET_PLAYER_ID = 0x62E319C6,
  CONVERT_INT_TO_PLAYERINDEX = 0x5996315E,
  GET_PLAYER_CHAR = 0x511454A9,
  IS_PLAYER_PLAYING = 0x08274BA4,
  IS_PLAYER_CONTROL_ON = 0x30CD2F1F,
  IS_PAUSE_MENU_ACTIVE = 0x6C4568A7,
  IS_SCREEN_FADED_OUT = 0x59EE3A11,
  IS_CHAR_IN_ANY_CAR = 0x71184DA3,
  IS_CHAR_GETTING_IN_TO_A_CAR = 0x5C8C2E39,
  IS_CHAR_SWIMMING = 0x75D21B78,
  GET_CURRENT_CHAR_WEAPON = 0x5AB8289F,
  SET_CURRENT_CHAR_WEAPON = 0x6CF44DD6,
  GET_CHAR_WEAPON_IN_SLOT = 0x74EC7580,
  GET_AMMO_IN_CHAR_WEAPON = 0x23E140A9,
  GET_AMMO_IN_CLIP = 0x612C748F,
  SHAKE_PAD = 0x66CC16BD,
  IS_MINIGAME_IN_PROGRESS = 0x68F06A02,
  IS_NETWORK_SESSION = 0x6E2B38F3,
  IS_PED_RAGDOLL = 0x3E251ADE,
  IS_PED_CLIMBING = 0x66F5118F,
  IS_PLAYER_CLIMBING = 0x3BF5404E,
  IS_CHAR_IN_AIR = 0x23C15141,
  GET_CHAR_DRAWABLE_VARIATION = 0x1A1A6D83,
  GET_STRING_FROM_HASH_KEY = 0x16E14EA4,
};

constexpr gaddr kTimeScale = 0x00F2E090;      // the game's speed, and at +4 its copy (SET_TIME_SCALE sets both)
constexpr gaddr kWorldSounds = 0x010F5540;    // the audio category GAME_WORLD: all but the radio, the menus and cutscenes
constexpr gaddr kOtherRadios = 0x010F5528;    // POSITIONED_RADIO: the radios of other cars, shops and flats
constexpr uint32_t kCategoryVolume = 0x28;    // its volume, dB
constexpr uint32_t kCategoryLowPass = 0x46;   // its low-pass filter, Hz
constexpr uint16_t kNoLowPass = 0x5D5C;       // (as the game starts it)
constexpr gaddr kShowHud = 0x011FD1EC;        // DISPLAY_HUD's: 0 leaves the radar and the subtitles
constexpr gaddr kShowRadar = 0x011FD1EF;      // DISPLAY_RADAR's
// The hint box: its text (IS_THIS_HELP_MESSAGE_BEING_DISPLAYED compares it)
// and, behind that, whether it is shown.
constexpr gaddr kHintText = 0x00F38668 + 0x4B0, kHintShown = 0x00F38668 + 0x9A8;
constexpr int kObjectInHand = 46;             // the weapon number of a picked up object
constexpr gaddr kPhoneOut = 0x01792CB6;       // the phone is in the player's hand
constexpr gaddr kEpisode = 0x0112D754;        // 0 IV, 1 TLAD, 2 TBoGT
constexpr gaddr kLanguage = 0x010FC138;       // language.h's GameLanguage
constexpr gaddr kArchiveKey = 0x01095FD8;     // in the game's data, 0xC95FD8 in its file
constexpr gaddr kDrawPlayerPart = 0x012CEBB0; // SET_DRAW_PLAYER_COMPONENT's: a byte for each part of the player's model
constexpr uint32_t kBackPart = 8;             // the one TBoGT has the parachute in
constexpr uint32_t kPedNoSwitch = 0x264;      // CPed: bit 31 BLOCK_PED_WEAPON_SWITCHING

constexpr gaddr kMenuAudio = 0x011791F8, kPlayMenuSound = 0x0081CAD0;  // ecx: the first; (name)

// The player's radio (the object of 008102C0, its update): what it does (0
// off, 1 starting, 2 playing, 3 going off, 4 between stations), the station
// (0xFF none), the one it is going to, the last one, the one asked for
// (RETUNE_RADIO_TO_STATION_INDEX's, 0xFE none), whether the player's vehicle
// has a radio and whether it listens to the player, and the vehicle.
constexpr gaddr kRadio = 0x01171F48;
constexpr uint32_t kRadioState = 0x6C, kRadioStation = 0x74, kRadioGoingTo = 0x78, kRadioLast = 0x7C, kRadioAsked = 0x80,
                   kRadioInVehicle = 0x84, kRadioListens = 0x89, kRadioVehicle = 0x28;
constexpr uint32_t kVehicleRadioOff = 0xD8B;     // CVehicle: the player turned it off
constexpr gaddr kRadioByName = 0x00810250;       // thiscall (name): "OFF" turns it off
constexpr gaddr kNameOff = 0x00D7DE58;
constexpr gaddr kStationCount = 0x007D6BF0;      // those that can be tuned in
constexpr gaddr kStations = 0x0112E068;
constexpr gaddr kRadioHudShown = 0x011F8140, kRadioHudOff = 0x00894F10;  // the game's own row of logos; (at once)
constexpr gaddr kRadioHudRecords = 0x011F8110;   // radiohud.dat's lines (fixes.cpp)
constexpr uint32_t kRestMs = 1000;               // on a station before it is tuned in

// Real time to open, and to close.
constexpr float kOpenSeconds = 0.13f, kCloseSeconds = 0.10f;

// Guest stack taken below the main loop's: a command's context, then a
// sound's name.
constexpr uint32_t kName = natives::kSize, kFrame = kName + 0x40;

gaddr Handler(Ctx& c, Command command) {
  struct Known {
    uint32_t hash;
    gaddr handler;
  };
  static Known known[32];
  static int count = 0;
  for (int i = 0; i < count; i++)
    if (known[i].hash == command) return known[i].handler;
  const gaddr handler = natives::Find(c, command);
  if (!handler) WarnF("gtaiv: weapon wheel: no command %08X\n", uint32_t(command));
  if (count < 32) known[count++] = {command, handler};
  return handler;
}
uint32_t Native(Ctx& c, uint32_t base, Command command, std::initializer_list<uint32_t> args) {
  const gaddr handler = Handler(c, command);
  return handler ? natives::Call(c, base, handler, args) : 0;
}
bool Flag(Ctx& c, uint32_t base, Command command, std::initializer_list<uint32_t> args) {
  return (Native(c, base, command, args) & 0xFF) != 0;
}
uint32_t Out(Ctx& c, uint32_t base, Command command, uint32_t arg) {
  Wr32(base + kOut, 0);
  Native(c, base, command, {arg, base + kOut});
  return Rd32(base + kOut);
}

uint32_t NowMs() {
  return uint32_t(std::chrono::duration_cast<std::chrono::milliseconds>(
                      std::chrono::steady_clock::now().time_since_epoch())
                      .count());
}

// Whether a time set ahead (0: none) is still to come.
bool Before(uint32_t now, uint32_t until) { return until && int32_t(until - now) > 0; }

bool On() {
  static const bool on = OptionOn("GTAIV_WEAPON_WHEEL", false);
  return on;
}
float SlowTo() {
  static const float slow = [] {
    const char* e = std::getenv("GTAIV_WEAPON_WHEEL_SLOW");
    const float v = e && *e ? float(std::atof(e)) / 100 : 0.2f;
    return std::clamp(v, 0.05f, 1.0f);
  }();
  return slow;
}

float SwapSpeed() {
  static const float speed = [] {
    const char* e = std::getenv("GTAIV_WEAPON_SWAP_SPEED");
    const float v = e && *e ? float(std::atof(e)) / 100 : 2.25f;
    return std::clamp(v, 1.0f, 4.0f);
  }();
  return speed;
}

// ---- the input, from the game's thread (pads) and the main thread (mouse)

std::atomic<bool> g_may_open{false};  // the wheel may stay open
std::atomic<bool> g_may_start{false};  // and may open
std::atomic<bool> g_lb_taken{false};   // a hint on screen asks for LB: the game's own
std::atomic<bool> g_shown{false};     // it is open
// The same of the radio wheel; shown: until it has faded.
std::atomic<bool> g_radio_may_open{false}, g_radio_may_start{false}, g_radio_open{false}, g_radio_shown{false};

struct Input {
  HoldButton pad[4], left[4];  // LB, d-pad left
  uint32_t pad_free_at = 0;    // until then the right stick is still the wheel's
  uint32_t aim_at = 0;         // until then LT is kept from the game
  uint16_t last_buttons[4] = {};
  int unread[4] = {};          // frames since the game last read it
  bool firing[4] = {};         // RT held
  float stick_x = 0, stick_y = 0;
  MouseStick mouse;
  bool mouse_moved = false;    // since it opened: it points, until the stick does
  int steps = 0;               // d-pad and mouse wheel, not yet taken
};
std::mutex g_input_mu;
Input g_input;

constexpr uint16_t kDpad = 0x000F, kLb = 0x0100, kDpadLeft = 0x0004, kDpadRight = 0x0008;
// What the game still gets of the buttons: Start, Back and A (sprint).
constexpr uint16_t kKeep = 0x0010 | 0x0020 | 0x1000;

void PadToGame(uint32_t index, uint8_t g[12]) {
  if (index >= 4) return;
  uint16_t buttons;
  int16_t rx, ry;
  std::memcpy(&buttons, g, 2);
  std::memcpy(&rx, g + 8, 2);
  std::memcpy(&ry, g + 10, 2);
  const uint32_t now = NowMs();
  std::lock_guard<std::mutex> l(g_input_mu);
  HoldButton& hold = g_input.pad[index];
  const bool was_open = hold.open();
  g_input.unread[index] = 0;
  g_input.firing[index] = g[3] > 30;
  const bool can = hold.open() ? g_may_open.load(std::memory_order_relaxed)
                               : g_may_start.load(std::memory_order_relaxed) &&
                                     !g_lb_taken.load(std::memory_order_relaxed);
  bool lb = hold.Update((buttons & kLb) != 0, can, now);
  // LB and a direction at once is the game's own quick swap.
  if (!lb && (buttons & kLb) && (buttons & kDpad)) lb = hold.GiveBack();
  const uint16_t pressed_now = buttons;
  const uint16_t pressed = buttons & uint16_t(~g_input.last_buttons[index]);
  g_input.last_buttons[index] = buttons;
  buttons = uint16_t(lb ? buttons | kLb : buttons & ~kLb);
  HoldButton& left = g_input.left[index];
  const bool radio_was_open = left.open();
  bool to_left = left.Update((pressed_now & kDpadLeft) != 0,
                             (left.open() ? g_radio_may_open : g_radio_may_start).load(std::memory_order_relaxed), now);
  if (!to_left && (pressed_now & kDpadLeft) && (pressed_now & kLb)) to_left = left.GiveBack();
  buttons = uint16_t(to_left ? buttons | kDpadLeft : buttons & ~kDpadLeft);
  if (radio_was_open && !left.open()) g_input.pad_free_at = (now + 200) | 1;
  if (left.open()) {  // (driving and shooting stay the game's)
    g_input.stick_x = rx / 32767.0f;
    g_input.stick_y = ry / 32767.0f;
  }
  if (was_open && !hold.open()) g_input.pad_free_at = (now + 200) | 1;  // (the stick swings back)
  if (hold.open()) {
    g_input.stick_x = rx / 32767.0f;
    g_input.stick_y = ry / 32767.0f;
    if (pressed & kDpadLeft) g_input.steps--;
    if (pressed & kDpadRight) g_input.steps++;
    buttons &= kKeep;
    g[3] = 0;  // (LT stays the game's: who aims goes on aiming)
  }
  if (hold.open() || left.open() || Before(now, g_input.pad_free_at)) {
    buttons &= uint16_t(~kDpad);
    std::memset(g + 8, 0, 4);
  }
  if (Before(now, g_input.aim_at)) g[2] = 0;
  std::memcpy(g, &buttons, 2);
}

std::atomic<bool> g_aim_down{false};  // the mouse's right button, as the player has it

bool PointerToGame(PointerInput kind, float a, float b) {
  if (kind == PointerInput::kButton || kind == PointerInput::kRelease) {
    // The right button goes on aiming under the wheel, as LT does.
    if (a == 3) g_aim_down = kind == PointerInput::kButton;
    return a != 3 && kind == PointerInput::kButton && g_shown.load(std::memory_order_relaxed) &&
           !g_radio_open.load(std::memory_order_relaxed);
  }
  if (!g_shown.load(std::memory_order_relaxed)) return false;
  std::lock_guard<std::mutex> l(g_input_mu);
  if (kind == PointerInput::kMotion) {
    g_input.mouse.Move(a, b);
    g_input.mouse_moved = true;
  } else if (kind == PointerInput::kWheel) {
    g_input.steps += a > 0 ? -1 : a < 0 ? 1 : 0;
  }
  return true;
}

// Tab in TLAD: kept from the game (from the main thread), which gets what
// HoldButton leaves of it (GtaivWeaponWheelFrame).
std::atomic<bool> g_tab_ours{false}, g_tab_down{false};

// Q in a vehicle, the same way; down: only from a press that was ours.
std::atomic<bool> g_q_ours{false}, g_q_down{false};

bool RadioKeyToGame(bool down) {
  static bool held = false;
  const bool was = g_q_down;
  if (down && !held)
    g_q_down = g_q_ours && !g_key_down[0x12] && !g_key_down[0x11] && !g_key_down[0x5B] && !g_key_down[0x5C];
  held = down;
  if (down) return g_q_down;
  g_q_down = false;
  return was;
}

bool KeyToGame(uint8_t vk, bool down) {
  if (vk == 0x51) return RadioKeyToGame(down);
  static bool taken = false;
  if (vk != 0x09) return false;
  if (down && !g_tab_down.load(std::memory_order_relaxed)) taken = g_tab_ours.load(std::memory_order_relaxed);
  g_tab_down = down;
  const bool was = taken;
  if (!down) taken = false;  // (a release goes where its press went)
  return was;
}

// Lets go of the aim for a moment, on the pad and with the mouse: through a
// rifle's scope the game takes no other weapon in hand before that.
constexpr uint32_t kAimOffMs = 250;

// ---- what is drawn, from the game's thread to the encoding thread

struct Shown {
  std::shared_ptr<const Files> files;
  View view;
  std::shared_ptr<const RadioView> radio;  // set: the radio wheel instead
  float alpha = 0;
};
std::mutex g_draw_mu;
Shown g_draw;

// The first picture takes 10 to 25 ms to draw, the next ones 2 to 4: on a
// thread of its own, so that none costs a frame. Until it is done the one before stays.
struct Drawn {
  std::shared_ptr<const Files> files;
  View view;
  std::shared_ptr<const RadioView> radio;
  int w = 0, h = 0;
  Picture pictures[2];
  bool Is(const Shown& s, int width, int height) const {
    return s.files == files && s.radio == radio && (radio || s.view == view) && width == w && height == h;
  }
};

Drawn Draw(Shown now, int w, int h) {
  // (One drawing at a time: Layers starts the next once it has the last.)
  static Memo memo;
  static std::shared_ptr<const Files> memo_of;
  if (memo_of != now.files) memo = {}, memo_of = now.files;
  Drawn d{now.files, now.view, now.radio, w, h, {}};
  d.pictures[0] = d.radio ? DrawRadio(*d.files, *d.radio, w, h, &memo) : DrawWheel(*d.files, d.view, w, h, &memo);
  if (!d.radio) d.pictures[1] = DrawStats(*d.files, d.view, w, h, &memo);
  return d;
}

int Layers(int w, int h, PresentLayer* out) {
  static Drawn drawn;
  static std::future<Drawn> next;
  static bool fresh = false;  // drawn since the wheel opened
  static uint64_t serial = 0;
  Shown now;
  {
    std::lock_guard<std::mutex> l(g_draw_mu);
    now = g_draw;
  }
  if (now.alpha <= 0) fresh = false;
  if (now.alpha <= 0 || !now.files || w < 320 || h < 240) return 0;
  if (next.valid() && next.wait_for(std::chrono::seconds(0)) == std::future_status::ready) {
    drawn = next.get();
    serial++;
  }
  if (drawn.Is(now, w, h)) fresh = true;
  else if (!next.valid()) next = std::async(std::launch::async, Draw, now, w, h);
  // Not the last wheel's picture on a new one, nor the weapons' on the radio.
  if (!fresh || !drawn.radio != !now.radio || drawn.w != w || drawn.h != h) return 0;
  int n = 0;
  for (const Picture& p : drawn.pictures) {
    PresentLayer& l = out[n++];
    l = {p.w ? p.rgba.data() : nullptr, p.w, p.h, p.x, p.y, serial, now.alpha};
  }
  return n;
}

// ---- the wheel

struct Wheel {
  std::shared_ptr<const Files> files;
  int files_of = -1;       // the episode they were read for
  bool open = false;
  float shown = 0;         // 0..1, eased
  View view;
  int carried[kHands] = {0, -1, -1};  // the hand part's: fists, melee weapon, parachute
  int hand = 0;              // which of them
  int in_hand = 0;           // the weapon when it opened
  int last = 0;              // the last weapon in hand, fists aside
  bool picked = false;       // something was chosen since
  uint8_t radar = 1;         // the radar's switch when the HUD was put off
  uint32_t ground_ms = 0;    // when the player last stood on something
  uint32_t swaps_fast = 0;   // the player's CPed, 0 online: its weapon changes are quicker
  bool settled = false;      // the player has the game in hand: no scene, no minigame
  bool own_speed = false;    // the game's speed is the wheel's
  float speed = 1;           // as last set
  SoundFade sound;
  uint32_t frames = 0, longest_ms = 0, timed_from = 0, timed_to = 0;  // since a wheel opened, for the log
  float work_ms = 0, usual_ms = 16.7f;                                 // and a frame without one
  bool tab_sent = false;     // the game has Tab down from here
  uint32_t aim_again = 0;    // when the mouse aims again, 0: it was not let go
  bool hud_off = false;
  uint8_t hud = 1;           // what the HUD's switch was
  uint32_t settled_from = 0; // since when `settled`, with the wheel gone and the HUD still off
  HoldButton tab;
  uint32_t last_ms = 0;

  // The radio wheel, when it is that one that is open or fading.
  bool radio = false;
  RadioView stations;
  std::vector<std::string> names;             // of its places
  std::shared_ptr<const RadioView> radio_shown;  // what is drawn: a new one for each change
  uint32_t rest_from = 0, song_at = 0;        // since when a place is chosen; the song last asked for
  HoldButton q;
  bool q_sent = false;
  int tune = -1;                              // the place to be tuned in, -1: none
  uint32_t tune_until = 0;
};
Wheel g;

// A sound of the game's own menus, the way its menus play it. (Not with
// PLAY_SOUND_FRONTEND: that keeps the sound for the script that asks, and
// from the main loop there is none: a null pointer.)
void Sound(Ctx& c, uint32_t base, const char* name) {
  std::memcpy(GPtr(base + kName), name, std::strlen(name) + 1);
  c.ecx = kMenuAudio;
  CallGuest(c, kPlayMenuSound, {base + kName});
}

void ReadGameFiles(int episode) {
  g.files_of = episode;
  g.files = nullptr;
  uint8_t key[32];
  std::memcpy(key, GPtr(kArchiveKey), 32);
  if (!IsGameKey(key)) {
    std::ifstream exe(HostPath(Game().guest_dir + "\\GTAIV.exe"), std::ios::binary);
    exe.seekg(0xC95FD8);
    exe.read(reinterpret_cast<char*>(key), 32);
  }
  std::vector<std::string> added;
  for (const std::string& path : UpdateFolderArchives(uint32_t(episode))) added.push_back(HostPath(path));
  std::string error = "the game's archive key was not found";
  if (IsGameKey(key))
    g.files = ReadFiles(episode, [](const std::string& rel) { return HostPath(Game().guest_dir + "\\" + rel); },
                        [](std::string rel) {
                          std::replace(rel.begin(), rel.end(), '\\', '/');
                          return std::string(g_proc->game_dir) + "/" + rel;
                        },
                        added, key, &error);
  if (g.files)
    WarnF("gtaiv: weapon wheel: on, episode %d, %zu weapons, %zu icons, %zu archives of mods\n", episode,
          g.files->weapons.size(), g.files->icons.size(), added.size());
  else
    WarnF("gtaiv: weapon wheel: off: %s\n", error.c_str());
}

const Weapon* WeaponOf(int number) {
  const auto it = g.files->weapons.find(number);
  return it == g.files->weapons.end() ? nullptr : &it->second;
}

// The hand part's choice, into the view.
void ShowHand() {
  View& v = g.view;
  v.hand_at = v.hand_of = 0;
  for (int i = 0; i < kHands; i++) {
    if (g.carried[i] < 0) continue;
    v.hand_of++;
    if (i <= g.hand) v.hand_at++;
  }
  v.weapon[kHandPart] = g.carried[g.hand];
}

// What the player carries now, into the view.
void ReadWeapons(Ctx& c, uint32_t base, uint32_t ped) {
  View& v = g.view;
  v.episode = g.files_of;
  v.german = Rd32(kLanguage) == 2;
  auto in_slot = [&](int slot) {
    for (int i = 0; i < 3; i++) Wr32(base + kOut + 4 * i, 0);
    Native(c, base, GET_CHAR_WEAPON_IN_SLOT, {ped, uint32_t(slot), base + kOut, base + kOut + 4, base + kOut + 8});
    const int number = int(Rd32(base + kOut));
    const Weapon* w = number > 0 ? WeaponOf(number) : nullptr;
    return w && w->slot == slot ? number : -1;
  };
  for (int i = 0; i < kParts; i++) {
    if (i == kHandPart) continue;
    const int number = in_slot(kPartSlot[i]);
    v.weapon[i] = number;
    v.ammo[i] = {};
    if (number < 0) continue;
    Wr32(base + kOut, 0);
    Native(c, base, GET_AMMO_IN_CHAR_WEAPON, {ped, uint32_t(number), base + kOut});
    const int total = int(Rd32(base + kOut));
    int in_clip = -1;  // (known only of the weapon in hand)
    Wr32(base + kOut, 0);
    if (Flag(c, base, GET_AMMO_IN_CLIP, {ped, uint32_t(number), base + kOut})) in_clip = int(Rd32(base + kOut));
    v.ammo[i] = AmmoOf(total, WeaponOf(number)->clip, in_clip, kPartSlot[i]);
  }
  for (int i = 1; i < kHands; i++) g.carried[i] = in_slot(kHandSlot[i]);
  if (g.carried[g.hand] < 0) g.hand = 0;
  ShowHand();
  // Put on (the attack button, with it in hand), the parachute is no weapon
  // any more: TBoGT's script has it drawn on the player's back.
  v.parachute = v.episode == 2 && Rd8(kDrawPlayerPart + kBackPart) &&
                Native(c, base, GET_CHAR_DRAWABLE_VARIATION, {ped, kBackPart});
  if (v.weapon[v.part] < 0) v.part = kHandPart;  // (its weapon went meanwhile)
}

void Open(Ctx& c, uint32_t base, uint32_t ped) {
  g.open = true;
  g.picked = false;
  g.in_hand = int(Out(c, base, GET_CURRENT_CHAR_WEAPON, ped));
  const Weapon* w = WeaponOf(g.in_hand);
  const int part = w ? PartOfSlot(w->slot) : -1;
  g.view.part = part >= 0 ? part : kHandPart;
  // (With another weapon in hand, the part keeps what was chosen in it.)
  for (int i = 0; i < kHands; i++)
    if (w && w->slot == kHandSlot[i]) g.hand = i;
  ReadWeapons(c, base, ped);
  if (!g.hud_off) {
    g.hud = Rd8(kShowHud);
    g.radar = Rd8(kShowRadar);
    g.hud_off = true;
  }
  g.own_speed = true;
  {
    std::lock_guard<std::mutex> l(g_input_mu);
    g_input.mouse = {};
    g_input.mouse_moved = false;
    g_input.stick_x = g_input.stick_y = 0;
    g_input.steps = 0;
  }
  g_shown = true;
  Sound(c, base, "FRONTEND_MENU_HIGHLIGHT");
  const View& v = g.view;
  WarnF("gtaiv: weapon wheel: open, in hand %d; carried %d %d %d %d %d %d %d %d, melee %d, parachute %d%s\n", g.in_hand, v.weapon[0],
        v.weapon[1], v.weapon[2], v.weapon[3], v.weapon[4], v.weapon[5], v.weapon[6], v.weapon[7], g.carried[1],
        g.carried[2], v.parachute ? " on the back" : "");
}

void Point(Ctx& c, uint32_t base) {
  int part = -1, steps = 0;
  {
    std::lock_guard<std::mutex> l(g_input_mu);
    part = PartAt(g_input.stick_x, g_input.stick_y, 0.5f, g.view.part);
    if (part >= 0) {
      g_input.mouse_moved = false;
      g_input.mouse = {};
    } else if (g_input.mouse_moved) {
      part = PartAt(g_input.mouse.x, g_input.mouse.y, MouseStick::kLeast, g.view.part);
    }
    steps = g_input.steps;
    g_input.steps = 0;
  }
  bool moved = false;
  // (An empty part is passed over: the last one stays chosen.)
  if (part >= 0 && part != g.view.part && g.view.weapon[part] >= 0) {
    g.view.part = part;
    moved = true;
  } else if (steps && g.view.part == kHandPart && g.view.hand_of > 1) {
    g.hand = NextHand(g.carried, g.hand, steps);
    ShowHand();
    moved = true;
  }
  if (!moved) return;
  g.picked = true;
  Sound(c, base, "FRONTEND_MENU_HIGHLIGHT_DOWN_UP");
  Native(c, base, SHAKE_PAD, {0, 40, 60});
}

// ---- the radio

// The place of what the radio plays or is going to: 0 off.
int Tuned() {
  const uint32_t state = Rd32(kRadio + kRadioState);
  if (state == 0 || state == 3) return 0;
  const uint32_t asked = Rd32(kRadio + kRadioAsked);
  return 1 + int((asked < 0xFE ? asked : Rd32(kRadio + kRadioGoingTo)) & 0xFF);
}

// Brings the radio to the place asked for, a step a frame: it takes a station
// only while one plays, and turning on or off takes it a moment.
void TuneStep(Ctx& c, uint32_t now) {
  if (g.tune < 0) return;
  const uint32_t vehicle = Rd32(kRadio + kRadioVehicle), state = Rd32(kRadio + kRadioState);
  if (!Before(now, g.tune_until) || !vehicle || !Rd8(kRadio + kRadioInVehicle) || Tuned() == g.tune) {
    g.tune = -1;
    return;
  }
  if (state == 3) return;
  if (!g.tune) {
    if (Rd32(kRadio + kRadioStation) == 0xFF) return;
    Wr32(kRadio + kRadioAsked, 0xFE);
    c.ecx = kRadio;
    CallGuest(c, kRadioByName, {kNameOff});
    return;
  }
  const uint32_t station = uint32_t(g.tune - 1);
  if (state == 0) {  // as 0080ECF0 turns it on for the d-pad
    Wr32(kRadio + kRadioAsked, 0xFE);
    Wr32(kRadio + kRadioLast, station);
    Wr32(kRadio + kRadioStation, station);
    Wr32(kRadio + kRadioGoingTo, station);
    Wr8(vehicle + kVehicleRadioOff, 0);
    Wr32(kRadio + kRadioState, 1);
  } else {
    Wr32(kRadio + kRadioAsked, station);
  }
}
void Tune(int place, uint32_t now) {
  g.tune = place;
  g.tune_until = (now + 5000) | 1;
}

// The game's text has a byte a letter; the drawing takes UTF-8.
std::string Utf8(const std::string& text) {
  std::string s;
  for (const char ch : text) {
    const uint8_t u = uint8_t(ch);
    if (u < 0x80) s += ch;
    else s += char(0xC0 | u >> 6), s += char(0x80 | (u & 0x3F));
  }
  return s;
}

// The stations the game has now, in its own order.
void ReadStations(Ctx& c, uint32_t base) {
  RadioView& v = g.stations;
  v = {};
  v.episode = g.files_of;
  v.places.resize(1);
  g.names.assign(1, Rd32(kLanguage) == 2 ? "Radio aus" : "Radio Off");
  const uint32_t count = std::min(uint32_t(CallGuest(c, kStationCount, {})) & 0xFF, 0x40u);
  auto lower = [](std::string s) {
    for (char& ch : s) ch = char(std::tolower(static_cast<unsigned char>(ch)));
    return s;
  };
  for (uint32_t i = 0; i < count; i++) {
    const uint32_t station = Rd32(Rd32(kStations) + 4 * i);
    const uint32_t data = station ? Rd32(station + 0x17D0) : 0;
    uint32_t record = data ? Rd32(kRadioHudRecords) : 0;
    while (record && Rd32(record + 0xC) != Rd32(data + 0xA)) record = Rd32(record);
    RadioView::Place place;
    std::string name;
    if (record) {  // the line's grey logo, its coloured one, its text's label
      place = {lower(GtaivGuestText(record + 0x10, 0xFF)), lower(GtaivGuestText(record + 0x10F, 0xFF))};
      const uint32_t key = GtaivTextKey(GtaivGuestText(record + 0x20E, 0xFF));
      name = Utf8(GtaivGuestText(Native(c, base, GET_STRING_FROM_HASH_KEY, {key}), 0x80));
    }
    v.places.push_back(place);
    g.names.push_back(name);
  }
}

void ShowPlace() {
  RadioView& v = g.stations;
  v.name = g.names[size_t(v.place)];
  if (!g.radio_shown || !(*g.radio_shown == v)) g.radio_shown = std::make_shared<const RadioView>(v);
}

void OpenRadio(Ctx& c, uint32_t base, uint32_t now) {
  ReadStations(c, base);
  g.open = g.radio = true;
  g.picked = false;
  const int tuned = Tuned();
  g.stations.place = tuned < int(g.stations.places.size()) ? tuned : 0;
  g.rest_from = now;
  g.song_at = 0;
  if (!g.hud_off) {
    g.hud = Rd8(kShowHud);
    g.radar = Rd8(kShowRadar);
    g.hud_off = true;
  }
  g.own_speed = true;
  {
    std::lock_guard<std::mutex> l(g_input_mu);
    g_input.mouse = {};
    g_input.mouse_moved = false;
    g_input.stick_x = g_input.stick_y = 0;
    g_input.steps = 0;
  }
  g_shown = g_radio_open = g_radio_shown = true;
  ShowPlace();
  Sound(c, base, "FRONTEND_MENU_HIGHLIGHT");
  WarnF("gtaiv: radio wheel: open, %zu stations, %d tuned in (\"%s\")\n", g.stations.places.size() - 1, tuned - 1,
        g.stations.name.c_str());
}

void PointRadio(Ctx& c, uint32_t base, uint32_t now) {
  RadioView& v = g.stations;
  const int count = int(v.places.size());
  int place = -1, steps = 0;
  {
    std::lock_guard<std::mutex> l(g_input_mu);
    place = PlaceAt(g_input.stick_x, g_input.stick_y, 0.5f, count, v.place);
    if (place >= 0) {
      g_input.mouse_moved = false;
      g_input.mouse = {};
    } else if (g_input.steps) {  // the mouse's wheel, one place a notch
      g_input.mouse_moved = false;
      g_input.mouse = {};
    } else if (g_input.mouse_moved) {
      place = PlaceAt(g_input.mouse.x, g_input.mouse.y, MouseStick::kLeast, count, v.place);
    }
    steps = g_input.steps;
    g_input.steps = 0;
  }
  if (place < 0) place = steps ? ((v.place + steps) % count + count) % count : v.place;
  if (place != v.place) {
    v.place = place;
    v.artist.clear();
    v.song.clear();
    g.picked = true;
    g.rest_from = now;
    g.song_at = 0;
    Sound(c, base, "FRONTEND_MENU_HIGHLIGHT_DOWN_UP");
    Native(c, base, SHAKE_PAD, {0, 40, 60});
  } else if (g.picked && g.tune != place && now - g.rest_from >= kRestMs && Tuned() != place) {
    Tune(place, now);
  }
  // The song, once the chosen station is the one heard.
  if (now - g.song_at >= 250) {
    g.song_at = now;
    v.artist.clear();
    v.song.clear();
    if (place && Tuned() == place && Rd32(kRadio + kRadioState) == 2) {
      const std::string title = Utf8(GtaivSongPlaying(c, base));
      const size_t cut = title.find(": ");
      v.artist = title.substr(0, cut);
      if (cut != title.npos) v.song = title.substr(cut + 2);
    }
  }
  ShowPlace();
}

void CloseRadio(Ctx& c, uint32_t base, uint32_t now, bool take) {
  g.open = false;
  g_shown = g_radio_open = false;
  WarnF("gtaiv: radio wheel: %s, \"%s\"\n", take ? "let go" : "shut by the game", g.stations.name.c_str());
  if (!take || !g.picked) return;
  if (Tuned() != g.stations.place) Tune(g.stations.place, now);
  Sound(c, base, "FRONTEND_MENU_SELECT");
}

// The HUD's switch. A mission's script that begins a scene under the open
// wheel puts the HUD off itself, which cannot be told from the wheel's own
// doing: so it comes back only once the player has the game in hand again.
// The radar as it was tells so at once; where a script changed it for good,
// a few seconds in hand do.
constexpr uint32_t kHudBackMs = 3000;
void Hud(uint32_t now) {
  if (!g.hud_off) return;
  if (g.open || g.shown > 0) {
    Wr8(kShowHud, 0);
    g.settled_from = 0;
  } else if (!g.settled) {
    g.settled_from = 0;
  } else {
    if (!g.settled_from) g.settled_from = now | 1;
    if (Rd8(kShowRadar) != g.radar && int32_t(now - g.settled_from) < int32_t(kHudBackMs)) return;
    Wr8(kShowHud, g.hud);
    g.hud_off = false;
  }
}

// Chooses the weapon as the game's own keys do: the player's task then sees
// that another one is still in hand and puts it away and takes this one out,
// with the animations (00A6097D). (With 1 for the last it is there at once.)
void TakeInHand(Ctx& c, uint32_t base, uint32_t ped, int number) {
  Native(c, base, SET_CURRENT_CHAR_WEAPON, {ped, uint32_t(number), 0});
}

// Shuts it; take: with the chosen weapon in hand.
void Close(Ctx& c, uint32_t base, uint32_t ped, bool take) {
  g.open = false;
  g_shown = false;
  if (!take) {
    WarnF("gtaiv: weapon wheel: shut by the game\n");
    return;
  }
  const int number = g.view.weapon[g.view.part];
  WarnF("gtaiv: weapon wheel: %d chosen\n", number);
  // (Nothing pointed at: nothing changes, whatever is in hand.)
  const int in_hand = int(Out(c, base, GET_CURRENT_CHAR_WEAPON, ped));
  if (!g.picked || number < 0 || number == in_hand) return;
  if (const Weapon* w = WeaponOf(in_hand); w && w->slot == kSniper) {
    const uint32_t now = NowMs();
    {
      std::lock_guard<std::mutex> l(g_input_mu);
      g_input.aim_at = (now + kAimOffMs) | 1;
    }
    if (g_key_down[0x02]) {
      SendButtonToGame(3, false);
      g.aim_again = (now + kAimOffMs) | 1;
    }
  }
  TakeInHand(c, base, ped, number);
  Sound(c, base, "FRONTEND_MENU_SELECT");
}

// A short press of Tab.
void Tap(Ctx& c, uint32_t base, uint32_t ped, int in_hand) {
  bool carried = false;
  if (const Weapon* w = WeaponOf(g.last)) {
    for (int i = 0; i < 3; i++) Wr32(base + kOut + 4 * i, 0);
    Native(c, base, GET_CHAR_WEAPON_IN_SLOT, {ped, uint32_t(w->slot), base + kOut, base + kOut + 4, base + kOut + 8});
    carried = int(Rd32(base + kOut)) == g.last;
  }
  const int number = TapTakes(in_hand, g.last, carried);
  if (number < 0) return;
  WarnF("gtaiv: weapon wheel: Tab pressed, %d for %d\n", number, in_hand);
  TakeInHand(c, base, ped, number);
}

// How far the wheel is open, 0..1, for the sound.
std::atomic<float> g_sound{0};
std::atomic<bool> g_sound_of_radio{false};  // the wheel it is, or was, down for

// The game's speed, its HUD and the picture, as far as the wheel is open.
void Show(float seconds, bool at_once) {
  const float step = seconds / (g.open ? kOpenSeconds : kCloseSeconds);
  g.shown = at_once ? 0 : std::clamp(g.shown + (g.open ? step : -step), 0.0f, 1.0f);
  const float eased = g.shown * g.shown * (3 - 2 * g.shown);
  if (g.own_speed) {
    // Someone else's speed set meanwhile (a stunt's slow motion) stays.
    const float now = RdF32(kTimeScale);
    if (std::fabs(now - g.speed) > 0.001f && std::fabs(now - 1) > 0.001f) {
      g.own_speed = false;
    } else {
      g.speed = 1 + (SlowTo() - 1) * eased;
      WrF32(kTimeScale, g.speed);
      WrF32(kTimeScale + 4, g.speed);
    }
  }
  if (!g.open && g.shown <= 0) {
    g.own_speed = false;
    g.speed = 1;
    g_radio_shown = false;
  }
  if (at_once) g.sound.Reset();
  if (g.open) g_sound_of_radio = g.radio;
  PresentDim dim;
  dim.amount = eased;
  // The radar, where the frame is dimmed with the HUD on it (hud.dat).
  dim.keep_x = 0.107f;
  dim.keep_y = 0.847f;
  dim.keep_rx = 0.0555f;
  dim.keep_ry = 0.0975f;
  SetPresentDim(dim);
  std::lock_guard<std::mutex> l(g_draw_mu);
  g_draw = {g.files, g.view, g.radio ? g.radio_shown : nullptr, eased};
}

}  // namespace

// Once a frame, from the main loop (bench.cpp).
void GtaivWeaponWheelFrame(Ctx& c) {
  if (!On()) return;
  static bool installed = false;
  if (!installed) {
    installed = true;
    hle::SetPadFilter(PadToGame);
    SetPointerFilter(PointerToGame);
    SetKeyFilter(KeyToGame);
    SetPresentLayers(Layers);
  }
  const uint32_t now = NowMs();
  const float seconds = std::min(float(now - g.last_ms) / 1000, 0.1f);
  if (g.timed_from) {
    g.frames++;
    g.longest_ms = std::max(g.longest_ms, now - g.last_ms);
    if (g.open || g.shown > 0) g.timed_to = now + 1000;  // (and the weapon change after it)
    else if (int32_t(now - g.timed_to) >= 0) {
      WarnF("gtaiv: wheel: %u frames in %u ms (%.0f a second, %.0f before), the longest %u ms; its own work %.3f ms a frame\n",
            g.frames, now - g.timed_from, 1000.0 * g.frames / std::max(now - g.timed_from, 1u), 1000.0 / g.usual_ms,
            g.longest_ms, g.work_ms / std::max(g.frames, 1u));
      g.timed_from = 0;
    }
  } else if (g.open) {
    g.timed_from = now | 1;
    g.frames = g.longest_ms = 0;
    g.work_ms = 0;
    g.timed_to = now + 1000;
  }
  if (!g.timed_from) g.usual_ms += (float(std::clamp(now - g.last_ms, 1u, 100u)) - g.usual_ms) * 0.02f;
  g.last_ms = now;
  struct Work {  // of this function, for the log
    std::chrono::steady_clock::time_point from = std::chrono::steady_clock::now();
    ~Work() {
      if (g.timed_from) g.work_ms += std::chrono::duration<float, std::milli>(std::chrono::steady_clock::now() - from).count();
    }
  } work;

  KeepRegs keep(c);
  const uint32_t esp = c.esp;  // (KeepRegs leaves it)
  const uint32_t player_ped = CallGuest(c, natives::kFindPlayerPed, {});
  // The mouse aims again, if its button is still down.
  if (g.aim_again && int32_t(now - g.aim_again) >= 0) {
    g.aim_again = 0;
    if (g_aim_down) SendButtonToGame(3, true);
  }
  // Tab in TLAD, as HoldButton has it.
  auto send_tab = [&](bool down) {
    if (down != g.tab_sent) SendKeyToGame(0x09, down);
    g.tab_sent = down;
  };
  // And Q in a vehicle.
  auto send_q = [&](bool down) {
    if (down != g.q_sent) SendKeyToGame(0x51, down);
    g.q_sent = down;
  };
  g.swaps_fast = 0;
  if (!player_ped) {  // menus, loading
    g_q_ours = g_radio_may_open = g_radio_may_start = g_radio_open = false;
    send_q(false);
    g.q.Reset();
    g.tune = -1;
    g_tab_ours = false;
    send_tab(false);
    g_may_open = g_may_start = false;
    g.settled = false;
    g.tab.Reset();
    if (g.open || g.shown > 0) {
      g.open = false;
      g_shown = false;
      Show(seconds, true);
    }
    g.sound.Reset();
    g_sound = 0;
    c.esp = esp;
    return;
  }
  const int episode = int(Rd32(kEpisode));
  if (g.files_of != episode && episode >= 0 && episode <= 2) ReadGameFiles(episode);
  if (!g.files) {
    c.esp = esp;
    return;
  }

  c.esp = (esp - kFrame) & ~0xFu;
  const uint32_t base = c.esp;
  const uint32_t player = Native(c, base, CONVERT_INT_TO_PLAYERINDEX, {Native(c, base, GET_PLAYER_ID, {})});
  const uint32_t ped = Out(c, base, GET_PLAYER_CHAR, player);
  if (!Flag(c, base, IS_NETWORK_SESSION, {})) g.swaps_fast = player_ped;
  // Minigames (pool, darts, the telescopes, the food stands...) have LB and
  // the sticks for themselves.
  g.settled = ped && Flag(c, base, IS_PLAYER_PLAYING, {player}) && Flag(c, base, IS_PLAYER_CONTROL_ON, {player}) &&
              !Flag(c, base, IS_SCREEN_FADED_OUT, {}) && !uint8_t(CallGuest(c, natives::kCutsceneRunning, {})) &&
              !Flag(c, base, IS_MINIGAME_IN_PROGRESS, {});
  const int in_hand = g.settled ? int(Out(c, base, GET_CURRENT_CHAR_WEAPON, ped)) : 0;
  // (Online the game's speed is everyone's, and Tab the list of players.)
  const bool free = g.settled && !Flag(c, base, IS_PAUSE_MENU_ACTIVE, {}) && !Flag(c, base, IS_NETWORK_SESSION, {}) &&
                    !Rd8(kPhoneOut) && (g.own_speed || std::fabs(RdF32(kTimeScale) - 1) < 0.001f);
  const bool in_car = ped && Flag(c, base, IS_CHAR_IN_ANY_CAR, {ped});
  const bool radio_may = free && in_car && Rd8(kRadio + kRadioInVehicle) && Rd8(kRadio + kRadioListens) &&
                         Rd32(kRadio + kRadioVehicle);
  const bool may = free && in_hand != kObjectInHand && !Flag(c, base, IS_PED_RAGDOLL, {ped}) &&
                   !Flag(c, base, IS_PED_CLIMBING, {ped}) && !Flag(c, base, IS_PLAYER_CLIMBING, {player}) &&
                   !in_car &&
                   !Flag(c, base, IS_CHAR_GETTING_IN_TO_A_CAR, {ped}) && !Flag(c, base, IS_CHAR_SWIMMING, {ped}) &&
                   !(Rd32(player_ped + kPedNoSwitch) >> 31);
  // Not in a fall (a step down is none), and not over a grenade already
  // held back to throw: with the trigger kept from the game it would go.
  if (!may || !Flag(c, base, IS_CHAR_IN_AIR, {ped})) g.ground_ms = now;
  bool firing = g_key_down[0x01] != 0;
  {
    std::lock_guard<std::mutex> l(g_input_mu);
    for (int i = 0; i < 4; i++) {
      // A pad gone while its button was down is let go.
      if (++g_input.unread[i] <= 30) firing |= g_input.firing[i];
      else if (g_input.pad[i].open() || g_input.left[i].open()) g_input.pad[i].Reset(), g_input.left[i].Reset();
    }
  }
  const Weapon* held_weapon = WeaponOf(in_hand);
  const bool may_start = may && now - g.ground_ms < 300 && !(firing && held_weapon && held_weapon->slot == kThrown);
  g_may_open = may;
  g_may_start = may_start;
  const bool lb_taken = Rd32(kHintShown) && HintNamesButton([](int i) { return Rd16(kHintText + 2 * uint32_t(i)); },
                                                           int(kHintShown - kHintText) / 2);
  if (lb_taken && !g_lb_taken) WarnF("gtaiv: weapon wheel: a hint asks for LB / L1: the game's own\n");
  g_lb_taken = lb_taken;

  // Tab, but not with Alt, Ctrl or a Command key (the system's).
  const bool own_tab = episode == 1 && !Flag(c, base, IS_NETWORK_SESSION, {});
  g_tab_ours = own_tab;
  const bool tab = (own_tab ? g_tab_down.load() : g_key_down[0x09] != 0) && !g_key_down[0x12] && !g_key_down[0x11] && !g_key_down[0x5B] && !g_key_down[0x5C];
  const bool tab_to_game = g.tab.Update(tab, g.tab.open() ? may : may_start, now);
  send_tab(own_tab && tab_to_game);
  if (held_weapon && in_hand > 0 && held_weapon->slot != kParachute) g.last = in_hand;
  if (!own_tab && g.tab.tapped(now) && may_start && !g.open) Tap(c, base, ped, in_hand);
  // Q goes the game's way whenever the radio wheel may not open.
  g_radio_may_open = g_radio_may_start = radio_may;
  g_q_ours = radio_may;
  send_q(g.q.Update(g_q_down, radio_may, now));
  bool held = g.tab.open(), radio_held = g.q.open();
  {
    std::lock_guard<std::mutex> l(g_input_mu);
    for (const HoldButton& h : g_input.pad) held |= h.open();
    for (const HoldButton& h : g_input.left) radio_held |= h.open();
  }

  if (!g.open && held && may) {
    g.radio = false;
    g_radio_shown = false;
    Open(c, base, ped);
  } else if (!g.open && radio_held && radio_may) {
    OpenRadio(c, base, now);
  }
  if (g.open && g.radio) {
    if (radio_may) PointRadio(c, base, now);
    if (!radio_may || !radio_held) CloseRadio(c, base, now, radio_may);
  } else if (g.open) {
    if (!may) {
      Close(c, base, ped, false);
    } else {
      ReadWeapons(c, base, ped);
      Point(c, base);
      if (!held) Close(c, base, ped, true);
    }
  }
  // The pause menu, a cutscene or a black screen gets the game's own speed
  // and HUD back at once; anything else sees the wheel fade.
  if (g.open || g.shown > 0) Show(seconds, !(g.radio ? free : may) && !g.open);
  g.sound.Update(g.open, seconds);
  g_sound = g.sound.now();
  TuneStep(c, now);
  if (g_radio_shown && Rd32(kRadioHudShown)) CallGuest(c, kRadioHudOff, {1});
  Hud(now);
  c.esp = esp;
}

// CTaskSimpleSwapWeapon has just started an animation (its player is at +10
// of the task in esi, the ped is in edi): the speed of the player's own. The
// weapon changes hands at marks in the animations, so it all stays in step;
// everyone else swaps as before. (Set, not multiplied: a change broken off and
// begun again gets the same player back, its speed still on it.)
constexpr uint32_t kTaskAnim = 0x10, kTaskDraws = 0x1C, kAnimSpeed = 0x54;
void SwapFaster(Ctx& c) {
  constexpr uint32_t kTimeStep = 0x010FCB74;
  const uint32_t anim = Rd32(c.esi + kTaskAnim);
  if (!On() || !anim || !c.edi || c.edi != g.swaps_fast) return;
  // (A frame at full speed: the wheel's slow motion is about to end.)
  const float step = RdF32(kTimeStep) / std::max(RdF32(kTimeScale), 0.05f);
  WrF32(anim + kAnimSpeed, SwapRate(SwapSpeed(), step));
  static bool said = false;
  if (!said) WarnF("gtaiv: weapon wheel: weapon changes at %.0f%%\n", double(SwapSpeed() * 100));
  said = true;
}

void hook_00CB9F95(Ctx& c) {  // pop ebx: the weapon in hand is being put away
  SwapFaster(c);
  c.ebx = Rd32(c.esp);
  c.esp += 4;
}

void hook_00CB9E7E(Ctx& c) {  // cmp dword ptr [esi+0x1C], 5: the next one is being drawn
  SwapFaster(c);
  CmpFlags<4>(c, Rd32(c.esi + kTaskDraws), 5);
}

// mov ecx, [esi+0x10]: the task's animation, looked at each frame. The game
// plays the putting away to its end, a third to three quarters of it with the
// hand already empty, and only then reaches for the next weapon. The player's own
// ends once the hand is empty and the next weapon is loaded, the way the task
// ends one itself (00B02CA0: it fades in an eighth of a second, under the
// drawing). And once the next is in hand, what fades runs at its own speed.
void hook_00CB9B97(Ctx& c) {
  constexpr uint32_t kAnimEvents = 0x74, kEventDrawn = 0x800, kTaskFlags = 0x14, kDrawsNext = 0x200, kTaskHad = 0x20;
  constexpr uint32_t kPedWeaponObject = 0x2DC, kPedSlot = 0x2C8, kPedWeapons = 0x2EC, kPedLoaded = 0x2F4;
  const uint32_t anim = Rd32(c.esi + kTaskAnim);
  if (anim && c.edi && c.edi == g.swaps_fast && On() && SwapSpeed() > 1) {
    if (int32_t(Rd32(c.esi + kTaskDraws)) > 0) {
      if (Rd32(anim + kAnimEvents) & kEventDrawn) WrF32(anim + kAnimSpeed, 1);
    } else if (!Rd32(c.edi + kPedWeaponObject) && (Rd32(c.esi + kTaskFlags) & kDrawsNext)) {
      const uint32_t of_slot = c.edi + 12 * Rd32(c.edi + kPedSlot);
      const uint32_t next = Rd32(of_slot + kPedWeapons);
      if (next && next != Rd32(c.esi + kTaskHad) && Rd8(of_slot + kPedLoaded)) {
        KeepRegs keep(c);
        const uint32_t esp = c.esp;
        c.ecx = c.esi;
        CallGuest(c, 0x00B02CA0, {});
        c.esp = esp;
      }
    }
  }
  c.ecx = Rd32(c.esi + kTaskAnim);
}

// The world's sound under a wheel: quieter, dull and deep. The game's own
// slow motion lowers it by 2.5 semitones at most, and over game time, so late:
// an engine sounded as before. The radio and the wheel's own sounds are not
// in this category. Under the weapon wheel the radios around you go down too
// (without the pitch: a station's place in its song hangs on it).
bool OtherRadiosDown() { return g_sound.load(std::memory_order_relaxed) > 0 && !g_sound_of_radio.load(std::memory_order_relaxed); }

void hook_007BB608(Ctx& c) {  // call 00C0CA90: POSITIONED_RADIO's volume
  const float volume = RdF32(c.esp);
  WrF32(c.ecx + kCategoryVolume, OtherRadiosDown() ? volume + WorldVolume(g_sound.load(std::memory_order_relaxed)) : volume);
  c.esp += 4;  // its argument
}

void hook_007BAFCB(Ctx& c) {  // mov ecx, [0117C12C]: GAME_WORLD's volume has just been set
  const uint32_t world = Rd32(kWorldSounds);
  const float open = g_sound.load(std::memory_order_relaxed);
  if (world && open > 0) WrF32(world + kCategoryVolume, RdF32(world + kCategoryVolume) + WorldVolume(open));
  c.ecx = Rd32(0x0117C12C);
}

void hook_007BBFB8(Ctx& c) {  // mov ecx, [010F5540]: GAME_WORLD is about to get edi as its pitch, in cents
  static bool dull = false;
  c.ecx = Rd32(kWorldSounds);
  const float open = g_sound.load(std::memory_order_relaxed);
  if (!c.ecx || (open <= 0 && !dull)) return;
  dull = open > 0;
  Wr16(c.ecx + kCategoryLowPass, dull ? WorldLowPass(open) : kNoLowPass);
  if (const uint32_t radios = Rd32(kOtherRadios))
    Wr16(radios + kCategoryLowPass, OtherRadiosDown() ? WorldLowPass(open) : kNoLowPass);
  if (dull) c.edi = uint16_t(std::min<int>(int16_t(c.edi), WorldPitch(open)));
}

// Whether the radio wheel is on screen (any thread).
bool GtaivRadioWheelShown() { return g_radio_shown.load(std::memory_order_relaxed); }

}  // namespace recomp::gen
