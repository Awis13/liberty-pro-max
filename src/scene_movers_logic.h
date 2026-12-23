#pragma once
// scene_movers.cpp's sums, apart from the game's memory.

#include <cmath>
#include <cstdint>

#include "runtime/gfx/device.h"

namespace gtaiv_movers {

// Where a pool's slot was in the last frames, for its velocity.
struct Track {
  static constexpr int kKept = 6;
  static constexpr float kJump = 120.0f;  // metres a second: faster is a new place
  float at[kKept][3] = {};
  uint32_t ms[kKept] = {};
  int n = 0;
  uint8_t flag = 0;  // the slot's: another one is another vehicle

  // Seen at `now`; `out`: metres a second, over the frames kept.
  void Seen(uint8_t slot_flag, const float place[3], uint32_t now, float out[3]) {
    out[0] = out[1] = out[2] = 0;
    if (n && (slot_flag != flag || now < ms[n - 1] || now - ms[n - 1] > 500)) n = 0;
    flag = slot_flag;
    if (n && now > ms[n - 1]) {
      const float* l = at[n - 1];
      const float way = std::hypot(place[0] - l[0], place[1] - l[1], place[2] - l[2]);
      // (Two frames' way at most in one's time, and a metre for a nudge.)
      if (way > kJump * 2 * float(now - ms[n - 1]) * 1e-3f + 1.0f) n = 0;
    }
    if (!n || now > ms[n - 1]) {
      if (n == kKept) {
        for (int i = 1; i < kKept; i++) {
          ms[i - 1] = ms[i];
          for (int k = 0; k < 3; k++) at[i - 1][k] = at[i][k];
        }
        n--;
      }
      ms[n] = now;
      for (int k = 0; k < 3; k++) at[n][k] = place[k];
      n++;
    }
    if (n < 2) return;
    const float seconds = float(ms[n - 1] - ms[0]) * 1e-3f;
    for (int k = 0; k < 3; k++) out[k] = (at[n - 1][k] - at[0][k]) / seconds;
  }
};

// The box longer to both sides by the way gone in a frame (the drawn frame
// is up to one behind the game's memory).
inline void Stretch(recomp::gfx::SceneMover* m) {
  constexpr float kFrame = 0.034f;
  for (int i = 0; i < 3; i++) {
    float along = 0;
    for (int k = 0; k < 3; k++) along += m->velocity[k] * m->axis[i][k];
    m->lo[i] -= std::fabs(along) * kFrame;
    m->hi[i] += std::fabs(along) * kFrame;
  }
}

// A vehicle's box from its model's bounds: room for mirrors and what sticks
// out, a rider on something as narrow as a motorbike, and the road it stands
// on left out.
inline void VehicleBox(recomp::gfx::SceneMover* m) {
  constexpr float kRoom = 0.12f, kRoad = 0.06f, kNarrow = 1.3f, kRider = 0.7f;
  const bool narrow = m->hi[0] - m->lo[0] < kNarrow;
  Stretch(m);
  m->lo[0] -= kRoom;
  m->hi[0] += kRoom;
  m->lo[1] -= kRoom;
  m->hi[1] += kRoom;
  m->lo[2] += kRoad;
  m->hi[2] += narrow ? kRider : kRoom;
}

// The player's: a person's height, the origin at the hips; riding, no
// further down than the seat, for the road beside it.
inline void PlayerBox(recomp::gfx::SceneMover* m, bool rides) {
  const float lo[3] = {-0.65f, -0.65f, rides ? -0.4f : -0.97f}, hi[3] = {0.65f, 0.65f, 1.0f};
  for (int i = 0; i < 3; i++) m->lo[i] = lo[i], m->hi[i] = hi[i];
  Stretch(m);
  m->lo[2] = lo[2];
}

}  // namespace gtaiv_movers
