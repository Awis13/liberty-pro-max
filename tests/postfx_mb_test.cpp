// The PostFX composite's motion blur skipped while its strength is 0
// (src/postfx_mb_tokens.h). The option's values (GTAIV_POSTFX_SKIP_IDLE_MB:
// on unless 0; all, check). With GTAIV_GAME_DIR set (the install): every
// fragment of the game's rage_postfx.fxc in each of the six shader folders;
// by default the patch takes pixel shader 12 only, of the folders whose
// shaders are the ones it was written from; with the near depth of field's
// too (all, check) 12 and 14 (14: the same composite with the near depth of
// field, its blur and what follows it the same), and nothing else, not
// twice, 8 tokens more (23 for the check), and both translate
// (hlsl::TranslateBytecode); the patched shader runs the original's
// instructions in the same order with the if, else, mov and endif inserted.
// Skipped without it.

#include <cstdio>
#include <cstdlib>
#include <cstring>
#include <fstream>
#include <iterator>
#include <string>
#include <vector>

#include "postfx_mb_tokens.h"
#include "runtime/hlsl/hlsl.h"

namespace {

using Tokens = std::vector<uint32_t>;
int failures = 0;

void Check(bool ok, const char* what) {
  std::printf("%s: %s\n", ok ? "ok  " : "FAIL", what);
  if (!ok) failures++;
}

struct Fragment {
  bool pixel;
  int index;
  Tokens tokens;
};

// tools/fxc_shaders.py's reading of an rgxa effect.
bool Fragments(const std::vector<uint8_t>& d, std::vector<Fragment>* out) {
  if (d.size() < 5 || std::memcmp(d.data(), "rgxa", 4) != 0) return false;
  size_t p = 4;
  for (int stage = 0; stage < 2; stage++) {
    if (p >= d.size()) return false;
    const int n = d[p++];
    for (int k = 0; k < n; k++) {
      if (p >= d.size()) return false;
      const int vars = d[p++];
      for (int v = 0; v < vars; v++) {
        p += 4;
        if (p >= d.size()) return false;
        p += 1 + d[p];
      }
      if (p + 4 > d.size()) return false;
      const size_t size = size_t(d[p]) | size_t(d[p + 1]) << 8;
      p += 4;
      if (p + size > d.size()) return false;
      if (size) {
        Fragment f{stage == 1, k, Tokens(size / 4)};
        std::memcpy(f.tokens.data(), d.data() + p, size / 4 * 4);
        out->push_back(std::move(f));
      }
      p += size;
    }
  }
  return true;
}

// The tokens with the patch's insertions taken out (if_ne c80.x, c1.x;
// else; mov r0.xyz, r3; endif): the original's, when it only inserted.
Tokens Unpatched(const Tokens& t) {
  Tokens u;
  for (size_t i = 0; i < t.size(); i++) {
    if (i + 2 < t.size() && t[i] == 0x02050029 && t[i + 1] == 0xA0000050 && t[i + 2] == 0xA0000001) {
      i += 2;
      continue;
    }
    if (i + 4 < t.size() && t[i] == 0x2A && t[i + 1] == 0x02000001 && t[i + 2] == 0x80070000 &&
        t[i + 3] == 0x80E40003 && t[i + 4] == 0x2B) {
      i += 4;
      continue;
    }
    u.push_back(t[i]);
  }
  return u;
}

void GameChecks(const char* game) {
  int folders = 0, patched_total = 0;
  for (const char* folder :
       {"win32_30", "win32_30_nv6", "win32_30_nv7", "win32_30_nv8", "win32_30_atidx10", "win32_30_low_ati"}) {
    const std::string path = std::string(game) + "/common/shaders/" + folder + "/rage_postfx.fxc";
    std::ifstream in(path, std::ios::binary);
    if (!in) {
      Check(false, (path + ": there").c_str());
      continue;
    }
    folders++;
    const std::vector<uint8_t> data((std::istreambuf_iterator<char>(in)), std::istreambuf_iterator<char>());
    std::vector<Fragment> frags;
    if (!Fragments(data, &frags)) {
      Check(false, (path + ": an rgxa effect").c_str());
      continue;
    }
    bool ok = true;
    int patched = 0;
    int patched_default = 0;
    for (const Fragment& f : frags) {
      // The default: ps12's only (ps14 the game's own until seen in play).
      Tokens d = f.tokens;
      if (gtaiv_postfx::PatchIdleMotionBlur(d)) {
        patched_default++;
        ok = ok && f.pixel && f.index == 12 && !gtaiv_postfx::IsNearDof(f.tokens) && d.size() == f.tokens.size() + 8;
      } else {
        ok = ok && d == f.tokens;
      }
      Tokens t = f.tokens, c = f.tokens;
      const bool p = gtaiv_postfx::PatchIdleMotionBlur(t, false, true),
                 pc = gtaiv_postfx::PatchIdleMotionBlur(c, true, true);
      if (!p) {
        ok = ok && !pc && t == f.tokens && c == f.tokens;
        continue;
      }
      patched++;
      ok = ok && gtaiv_postfx::IsNearDof(f.tokens) == (f.index == 14);
      Tokens again = t;
      ok = ok && (f.index != 12 || d == t);
      std::string err;
      recomp::hlsl::Program a, b;
      const bool ta = recomp::hlsl::TranslateBytecode(t.data(), t.size(), &a, &err);
      if (!ta) std::printf("  %s ps%d: %s\n", folder, f.index, err.c_str());
      const bool tb = recomp::hlsl::TranslateBytecode(c.data(), c.size(), &b, &err);
      if (!tb) std::printf("  %s ps%d check: %s\n", folder, f.index, err.c_str());
      ok = ok && f.pixel && (f.index == 12 || f.index == 14) && pc && t.size() == f.tokens.size() + 8 &&
           c.size() == f.tokens.size() + 23 && !gtaiv_postfx::PatchIdleMotionBlur(again) && again == t &&
           Unpatched(t) == f.tokens && ta && tb;
    }
    patched_total += patched;
    std::printf("  %s: %d patched by default, %d with the near depth of field's\n", folder, patched_default, patched);
    ok = ok && ((patched_default == 0 && patched == 0) || (patched_default == 1 && patched == 2));
    Check(ok, (std::string(folder) + ": by default pixel shader 12 only, with the near depth of field's 12 and 14 (or none), "
                                     "once, both forms translated, nothing else of the original changed")
                  .c_str());
  }
  Check(folders == 6, "the game's rage_postfx.fxc in all six shader folders");
  Check(patched_total >= 1, "the shader found in one folder at least");
}

}  // namespace

int main() {
  // Not a ps_3_0: left alone.
  Tokens vs = {0xFFFE0300, 0x0000FFFF};
  Check(!gtaiv_postfx::PatchIdleMotionBlur(vs, false, true) && vs.size() == 2, "a vertex shader left alone");
  // The option: on unless 0 (ps12); all: ps14 too; check: both compared.
  using gtaiv_postfx::Mode;
  using gtaiv_postfx::ModeFrom;
  Check(ModeFrom(nullptr) == Mode::kOn && ModeFrom("") == Mode::kOn && ModeFrom("1") == Mode::kOn,
        "unset, empty or 1: on (pixel shader 12)");
  Check(ModeFrom("0") == Mode::kOff, "0: off");
  Check(ModeFrom("all") == Mode::kAll, "all: 12 and 14");
  Check(ModeFrom("check") == Mode::kCheck, "check: 12 and 14 compared");
  if (const char* game = std::getenv("GTAIV_GAME_DIR"); game && *game)
    GameChecks(game);
  else
    std::printf("skipped the game's shaders: GTAIV_GAME_DIR not set\n");
  if (failures) return 1;
  std::puts("postfx motion blur patch: ok");
  return 0;
}
