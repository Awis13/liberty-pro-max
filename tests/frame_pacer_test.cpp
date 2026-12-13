#include "frame_pacer.h"

#include <cstdlib>

int main() {
  gtaiv::FramePacer pacer;
  uint64_t time = 100, waits = 0;
  auto clock = [&] { return time; };
  auto sleep = [&](uint64_t delay) {
    ++waits;
    time += delay + 1;  // one tick of scheduling delay
  };
  pacer.Wait(0, clock, sleep);
  pacer.Wait(10, clock, sleep);
  if (waits || time != 100) return EXIT_FAILURE;
  time += 3;
  pacer.Wait(10, clock, sleep);
  if (waits != 1 || time != 111) return EXIT_FAILURE;
  time += 6;
  pacer.Wait(10, clock, sleep);
  if (waits != 2 || time != 122) return EXIT_FAILURE;
  time += 35;
  pacer.Wait(10, clock, sleep);
  if (waits != 2 || time != 157) return EXIT_FAILURE;
  pacer.Wait(10, clock, sleep);
  if (waits != 3 || time != 168) return EXIT_FAILURE;
  pacer.Wait(0, clock, sleep);
  if (waits != 3 || time != 168) return EXIT_FAILURE;
}
