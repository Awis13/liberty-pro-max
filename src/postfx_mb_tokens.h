// The game's PostFX composite (rage_postfx.fxc pixel shader 12, and 14: the
// same with the near depth of field too): its camera
// motion blur (7 samples of the stencil copy and the HDR scene along the
// pixel's velocity, c80.x gDirectionalMotionBlurLength times the
// reprojected motion) is wrapped in "if (c80.x != 0)", the result without
// it (r3.xyz, the depth of field's) taken otherwise. With the strength 0
// (the launcher's motion blur Off) the velocity is 0 and the shader blends
// the samples in by 0: the same image, 16 of its 25 texture reads skipped
// (measured 2.67 -> 1.34 ms at 3840x2160 on an M4, bit-identical output).
// A uniform branch. Matched by its exact instructions (the win32_30,
// _nv8, _atidx10 and _low_ati shaders; _nv6 and _nv7 left as they are):
// the texld from s6 that starts the blur, the multiply by c80 before it and
// the player-mask cmp that ends it.
//
// On by default for pixel shader 12 only; 14 (told by its near depth of
// field's instructions, IsNearDof) is left as the game has it until it is
// seen right in play. GTAIV_POSTFX_SKIP_IDLE_MB: 0 off; all: 14 skipped
// too; check: both compared, as below.
//
// `check` (GTAIV_POSTFX_SKIP_IDLE_MB=check): nothing skipped; the shader
// runs the blur as the game's does and compares its result with what the
// skip would give (r3), in the same frame from the same inputs, before the
// tone mapping: a pixel where they differ (squared distance over 1e-12, or
// NaN) is drawn magenta (1, 0, 1). Meaningful only with the blur's
// strength 0, where the two are meant to be the same.
#pragma once
#include <cstddef>
#include <cstdint>
#include <cstring>
#include <initializer_list>
#include <vector>

namespace gtaiv_postfx {

inline bool At(const std::vector<uint32_t>& t, size_t i, std::initializer_list<uint32_t> want) {
  if (i + want.size() > t.size()) return false;
  for (uint32_t w : want)
    if (t[i++] != w) return false;
  return true;
}

// GTAIV_POSTFX_SKIP_IDLE_MB: kOn (unset, or anything but the others):
// ps12 skipped; kOff (0); kAll: ps12 and ps14 skipped; kCheck: both
// compared, nothing skipped.
enum class Mode { kOff, kOn, kAll, kCheck };
inline Mode ModeFrom(const char* e) {
  if (!e || !*e) return Mode::kOn;
  if (std::strcmp(e, "check") == 0) return Mode::kCheck;
  if (std::strcmp(e, "all") == 0) return Mode::kAll;
  return *e == '0' ? Mode::kOff : Mode::kOn;
}

// Whether the shader has ps14's near depth of field: rcp r0.x, c78.x and
// mad r1.w, r0.z, -r0.x, c78.w (c78: its near planes; not in ps12).
inline bool IsNearDof(const std::vector<uint32_t>& t) {
  bool rcp = false, mad = false;
  for (size_t i = 0; i < t.size(); i++) {
    rcp = rcp || At(t, i, {0x02000006, 0x80010000, 0xA000004E});
    mad = mad || At(t, i, {0x04000004, 0x80080001, 0x80AA0000, 0x81000000, 0xA0FF004E});
  }
  return rcp && mad;
}

// True where the shader was ps12 (or ps14, with near_dof) and is patched now.
inline bool PatchIdleMotionBlur(std::vector<uint32_t>& t, bool check = false, bool near_dof = false) {
  if (t.empty() || t[0] != 0xFFFF0300u) return false;  // ps_3_0
  if (!near_dof && IsNearDof(t)) return false;
  size_t start = 0, end = 0, defs = 0, out = 0;
  for (size_t i = 1; i < t.size();) {
    const uint32_t op = t[i] & 0xFFFF;
    if (op == 0xFFFF) break;
    if (op == 0xFFFE) {
      i += 1 + ((t[i] >> 16) & 0x7FFF);
      continue;
    }
    if ((t[i] & 0xFFFF) == 0x51) defs = i + 6;  // def: past the last one
    // mul oC0.xyz, r0, r2.x (the colour written)
    if (At(t, i, {0x03000005, 0x80070800, 0x80E40000, 0x80000002})) out = i;
    // mul r0.yz, r0, c80 / mul r4.xy, r0.yzzw, c5.z / texld r5, v0, s6
    if (!start && At(t, i, {0x03000005, 0x80060000, 0x80E40000, 0xA0000050, 0x03000005, 0x80030004, 0x80E90000,
                            0xA0AA0005, 0x03000042, 0x800F0005, 0x90E40000, 0xA0E40806}))
      start = i + 8;
    // cmp r0.xyz, r1.w, r3, r0 (the player's pixels keep r3)
    if (start && !end && At(t, i, {0x04000058, 0x80070000, 0x80FF0001, 0x80E40003, 0x80E40000})) end = i + 5;
    i += 1 + ((t[i] >> 24) & 0xF);
  }
  if (!start || !end || !defs || !out || !(defs < start && end < out)) return false;
  if (t[start] == 0x02050029) return false;  // patched already
  if (check) {
    // (From the last place back, so the earlier ones' indices hold.)
    // The colour into r10; then oC0.xyz = (1e-12 - r9.w >= 0) ? r10 : magenta.
    t[out + 1] = 0x8007000A;
    t.insert(t.begin() + out + 4, {0x03000002, 0x8001000B, 0x81FF0009, 0xA0FF0007,    // add r11.x, -r9.w, c7.w
                                   0x04000058, 0x80070800, 0x8000000B, 0x80E4000A, 0xA0E40007});  // cmp oC0.xyz, r11.x, r10, c7
    // r9.w = |blurred result - r3|^2 (r9-r11 are free from here on).
    t.insert(t.begin() + end, {0x03000002, 0x80070009, 0x80E40000, 0x81E40003,     // add r9.xyz, r0, -r3
                               0x03000008, 0x80080009, 0x80E40009, 0x80E40009});  // dp3 r9.w, r9, r9
    // def c7, 1, 0, 1, 1e-12 (c7: no other register of the shader's)
    t.insert(t.begin() + defs, {0x05000051, 0xA00F0007, 0x3F800000, 0x00000000, 0x3F800000, 0x2B8CBCCC});
    return true;
  }
  // else; mov r0.xyz, r3; endif
  t.insert(t.begin() + end, {0x0000002A, 0x02000001, 0x80070000, 0x80E40003, 0x0000002B});
  // if_ne c80.x, c1.x (c1.x: a def's 0)
  t.insert(t.begin() + start, {0x02050029, 0xA0000050, 0xA0000001});
  return true;
}

}  // namespace gtaiv_postfx
