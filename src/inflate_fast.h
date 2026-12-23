// The fast loop of zlib's inflate, for the copy of zlib 1.2.3 that is linked into the game: same tables, same state, the
// same bytes out, with a 64-bit bit buffer instead of a 32-bit one, tables that answer nearly every code at once, and
// matches copied 16 bytes at a time instead of one.
//
// inflate hands over at least 6 bytes of input and room for 258 bytes of output, and takes over again where this stops:
// at the end of a block, at an error, or when one of the two runs short. Every symbol leaves a state inflate can go on
// from, so it does not matter that this may stop at another symbol than the original.
//
// It reads nothing outside the input and the window. It may write up to 32 bytes past the end of a match, always inside
// the output's room.
#pragma once
#include <cstddef>
#include <cstdint>
#include <cstring>

namespace recomp::zlib {

// An entry of a decoding table. op: 0 a literal; 16 + n a base length or distance with n extra bits; 1 to 15 a second
// table at `val` indexed by that many bits; 32 set the end of the block; 64 set, but not 32, an invalid code.
struct Code { uint16_t val; uint8_t op, bits; };
static_assert(sizeof(Code) == 4);

enum class Stop { kShort, kEndOfBlock, kBadLength, kBadDistanceCode, kBadDistance };

struct FastState {
  const uint8_t* in;            // the next byte of the input
  const uint8_t* in_end;
  uint8_t* out;                 // where the next byte goes
  uint8_t* out_end;
  const uint8_t* out_begin;     // where this call of inflate began to write: what is older is in the window
  const uint8_t* window;        // a ring of the last `whave` bytes written before; the next would go to `write`
  uint32_t wsize, whave, write;
  const Code* lencode;
  const Code* distcode;
  uint32_t lenbits, distbits;   // the bits the first tables are indexed by
  uint32_t hold, bits;          // bits taken from the input but not used yet
};

// zlib's two-level table as one of 2^kBits entries, so that hardly a code needs a second look, with the bits of a code
// and of its extra bits already added up. An entry: in the lowest 8 bits how many to take from the input, in the next 5
// how many of these are the code's own; kSlow for what zlib's table has to answer; from bit 16 the literal or the base.
constexpr uint32_t kSlow = 0x8000u, kLiteral = 0x80000000u;
template <uint32_t kBits, bool kLengths> class WideTable {
 public:
  uint32_t operator[](uint64_t hold) const { return entry_[hold & ((1u << kBits) - 1)]; }
  // Makes it from `from`, unless it was made from the same table before. False: not a table this can take.
  bool Make(const Code* from, uint32_t bits) {
    if (from == from_ && bits == bits_ && !std::memcmp(from, made_from_, used_ * sizeof *from)) return true;
    if (bits > kBits) return false;
    const uint32_t n = 1u << bits;
    uint32_t used = n;
    for (uint32_t i = 0; i < n; i++) {
      entry_[i] = Entry(from[i]);
      if (Link(from[i]) && used < from[i].val + (1u << from[i].op)) used = from[i].val + (1u << from[i].op);
    }
    bits_ = ~0u;
    if (used > kMost) return false;
    for (uint32_t have = n; have < 1u << kBits; have *= 2) std::memcpy(entry_ + have, entry_, have * sizeof *entry_);
    if (used > n) for (uint32_t i = 0; i < n; i++) {
      const Code c = from[i];
      if (Link(c)) for (uint32_t k = 0; k < 1u << (kBits - bits); k++) {
        Code d = from[c.val + (k & ((1u << c.op) - 1))];
        if (d.bits > kBits - bits || Link(d)) continue;  // (a longer code: stays kSlow)
        d.bits = uint8_t(d.bits + c.bits);
        entry_[i | k << bits] = Entry(d);
      }
    }
    std::memcpy(made_from_, from, used * sizeof *from);
    from_ = from;
    used_ = used;
    bits_ = bits;
    return true;
  }

 private:
  static bool Link(Code c) { return c.op && c.op < 16; }
  static uint32_t Entry(Code c) {
    if (kLengths && c.op == 0) return kLiteral | uint32_t{uint8_t(c.val)} << 16 | c.bits;
    return c.op & 16 ? uint32_t{c.val} << 16 | uint32_t{c.bits} << 8 | (c.bits + (c.op & 15u)) : kSlow;
  }
  static constexpr uint32_t kMost = 2048;  // (zlib keeps both tables in 2,048 entries)
  uint32_t entry_[1u << kBits];
  Code made_from_[kMost];
  const Code* from_ = nullptr;
  uint32_t used_ = 0, bits_ = ~0u;
};
struct Tables { WideTable<11, true> len; WideTable<8, false> dist; };  // one for each thread

inline uint64_t Load64(const uint8_t* p) { uint64_t v; std::memcpy(&v, p, 8); return v; }
template <size_t N> inline void Chunk(uint8_t* to, const uint8_t* from) {
  uint64_t v[N / 8]; std::memcpy(v, from, N); std::memcpy(to, v, N);
}

// The part of a match that lies before this call's output, from the window, which may go around its end; `len` is what is
// left of it then. False if the window does not reach that far back.
inline bool FromWindow(const FastState& s, uint8_t*& out, size_t dist, size_t& len) {
  size_t back = dist - size_t(out - s.out_begin);
  if (back > s.whave) return false;
  size_t at = s.write >= back ? s.write - back : s.wsize + s.write - back;
  while (len && back) {
    size_t n = s.wsize - at;
    if (n > back) n = back;
    if (n > len) n = len;
    std::memcpy(out, s.window + at, n);
    out += n; len -= n; back -= n; at = 0;
  }
  return true;
}

// Writes a match of `len` bytes from `dist` bytes back, which may read what it writes, and up to 32 bytes more. Returns
// its end, or null if the distance is too far.
inline uint8_t* CopyMatch(const FastState& s, uint8_t* out, size_t dist, size_t len) {
  const uint8_t* from = out - dist;
  bool plain = dist >= 16;
  const size_t have = size_t(out - s.out_begin);
  if (dist > have) {
    const size_t back = dist - have;
    const bool around = back > s.write;
    const size_t at = s.write - back + (around ? s.wsize : 0);
    from = s.window + at;
    plain = back <= s.whave && len <= (around ? back - s.write : back) && at + len + 32 <= s.wsize;
  }
  if (plain) [[likely]] {
    Chunk<16>(out, from);  // (two at once: a loop that ends sometimes after one and sometimes after two is slow)
    Chunk<16>(out + 16, from + 16);
    for (size_t k = 32; k < len; k += 16) Chunk<16>(out + k, from + k);
    return out + len;
  }
  if (dist > have && !FromWindow(s, out, dist, len)) return nullptr;
  uint8_t* const end = out + len;
  from = out - dist;
  if (dist < 8) {
    // The first 8 bytes one by one; then the pattern also repeats at a distance of 8 or more.
    static constexpr uint8_t kPeriod[8] = {8, 8, 8, 9, 8, 10, 12, 14};
    for (int i = 0; i < 8; i++) out[i] = from[i];
    out += 8;
    from = out - kPeriod[dist];
  }
  while (out < end) { Chunk<8>(out, from); out += 8; from += 8; }
  return end;
}

inline Stop InflateFast(FastState& s, Tables& tables) {
  const uint8_t* in = s.in;
  uint8_t* out = s.out;
  uint64_t hold = s.hold;
  uint32_t bits = s.bits;  // (only the lowest 6 bits count: see `refill`)
  const Code* const lcode = s.lencode;
  const Code* const dcode = s.distcode;
  const auto mask = [](uint32_t n) { return (uint64_t{1} << (n & 63)) - 1; };
  const auto refill = [&] {  // to 56 bits or more; those above are the input's next ones too, so that they may stay
    hold |= Load64(in) << (bits & 63);
    in += 7 - (bits >> 3 & 7);
    bits |= 56;
  };
  // One round of the loop below takes up to three loads of 8 bytes and writes two literals and a match.
  constexpr ptrdiff_t kIn = 24, kOut = 2 + 258 + 32;
  const bool wide = s.in_end - in >= 256 && s.out_end - out >= 1024 && tables.len.Make(lcode, s.lenbits) && tables.dist.Make(dcode, s.distbits);
  Stop stop = Stop::kShort;

  for (;;) {
    if (wide && s.in_end - in >= kIn && s.out_end - out >= kOut) {
      const uint8_t* const in_last = s.in_end - kIn;
      uint8_t* const out_last = s.out_end - kOut;
      refill();
      uint32_t e = tables.len[hold];
      do {
        if (e & kLiteral) {
          hold >>= e & 63; bits -= e; *out++ = uint8_t(e >> 16);
          e = tables.len[hold];
          if (e & kLiteral) {
            hold >>= e & 63; bits -= e; *out++ = uint8_t(e >> 16);
            e = tables.len[hold];
            if (e & kLiteral) {
              hold >>= e & 63; bits -= e; *out++ = uint8_t(e >> 16);
              refill();
              e = tables.len[hold];
              continue;
            }
          }
        }
        if (e & kSlow) [[unlikely]] break;
        const size_t len = (e >> 16) + ((hold & mask(e)) >> (e >> 8 & 31));
        hold >>= e & 63; bits -= e;
        refill();
        const uint32_t d = tables.dist[hold];
        size_t dist;
        if (d & kSlow) [[unlikely]] {
          Code c = dcode[hold & mask(s.distbits)];
          hold >>= c.bits; bits -= c.bits;
          while (!(c.op & 16)) {
            if (c.op & 64) { stop = Stop::kBadDistanceCode; goto done; }
            c = dcode[c.val + (hold & mask(c.op))];
            hold >>= c.bits; bits -= c.bits;
          }
          dist = c.val + (hold & mask(c.op & 15));
          hold >>= c.op & 15; bits -= c.op & 15;
        } else {
          dist = (d >> 16) + ((hold & mask(d)) >> (d >> 8 & 31));
          hold >>= d & 63; bits -= d;
        }
        refill();
        e = tables.len[hold];
        uint8_t* const end = CopyMatch(s, out, dist, len);
        if (!end) [[unlikely]] { stop = Stop::kBadDistance; goto done; }
        out = end;
      } while (in <= in_last && out <= out_last);
    }

    // One symbol with zlib's tables: near the ends, and what ours leave out. It takes 48 bits at most: 15 and 5 for a
    // length, 15 and 13 for a distance.
    bits &= 63;
    if (s.in_end - in + (bits >> 3) < 6 || s.out_end - out < 258) break;
    if (s.in_end - in >= 8) refill();
    else for (; bits < 56 && in < s.in_end; bits += 8) hold |= uint64_t{*in++} << bits;
    Code c = lcode[hold & mask(s.lenbits)];
    hold >>= c.bits; bits -= c.bits;
    while (c.op && !(c.op & 16)) {
      if (c.op & 64) { stop = c.op & 32 ? Stop::kEndOfBlock : Stop::kBadLength; goto done; }
      c = lcode[c.val + (hold & mask(c.op))];
      hold >>= c.bits; bits -= c.bits;
    }
    if (c.op == 0) { *out++ = uint8_t(c.val); continue; }
    size_t len = c.val + (hold & mask(c.op & 15));
    hold >>= c.op & 15; bits -= c.op & 15;
    c = dcode[hold & mask(s.distbits)];
    hold >>= c.bits; bits -= c.bits;
    while (!(c.op & 16)) {
      if (c.op & 64) { stop = Stop::kBadDistanceCode; goto done; }
      c = dcode[c.val + (hold & mask(c.op))];
      hold >>= c.bits; bits -= c.bits;
    }
    const size_t dist = c.val + (hold & mask(c.op & 15));
    hold >>= c.op & 15; bits -= c.op & 15;
    if (dist > size_t(out - s.out_begin) && !FromWindow(s, out, dist, len)) { stop = Stop::kBadDistance; goto done; }
    for (const uint8_t* from = out - dist; len; len--) *out++ = *from++;  // (exactly: there may be no room for more)
  }
done:
  bits &= 63;
  in -= bits >> 3;  // whole bytes go back
  bits &= 7;
  s.in = in;
  s.out = out;
  s.hold = uint32_t(hold & mask(bits));
  s.bits = bits;
  return stop;
}

}  // namespace recomp::zlib
