// The Mac launcher's window height (src/launcher_height.h).
#include "launcher_height.h"

#include <cstdio>

using namespace launcher_height;

int main() {
  int failures = 0;
  auto check = [&](double got, double want, const char* what) {
    if (got == want) return;
    std::fprintf(stderr, "FAIL: %s: got %g, want %g\n", what, got, want);
    failures++;
  };
  // A 620 pt window showing 402 pt of a 692 pt General tab needs 290 more.
  check(InitialContentHeight(620, 692, 402, 1266), 910, "the General tab fits on a tall screen");
  check(InitialContentHeight(620, 692, 402, 620), 620, "a small screen limits the height");
  check(InitialContentHeight(620, 200, 402, 1266), 500, "a short tab keeps the minimum");
  // A 540 pt screen: the tallest content is below the minimum.
  check(InitialContentHeight(620, 200, 402, 488), 488, "the screen wins over the minimum");
  check(MaxFrameHeight(700), 652, "a margin is left on the screen");
  check(MaxFrameHeight(540), 520, "the smallest limit");

  auto round_trip = [&](double frame, double max, double shown, const char* what) {
    const double up = ShownHeight(frame, max);
    check(up, shown, what);
    check(HiddenHeight(up, up - frame), frame, what);
  };
  round_trip(784, 1298, 814, "room for the line");
  round_trip(652, 652, 652, "a window at its tallest");
  round_trip(640, 652, 652, "room for part of the line");
  round_trip(700, 652, 700, "a window the player made taller than the limit");
  check(HiddenHeight(500, 30), 500, "resized down while the line was shown");
  return failures ? 1 : 0;
}
