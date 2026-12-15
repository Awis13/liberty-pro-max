#pragma once
// Draw owners for temporal object motion (src/motion_owner.cpp).

#include <cstdint>

#include "runtime/runtime.h"

namespace recomp::gen::motion_owner {

// After the draw list's allocator (0085E390) returned `command` (c.eax) to
// the main thread: notes it as the current entity's, if any.
void Allocated(uint32_t command);
// The render thread's call of one command's Execute (thiscall, c.ecx the
// command, its return address pushed), made inside that command's owner.
void Execute(Ctx& c, uint32_t target, uint32_t site);

}  // namespace recomp::gen::motion_owner
