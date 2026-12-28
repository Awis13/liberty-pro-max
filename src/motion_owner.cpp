// Draw owners for temporal object motion (x86recomp gfx::SetDrawOwner):
// which vehicle, pedestrian or cutscene object each draw belongs to, so
// identical parts of different entities (two taxis, a crowd in one outfit)
// never pair between frames. Nothing happens unless the renderer uses
// owners (GTAIV_OBJECT_MOTION=1 or GTAIV_MFX_REACTIVE=1 with MetalFX);
// GTAIV_MOTION_OWNERS=0 turns them off there (for comparisons).
//
// One submission can emit multiple commands. Record the owner while
// allocating those commands on the main thread, then restore it for the
// duration of each Execute call on the render thread. Invalidate stale
// entries when either command buffer is reused.
//
// A live pool slot identifies an entity by address, generation, pool and
// model. Vehicles, peds and cutscene objects are tracked even without
// shader tags. Other objects own their draws without forcing capture.

#include "motion_owner.h"

#include <algorithm>
#include <iterator>
#include <mutex>
#include <vector>

#include "runtime/gfx/device.h"
#include "runtime/lifted.h"
#include "runtime/runtime.h"

namespace recomp::gen {

namespace motion_owner {
namespace {

constexpr uint32_t kBuffers = 0x011D6120, kWriteIndex = 0x011D6134;
constexpr uint32_t kWriteOffset = 0x011D613C, kBufferSize = 0x200000;

struct Span {
  uint32_t start, end;
  gfx::DrawOwner owner;
};
// One buffer's spans this frame, ascending: the main thread appends to the
// buffer it writes while the render thread reads the other's (under g_mu).
// `last`, the last command allocated, is the main thread's alone.
struct Table {
  uint32_t base = 0, last = 0;
  std::vector<Span> spans;
  // Execute usually walks a sequence in address order. Keep the index
  // of the first span that might own the next command. Allocated can
  // append or extend the last span between lookups, so check both
  // boundaries on every hit and never retain a vector iterator.
  size_t cursor = 0;

  gfx::DrawOwner Lookup(uint32_t command) {
    if (cursor < spans.size() && spans[cursor].end <= command) ++cursor;
    if ((cursor && spans[cursor - 1].end > command) ||
        (cursor < spans.size() && spans[cursor].end <= command)) {
      // Another list, a nested execution, or a jump over multiple owners.
      cursor = std::upper_bound(spans.begin(), spans.end(), command,
                                [](uint32_t a, const Span& s) { return a < s.end; }) - spans.begin();
    }
    if (cursor < spans.size() && spans[cursor].start <= command) return spans[cursor].owner;
    return {};
  }
};
std::mutex g_mu;
Table g_tables[2];

bool On() {
  static const bool off = [] {
    const char* e = Env("MOTION_OWNERS");
    return e && *e == '0';
  }();
  return !off && gfx::WantsDrawOwners();
}

// IV-SDK CPools, 1.0.8.0 (image base 0x400000). The pool flag has the
// generation used by a script handle (vehicles_misc.cpp) and a free bit.
constexpr uint32_t kVehiclePool = 0x01252CD0, kPedPool = 0x018CB03C, kObjectPool = 0x01252B48;

gfx::DrawOwner Identify(uint32_t entity, bool tracked) {
  constexpr uint32_t pools[] = {kVehiclePool, kPedPool, kObjectPool};
  for (uint64_t kind = 0; kind < std::size(pools); ++kind) {
    const uint32_t pool = Rd32(pools[kind]);
    if (!pool) continue;
    const uint32_t base = Rd32(pool), stride = Rd32(pool + 12);
    if (!base || !stride || entity < base || (entity - base) % stride) continue;
    const uint32_t slot = (entity - base) / stride;
    const uint32_t flags = Rd32(pool + 4);
    if (!flags || slot >= Rd32(pool + 8)) continue;
    const uint8_t generation = Rd8(flags + slot);
    if (generation & 0x80) break;
    const uint64_t id = (kind << 56) | (uint64_t(generation) << 48) |
                        (uint64_t(Rd16(entity + 0x2E)) << 32) | entity;
    return {id, tracked || pools[kind] != kObjectPool};
  }
  // An unverified slot must not inherit history. Zero would allow matching
  // by place, so give this submission a distinct ID outside the pool range.
  static uint64_t transient = 1ull << 63;  // draw-list producer only
  return {transient++, tracked};
}

// A cutscene object can call the physical wrapper for its main command.
// Nested calls on that same entity retain both its identity and tracking.
struct Submission {
  uint32_t entity = 0;
  gfx::DrawOwner owner{};
};
thread_local Submission current;
struct Scope {
  Submission was = current;
  Scope(uint32_t entity, bool tracked) {
    if (!On() || !entity)
      current = {};
    else if (current.entity == entity)
      current.owner.tracked |= tracked;
    else
      current = {entity, Identify(entity, tracked)};
  }
  ~Scope() { current = was; }
};

gfx::DrawOwner Find(uint32_t command) {
  std::lock_guard<std::mutex> l(g_mu);
  for (Table& t : g_tables) {
    if (!t.base || command - t.base >= kBufferSize || t.spans.empty()) continue;
    if (auto owner = t.Lookup(command); owner.id) return owner;
  }
  return {};
}

// Restores the owner the render thread had, also when the command's code
// leaves by a guest exception.
struct Restore {
  gfx::DrawOwner was = gfx::CurrentDrawOwner();
  ~Restore() { gfx::SetDrawOwner(was); }
};

}  // namespace

void Allocated(uint32_t command) {
  if (!On()) return;
  const uint32_t index = Rd32(kWriteIndex);
  if (index > 1) return;
  const uint32_t base = Rd32(kBuffers + 4 * index);
  Table& t = g_tables[index];
  // Positive-size commands advance strictly. After a single allocation
  // the next cycle can start at the very same address, even if unowned.
  const bool fresh = t.base != base || command <= t.last;
  t.last = command;
  const uint32_t end = base + Rd32(kWriteOffset);
  const gfx::DrawOwner owner = current.owner;
  const bool owned = owner.id && end > command;
  if (!fresh && !owned) return;
  std::lock_guard<std::mutex> l(g_mu);
  if (fresh) {
    t.spans.clear();
    t.cursor = 0;
    t.base = base;
  }
  if (!owned) return;
  if (!t.spans.empty() && t.spans.back().end == command && t.spans.back().owner.id == owner.id &&
      t.spans.back().owner.tracked == owner.tracked)
    t.spans.back().end = end;
  else
    t.spans.push_back({command, end, owner});
}

void Execute(Ctx& c, uint32_t target, uint32_t site) {
  if (!On()) return Dispatch(c, target, site);
  Restore r;
  gfx::SetDrawOwner(Find(c.ecx));
  Dispatch(c, target, site);
}

}  // namespace motion_owner

// CPhysical::AddToDrawList (also for vehicles, objects and cutscene
// objects), CPed's and CCutsceneObject's (its peds make their commands
// without CPhysical's).
void f_00903B70_lifted(Ctx& c);
void f_00903B70(Ctx& c) {
  motion_owner::Scope s(c.ecx, false);
  f_00903B70_lifted(c);
}
void f_00940C60_lifted(Ctx& c);
void f_00940C60(Ctx& c) {
  motion_owner::Scope s(c.ecx, true);
  f_00940C60_lifted(c);
}
void f_00A26100_lifted(Ctx& c);
void f_00A26100(Ctx& c) {
  motion_owner::Scope s(c.ecx, true);
  f_00A26100_lifted(c);
}

// The lifted command loop's call eax (the native one: src/native.cpp).
void hook_0085E2D9(Ctx& c) {
  if (!motion_owner::On()) {
    CallGuest(c, c.eax, {});
    return;
  }
  motion_owner::Restore r;
  gfx::SetDrawOwner(motion_owner::Find(c.ecx));
  CallGuest(c, c.eax, {});
}

}  // namespace recomp::gen
