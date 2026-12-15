// A repeatable benchmark scene: the game's own script commands (natives)
// put the player at a fixed place, facing a fixed way with the camera
// behind, at a fixed time of day and weather, once the game has been
// running for a while after loading. Input scripts then walk or drive the
// same route every run, whatever way the camera faced after loading.
//
//   GTAIV_BENCH=x,y,z,heading[,hour,weather]: the scene;
//   GTAIV_BENCH=log: only the player's position and heading every 2 s
//   (logged after placing too).
//   GTAIV_BENCH_MOTION with a placement: the isolated Neo Bench shot
//   sequences (docs/neo-bench.md). No gameplay changes when unset.
//
// And, unless GTAIV_PLAY_LOG=0, every 5 s of play a line in the game's log
// with where the player is, on foot or in a car, the time of day and the
// interior: a crash report then says where it happened.
//
// Natives are looked up and called as ScriptHook does (iv-sdk,
// CTheScripts::FindNativeAddress and NativeInvoke), from the main loop,
// right after it has waited for the render thread (008A1860).

#include <atomic>
#include <chrono>
#include <cstdio>
#include <cstdlib>
#include <cstring>
#include <initializer_list>
#include <string>
#include <utility>
#include <vector>

#include "runtime/hle/present.h"
#include "runtime/lifted.h"
#include "runtime/log.h"
#include "runtime/runtime.h"
#include "script_natives.h"

#if defined(__APPLE__)
#include <TargetConditionals.h>
#endif
#if defined(TARGET_OS_IOS) && TARGET_OS_IOS && !TARGET_OS_TV
void GtaivTouchContext(bool in_game, bool in_vehicle, bool menu);  // touch_ios.mm
#endif

namespace recomp::gen {

void MainLoopWaitRender(Ctx& c);  // perf.cpp: 008A1860's lifted body, timed

namespace {
std::atomic<int> bench_fov{0};
}

int BenchFovOffset() { return bench_fov.load(std::memory_order_relaxed); }

namespace {

using natives::kFindPlayerPed;
using natives::kOut;
using natives::kSize;

enum : uint32_t {
  GET_PLAYER_ID = 0x62E319C6,
  CONVERT_INT_TO_PLAYERINDEX = 0x5996315E,
  GET_PLAYER_CHAR = 0x511454A9,
  GET_CHAR_COORDINATES = 0x2B5C06E6,
  GET_CHAR_HEADING = 0x057A3AC7,
  SET_CHAR_COORDINATES = 0x689D0F5F,
  SET_CHAR_HEADING = 0x46B5523B,
  SET_CAM_BEHIND_PED = 0x48740598,
  LOAD_SCENE = 0x39F62BFB,
  FORCE_TIME_OF_DAY = 0x0B9B5070,
  FORCE_WEATHER_NOW = 0x63737D31,
  IS_CHAR_IN_ANY_CAR = 0x71184DA3,
  IS_PAUSE_MENU_ACTIVE = 0x6C4568A7,
  GET_TIME_OF_DAY = 0x384B3876,
  GET_INTERIOR_FROM_CHAR = 0x028227F7,
  GET_CLOSEST_CAR = 0x2CB303F8,
  GET_CLOSEST_CAR_NODE_WITH_HEADING = 0x371467E0,
  SET_CAR_COORDINATES = 0x567B6C56,
  SET_CAR_HEADING = 0x75E40528,
  SET_CAR_ON_GROUND_PROPERLY = 0x0E717E98,
  WARP_CHAR_INTO_CAR = 0x73D3504A,
  SET_CAR_FORWARD_SPEED = 0x65BB0060,
  SET_CHAR_COMPONENT_VARIATION = 0x71A52973,
  GET_CHAR_SPEED = 0x3E156AFC,
  GET_CAR_SPEED = 0x16DD2D00,
  GET_CAR_COORDINATES = 0x2D432EAB,
  GET_CAR_MODEL = 0x5FF84497,
  IS_THIS_MODEL_A_CAR = 0x6EA92FD5,
  IS_CAR_DEAD = 0x2AAB340A,
  DOES_VEHICLE_EXIST = 0x67A42263,
  DISPLAY_HUD = 0x52632919,
  DISPLAY_RADAR = 0x17920FA7,
  SET_CHAR_VISIBLE = 0x04CF0105,
  GET_PED_BONE_POSITION = 0x43475BB3,
  GET_CURRENT_WEATHER = 0x27E421EA,
  IS_VEH_WINDOW_INTACT = 0x1D0B131A,
  REMOVE_CAR_WINDOW = 0x038A7526,
  FREEZE_CAR_POSITION = 0x295C4C52,
  PRINT_STRING_WITH_LITERAL_STRING_NOW = 0x0CA539D6,
  CLEAR_PRINTS = 0x1D8C324A,
  GET_CAR_CHAR_IS_USING = 0x1B067237,
};

uint32_t Bits(float f) {
  uint32_t u;
  std::memcpy(&u, &f, 4);
  return u;
}

float Float(uint32_t u) {
  float f;
  std::memcpy(&f, &u, 4);
  return f;
}

// Calls native `hash` with 4-byte arguments; returns its first result.
uint32_t Native(Ctx& c, uint32_t base, uint32_t hash, std::initializer_list<uint32_t> args) {
  const gaddr fn = natives::Find(c, hash);
  if (!fn) {
    WarnF("gtaiv: bench: no native %08X\n", hash);
    return 0;
  }
  return natives::Call(c, base, fn, args);
}

struct Scene {
  bool log = false;
  bool coast = false, drive = false, sprint = false, crossing = false;
  bool still = false, camera = false, hud = false, reference = false;
  bool night = false, joints = false, glass = false, lod = false, interface_test = false;
  int count = 3;
  float x = 0, y = 0, z = 0, heading = 0;
  int hour = -1, weather = -1;
};

const Scene& Config() {
  static const Scene s = [] {
    Scene s;
    const char* e = std::getenv("GTAIV_BENCH");
    if (!e || !*e) return s;
    if (!std::strcmp(e, "log")) {
      s.log = true;
      return s;
    }
    std::sscanf(e, "%f,%f,%f,%f,%d,%d", &s.x, &s.y, &s.z, &s.heading, &s.hour, &s.weather);
    if (const char* motion = std::getenv("GTAIV_BENCH_MOTION")) {
      auto is = [&](const char* name) { return !std::strcmp(motion, name); };
      s.crossing = is("crossing") || is("occlusion");
      s.reference = is("reference");
      s.night = is("night");
      s.joints = is("joints");
      s.glass = is("glass");
      s.lod = is("lod");
      s.interface_test = is("interface");
      s.coast = is("coast");
      s.drive = s.coast || s.night || is("drive") || is("follow") || s.reference;
      s.sprint = s.joints || is("sprint") || is("animation");
      s.still = is("static");
      s.camera = is("camera");
      s.hud = is("hud");
      if (is("follow") || is("animation")) s.count = 9;
      if (s.still) s.count = 19;  // 18 jitter phases and the first one again
      if (s.camera) s.count = 16;
      if (s.hud) s.count = 12;
      if (s.night || s.joints) s.count = 10;
    }
    return s;
  }();
  return s;
}

// The engine's device serial includes readback work. Record the game's
// simulation frame and step separately, at the same point as actor data.
void Shot(int index) {
  WarnF("gtaiv: bench: sample %d tick %u step %.9f\n", index, Rd32(0x010FCC30), Float(Rd32(0x010FCB74)));
  hle::RequestShot("motion-" + std::to_string(index) + ".bmp");
}

void CameraSequence(Ctx& c, uint32_t base, uint32_t ped, const Scene& s, uint32_t frames) {
  static int shot = 0;
  if (frames == 175) Native(c, base, SET_CHAR_VISIBLE, {ped, 0});
  if (frames < 230 || shot >= s.count) return;
  if (s.camera) {
    if (shot == 3 || shot == 7) bench_fov.store(shot == 3 ? 12 : 0, std::memory_order_relaxed);
    if (shot == 10) {
      Native(c, base, SET_CHAR_HEADING, {ped, Bits(s.heading + 140.f)});
      Native(c, base, SET_CAM_BEHIND_PED, {ped});
    }
  }
  if (s.hud && (shot == 0 || shot == 3 || shot == 8)) {
    Native(c, base, DISPLAY_HUD, {uint32_t(shot != 3)});
    Native(c, base, DISPLAY_RADAR, {uint32_t(shot != 3)});
  }
  Shot(shot++);
}

// Calibrate a known subtitle before the runner uses scripted input to
// open the phone and pause map. The menu can suspend simulation ticks.
void InterfaceSequence(Ctx& c, uint32_t base, uint32_t frames) {
  if (frames < 230) return;
  const unsigned i = frames - 230;
  if (i < 10) {
    if (i == 2) {
      constexpr char label[] = "STRING", text[] = "NEO BENCH 123";
      static_assert(sizeof label + sizeof text <= kSize - kOut);
      const uint32_t out = base + kOut;
      std::memcpy(GPtr(out), label, sizeof label);
      std::memcpy(GPtr(out + sizeof label), text, sizeof text);
      Native(c, base, PRINT_STRING_WITH_LITERAL_STRING_NOW, {out, out + uint32_t(sizeof label), 5000, 1});
    }
    if (i == 6) Native(c, base, CLEAR_PRINTS, {});
    Shot(i);
  } else {
    static int paused = -1;
    const int active = Native(c, base, IS_PAUSE_MENU_ACTIVE, {}) & 0xff;
    if (active != paused) WarnF("gtaiv: bench: paused %d\n", active);
    paused = active;
  }
}

// Reuse a single vehicle. The fixed camera observes a change to the
// side windows, or the same model receding along the road in small steps.
void VehicleSequence(Ctx& c, uint32_t base, uint32_t ped, const Scene& s, uint32_t frames) {
  static uint32_t car = 0, start = 0;
  if (frames < 245 || (car && frames >= start + (s.glass ? 12 : 24))) return;
  const uint32_t out = base + kOut;
  auto place = [&](float distance) {
    Native(c, base, SET_CAR_COORDINATES, {car, Bits(s.x - distance), Bits(s.glass ? 1497.17f : s.y), Bits(18.65f)});
    Native(c, base, SET_CAR_HEADING, {car, Bits(90.f)});
    Native(c, base, SET_CAR_ON_GROUND_PROPERLY, {car});
  };
  if (!car) {
    car = Native(c, base, GET_CLOSEST_CAR, {Bits(s.x), Bits(s.y), Bits(s.z), Bits(80.f), 0, 70});
    if (!car) return;
    Native(c, base, SET_CHAR_VISIBLE, {ped, 0});
    place(s.glass ? 0.f : 4.f);
    Native(c, base, FREEZE_CAR_POSITION, {car, 1});
    start = frames + 35;
    return;
  }
  if (frames < start) return;
  if (!(Native(c, base, DOES_VEHICLE_EXIST, {car}) & 0xff)) return WarnF("gtaiv: bench: lost vehicle\n");
  const unsigned i = frames - start;
  if (s.lod && i >= 2 && i < 22) place(4.f + 3.5f * (i - 1));
  if (s.glass && i == 4)
    for (unsigned j = 0; j < 4; ++j) Native(c, base, REMOVE_CAR_WINDOW, {car, j});
  unsigned windows = 0;
  if (s.glass)
    for (unsigned j = 0; j < 4; ++j)
      if (Native(c, base, IS_VEH_WINDOW_INTACT, {car, j}) & 0xff) windows |= 1u << j;
  const uint32_t pool = Rd32(0x01252CD0);
  if (!pool || (car >> 8) >= Rd32(pool + 8)) return WarnF("gtaiv: bench: lost vehicle\n");
  const uint32_t vehicle = Rd32(pool) + (car >> 8) * Rd32(pool + 12);
  Native(c, base, GET_CAR_MODEL, {car, out});
  const uint32_t model = Rd32(out);
  Native(c, base, GET_CAR_COORDINATES, {car, out, out + 4, out + 8});
  WarnF("gtaiv: bench: vehicle %u %08X %08X %08X %.4f %.4f %.4f windows %u\n",
        i, car, vehicle, model, Float(Rd32(out)), Float(Rd32(out + 4)), Float(Rd32(out + 8)), windows);
  Shot(i);
}

void JointSample(Ctx& c, uint32_t base, uint32_t ped, int shot) {
  // PedBone tags (Sanny Builder, GTA IV). No offsets from joint centres.
  constexpr unsigned bones[] = {417, 418, 419, 420, 421, 423, 424, 425, 1200, 1202, 1203,
                                1204, 1205, 1216, 1217, 1218, 1219, 1223, 1224, 1225, 1232};
  const uint32_t out = base + kOut;
  for (auto bone : bones) {
    std::memset(GPtr(out), 0, 16);
    Native(c, base, GET_PED_BONE_POSITION, {ped, bone, 0, 0, 0, out});
    // A native with one Vector3 output uses the context's aligned
    // scratch vector. Only accept it for the output we supplied.
    const uint32_t count = Rd32(base + 0x0C);
    if (count && (count != 1 || Rd32(base + 0x10) != out)) {
      WarnF("gtaiv: bench: invalid vector result for joint %u\n", bone);
      return;
    }
    const uint32_t xyz = count ? base + 0x20 : out;
    WarnF("gtaiv: bench: joint %d %u %.6f %.6f %.6f\n", shot, bone, Float(Rd32(xyz)),
          Float(Rd32(xyz + 4)), Float(Rd32(xyz + 8)));
  }
}

// IV-SDK CVehicle and CVehicleWheel. Record physics separately from the
// GPU field so a sliding or locked wheel is distinguishable from a bad
// motion vector. Called only after checking both live script handles.
void WheelSample(uint32_t car, unsigned shot) {
  const uint32_t pool = Rd32(0x01252CD0);
  if (!pool || (car >> 8) >= Rd32(pool + 8)) return;
  const uint32_t vehicle = Rd32(pool) + (car >> 8) * Rd32(pool + 12);
  const uint32_t wheels = Rd32(vehicle + 0xFD0);
  if (!wheels || Rd32(vehicle + 0xFD4) != 4) return;
  for (int j = 0; j < 4; ++j) {
    const uint32_t w = wheels + j * 0x170;
    WarnF("gtaiv: bench: wheel %u car %08X index %d pos %.3f,%.3f,%.3f radius %.4f angle %.6f speed %.4f\n",
          shot, car, j, Float(Rd32(w + 0x60)), Float(Rd32(w + 0x64)), Float(Rd32(w + 0x68)),
          Float(Rd32(w + 8)), Float(Rd32(w + 0x7C)), Float(Rd32(w + 0x80)));
  }
}

// Fixed side view at the S1 street. Reuse two live, streamed instances
// of one car model. The two lanes have opposite world X velocities.
void Crossing(Ctx& c, uint32_t base, uint32_t ped, const Scene& s, uint32_t frames) {
  static uint32_t cars[2]{}, model = 0;
  static unsigned shot = 0;
  if (shot >= 15 || frames < 270) return;
  const uint32_t out = base + kOut;
  auto live = [&](uint32_t car) {
    return (Native(c, base, DOES_VEHICLE_EXIST, {car}) & 0xff) &&
           !(Native(c, base, IS_CAR_DEAD, {car}) & 0xff);
  };
  auto carModel = [&](uint32_t car) {
    Native(c, base, GET_CAR_MODEL, {car, out});
    return Rd32(out);
  };
  if (!model) {
    if (frames % 15) return;
    // The slot and flag form the same script handle as in vehicles_misc.cpp.
    const uint32_t pool = Rd32(0x01252CD0);
    if (!pool) return;
    const uint32_t flags = Rd32(pool + 4), count = Rd32(pool + 8);
    if (!flags || count > 4096) return;
    std::vector<std::pair<uint32_t, uint32_t>> candidates;
    for (uint32_t i = 0; i < count && !model; ++i) {
      const uint8_t flag = Rd8(flags + i);
      const uint32_t car = i << 8 | flag;
      if ((flag & 0x80) || !car || !live(car)) continue;
      Native(c, base, GET_CAR_SPEED, {car, out});
      if (!(Float(Rd32(out)) > 1.f)) continue;
      const uint32_t hash = carModel(car);
      if (!hash || !(Native(c, base, IS_THIS_MODEL_A_CAR, {hash}) & 0xff)) continue;
      for (auto [other, h] : candidates) {
        if (hash == h) {
          cars[0] = other;
          cars[1] = car;
          model = hash;
          break;
        }
      }
      candidates.emplace_back(car, hash);
    }
    if (!model) return;
    Native(c, base, SET_CHAR_VISIBLE, {ped, 0});
    for (int i = 0; i < 2; ++i) {
      const uint32_t car = cars[i];
      Native(c, base, SET_CAR_COORDINATES,
             {car, Bits(s.x + (i ? 6.f : -6.f)), Bits(i ? 1500.8f : 1497.17f), Bits(18.65f)});
      Native(c, base, SET_CAR_HEADING, {car, Bits(i ? 90.f : 270.f)});
      Native(c, base, SET_CAR_ON_GROUND_PROPERLY, {car});
      Native(c, base, SET_CAR_FORWARD_SPEED, {car, Bits(8.f)});
    }
    WarnF("gtaiv: bench: crossing ready %08X %08X %08X\n", model, cars[0], cars[1]);
    return;
  }
  float xyz[2][3];
  for (int i = 0; i < 2; ++i) {
    const uint32_t car = cars[i];
    if (!live(car) || carModel(car) != model) {
      WarnF("gtaiv: bench: crossing lost actor\n");
      shot = 15;
      return;
    }
    Native(c, base, GET_CAR_COORDINATES, {car, out, out + 4, out + 8});
    for (int j = 0; j < 3; j++) xyz[i][j] = Float(Rd32(out + 4 * j));
    // Let the foreground car roll under physics. Keep the second car in
    // its lane against AI steering and check both trajectories afterwards.
    if (i) Native(c, base, SET_CAR_HEADING, {car, Bits(90.f)});
    Native(c, base, GET_CAR_SPEED, {car, out});
    if (Float(Rd32(out)) < 6.f) Native(c, base, SET_CAR_FORWARD_SPEED, {car, Bits(8.f)});
  }
  if (!shot && xyz[1][0] - xyz[0][0] > 5.2f) return;
  for (int i = 0; i < 2; ++i)
    WarnF("gtaiv: bench: crossing %u lane %d model %08X handle %08X at %.4f,%.4f,%.4f\n",
          shot, i, model, cars[i], xyz[i][0], xyz[i][1], xyz[i][2]);
  for (uint32_t car : cars) WheelSample(car, shot);
  Shot(shot++);
}

// Short, isolated image checks. Wait for streaming and for a moving
// player, then request consecutive screenshots at render waits.
void MotionScene(Ctx& c, uint32_t base, uint32_t ped, const Scene& s, uint32_t frames) {
  static bool started = false;
  static int moving = 0, shots = 0;
  if (shots == s.count) return;
  if (frames < (s.drive ? 240u : 170u)) return;
  const uint32_t out = base + kOut;
  if (!started) {
    if (s.drive) {
      // Reuse a streamed car. Loading a model requires a running script
      // thread, which the main loop's render wait does not have.
      const uint32_t car = Native(c, base, GET_CLOSEST_CAR, {Bits(s.x), Bits(s.y), Bits(s.z), Bits(80.f), 0, 70});
      if (!car) return;
      if (!(Native(c, base, GET_CLOSEST_CAR_NODE_WITH_HEADING,
                   {Bits(s.x), Bits(s.y), Bits(s.z), out, out + 4, out + 8, out + 12}) & 0xff)) return;
      const uint32_t heading = Rd32(out + 12);
      Native(c, base, SET_CAR_COORDINATES, {car, Rd32(out), Rd32(out + 4), Rd32(out + 8)});
      Native(c, base, SET_CAR_HEADING, {car, heading});
      Native(c, base, SET_CAR_ON_GROUND_PROPERLY, {car});
      Native(c, base, WARP_CHAR_INTO_CAR, {ped, car});
      Native(c, base, SET_CAM_BEHIND_PED, {ped});
      Native(c, base, SET_CAR_FORWARD_SPEED, {car, Bits(14.f)});
    } else {
      Native(c, base, SET_CHAR_COMPONENT_VARIATION, {ped, 1, 16, 0});
    }
    started = true;
    WarnF("gtaiv: bench: motion ready\n");
    return;
  }
  const bool in_car = (Native(c, base, IS_CHAR_IN_ANY_CAR, {ped}) & 0xff) != 0;
  Native(c, base, GET_CHAR_SPEED, {ped, out});
  const float speed = Float(Rd32(out));
  if (s.coast) {
    // Sample the unassisted roll. Neither read the back buffer nor force
    // the speed or simulation step while measuring.
    if (frames % 10 != 0) return;
    Native(c, base, GET_TIME_OF_DAY, {out, out + 4});
    const uint32_t hour = Rd32(out);
    Native(c, base, GET_CURRENT_WEATHER, {out});
    const uint32_t weather = Rd32(out);
    Native(c, base, GET_CAR_CHAR_IS_USING, {ped, out});
    const uint32_t car = in_car ? Rd32(out) : 0;
    Native(c, base, GET_CHAR_COORDINATES, {ped, out, out + 4, out + 8});
    const double now = std::chrono::duration<double>(std::chrono::system_clock::now().time_since_epoch()).count();
    WarnF("gtaiv: bench: coast %.6f %08X %.3f %.3f %.3f %u %u %.4f\n", now, car,
          Float(Rd32(out)), Float(Rd32(out + 4)), speed, hour, weather, Float(Rd32(0x01311D48)));
    return;
  }
  if (frames % 30 == 0) WarnF("gtaiv: bench: awaiting motion, speed %.3f\n", speed);
  if (s.drive != in_car || !(speed > (s.drive ? 7.f : 3.f))) {
    moving = 0;
    return;
  }
  if (++moving < 18) return;
  uint32_t actor = ped;
  if (in_car) {
    Native(c, base, GET_CAR_CHAR_IS_USING, {ped, out});
    actor = Rd32(out);
  }
  Native(c, base, GET_CHAR_COORDINATES, {ped, out, out + 4, out + 8});
  WarnF("gtaiv: bench: motion %s %d at %.3f,%.3f,%.3f speed %.3f handle %08X\n", in_car ? "drive" : "sprint",
        shots, Float(Rd32(out)), Float(Rd32(out + 4)), Float(Rd32(out + 8)), speed, actor);
  if (s.joints) JointSample(c, base, ped, shots);
  if (s.night) {
    Native(c, base, GET_TIME_OF_DAY, {out, out + 4});
    const uint32_t hour = Rd32(out);
    Native(c, base, GET_CURRENT_WEATHER, {out});
    WarnF("gtaiv: bench: weather %d hour %u type %u rain %.5f\n", shots, hour, Rd32(out), Float(Rd32(0x01311D48)));
  }
  Shot(shots++);
}

// The play log (GTAIV_PLAY_LOG, on unless 0).
bool PlayLog() {
  static const bool on = [] {
    const char* e = std::getenv("GTAIV_PLAY_LOG");
    return !(e && *e == '0');
  }();
  return on;
}

// Whether 5 s have passed since the last play log line.
bool PlayLogDue() {
  using Clock = std::chrono::steady_clock;
  static Clock::time_point last{};
  const Clock::time_point now = Clock::now();
  if (now - last < std::chrono::seconds(5)) return false;
  last = now;
  return true;
}

}  // namespace

void GtaivPadIconsFrame();  // pad_icons.cpp
void GtaivPadFeedbackFrame(Ctx& c);  // pad_feedback.cpp
void GtaivAchievementVehicleFrame(Ctx& c);  // vehicles_misc.cpp
void GtaivBloomSettingsFrame(Ctx& c);  // bloom_menu.cpp

// The main loop's wait for the render thread (thiscall, no arguments).
void f_008A1860(Ctx& c) {
  MainLoopWaitRender(c);
  GtaivBloomSettingsFrame(c);
  GtaivPadIconsFrame();
  GtaivPadFeedbackFrame(c);
  GtaivAchievementVehicleFrame(c);
#if defined(TARGET_OS_IOS) && TARGET_OS_IOS && !TARGET_OS_TV
  // The touch controls' layout, a few times a second.
  static uint32_t touch_frames = 0;
  if (++touch_frames % 10 == 0) {
    const uint32_t eax = c.eax, ebx = c.ebx, esi = c.esi, edi = c.edi, ebp = c.ebp;
    const uint32_t esp = c.esp;
    const bool in_game = CallGuest(c, kFindPlayerPed, {}) != 0;
    bool in_vehicle = false, menu = false;
    if (in_game) {
      c.esp -= kSize;
      const uint32_t base = uint32_t(c.esp) & ~0xFu;
      c.esp = base;
      const uint32_t player =
          Native(c, base, CONVERT_INT_TO_PLAYERINDEX, {Native(c, base, GET_PLAYER_ID, {})});
      Native(c, base, GET_PLAYER_CHAR, {player, base + kOut});
      in_vehicle = (Native(c, base, IS_CHAR_IN_ANY_CAR, {Rd32(base + kOut)}) & 0xFF) != 0;
      menu = (Native(c, base, IS_PAUSE_MENU_ACTIVE, {}) & 0xFF) != 0;
    }
    c.eax = eax;
    c.ebx = ebx;
    c.esi = esi;
    c.edi = edi;
    c.ebp = ebp;
    c.esp = esp;
    ::GtaivTouchContext(in_game, in_vehicle, menu);
  }
#endif
  const Scene& s = Config();
  if (!s.log && s.x == 0 && s.y == 0 && !PlayLog()) return;

  // Frames since the player first existed: the scene is set up once the
  // world has settled after loading.
  static uint32_t frames = 0;
  static bool placed = false;
  const uint32_t eax = c.eax, ebx = c.ebx, esi = c.esi, edi = c.edi, ebp = c.ebp;
  const uint32_t esp = c.esp;
  const bool bench = s.log || s.x != 0 || s.y != 0;
  if (!CallGuest(c, kFindPlayerPed, {})) {
    frames = 0;
  } else if (++frames >= 120 && (bench || PlayLogDue())) {
    c.esp -= kSize;
    const uint32_t base = uint32_t(c.esp) & ~0xFu;
    c.esp = base;
    const uint32_t player =
        Native(c, base, CONVERT_INT_TO_PLAYERINDEX, {Native(c, base, GET_PLAYER_ID, {})});
    Native(c, base, GET_PLAYER_CHAR, {player, base + kOut});
    const uint32_t ped = Rd32(base + kOut);
    if (PlayLog() && (!bench || PlayLogDue())) {
      Native(c, base, GET_CHAR_COORDINATES, {ped, base + kOut, base + kOut + 4, base + kOut + 8});
      Native(c, base, GET_CHAR_HEADING, {ped, base + kOut + 12});
      const bool car = (Native(c, base, IS_CHAR_IN_ANY_CAR, {ped}) & 0xFF) != 0;
      const float x = Float(Rd32(base + kOut)), y = Float(Rd32(base + kOut + 4)), z = Float(Rd32(base + kOut + 8)),
                  h = Float(Rd32(base + kOut + 12));
      Native(c, base, GET_TIME_OF_DAY, {base + kOut, base + kOut + 4});
      const uint32_t hour = Rd32(base + kOut), minute = Rd32(base + kOut + 4);
      Native(c, base, GET_INTERIOR_FROM_CHAR, {ped, base + kOut});
      WarnF("gtaiv: play: at %.1f,%.1f,%.1f heading %.0f, %s, %02u:%02u, interior %u\n", x, y, z, h,
            car ? "in a car" : "on foot", hour, minute, Rd32(base + kOut));
    }
    if (!bench) {
    } else if (!s.log && !placed) {
      placed = true;
      if (s.hour >= 0) Native(c, base, FORCE_TIME_OF_DAY, {uint32_t(s.hour), 0});
      if (s.weather >= 0) Native(c, base, FORCE_WEATHER_NOW, {uint32_t(s.weather)});
      Native(c, base, LOAD_SCENE, {Bits(s.x), Bits(s.y), Bits(s.z)});
      Native(c, base, SET_CHAR_COORDINATES, {ped, Bits(s.x), Bits(s.y), Bits(s.z)});
      Native(c, base, SET_CHAR_HEADING, {ped, Bits(s.heading)});
      Native(c, base, SET_CAM_BEHIND_PED, {ped});
      WarnF("gtaiv: bench: player placed at %.2f,%.2f,%.2f heading %.1f\n", s.x, s.y, s.z,
            s.heading);
      if (s.reference) {
        // Clamp the timer's floor and ceiling only in the isolated
        // triplet. Synchronous readbacks must not shift the midpoint.
        Wr32(0x00F2E09C, Bits(1.f / 60.f));
        Wr32(0x00F2E0A0, Bits(1.f / 60.f));
      }
    } else if (s.glass || s.lod) {
      VehicleSequence(c, base, ped, s, frames);
    } else if (s.interface_test) {
      InterfaceSequence(c, base, frames);
    } else if (s.still || s.camera || s.hud) {
      CameraSequence(c, base, ped, s, frames);
    } else if (s.crossing) {
      Crossing(c, base, ped, s, frames);
    } else if (s.drive || s.sprint) {
      MotionScene(c, base, ped, s, frames);
    } else if (frames % 240 == 0) {
      Native(c, base, GET_CHAR_COORDINATES, {ped, base + kOut, base + kOut + 4, base + kOut + 8});
      Native(c, base, GET_CHAR_HEADING, {ped, base + kOut + 12});
      WarnF("gtaiv: bench: player at %.2f,%.2f,%.2f heading %.1f\n", Float(Rd32(base + kOut)),
            Float(Rd32(base + kOut + 4)), Float(Rd32(base + kOut + 8)),
            Float(Rd32(base + kOut + 12)));
    }
  }
  c.eax = eax;
  c.ebx = ebx;
  c.esi = esi;
  c.edi = edi;
  c.ebp = ebp;
  c.esp = esp;
}

}  // namespace recomp::gen
