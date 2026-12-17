#pragma once

#include <cmath>
#include <cstdint>

#include "rt_cascades.h"

namespace gtaiv_shadows {

// The game's shader selects a tile by summing the first k+1 components
// of each scale and offset vector. Its light-space depth is distance
// along the light direction relative to the camera (008C7360).
struct Projection {
  float select[4][4];  // scale x, scale y, offset x, offset y
  float splits[4];
  float texels[4];     // 1/atlas width, 1/height, half texel, shadow range
  float matrix[4][4];
  float light[3];
  float camera[3];

  double UV(int k, int axis, int row) const {
    double scale = 0, offset = 0;
    for (int i = 0; i <= k; ++i) {
      scale += select[axis][i];
      offset += select[axis + 2][i];
    }
    return matrix[row][axis] * scale + (row == 3 ? offset : 0);
  }

  // Bound the change of an affine lookup over a sphere around the
  // camera by its change at the centre plus radius times gradient length.
  bool CloseTo(const Projection& old, int k) const {
    const double range = texels[3];
    if (!(range > 0 && range == old.texels[3])) return false;
    double depth = 0, tilt = 0;
    for (int i = 0; i < 3; ++i) {
      depth += (double(camera[i]) - old.camera[i]) * old.light[i];
      const double d = double(light[i]) - old.light[i];
      tilt += d * d;
    }
    if (!(std::abs(depth) + range * std::sqrt(tilt) <= 0.02)) return false;
    for (int a = 0; a < 2; ++a) {
      if (!(texels[a] > 0 && texels[a] == old.texels[a])) return false;
      double centre = UV(k, a, 3) - old.UV(k, a, 3), slope = 0;
      for (int i = 0; i < 3; ++i) {
        const double d = UV(k, a, i) - old.UV(k, a, i);
        centre += camera[i] * d;
        slope += d * d;
      }
      if (!(std::abs(centre) + range * std::sqrt(slope) <= 0.5 * texels[a])) return false;
    }
    return true;
  }
};

// Keep the nearest tile fresh. The two middle tiles together cost about
// as many draws as the far tile. Alternate the two groups, reusing only
// tiles actually copied on the preceding frame, and only at high rates.
class Schedule {
 public:
  using Targets = gtaiv_rt_cascades::CascadeTargets;

  void Begin(const Projection& current, const Targets& targets, uint64_t now) {
    reuse_ = 0;
    if (now - last_ <= 20000000 && gtaiv_rt_cascades::SameTargets(targets, targets_)) {
      for (int k = 1; k <= 3; ++k) {
        const unsigned bit = 1u << k;
        if ((copied_ & group_ & bit) && current.CloseTo(previous_, k)) reuse_ |= bit;
      }
    }
    group_ ^= 0xE;
    copied_ = 0;
    last_ = now;
    targets_ = targets;
    previous_ = current;
  }

  bool Reuse(uint32_t bit) const { return (reuse_ & bit) != 0; }
  void Copied(uint32_t bit) { copied_ |= bit; }

 private:
  Projection previous_{};
  Targets targets_{};
  uint64_t last_ = 0;
  uint32_t group_ = 8, copied_ = 0, reuse_ = 0;
};

}  // namespace gtaiv_shadows
