// The motion blur's moving boxes (scene_movers_logic.h): a velocity over
// uneven frames, a new vehicle in the slot and a jump start over, a pause
// stops it; the boxes' room, the road left out, longer along the motion.

#include <cstdio>

#include "scene_movers_logic.h"

using namespace gtaiv_movers;

namespace {
int failures = 0;
void Check(bool ok, const char* what) {
  if (ok) return;
  std::fprintf(stderr, "FAIL: %s\n", what);
  failures++;
}
bool Near(float a, float b, float by) { return std::fabs(a - b) <= by; }
}  // namespace

int main() {
  float v[3];
  {
    // 30 m/s, seen 16 ms apart; every other time the game is a frame ahead.
    Track t;
    uint32_t ms = 1000;
    for (int i = 0; i < 40; i++, ms += 16) {
      const float at[3] = {100 + 0.48f * float(i + (i & 1)), 5, 0};
      t.Seen(1, at, ms, v);
      if (i == 0) Check(v[0] == 0, "one frame has no velocity");
      if (i > 6) Check(Near(v[0], 30, 6.5f) && v[1] == 0, "a velocity over the frames");
    }
    const float stop[3] = {120, 5, 0};
    for (int i = 0; i < 8; i++, ms += 16) t.Seen(1, stop, ms, v);
    Check(v[0] == 0, "a pause stops it");
    const float next[3] = {121, 5, 0};
    t.Seen(2, next, ms, v);
    Check(v[0] == 0 && t.n == 1, "another vehicle in the slot");
    const float far[3] = {400, 5, 0};
    t.Seen(2, far, ms + 16, v);
    Check(v[0] == 0 && t.n == 1, "a jump");
    t.Seen(2, far, ms + 2000, v);
    Check(t.n == 1, "long unseen");
    t.Seen(2, far, ms + 2000, v);
    Check(t.n == 1 && v[0] == 0, "twice at one time");
  }
  {
    recomp::gfx::SceneMover m = {{{1, 0, 0}, {0, 1, 0}, {0, 0, 1}}, {}, {-1, -2.5f, -0.6f}, {1, 2.5f, 0.9f}, {0, 30, 0}, false};
    recomp::gfx::SceneMover bike = m;
    VehicleBox(&m);
    Check(Near(m.lo[0], -1.12f, 1e-4f) && Near(m.hi[0], 1.12f, 1e-4f), "room for the mirrors");
    Check(Near(m.lo[1], -3.64f, 1e-3f) && Near(m.hi[1], 3.64f, 1e-3f), "longer by a frame's way");
    Check(Near(m.lo[2], -0.54f, 1e-4f), "without the road");
    bike.lo[0] = -0.4f, bike.hi[0] = 0.4f;
    VehicleBox(&bike);
    Check(bike.hi[2] - m.hi[2] > 0.5f, "room for a rider");
    recomp::gfx::SceneMover a = {{{1, 0, 0}, {0, 1, 0}, {0, 0, 1}}, {}, {}, {}, {0, 6, -9}, true}, b = a;
    PlayerBox(&a, false);
    PlayerBox(&b, true);
    Check(Near(a.lo[2], -0.97f, 1e-4f) && Near(b.lo[2], -0.4f, 1e-4f) && a.hi[1] > 0.8f, "the player's box");
  }
  if (!failures) std::printf("scene_movers_test: ok\n");
  return failures ? 1 : 0;
}
