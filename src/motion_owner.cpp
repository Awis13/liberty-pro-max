// Draw owners for temporal object motion (x86recomp gfx::SetDrawOwner):
// which vehicle, pedestrian or cutscene object each draw belongs to, so
// identical parts of different entities (two taxis, a crowd in one outfit)
// never pair between frames. Nothing happens unless the renderer uses
// owners (GTAIV_OBJECT_MOTION=1 or GTAIV_MFX_REACTIVE=1 with MetalFX);
// GTAIV_MOTION_OWNERS=0 turns them off there (for comparisons).
//
// The main thread adds an entity to the draw list in one virtual call
// (vtable +8Ch, thiscall, the entity in ecx): CPhysical's 00903B70, which
// vehicles (008F2630), objects (008EAEA0) and cutscene objects (00A26100)
// call for their main command, and CPed's 00940C60. The commands come from
// a bump allocator (0085E390): two 2 MB buffers whose bases are the dwords
// at 011D6120, [011D6134] the one being written, at offset [011D613C]
// (back to 0 when full). So the commands made inside such a call are one
// span of a buffer, noted here with the entity as each is allocated. The
// render thread runs every command through one loop (0085E250, in
// src/native.cpp; 0085E2D9 in the lifted one), its Execute (vtable +4,
// thiscall) inside the owner of the span the command lies in.
//
// The owner is the entity's address with its model index ([+2E]):
// vehicles and peds live in pools, so an address is reused only by a later
// entity, and one of the same model taking a freed slot within a frame
// costs that entity one frame of history. Vehicles, peds and cutscene
// objects are tracked (their draws captured whatever their shaders); other
// objects own their draws without being tracked.

#include "motion_owner.h"

#include <algorithm>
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
};
std::mutex g_mu;
Table g_tables[2];

// The entity whose commands the main thread is making (Scope).
thread_local gfx::DrawOwner t_entity;

bool On() {
  static const bool off = [] {
    const char* e = Env("MOTION_OWNERS");
    return e && *e == '0';
  }();
  return !off && gfx::WantsDrawOwners();
}

bool Tracked(uint32_t vtable) {
  switch (vtable) {
    case 0x00D91524:  // CVehicle
    case 0x00DB06AC:  // CAutomobile
    case 0x00DCD9F4:  // CBike
    case 0x00DCEFE4:  // CBoat
    case 0x00D9D454:  // CHeli
    case 0x00D9FC6C:  // CPlane
    case 0x00DAFAAC:  // CTrain
    case 0x00DAC904:  // CCutsceneObject
      return true;
    default:
      return false;
  }
}

// An entity's AddToDrawList: its commands are its own (nested calls for
// the same entity, or another, restore the outer one after).
struct Scope {
  gfx::DrawOwner was;
  bool on;
  Scope(uint32_t entity, bool tracked) : was(t_entity), on(entity && On()) {
    if (on) t_entity = {(uint64_t(Rd16(entity + 0x2E)) << 32) | entity, tracked};
  }
  ~Scope() {
    if (on) t_entity = was;
  }
};

gfx::DrawOwner Find(uint32_t command) {
  std::lock_guard<std::mutex> l(g_mu);
  for (const Table& t : g_tables) {
    if (!t.base || command - t.base >= kBufferSize || t.spans.empty()) continue;
    auto it = std::upper_bound(t.spans.begin(), t.spans.end(), command,
                               [](uint32_t a, const Span& s) { return a < s.start; });
    if (it != t.spans.begin() && command < (--it)->end) return it->owner;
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
  // Offsets only grow within a frame: one going back is the next frame
  // in this buffer (or the buffer wrapping around, over its own commands).
  const bool fresh = t.base != base || command < t.last;
  t.last = command;
  const uint32_t end = base + Rd32(kWriteOffset);
  const bool owned = t_entity.id && end > command;
  if (!fresh && !owned) return;
  std::lock_guard<std::mutex> l(g_mu);
  if (fresh) {
    t.spans.clear();
    t.base = base;
  }
  if (!owned) return;
  if (!t.spans.empty() && t.spans.back().end == command && t.spans.back().owner.id == t_entity.id &&
      t.spans.back().owner.tracked == t_entity.tracked)
    t.spans.back().end = end;
  else
    t.spans.push_back({command, end, t_entity});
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
  motion_owner::Scope s(c.ecx, c.ecx && motion_owner::Tracked(Rd32(c.ecx)));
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
