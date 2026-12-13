#pragma once

#include <cstdint>

namespace gtaiv {

// One clock per presenting thread. A slow frame or a pause resets the
// deadline so there's no burst of short frames to catch up afterwards.
class FramePacer {
 public:
  template <class Clock, class Sleep>
  void Wait(uint64_t period, Clock now, Sleep sleep) {
    if (!period) return;
    uint64_t ready = now();
    if (ready < next_) {
      sleep(next_ - ready);
      ready = now();
    }
    next_ = ready + period;
  }

 private:
  uint64_t next_ = 0;
};

}  // namespace gtaiv
