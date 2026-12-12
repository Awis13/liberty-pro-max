#pragma once

// Material tags for temporal motion, independent of the lighting path.
// Vehicle bodies can use the deferred techniques and may themselves be
// skinned. Recognize their damage and dirt samplers before bone inputs.
#include "shader_ctab.h"

namespace gtaiv_motion {
inline uint8_t Group(const std::vector<uint32_t>& t) {
  using namespace gtaiv_shader;
  if (t.empty()) return 0;
  if ((t[0] >> 16) == 0xfffe) {
    if (CtabRegister(t, "gBoneDamage0", kFloatSet) >= 0) return 2;
    // Projected decals can also have a damage sampler.
    if (CtabRegister(t, "DamageSampler", kSamplerSet) >= 0 && CtabRegister(t, "gDayNightEffects", kFloatSet) < 0)
      return 1;
  } else if ((t[0] >> 16) == 0xffff) {
    if (CtabRegister(t, "damageTextureSampler", kSamplerSet) >= 0) return 2;
    if (CtabRegister(t, "DirtSampler", kSamplerSet) >= 0 || CtabRegister(t, "DamageVertBuffer", kSamplerSet) >= 0 ||
        CtabRegister(t, "DamageSampler", kSamplerSet) >= 0)
      return 1;
  }
  return 0;
}
}  // namespace gtaiv_motion
