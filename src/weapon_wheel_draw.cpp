// The layout follows the wheel of the game after this one, in this game's
// own typeface, icons and colours. Sizes are for a picture 1080 lines high.

#include "weapon_wheel_draw.h"

#include <algorithm>
#include <cmath>

namespace weapon_wheel {
namespace {

struct Colour {
  float r, g, b;
};
constexpr Colour kWhite = {235, 235, 235}, kGrey = {150, 150, 150}, kLight = {205, 205, 205}, kBlack = {0, 0, 0};
// The menus' own colours of each game (hudColor.dat).
constexpr Colour kAccent[3] = {{240, 160, 0}, {118, 14, 16}, {215, 17, 110}};

constexpr float kPi = 3.14159265f;
constexpr float kCentreY = 0.412f, kOuter = 0.278f, kInner = 0.63f;
constexpr float kHalf = 0.365f;  // of the wheel's own picture

// Where each part has its weapon (its middle, and the room it gets) and its
// rounds (their middle and top), from the wheel's centre. A long weapon may
// reach over the ring's edges, but not into the next part; the rounds stay on
// the ring.
struct Spot {
  float x, y, w, h, rounds_x, rounds_y;
};
constexpr Spot kSpots[kParts] = {{0, -252, 130, 56, 0, -218},      {182, -186, 130, 54, 182, -152},
                                 {245, -12, 210, 60, 245, 26},     {186, 152, 200, 52, 160, 180},
                                 {0, 247, 160, 54, 0, 0},          {-186, 152, 200, 52, -160, 180},
                                 {-245, -12, 210, 60, -245, 26},   {-182, -186, 110, 54, -182, -152}};

struct Canvas {
  Picture p;
  Memo* memo;
  Canvas(int x, int y, int w, int h, Memo* memo = nullptr) : memo(memo) {
    p.x = x;
    p.y = y;
    p.w = w;
    p.h = h;
    p.rgba.resize(size_t(w) * size_t(h) * 4);
  }
  // `c` over what is there, by `a` (0..1).
  void Put(int x, int y, Colour c, float a) {
    if (x < 0 || y < 0 || x >= p.w || y >= p.h || a <= 0) return;
    uint8_t* o = &p.rgba[(size_t(y) * size_t(p.w) + size_t(x)) * 4];
    a = std::min(a, 1.0f);
    const float rest = 1 - a;
    o[0] = uint8_t(std::min(255.0f, c.r * a + o[0] * rest + 0.5f));
    o[1] = uint8_t(std::min(255.0f, c.g * a + o[1] * rest + 0.5f));
    o[2] = uint8_t(std::min(255.0f, c.b * a + o[2] * rest + 0.5f));
    o[3] = uint8_t(std::min(255.0f, 255 * a + o[3] * rest + 0.5f));
  }
  // A finished picture over what is there, its corner at x, y.
  void Over(const Picture& s, int x, int y) {
    for (int v = std::max(0, -y); v < std::min(s.h, p.h - y); v++)
      for (int u = std::max(0, -x); u < std::min(s.w, p.w - x); u++) {
        const uint8_t* t = &s.rgba[(size_t(v) * size_t(s.w) + size_t(u)) * 4];
        if (!t[3]) continue;
        uint8_t* o = &p.rgba[(size_t(y + v) * size_t(p.w) + size_t(x + u)) * 4];
        for (int c = 0; c < 4; c++) o[c] = uint8_t(std::min(255, t[c] + (o[c] * (255 - t[3]) + 127) / 255));
      }
  }
  // What `draw(canvas, x, y)` draws at x, y, in a box of `w` x `h` with some
  // room around it: drawn once, then kept under `key`, where there is a memo.
  template <class F>
  void Stamp(std::string key, float x, float y, float w, float h, F draw) {
    if (!memo) return draw(*this, x, y);
    constexpr int kRoom = 8;
    const int x0 = int(std::floor(x)) - kRoom, y0 = int(std::floor(y)) - kRoom;
    for (float f : {x - float(x0), y - float(y0), w, h}) key += '|' + std::to_string(int(std::lround(f * 64)));
    if (memo->stamps.size() > 300) memo->stamps.clear();  // (songs)
    const auto [it, made] = memo->stamps.try_emplace(std::move(key));
    if (made) {
      Canvas to(0, 0, int(std::ceil(w)) + 2 * kRoom + 1, int(std::ceil(h)) + 2 * kRoom + 1);
      draw(to, x - float(x0), y - float(y0));
      it->second = std::move(to.p);
    }
    Over(it->second, x0, y0);
  }
  void Rect(float x0, float y0, float x1, float y1, Colour c, float a) {
    for (int y = int(y0); y < int(std::ceil(y1)); y++)
      for (int x = int(x0); x < int(std::ceil(x1)); x++) {
        const float cover = std::clamp(std::min(x1, x + 1.0f) - std::max(x0, float(x)), 0.0f, 1.0f) *
                            std::clamp(std::min(y1, y + 1.0f) - std::max(y0, float(y)), 0.0f, 1.0f);
        Put(x, y, c, a * cover);
      }
  }
  // A part of a sheet (sx, sy, sw, sh) as `dw` x `dh` at (dx, dy), its
  // colours times `tint`: each pixel the mean of what it covers.
  void Draw(const Image& im, float sx, float sy, float sw, float sh, float dx, float dy, float dw, float dh,
            Colour tint = {255, 255, 255}, float alpha = 1) {
    if (!im || dw <= 0 || dh <= 0) return;
    const float kx = sw / dw, ky = sh / dh;
    const int nx = std::max(1, int(std::ceil(kx * 2))), ny = std::max(1, int(std::ceil(ky * 2)));
    auto texel = [&](int x, int y, float w, float sum[4]) {
      if (x < int(sx) || y < int(sy) || x >= int(sx + sw) || y >= int(sy + sh)) return;
      const uint8_t* t = &im.rgba[(size_t(y) * size_t(im.w) + size_t(x)) * 4];
      const float a = w * t[3];
      sum[0] += a * t[0];
      sum[1] += a * t[1];
      sum[2] += a * t[2];
      sum[3] += a;
    };
    for (int y = int(std::floor(dy)); y < int(std::ceil(dy + dh)); y++)
      for (int x = int(std::floor(dx)); x < int(std::ceil(dx + dw)); x++) {
        float sum[4] = {};
        for (int j = 0; j < ny; j++)
          for (int i = 0; i < nx; i++) {
            const float u = sx + (x + (i + 0.5f) / nx - dx) * kx - 0.5f, v = sy + (y + (j + 0.5f) / ny - dy) * ky - 0.5f;
            const int u0 = int(std::floor(u)), v0 = int(std::floor(v));
            const float fu = u - u0, fv = v - v0;
            texel(u0, v0, (1 - fu) * (1 - fv), sum);
            texel(u0 + 1, v0, fu * (1 - fv), sum);
            texel(u0, v0 + 1, (1 - fu) * fv, sum);
            texel(u0 + 1, v0 + 1, fu * fv, sum);
          }
        if (sum[3] <= 0) continue;
        const float inv = 1 / (sum[3] * 255);
        Put(x, y, {sum[0] * inv * tint.r, sum[1] * inv * tint.g, sum[2] * inv * tint.b},
            alpha * sum[3] / (255.0f * nx * ny));
      }
  }
};

std::vector<uint32_t> Characters(const std::string& s) {  // UTF-8
  std::vector<uint32_t> v;
  for (size_t i = 0; i < s.size();) {
    const uint8_t c = uint8_t(s[i++]);
    if (c >= 0xC0 && c < 0xE0 && i < s.size()) v.push_back((uint32_t(c & 31) << 6) | (uint8_t(s[i++]) & 63));
    else if (c < 0x80) v.push_back(c);
  }
  return v;
}

// Text `size` high (the sheet's whole cell), its left edge and top at x, y;
// returns its width. With no canvas it is only measured.
float Text(Canvas* to, const Font& f, const std::string& s, float x, float y, float size, Colour c,
           bool digits = false) {
  const auto& set = digits ? f.digits : f.letters;
  const float k = size / Font::kCellH, from = x;
  if (to && to->memo) {
    const float wide = Text(nullptr, f, s, 0, 0, size, c, digits);
    to->Stamp("T" + std::to_string(int(c.r)) + (digits ? "d" : "l") + s, x, y, wide, size,
              [&](Canvas& on, float at_x, float at_y) { Text(&on, f, s, at_x, at_y, size, c, digits); });
    return wide;
  }
  for (uint32_t ch : Characters(s)) {
    const auto it = set.find(ch);
    if (it == set.end()) {
      x += 20 * k;
      continue;
    }
    const auto [cell, w] = it->second;
    if (to) {
      // The letter once, then its dark edge from that. (The digits of the
      // money display have an edge of their own.)
      const int edge = digits ? 0 : std::max(1, int(std::lround(size * 0.05f)));
      const int x0 = int(std::floor(x)) - edge, y0 = int(std::floor(y)) - edge;
      Canvas letter(0, 0, int(std::ceil(w * k)) + 2 * edge + 1, int(std::ceil(size)) + 2 * edge + 1);
      letter.Draw(f.sheet, float(cell % Font::kColumns * Font::kCellW) * f.fine,
                  float(cell / Font::kColumns * Font::kCellH) * f.fine, float(w) * f.fine, float(Font::kCellH) * f.fine,
                  x - x0, y - y0, w * k, size, c);
      auto cover = [&](int u, int v) -> int {
        if (u < 0 || v < 0 || u >= letter.p.w || v >= letter.p.h) return 0;
        return letter.p.rgba[(size_t(v) * size_t(letter.p.w) + size_t(u)) * 4 + 3];
      };
      for (int v = 0; v < letter.p.h; v++)
        for (int u = 0; u < letter.p.w; u++) {
          int around = 0;
          for (int b = -edge; edge && b <= edge; b++)
            for (int a = -edge; a <= edge; a++)
              if (a * a + b * b <= edge * edge + 1) around = std::max(around, cover(u + a, v + b));
          if (around) to->Put(x0 + u, y0 + v, kBlack, around / 255.0f * 0.8f);
          if (const int a = cover(u, v)) {
            const uint8_t* t = &letter.p.rgba[(size_t(v) * size_t(letter.p.w) + size_t(u)) * 4];
            const float un = 255.0f / a;
            to->Put(x0 + u, y0 + v, {t[0] * un, t[1] * un, t[2] * un}, a / 255.0f);
          }
        }
    }
    x += float(digits ? w - 2 : w) * k;
  }
  return x - from;
}
void Centred(Canvas& to, const Font& f, const std::string& s, float x, float y, float size, Colour c) {
  Text(&to, f, s, x - Text(nullptr, f, s, 0, 0, size, c) / 2, y - size / 2, size, c);
}

// A picture as large as fits `w` x `h`, its centre at x, y.
void Icon(Canvas& to, const Image& im, float x, float y, float w, float h, float alpha = 1) {
  if (!im) return;
  const float k = std::min(w / im.w, h / im.h);
  const float dw = im.w * k, dh = im.h * k;
  to.Stamp("I" + std::to_string(uintptr_t(&im)) + (alpha < 1 ? "a" : ""), x - dw / 2, y - dh / 2, dw, dh,
           [&](Canvas& on, float at_x, float at_y) {
             on.Draw(im, 0, 0, float(im.w), float(im.h), at_x, at_y, dw, dh, {255, 255, 255}, alpha);
           });
}

// The scratches of TLAD's radar (radarringfront) are its wheel's too: those
// that run from its line over the map, from `kScratch` inwards, and those
// around `kBetween`, between its two lines. The lines themselves are left out:
// the wheel's edges are as wide as in the other games. How dark that picture
// is (0..1) at a distance from its middle, in the 256 pixels a side it has in
// the game's own file, and in a direction, smoothly between them.
constexpr float kScratch = 104, kBetween = 118, kRough = 0.85f;
float Rough(const Image& g, float r, float angle) {
  r *= float(g.w) / 256;
  const float u = r * std::sin(angle) + g.w * 0.5f - 0.5f, v = -r * std::cos(angle) + g.h * 0.5f - 0.5f;
  const int u0 = int(std::floor(u)), v0 = int(std::floor(v));
  const float fu = u - u0, fv = v - v0;
  auto at = [&](int a, int b) {
    return a < 0 || b < 0 || a >= g.w || b >= g.h ? 0.0f : float(g.rgba[(size_t(b) * size_t(g.w) + size_t(a)) * 4 + 3]);
  };
  return ((at(u0, v0) * (1 - fu) + at(u0 + 1, v0) * fu) * (1 - fv) +
          (at(u0, v0 + 1) * (1 - fu) + at(u0 + 1, v0 + 1) * fu) * fv) / 255;
}

const Image* IconOf(const Files& files, int number) {
  const auto w = files.weapons.find(number);
  if (w == files.weapons.end()) return nullptr;
  if (w->second.slot == kUnarmed) return &files.fists;
  if (w->second.slot == kParachute) return &files.parachute;
  if (const auto it = files.icons.find(w->second.model); it != files.icons.end()) return &it->second;
  return w->second.slot == kThrown ? &files.thrown : nullptr;
}

// The ring with `part` chosen (-1: none); `only`: just what is new around the
// chosen part, on the ring without one.
void Ring(Canvas& to, const Files& files, const View& view, int part, bool only, float cx, float cy, float outer,
          float s) {
  const float inner = outer * kInner;
  const Colour accent = kAccent[std::clamp(view.episode, 0, 2)];
  auto edge = [](float d) { return std::clamp(d + 0.5f, 0.0f, 1.0f); };  // d: pixels inside
  auto band = [&](float d, float out, float in) { return edge(out - d) * edge(d - in); };
  // (Half a part is 22.5 degrees; its edge reaches a little over it.)
  const float mid = float(part) * 2 * kPi / kParts, mid_x = std::sin(mid), mid_y = -std::cos(mid);
  const float near_by = std::cos(26 * kPi / 180), least = inner - 1, most = outer + 2 * s + 1;
  for (int y = 0; y < to.p.h; y++)
    for (int x = 0; x < to.p.w; x++) {
      const float dx = x + 0.5f - cx, dy = y + 0.5f - cy, dd = dx * dx + dy * dy;
      if (dd < least * least || dd > most * most) continue;
      const float d = std::sqrt(dd);
      if (only) {
        if (dx * mid_x + dy * mid_y < near_by * d) continue;
        std::fill_n(&to.p.rgba[(size_t(y) * size_t(to.p.w) + size_t(x)) * 4], 4, uint8_t(0));
      }
      const float ring = band(d, outer, inner);
      const float turn = std::atan2(dx, -dy) / (2 * kPi) * kParts + kParts + 0.5f;
      // The chosen part: how far inside its sides (in pixels along the circle).
      const float off = std::remainder(turn - 0.5f - float(part), float(kParts));
      const float inside = part < 0 ? -1e6f : (0.5f - std::fabs(off)) * (2 * kPi / kParts) * d, chosen = edge(inside);
      // (Some dark under its colour too, or a bright street washes it out.)
      to.Put(x, y, kBlack, ring * (92 - 42 * chosen) / 255.0f);
      // How far (in pixels along the circle) from the middle line between
      // two parts.
      const float frac = turn - std::floor(turn);
      const float line = std::min(frac, 1 - frac) * (2 * kPi / kParts) * d;
      to.Put(x, y, accent, ring * chosen * (120 / 255.0f));
      to.Put(x, y, {255, 255, 255}, ring * edge(1.5f * s - line) * (190 / 255.0f));
      to.Put(x, y, kBlack, band(d, outer + 2 * s, outer - s) * (150 / 255.0f));
      // Its edge ends with the lines beside it, not halfway across them.
      to.Put(x, y, accent, band(d, outer + 2 * s, outer - 7 * s) * edge(inside + 1.5f * s));
      // Over all of it the radar's scratches, from both edges into the ring,
      // and, half as dark, in the chosen part's edge. (Three times around,
      // and four in that edge: they are about as fine as on the radar.)
      if (view.episode == 1 && files.rough) {
        const float angle = std::atan2(dx, -dy), in_edge = edge(d - (outer - 7 * s)) * edge(inside + 1.5f * s);
        const float from_out = Rough(files.rough, kScratch - (outer - d) * 3 * kScratch / outer, 3 * angle);
        const float from_in = Rough(files.rough, kScratch - (d - inner) * 3 * kScratch / inner, 3 * angle + 1);
        const float on_edge = in_edge > 0 ? Rough(files.rough, kBetween + (outer - 2.5f * s - d) / (3 * s), 4 * angle) / 2 : 0;
        const float dark = std::max(from_out, from_in) * (1 - in_edge) + on_edge * in_edge;
        to.Put(x, y, kBlack, ring * dark * kRough);
      }
    }
}

// An arrow head, to the left (way -1) or right (way 1), its middle at x, y.
void Arrow(Canvas& to, float x, float y, int way, float s) {
  const float w = 5 * s, h = 11 * s, thick = 2.6f * s;
  for (int v = int(y - h - 6 * s); v <= int(y + h + 6 * s); v++)
    for (int u = int(x - w - 6 * s); u <= int(x + w + 6 * s); u++) {
      // Its two strokes mirror each other: the distance from one is enough.
      const float px = (u + 0.5f - x) * float(way) + w, py = std::fabs(v + 0.5f - y);
      const float at = std::clamp((px * 2 * w + (h - py) * h) / (4 * w * w + h * h), 0.0f, 1.0f);
      const float d = std::hypot(px - at * 2 * w, py - (1 - at) * h);
      to.Put(u, v, kBlack, std::clamp(thick + 2 * s - d + 0.5f, 0.0f, 1.0f) * 0.8f);
      to.Put(u, v, kWhite, std::clamp(thick - d + 0.5f, 0.0f, 1.0f));
    }
}

}  // namespace

bool View::operator==(const View& o) const {
  for (int i = 0; i < kParts; i++)
    if (weapon[i] != o.weapon[i] || ammo[i].rest != o.ammo[i].rest || ammo[i].clip != o.ammo[i].clip) return false;
  return episode == o.episode && german == o.german && part == o.part && hand_at == o.hand_at && hand_of == o.hand_of &&
         parachute == o.parachute;
}

namespace {
void For(Memo* memo, int w, int h) {  // a picture of another size: all anew
  if (memo && (memo->w != w || memo->h != h)) *memo = {w, h, {}, {}};
}
}  // namespace

Picture DrawWheel(const Files& files, const View& view, int w, int h, Memo* memo) {
  For(memo, w, h);
  const float s = h / 1080.0f, outer = kOuter * h;
  const int half = int(std::ceil(kHalf * h));
  const int left = w / 2 - half, top = int(kCentreY * h) - half;
  Canvas to(left, top, 2 * half, 2 * half, memo);
  const float cx = float(half), cy = float(half);
  if (memo) {
    if (!memo->ring.w) {
      Ring(to, files, view, -1, false, cx, cy, outer, s);
      memo->ring = to.p;
    } else {
      to.p = memo->ring;
    }
  }
  Ring(to, files, view, view.part, memo != nullptr, cx, cy, outer, s);
  for (int i = 0; i < kParts; i++) {
    if (view.weapon[i] < 0) continue;
    const Image* icon = IconOf(files, view.weapon[i]);
    const Spot& spot = kSpots[i];
    if (icon) Icon(to, *icon, cx + spot.x * s, cy + spot.y * s, (icon == &files.fists ? 60 : spot.w) * s, spot.h * s);
    if (i == kHandPart) continue;
    const std::string rest = std::to_string(view.ammo[i].rest);
    const std::string clip = view.ammo[i].clip >= 0 ? " /" + std::to_string(view.ammo[i].clip) : "";
    const float size = 27 * s, wide = Text(nullptr, files.font, rest + clip, 0, 0, size, kWhite);
    const float x = cx + spot.rounds_x * s - wide / 2, y = cy + spot.rounds_y * s;
    const float after = Text(&to, files.font, rest, x, y, size, kWhite);
    // (On the chosen part's colour the grey would hardly be read.)
    Text(&to, files.font, clip, x + after, y, size, i == view.part ? kLight : kGrey);
  }
  const auto chosen = files.weapons.find(view.weapon[view.part]);
  if (chosen != files.weapons.end()) {
    const Weapon& weapon = chosen->second;
    const char* name = weapon.slot == kParachute ? (view.german ? "Fallschirm" : "Parachute")
                       : weapon.slot == kUnarmed || !weapon.model.empty() ? NameOf(weapon.model, view.german) : nullptr;
    // As large as the ring's middle has room for.
    if (name) {
      const float wide = Text(nullptr, files.font, name, 0, 0, 34 * s, kWhite), room = outer * kInner * 1.6f;
      Centred(to, files.font, name, cx, cy - 99 * s, 34 * s * std::min(1.0f, room / std::max(wide, 1.0f)), kWhite);
    }
  }
  if (view.part == kHandPart && view.hand_of > 1) {
    Centred(to, files.font, std::to_string(view.hand_at) + " / " + std::to_string(view.hand_of), cx, cy - 62 * s, 30 * s,
            kWhite);
    Arrow(to, cx - 54 * s, cy - 62 * s, -1, s);
    Arrow(to, cx + 54 * s, cy - 62 * s, 1, s);
  }
  if (view.parachute) Icon(to, files.parachute, cx + 258 * s, cy + 250 * s, 60 * s, 58 * s);
  return std::move(to.p);
}

Picture DrawStats(const Files& files, const View& view, int w, int h, Memo* memo) {
  For(memo, w, h);
  const auto chosen = files.weapons.find(view.weapon[view.part]);
  if (chosen == files.weapons.end() || !HasBars(chosen->second)) return {};
  const float s = h / 1080.0f;
  constexpr float kPanelW = 186, kPanelY = 48, kPad = 11, kBar = 9, kStep = 43;
  const Bars bars = BarsOf(chosen->second);
  const float kPanelH = 11 + kStep * float(std::count_if(bars.v, bars.v + 3, [](float v) { return v >= 0; }));
  const int wide = int(std::ceil(330 * s)), high = int(std::ceil((kPanelY + kPanelH + 1) * s));
  const int left = w - wide - int(22 * s), top = int(10 * s);
  Canvas to(left, top, wide, high, memo);
  const float right = float(wide);
  const Ammo& ammo = view.ammo[view.part];
  if (ammo.clip >= 0) {
    const std::string clip = std::to_string(ammo.clip), rest = std::to_string(ammo.rest);
    const float size = 38 * s, cw = Text(nullptr, files.font, clip, 0, 0, size, kGrey, true);
    Text(&to, files.font, clip, right - cw, 2 * s, size, kGrey, true);
    const float rw = Text(nullptr, files.font, rest, 0, 0, size, kWhite, true);
    Text(&to, files.font, rest, right - cw - 6 * s - rw, 2 * s, size, kWhite, true);
  }
  static constexpr const char* kLabels[2][3] = {{"Damage", "Accuracy", "Range"},
                                                {"Schaden", "Genauigkeit", "Reichweite"}};
  to.Rect(right - kPanelW * s, kPanelY * s, right, (kPanelY + kPanelH) * s, kBlack, 200 / 255.0f);
  const float x0 = right - (kPanelW - kPad) * s, x1 = right - kPad * s;
  for (int i = 0, row = 0; i < 3; i++) {
    if (bars.v[i] < 0) continue;
    const float y = (kPanelY + kStep * float(row++)) * s;
    Text(&to, files.font, kLabels[view.german][i], x0, y + 7 * s, 26 * s, kWhite);
    to.Rect(x0, y + 35 * s, x1, y + (35 + kBar) * s, {110, 110, 110}, 1);
    to.Rect(x0, y + 35 * s, x0 + (x1 - x0) * bars.v[i], y + (35 + kBar) * s, kWhite, 1);
  }
  return std::move(to.p);
}

Picture DrawRadio(const Files& files, const RadioView& view, int w, int h, Memo* memo) {
  For(memo, w, h);
  // Measured, as the weapon wheel is, from the wheel of the game after this.
  constexpr float kRadioY = 0.46f, kRadius = 0.302f, kTextY = 0.406f;
  const float s = h / 1080.0f, radius = kRadius * h;
  const int half = int(std::ceil(kHalf * h));
  Canvas to(w / 2 - half, int(kRadioY * h) - half, 2 * half, 2 * half, memo);
  const float cx = float(half), cy = float(half);
  const Colour accent = kAccent[std::clamp(view.episode, 0, 2)];
  const int count = int(view.places.size());
  if (!count) return {};
  // As large as they have room for beside each other.
  const float k = s * std::min(1.0f, 2 * kPi * kRadius * 1080 / float(count) / 94);
  auto one = [&](int i, bool chosen) {
    const float a = kPi + float(i) * 2 * kPi / float(count);
    const float x = cx + radius * std::sin(a), y = cy - radius * std::cos(a), r = (chosen ? 56 : 44) * k;
    auto edge = [](float d) { return std::clamp(d + 0.5f, 0.0f, 1.0f); };
    for (int v = int(y - r - 2); v <= int(y + r + 2); v++)
      for (int u = int(x - r - 2); u <= int(x + r + 2); u++) {
        const float dx = u + 0.5f - x, dy = v + 0.5f - y, d = std::hypot(dx, dy), in = edge(r - d);
        if (in <= 0) continue;
        if (chosen)  // nothing of its neighbours shows through it
          for (int c = 0; c < 4; c++)
            if (u >= 0 && v >= 0 && u < to.p.w && v < to.p.h) {
              uint8_t& o = to.p.rgba[(size_t(v) * size_t(to.p.w) + size_t(u)) * 4 + size_t(c)];
              o = uint8_t(o * (1 - in));
            }
        to.Put(u, v, kBlack, in * (chosen ? 0.88f : 0.36f));
        if (!i) {  // "Radio Off": a circle, struck through
          const float ro = r * 0.72f, thick = r * 0.085f;
          const float circle = edge(thick - std::fabs(d - ro)), bar = edge(thick - std::fabs(dx - dy) * 0.7071f) * edge(ro - d);
          to.Put(u, v, kWhite, std::max(circle, bar) * (chosen ? 1.0f : 0.6f));
        }
        if (chosen) to.Put(u, v, accent, in * edge(d - (r - 5 * k)));
        if (view.episode == 1 && files.rough) {  // the same scratches, on each turned their own way
          const float angle = std::atan2(dx, -dy) + float(i), to_line = kScratch / r;
          float dark = 0;  // (the picture is finer than the place: four looks a pixel)
          for (float o : {-0.375f, -0.125f, 0.125f, 0.375f}) dark += Rough(files.rough, (d + o) * to_line, angle + o / std::max(d, 1.0f)) / 4;
          to.Put(u, v, kBlack, in * dark * kRough * (chosen ? 0.5f : 1.0f));
        }
      }
    if (!i) return;
    const RadioView::Place& place = view.places[size_t(i)];
    auto logo = files.logos.find(chosen ? place.colour : place.grey);
    if (logo == files.logos.end()) logo = files.logos.find(chosen ? place.grey : place.colour);
    if (logo == files.logos.end()) return;
    Icon(to, logo->second, x, y, (chosen ? 90 : 76) * k, (chosen ? 66 : 56) * k, chosen ? 1.0f : 0.75f);
  };
  for (int i = 0; i < count; i++)
    if (i != view.place) one(i, false);
  if (view.place >= 0 && view.place < count) one(view.place, true);

  const float room = 2 * (radius - 70 * s), top = cy + (kTextY - kRadioY) * h;
  auto line = [&](const std::string& text, float y, float size, Colour c) {
    if (text.empty()) return;
    const float wide = Text(nullptr, files.font, text, 0, 0, size, c);
    Centred(to, files.font, text, cx, y, size * std::min(1.0f, room / std::max(wide, 1.0f)), c);
  };
  line(view.name, top, 38 * s, kWhite);
  line(view.artist, top + 42 * s, 30 * s, kWhite);
  line(view.song, top + 74 * s, 30 * s, kGrey);
  return std::move(to.p);
}

}  // namespace weapon_wheel
