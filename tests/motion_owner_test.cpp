// Exercise the real draw-list wrappers with synthetic guest pools and
// commands. The lifted callees and draw consumer below need no game files.
#include "motion_owner.h"
#include "runtime/gfx/device.h"
#include "runtime/lifted.h"

#include <cstdio>

namespace recomp {
Process* g_proc = nullptr;
const char* Env(const char*) { return nullptr; }
namespace gfx {
bool enabled = false;
DrawOwner active;
bool WantsDrawOwners() { return enabled; }
DrawOwner CurrentDrawOwner() { return active; }
void SetDrawOwner(DrawOwner owner) { active = owner; }
}  // namespace gfx

gfx::DrawOwner seen;
void Dispatch(Ctx&, uint32_t, uint32_t) { seen = gfx::CurrentDrawOwner(); }
uint64_t CallGuest(Ctx&, gaddr, std::initializer_list<uint64_t>) {
  seen = gfx::CurrentDrawOwner();
  return 0;
}

namespace gen {
void f_00903B70(Ctx&);
void f_00940C60(Ctx&);
void f_00A26100(Ctx&);
void hook_0085E2D9(Ctx&);
void f_00903B70_lifted(Ctx& c) { motion_owner::Allocated(c.eax); }
void f_00940C60_lifted(Ctx& c) { motion_owner::Allocated(c.eax); }
void f_00A26100_lifted(Ctx& c) { f_00903B70(c); }
}  // namespace gen
}  // namespace recomp

namespace {
using namespace recomp;
using namespace recomp::gen;
constexpr uint32_t kBase = 0x011D6120, kIndex = 0x011D6134, kOffset = 0x011D613C;
constexpr uint32_t kCars = 0x01252CD0, kPeds = 0x018CB03C, kObjects = 0x01252B48;
constexpr uint32_t kA = 0x400000, kB = 0x800000;
constexpr uint32_t kPool = 0x10000, kFlags = 0x10100, kEntity = 0x10200;
int failures = 0;
void Check(bool ok, const char* message) {
  if (!ok) {
    std::fprintf(stderr, "FAIL: %s\n", message);
    ++failures;
  }
}

gfx::DrawOwner Read(uint32_t command, bool lifted = false) {
  Ctx c{};
  c.ecx = command;
  gfx::SetDrawOwner({77, false});
  seen = {};
  if (lifted)
    hook_0085E2D9(c);
  else
    motion_owner::Execute(c, 0, 0);
  Check(gfx::CurrentDrawOwner().id == 77, "restore outer render owner");
  return seen;
}

gfx::DrawOwner Write(uint32_t buffer, void (*submit)(Ctx&), uint32_t offset = 0) {
  Wr32(kIndex, buffer == kB);
  Wr32(kOffset, offset + 16);
  Ctx c{};
  c.ecx = kEntity;
  c.eax = buffer + offset;
  if (submit)
    submit(c);
  else
    motion_owner::Allocated(c.eax);
  return Read(c.eax);
}

void Test() {
  // Before any guest memory exists, the disabled path may not touch it.
  Ctx c{};
  c.ecx = kEntity;
  f_00903B70(c);
  f_00940C60(c);
  f_00A26100(c);
  Check(Read(kA).id == 77, "disabled dispatch preserves owner");

  Process process;
  g_proc = &process;
  if (!process.mem.Reserve(32)) return Check(false, "reserve guest memory");
  for (uint32_t va : {kPool, kBase, kCars, kPeds, kObjects})
    if (!process.mem.Commit(va, 0x400, Prot::RW)) return Check(false, "commit guest memory");
  Wr32(kBase, kA);
  Wr32(kBase + 4, kB);
  Wr32(kPool, kEntity - 64);
  Wr32(kPool + 4, kFlags);
  Wr32(kPool + 8, 2);
  Wr32(kPool + 12, 64);
  Wr16(kEntity + 0x2e, 42);
  gfx::enabled = true;

  uint64_t last = 0;
  for (uint32_t pool : {kCars, kPeds, kObjects}) {
    Wr32(pool, kPool);
    auto submit = pool == kPeds ? f_00940C60 : f_00903B70;
    Wr8(kFlags + 1, 0);
    auto first = Write(kA, submit);
    Check(first.id && first.id != last && first.tracked == (pool != kObjects), "pool identity and tracking");
    last = first.id;
    Check(Write(kB, submit).id == first.id, "same live slot across buffers");
    Check(Read(kA + 8, true).id == first.id, "lifted path inside span in other buffer");
    Check(!Write(kA, nullptr).id, "equal first address clears prior single-command owner");
    Check(Read(kB).id == first.id, "other buffer unaffected");
    Wr8(kFlags + 1, 1);
    auto next = Write(kA, submit);
    Check(next.id && next.id != first.id, "same address and model, new generation");
    Check(Write(kA, submit, 16).id == next.id && Read(kA).id == next.id, "adjacent commands");
    Check(!Write(kA, nullptr).id && !Read(kA + 16).id, "rewind discards all old spans");
    Wr16(kEntity + 0x2e, 43);
    Check(Write(kB, submit).id != next.id, "model change");
    Wr16(kEntity + 0x2e, 42);
    if (pool == kObjects) {
      auto cutscene = Write(kA, f_00A26100);
      Check(cutscene.id == next.id && cutscene.tracked, "nested cutscene physical command");
      Check(!Write(kA, nullptr, 16).id, "outer submission restored");
    }
    Wr8(kFlags + 1, 0x81);
    const auto freed = Write(kA, submit);
    Check(freed.id && freed.id != next.id && freed.id != Write(kB, submit).id, "free slot cannot match");
    Wr32(pool, 0);
  }
  Wr32(kPeds, kPool);
  Wr8(kFlags + 1, 7);
  // The consumer crosses gaps between owners, executes nested lists,
  // and may reach the end before the producer extends the same owner.
  const auto a = Write(kA, f_00940C60);
  Check(!Read(kA + 16).id, "end is exclusive");
  Check(Write(kA, f_00940C60, 16).id == a.id, "extend a span after reading past it");
  Check(!Write(kA, nullptr, 32).id, "unowned command between spans");
  Wr8(kFlags + 1, 8);
  const auto b = Write(kA, f_00940C60, 48);
  Wr8(kFlags + 1, 9);
  const auto d = Write(kA, f_00940C60, 64);
  Check(a.id && b.id && d.id && a.id != b.id && b.id != d.id, "three distinct owners");
  Check(!Read(kA + 80).id && Read(kA).id == a.id && Read(kA + 64, true).id == d.id,
        "rewind then skip multiple spans");
  Check(!Read(kA + 47).id && Read(kA + 48).id == b.id && Read(kA + 63).id == b.id,
        "reverse lookup into a gap and both edges of the next span");
  Check(!Read(kA + 80).id && !Write(kA, nullptr).id && !Read(kA + 64).id,
        "rewind after reaching the end resets the cursor");
  Wr32(kPool + 12, 0);
  Check(Write(kA, f_00940C60).id != Write(kB, f_00940C60).id, "zero stride");
  Wr32(kPool + 12, 48);
  Check(Write(kA, f_00940C60).id != Write(kB, f_00940C60).id, "interior pointer");
  Wr32(kPool + 12, 64);
  Wr32(kPool + 8, 1);
  Check(Write(kA, f_00940C60).id != Write(kB, f_00940C60).id, "slot outside pool");
  Wr32(kPeds, 0);
  auto missing = Write(kA, f_00940C60);
  Check(missing.id && missing.id != Write(kB, f_00940C60).id, "unknown pool cannot match by place");
  g_proc = nullptr;
}
}  // namespace

int main() {
  Test();
  return failures ? 1 : 0;
}
