// Android diagnostic build only. An ADB request arms one normal / minimal /
// normal comparison. Keep the per-frame samples in memory until it finishes.
#include <unistd.h>

#include <array>
#include <atomic>
#include <cstdio>
#include <cstdlib>
#include <string>
#include <vector>

#include "runtime/gfx/cpu_ceiling.h"
#include "runtime/lifted.h"
#include "runtime/runtime.h"

namespace recomp::gen {
namespace {

std::atomic<uint64_t> render_ns{0};

// Same pool and occupied flag as rt_lights.cpp. Global, not just visible cars.
uint32_t VehicleCount() {
  const uint32_t pool = Rd32(0x01252CD0);
  if (!pool) return 0;
  const uint32_t flags = Rd32(pool + 4), size = Rd32(pool + 8);
  if (!flags || size > 4096) return 0;
  uint32_t used = 0;
  for (uint32_t i = 0; i < size; ++i) used += !(Rd8(flags + i) & 0x80);
  return used;
}

std::string RequestFile() {
  const char* dir = std::getenv("GTAIV_DATA_DIR");
  if (!dir || !*dir) return {};
  std::fprintf(stderr, "ceiling: ready pid=%d\n", getpid());
  return std::string(dir) + "/cpu-ceiling-" + std::to_string(getpid()) + ".once";
}

}  // namespace

void CpuCeilingRender(uint64_t elapsed_ns) {
  render_ns.fetch_add(elapsed_ns, std::memory_order_relaxed);
}

void CpuCeilingFrame(uint64_t now_ns, uint64_t handoff_ns) {
  static const std::string path = RequestFile();
  static uint64_t poll_ns = 0;
  static uint32_t vehicles = 0;
  static unsigned last_phase = 0;
  static std::vector<std::array<uint64_t, 14>> samples;
  auto& gpu = gfx::cpu_ceiling;
  const unsigned phase = gpu.phase.load();
  if (phase != last_phase) {
    last_phase = phase;
    if (phase) {
      std::fprintf(stderr, "ceiling: phase=%u\n", phase);
      poll_ns = 0;
    } else {
      std::string output;
      for (const auto& sample : samples) {
        output += "cc";
        for (uint64_t value : sample) output += " " + std::to_string(value);
        output += '\n';
      }
      output += "ceiling: done\n";
      std::fwrite(output.data(), 1, output.size(), stderr);
      samples.clear();
    }
  }
  if (now_ns >= poll_ns) {
    poll_ns = now_ns + 500'000'000;
    if (phase) {
      vehicles = VehicleCount();
    } else if (!path.empty()) {
      if (FILE* f = std::fopen(path.c_str(), "r")) {
        int seconds = 0;
        const bool valid = std::fscanf(f, "%3d", &seconds) == 1;
        std::fclose(f);
        if (std::remove(path.c_str()) == 0 && valid && gpu.Request(seconds)) {
          samples.reserve(3 * seconds * 240);
          std::fprintf(stderr, "ceiling: start pid=%d seconds=%d\n", getpid(), seconds);
        }
      }
    }
  }
  if (!phase) return;
  // CTimer frame counter and clock in ms, as in vehicles_misc.cpp.
  samples.push_back({phase, now_ns, Rd32(0x010FCC30), Rd32(0x010FCB6C), handoff_ns,
                     render_ns.load(), gpu.presents.load(), gpu.draws.load(), gpu.passes.load(),
                     gpu.shows.load(), gpu.submits.load(), gpu.submit_ns.load(), gpu.fence_ns.load(),
                     vehicles});
}

}  // namespace recomp::gen
