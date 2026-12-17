#pragma once

#include <cstdint>

namespace gtaiv_reflection {

// 00959B10 reads pairs of an entity pointer and its distance, preserving
// that distance for the optional fade. Keep the first occurrence in order.
struct Entry {
  uint32_t entity;
  float distance;
};
static_assert(sizeof(Entry) == 8);

struct List {
  static constexpr uint16_t kCapacity = 256;
  Entry entries[kCapacity];
  uint16_t count = 0;

  bool Add(Entry entry) {
    for (unsigned i = 0; i < count; ++i)
      if (entries[i].entity == entry.entity) return true;
    if (count == kCapacity) return false;
    entries[count++] = entry;
    return true;
  }
};

// The reflection's own lists supply the scenery. Add vehicles and
// pedestrians from any view, plus local detail from the main view. Other
// views' distances are relative to their own cameras.
inline bool Supplement(uint32_t phase, uint32_t type, float distance) {
  return type == 2 || type == 3 || (phase == 0 && distance >= 0 && distance < 20.0f);
}

}  // namespace gtaiv_reflection
