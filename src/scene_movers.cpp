// What moves on its own in the frame, for the motion blur (x86recomp's
// motion_blur.h): the vehicles near the camera, each with its own motion, so
// that oncoming traffic streaks and a car keeping pace stays sharp, and the
// player with the vehicle driven, which never blur. Read from the game's pools
// on the render thread, once a frame (rt_lights.cpp's 00A2E9D0); nothing in
// the game changes.
//
// The game's thread may already be moving them for its next frame. So a
// velocity is taken over several frames, and each box is made longer by the
// way a vehicle goes in one.

#include "scene_movers.h"

#include <algorithm>
#include <chrono>
#include <cmath>
#include <cstring>
#include <utility>
#include <vector>

#include "runtime/gfx/device.h"
#include "runtime/lifted.h"
#include "runtime/runtime.h"
#include "scene_movers_logic.h"

namespace gtaiv_movers {
namespace {

using namespace recomp;

constexpr uint32_t kVehiclePool = 0x01252CD0;  // objects, flags, count, size
constexpr uint32_t kModelInfos = 0x0122C168;   // by model index
constexpr uint32_t kModelCount = 31000;
constexpr uint32_t kMatrix = 0x20;             // an entity's: right, forward, up, place, 16 bytes each
constexpr uint32_t kModelIndex = 0x2E;
constexpr uint32_t kBoundsLo = 0x20, kBoundsHi = 0x30;  // a model info's (GET_MODEL_DIMENSIONS, 00B50640)
constexpr float kNear = 120.0f;                // metres from the player
constexpr float kSlowest = 1.0f;               // metres a second

float F32(uint32_t va) {
  const uint32_t b = Rd32(va);
  float v;
  std::memcpy(&v, &b, 4);
  return v;
}

// The player's CPed (what FindPlayerPed, 007CD230, reads) and the vehicle it
// is all the way in, or 0.
uint32_t PlayerPed() {
  const uint32_t i = Rd32(0x00F2E0B4);
  if (i >= 32) return 0;
  const uint32_t info = Rd32(0x01100498 + 4 * i);
  return info ? Rd32(info + 0x58C) : 0;
}
uint32_t PlayerVehicle(uint32_t ped) { return ped && (Rd8(ped + 0x26C) & 4) ? Rd32(ped + 0xB40) : 0; }

// An entity's directions and place. False without a matrix or with one that
// is none.
bool Place(uint32_t entity, gfx::SceneMover* m) {
  const uint32_t matrix = entity ? Rd32(entity + kMatrix) : 0;
  if (!matrix) return false;
  for (uint32_t r = 0; r < 3; r++) {
    float length = 0;
    for (uint32_t i = 0; i < 3; i++) {
      m->axis[r][i] = F32(matrix + r * 16 + i * 4);
      length += m->axis[r][i] * m->axis[r][i];
    }
    if (!(std::fabs(length - 1) < 0.1f)) return false;
  }
  for (uint32_t i = 0; i < 3; i++) {
    m->at[i] = F32(matrix + 0x30 + i * 4);
    if (!std::isfinite(m->at[i])) return false;
  }
  return true;
}

bool ModelBounds(uint32_t entity, float lo[3], float hi[3]) {
  const uint32_t model = Rd16(entity + kModelIndex);
  const uint32_t info = model < kModelCount ? Rd32(kModelInfos + 4 * model) : 0;
  if (!info) return false;
  for (uint32_t i = 0; i < 3; i++) {
    lo[i] = F32(info + kBoundsLo + i * 4);
    hi[i] = F32(info + kBoundsHi + i * 4);
    if (!(hi[i] - lo[i] > 0.1f) || !(hi[i] - lo[i] < 80.0f)) return false;
  }
  return true;
}

}  // namespace

void Give() {
  if (!gfx::WantsSceneMovers()) return;
  static std::vector<Track> tracks;
  static std::vector<gfx::SceneMover> movers;
  static std::vector<std::pair<float, gfx::SceneMover>> moving;
  movers.clear();
  moving.clear();
  const uint32_t ped = PlayerPed(), driven = PlayerVehicle(ped);
  // (Not the game's clock: as seen, slowed down with the game or paused.)
  const uint32_t now = uint32_t(std::chrono::duration_cast<std::chrono::milliseconds>(
                                    std::chrono::steady_clock::now().time_since_epoch()).count());
  gfx::SceneMover me = {};
  const bool known = Place(ped, &me);
  const uint32_t pool = Rd32(kVehiclePool);
  const uint32_t cars = pool ? Rd32(pool) : 0, flags = pool ? Rd32(pool + 4) : 0;
  const uint32_t count = cars && flags ? std::min(Rd32(pool + 8), 4096u) : 0, stride = pool ? Rd32(pool + 0xC) : 0;
  tracks.resize(count);
  for (uint32_t i = 0; known && i < count; i++) {
    const uint8_t flag = Rd8(flags + i);
    const uint32_t car = cars + i * stride;
    gfx::SceneMover m = {};
    float far = 0;
    if (!(flag & 0x80) && Place(car, &m)) far = std::hypot(m.at[0] - me.at[0], m.at[1] - me.at[1], m.at[2] - me.at[2]);
    if ((flag & 0x80) || !(far < kNear) || !ModelBounds(car, m.lo, m.hi)) {
      tracks[i] = {};
      continue;
    }
    tracks[i].Seen(flag, m.at, now, m.velocity);
    const float speed = std::hypot(m.velocity[0], m.velocity[1], m.velocity[2]);
    m.still = car == driven;
    if (!m.still && speed < kSlowest) continue;
    VehicleBox(&m);
    if (m.still) movers.push_back(m);
    else moving.emplace_back(far, m);
  }
  if (known) {
    // (On a motorbike, or leaning out of a window, beyond the vehicle's box.)
    const bool rides = !movers.empty();
    if (rides) std::memcpy(me.velocity, movers[0].velocity, sizeof me.velocity);
    me.still = true;
    PlayerBox(&me, rides);
    movers.push_back(me);
  }
  // The nearest first: the renderer takes only so many.
  std::sort(moving.begin(), moving.end(), [](const auto& a, const auto& b) { return a.first < b.first; });
  for (const auto& m : moving) movers.push_back(m.second);
  gfx::SetSceneMovers(movers.data(), movers.size());
}

}  // namespace gtaiv_movers
