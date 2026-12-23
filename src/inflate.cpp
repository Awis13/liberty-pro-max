// The fast loop of zlib's inflate, by hand (inflate_fast.h) instead of translated. The game keeps its models and textures
// packed by zlib and unpacks them while it runs, in pieces of 4 KB; most of the loading thread's time went into this loop.
// zlib 1.2.3 is linked into the game; the rest of it stays the translated one.
//
// The bytes are the same. GTAIV_FAST_INFLATE=0 goes back to the translated loop.

#include <cstdint>
#include <cstdlib>
#include <memory>

#include "inflate_fast.h"
#include "runtime/lifted.h"
#include "runtime/runtime.h"

namespace recomp::gen {

void f_004746D0_lifted(Ctx& c);

namespace {

bool Off() {
  static const bool off = [] {
    const char* e = std::getenv("GTAIV_FAST_INFLATE");
    return e && *e == '0';
  }();
  return off;
}

// z_stream and inflate_state as zlib 1.2.3 has them.
enum : uint32_t { kNextIn = 0, kAvailIn = 4, kNextOut = 12, kAvailOut = 16, kMsg = 24, kState = 28 };
enum : uint32_t {
  kMode = 0, kWsize = 40, kWhave = 44, kWrite = 48, kWindow = 52, kHold = 56, kBits = 60, kLencode = 76, kDistcode = 80,
  kLenbits = 84, kDistbits = 88
};
enum : uint32_t { kModeType = 11, kModeBad = 27 };

void New(Ctx& c) {
  using namespace zlib;
  thread_local const auto tables = std::make_unique<Tables>();  // (25 KB, only for threads that unpack)
  const uint32_t strm = Rd32(c.esp + 4), start = Rd32(c.esp + 8), state = Rd32(strm + kState);
  const uint32_t next_in = Rd32(strm + kNextIn), avail_in = Rd32(strm + kAvailIn);
  const uint32_t next_out = Rd32(strm + kNextOut), avail_out = Rd32(strm + kAvailOut);
  const auto at = [](uint32_t a) { return static_cast<uint8_t*>(GPtr(a)); };
  FastState s;
  s.in = at(next_in);
  s.in_end = s.in + avail_in;
  s.out = at(next_out);
  s.out_end = s.out + avail_out;
  s.out_begin = s.out - (start - avail_out);
  s.window = at(Rd32(state + kWindow));
  s.wsize = Rd32(state + kWsize);
  s.whave = Rd32(state + kWhave);
  s.write = Rd32(state + kWrite);
  s.lencode = reinterpret_cast<const Code*>(at(Rd32(state + kLencode)));
  s.distcode = reinterpret_cast<const Code*>(at(Rd32(state + kDistcode)));
  s.lenbits = Rd32(state + kLenbits);
  s.distbits = Rd32(state + kDistbits);
  s.hold = Rd32(state + kHold);
  s.bits = Rd32(state + kBits);
  const uint8_t *const in = s.in, *const out = s.out;
  const auto bad = [&](uint32_t message) { Wr32(strm + kMsg, message); Wr32(state + kMode, kModeBad); };
  switch (InflateFast(s, *tables)) {
    case Stop::kShort: break;
    case Stop::kEndOfBlock: Wr32(state + kMode, kModeType); break;
    case Stop::kBadLength: bad(0x01095F00); break;        // "invalid literal/length code"
    case Stop::kBadDistanceCode: bad(0x01095EE8); break;  // "invalid distance code"
    case Stop::kBadDistance: bad(0x01095EC8); break;      // "invalid distance too far back"
  }
  const uint32_t took = uint32_t(s.in - in), made = uint32_t(s.out - out);
  Wr32(strm + kNextIn, next_in + took);
  Wr32(strm + kAvailIn, avail_in - took);
  Wr32(strm + kNextOut, next_out + made);
  Wr32(strm + kAvailOut, avail_out - made);
  Wr32(state + kHold, s.hold);
  Wr32(state + kBits, s.bits);
  c.esp += 4;  // ret
}

}  // namespace

// void __cdecl inflate_fast(z_streamp strm, unsigned start)
void f_004746D0(Ctx& c) {
  if (Off()) f_004746D0_lifted(c);
  else New(c);
}

}  // namespace recomp::gen
