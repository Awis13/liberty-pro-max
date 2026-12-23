// src/inflate_fast.h against the data that was packed and against a plain decoder, one symbol at a time.
//
//   clang++ -std=c++20 -O2 -Isrc tests/inflate_fast_test.cpp -lz -o /tmp/t && /tmp/t
//
// zlib packs data of many kinds at every level; a small inflate with zlib's tables unpacks it in pieces of every size and
// hands over to InflateFast wherever zlib would. Input and output end at a page nobody may touch, so that a byte read or
// written too far stops the test. Damaged streams have to stop at the same bit with the same error.
#include <sys/mman.h>
#include <unistd.h>
#include <zlib.h>

#include <algorithm>
#include <cstdio>
#include <cstdlib>
#include <random>
#include <vector>

#include "inflate_fast.h"

using namespace recomp::zlib;
namespace {

std::mt19937 rng(20261223);
uint32_t Pick(uint32_t n) { return rng() % n; }

// A buffer whose end is the end of the memory that may be used.
struct Guarded {
  explicit Guarded(size_t n) {
    const size_t page = size_t(getpagesize()), room = (n + page - 1) / page * page + page;
    base = static_cast<uint8_t*>(mmap(nullptr, room + page, PROT_READ | PROT_WRITE, MAP_PRIVATE | MAP_ANON, -1, 0));
    mprotect(base + room, page, PROT_NONE);
    size = room + page; end = base + room; p = end - n;
  }
  ~Guarded() { munmap(base, size); }
  uint8_t *base, *p, *end; size_t size;
};

const uint16_t kLen[] = {3,4,5,6,7,8,9,10,11,13,15,17,19,23,27,31,35,43,51,59,67,83,99,115,131,163,195,227,258};
const uint8_t kLenExtra[] = {0,0,0,0,0,0,0,0,1,1,1,1,2,2,2,2,3,3,3,3,4,4,4,4,5,5,5,5,0};
const uint16_t kDist[] = {1,2,3,4,5,7,9,13,17,25,33,49,65,97,129,193,257,385,513,769,1025,1537,2049,3073,4097,6145,8193,12289,16385,24577};
const uint8_t kDistExtra[] = {0,0,0,0,1,1,2,2,3,3,4,4,5,5,6,6,7,7,8,8,9,9,10,10,11,11,12,12,13,13};

Code Entry(int kind, uint32_t symbol, uint32_t bits) {  // kind 0: code lengths, 1: literals and lengths, 2: distances
  if (kind == 0 || kind == 1 && symbol < 256) return {uint16_t(symbol), 0, uint8_t(bits)};
  if (kind == 1 && symbol == 256) return {0, 96, uint8_t(bits)};
  if (kind == 1 && symbol - 257 < 29) return {kLen[symbol - 257], uint8_t(16 + kLenExtra[symbol - 257]), uint8_t(bits)};
  if (kind == 2 && symbol < 30) return {kDist[symbol], uint8_t(16 + kDistExtra[symbol]), uint8_t(bits)};
  return {0, 64, uint8_t(bits)};
}

// zlib's table for these code lengths, at `to`; `root` is made smaller where no code is that long. False: not a code.
bool Table(int kind, const uint8_t* lens, uint32_t n, uint32_t& root, Code*& to) {
  uint32_t count[16] = {}, next[16] = {}, most = 0;
  for (uint32_t i = 0; i < n; i++) count[lens[i]]++, most = std::max<uint32_t>(most, lens[i]);
  if (!most) { root = 1; to[0] = to[1] = {0, 64, 1}; to += 2; return true; }
  root = std::min(root, most);
  int left = 1; count[0] = 0;
  for (int l = 1; l < 16; l++) { left = left * 2 - int(count[l]); if (left < 0) return false; next[l] = (next[l - 1] + count[l - 1]) << 1; }
  if (left > 0 && (kind == 0 || most != 1)) return false;
  Code* const table = to;
  std::fill(table, table + (1u << root), Code{0, 64, uint8_t(root)});
  std::vector<uint32_t> code(n), sub(1u << root);
  for (uint32_t i = 0; i < n; i++) if (const uint32_t l = lens[i]) {
    uint32_t c = next[l]++, r = 0;
    for (uint32_t k = 0; k < l; k++) r |= (c >> k & 1) << (l - 1 - k);
    code[i] = r;
    if (l > root) sub[r & ((1u << root) - 1)] = std::max(sub[r & ((1u << root) - 1)], l - root);
  }
  to += 1u << root;
  for (uint32_t r = 0; r < 1u << root; r++) if (sub[r]) { table[r] = {uint16_t(to - table), uint8_t(sub[r]), uint8_t(root)}; to += 1u << sub[r]; }
  for (uint32_t i = 0; i < n; i++) if (const uint32_t l = lens[i]) {
    if (l <= root) { for (uint32_t k = code[i]; k < 1u << root; k += 1u << l) table[k] = Entry(kind, i, l); continue; }
    const Code link = table[code[i] & ((1u << root) - 1)];
    for (uint32_t k = code[i] >> root; k < 1u << link.op; k += 1u << (l - root)) table[link.val + k] = Entry(kind, i, l - root);
  }
  return true;
}

struct Result { std::vector<uint8_t> out; size_t bit; int stop; uint64_t fast; };  // stop: 0 the end, else what went wrong

// Unpacks a raw deflate stream. `pieces`: how much input and output one call of inflate gets at most; 0: no InflateFast.
Result Unpack(const std::vector<uint8_t>& packed, size_t room, uint32_t pieces, Tables& tables) {
  Guarded in(packed.size()), out(room);
  std::copy(packed.begin(), packed.end(), in.p);
  std::vector<uint8_t> window(32768);
  std::vector<Code> codes(2048);
  size_t bit = 0; const size_t bits = packed.size() * 8;
  uint8_t* to = out.p;
  FastState s{};
  s.window = window.data(); s.wsize = 32768;
  const uint8_t* piece_in = in.p; uint8_t *piece_out = out.p, *begin = out.p; uint64_t fast = 0;
  const auto done = [&](int stop) { return Result{{out.p, to}, bit, stop, fast}; };
  const auto peek = [&](uint32_t n) { uint32_t v = 0; for (uint32_t k = 0; k < n && bit + k < bits; k++) v |= uint32_t(in.p[(bit + k) >> 3] >> ((bit + k) & 7) & 1) << k; return v; };
  const auto take = [&](uint32_t n) { const uint32_t v = peek(n); bit += n; return v; };
  const auto look = [&](const Code* t, uint32_t root) {
    Code c = t[peek(root)]; bit += c.bits;
    while (c.op && c.op < 16) { c = t[c.val + peek(c.op)]; bit += c.bits; }
    return c;
  };
  const auto call = [&] {  // the next call of inflate: what the last one wrote goes into the window
    size_t n = size_t(to - begin); const uint8_t* from = begin;
    if (n > 32768) from = to - 32768, n = 32768;
    for (size_t k = 0; k < n; k++) { window[s.write] = from[k]; s.write = (s.write + 1) % 32768; }
    s.whave = std::min<uint32_t>(32768, s.whave + uint32_t(n));
    begin = to;
    piece_in = std::min<const uint8_t*>(in.end, in.p + bit / 8 + 1 + Pick(pieces));
    piece_out = std::min(out.end, to + 1 + Pick(4 * pieces));
  };
  for (;;) {
    if (bit + 3 > bits) return done(9);
    const uint32_t last = take(1), type = take(2);
    if (type == 3) return done(1);
    if (type == 0) {
      bit = (bit + 7) & ~size_t{7};
      const uint32_t n = take(16), m = take(16);
      if (n != (~m & 0xFFFF)) return done(2);
      if (bit + n * 8 > bits || n > size_t(out.end - to)) return done(9);
      to = std::copy(in.p + bit / 8, in.p + bit / 8 + n, to); bit += n * 8;
    } else {
      uint8_t lens[320] = {}; uint32_t nlen = 288, ndist = 32;
      if (type == 1) { for (int i = 0; i < 288; i++) lens[i] = i < 144 ? 8 : i < 256 ? 9 : i < 280 ? 7 : 8; std::fill(lens + 288, lens + 320, 5); }
      else {
        static const uint8_t kOrder[] = {16,17,18,0,8,7,9,6,10,5,11,4,12,3,13,2,14,1,15};
        nlen = take(5) + 257; ndist = take(5) + 1; const uint32_t ncode = take(4) + 4; uint8_t cl[19] = {};
        if (nlen > 286 || ndist > 30) return done(3);
        for (uint32_t i = 0; i < ncode; i++) cl[kOrder[i]] = uint8_t(take(3));
        Code* end = codes.data(); uint32_t root = 7;
        if (!Table(0, cl, 19, root, end)) return done(4);
        for (uint32_t have = 0; have < nlen + ndist;) {
          if (bit > bits) return done(9);
          const Code c = look(codes.data(), root);
          if (c.op) return done(4);
          if (c.val < 16) { lens[have++] = uint8_t(c.val); continue; }
          if (c.val == 16 && !have) return done(5);
          const uint8_t v = c.val == 16 ? lens[have - 1] : 0; uint32_t n = c.val == 16 ? 3 + take(2) : c.val == 17 ? 3 + take(3) : 11 + take(7);
          if (have + n > nlen + ndist) return done(5);
          while (n--) lens[have++] = v;
        }
      }
      Code* end = codes.data(); s.lenbits = 9; s.distbits = type == 1 ? 5 : 6; s.lencode = end;
      if (!Table(1, lens, nlen, s.lenbits, end)) return done(6);
      s.distcode = end;
      if (!Table(2, lens + nlen, ndist, s.distbits, end)) return done(7);
      for (bool more = true; more;) {
        if (bit > bits) return done(9);
        if (pieces) {
          if (in.p + bit / 8 >= piece_in || to >= piece_out) call();
          const uint8_t* const at = in.p + (bit + 7) / 8;
          if (piece_in - at >= 6 && piece_out - to >= 258) {
            s.bits = uint32_t(-int(bit) & 7); s.hold = s.bits ? at[-1] >> (8 - s.bits) : 0;
            s.in = at; s.in_end = piece_in; s.out = to; s.out_end = piece_out; s.out_begin = begin;
            const uint8_t* const was_in = s.in; uint8_t* const was = s.out; const uint32_t had = s.bits;
            uint8_t behind[64]; const size_t n = std::min<size_t>(64, size_t(out.end - piece_out));
            for (size_t k = 0; k < n; k++) behind[k] = piece_out[k] = uint8_t(rng());
            const Stop stop = InflateFast(s, tables);
            fast++;
            if (!std::equal(behind, behind + n, piece_out)) { std::puts("FAIL: wrote past its piece"); std::exit(1); }
            if (s.in < was_in || s.in > piece_in || s.out < was || s.out > piece_out || s.bits > 7) { std::puts("FAIL: out of its piece"); std::exit(1); }
            if (stop == Stop::kShort && s.in == was_in && s.bits == had) { std::puts("FAIL: no progress"); std::exit(1); }
            to = s.out; bit = size_t(s.in - in.p) * 8 - s.bits;
            if (stop == Stop::kEndOfBlock) break;
            if (stop != Stop::kShort) return done(stop == Stop::kBadLength ? 10 : stop == Stop::kBadDistanceCode ? 11 : 12);
            continue;
          }
        }
        const Code c = look(s.lencode, s.lenbits);
        if (bit > bits) return done(9);
        if (c.op & 64) { if (c.op & 32) break; return done(10); }
        if (!c.op) { if (to == out.end) return done(9); *to++ = uint8_t(c.val); continue; }
        size_t len = c.val + take(c.op & 15);
        const Code d = look(s.distcode, s.distbits);
        if (bit > bits) return done(9);
        if (d.op & 64) return done(11);
        const size_t dist = d.val + take(d.op & 15);
        if (bit > bits) return done(9);
        if (dist > size_t(to - out.p)) return done(12);
        if (len > size_t(out.end - to)) return done(9);
        for (; len; len--, to++) *to = to[-ptrdiff_t(dist)];
      }
    }
    if (last) return done(0);
  }
}

std::vector<uint8_t> Data(uint32_t kind, size_t n) {
  std::vector<uint8_t> v(n);
  const uint32_t step = 1 + Pick(40), colours = 2 + Pick(60);
  for (size_t i = 0; i < n; i++) switch (kind) {
    case 0: v[i] = uint8_t(rng()); break;                                        // nothing to pack
    case 1: v[i] = uint8_t(rng() % colours); break;                              // literals only, short codes
    case 2: v[i] = i >= step && rng() % 50 ? v[i - step] : uint8_t(rng()); break;  // one distance, long matches
    case 3: v[i] = i >= 8 && rng() % 5 ? v[i - 8 * (1 + rng() % std::min<size_t>(i / 8, 4000))] : uint8_t(rng() % 97); break;  // blocks of 8, far and near
    case 4: v[i] = uint8_t((i / 3 % step) * (rng() % 9 ? 1 : 3)); break;
    default: { const uint32_t x = rng(); v[i] = uint8_t(__builtin_ctz(x | 1u << 20) * 11 + (x >> 24 & 1)); }  // codes of up to 15 bits
  }
  return v;
}

std::vector<uint8_t> Pack(const std::vector<uint8_t>& v, int level, int strategy) {
  z_stream z{};
  deflateInit2(&z, level, Z_DEFLATED, -15, 9, strategy);
  std::vector<uint8_t> o(deflateBound(&z, v.size()) + 64);
  z.next_in = const_cast<uint8_t*>(v.data()); z.avail_in = uint32_t(v.size()); z.next_out = o.data(); z.avail_out = uint32_t(o.size());
  deflate(&z, Z_FINISH); o.resize(z.total_out); deflateEnd(&z);
  return o;
}

}  // namespace

int main(int argc, char** argv) {
  const int rounds = argc > 1 ? std::atoi(argv[1]) : 1500;
  auto tables = std::make_unique<Tables>();
  uint64_t bytes = 0, fast = 0, damaged = 0, errors[13] = {};
  for (int r = 0; r < rounds; r++) {
    const auto data = Data(uint32_t(r) % 6, 1 + Pick(r % 10 ? 20000 : 200000));
    static const int kStrategy[] = {Z_DEFAULT_STRATEGY, Z_FILTERED, Z_FIXED, Z_HUFFMAN_ONLY, Z_RLE};
    auto packed = Pack(data, 1 + int(Pick(9)), kStrategy[Pick(5) * Pick(2)]);
    static const uint32_t kPieces[] = {40, 300, 4096, 100000};
    const Result a = Unpack(packed, data.size(), kPieces[Pick(4)], *tables);
    if (a.stop || a.out != data) { std::printf("FAIL: round %d: stop %d, %zu of %zu bytes\n", r, a.stop, a.out.size(), data.size()); return 1; }
    bytes += data.size(); fast += a.fast;
    for (int k = 0; k < 2; k++) {
      auto broken = packed;
      for (uint32_t n = 1 + Pick(3); n; n--) broken[Pick(uint32_t(broken.size()))] ^= uint8_t(1u << Pick(8));
      const Result slow = Unpack(broken, data.size() + 400, 0, *tables), quick = Unpack(broken, data.size() + 400, kPieces[Pick(4)], *tables);
      if (slow.stop != quick.stop || slow.out != quick.out || slow.bit != quick.bit) {
        std::printf("FAIL: round %d, damaged: stop %d %d, %zu %zu bytes, bit %zu %zu\n", r, slow.stop, quick.stop, slow.out.size(), quick.out.size(), slow.bit, quick.bit);
        return 1;
      }
      damaged++; errors[slow.stop]++; fast += quick.fast;
    }
  }
  std::printf("inflate_fast_test: %d streams, %.1f MB, and %llu damaged ones (%llu + %llu + %llu stopped inside the loop), %llu calls: ok\n", rounds, double(bytes) / 1e6,
              (unsigned long long)damaged, (unsigned long long)errors[10], (unsigned long long)errors[11], (unsigned long long)errors[12], (unsigned long long)fast);
}
