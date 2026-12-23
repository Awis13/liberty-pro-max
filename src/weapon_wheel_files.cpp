#include "weapon_wheel_files.h"

#include <CommonCrypto/CommonCrypto.h>
#include <zlib.h>

#include <algorithm>
#include <cstring>
#include <fstream>
#include <iterator>
#include <set>
#include <sstream>

namespace weapon_wheel {
namespace {

using Bytes = std::vector<uint8_t>;

uint32_t U32(const Bytes& b, size_t at) {
  uint32_t v = 0;
  if (at + 4 <= b.size()) std::memcpy(&v, &b[at], 4);
  return v;
}
uint16_t U16(const Bytes& b, size_t at) {
  uint16_t v = 0;
  if (at + 2 <= b.size()) std::memcpy(&v, &b[at], 2);
  return v;
}

std::string ReadText(const std::string& path) {
  std::ifstream in(path, std::ios::binary);
  return {std::istreambuf_iterator<char>(in), std::istreambuf_iterator<char>()};
}
Bytes ReadBytes(const std::string& path) {
  const std::string s = ReadText(path);
  return Bytes(s.begin(), s.end());
}

// ---- textures: .wtd, an RSC5 resource (zlib) with a texture dictionary

void Rgb565(uint16_t c, int out[3]) {
  const int r = c >> 11, g = (c >> 5) & 63, b = c & 31;
  out[0] = (r << 3) | (r >> 2);
  out[1] = (g << 2) | (g >> 4);
  out[2] = (b << 3) | (b >> 2);
}

Image DecodeDxt(const uint8_t* src, size_t size, int w, int h, int kind) {
  const size_t block = kind == 1 ? 8 : 16;
  if (w <= 0 || h <= 0 || w > 4096 || h > 4096) return {};
  if (size < size_t((w + 3) / 4) * size_t((h + 3) / 4) * block) return {};
  Image im{w, h, Bytes(size_t(w) * size_t(h) * 4)};
  for (int by = 0; by < h; by += 4)
    for (int bx = 0; bx < w; bx += 4, src += block) {
      int alpha[16];
      std::fill(alpha, alpha + 16, 255);
      if (kind == 3) {
        for (int i = 0; i < 16; i++) alpha[i] = ((src[i / 2] >> (i % 2 * 4)) & 15) * 17;
      } else if (kind == 5) {
        const int a0 = src[0], a1 = src[1];
        int a[8] = {a0, a1};
        if (a0 > a1) {
          for (int i = 1; i < 7; i++) a[i + 1] = ((7 - i) * a0 + i * a1) / 7;
        } else {
          for (int i = 1; i < 5; i++) a[i + 1] = ((5 - i) * a0 + i * a1) / 5;
          a[6] = 0;
          a[7] = 255;
        }
        uint64_t bits = 0;
        for (int i = 0; i < 6; i++) bits |= uint64_t(src[2 + i]) << (8 * i);
        for (int i = 0; i < 16; i++) alpha[i] = a[(bits >> (3 * i)) & 7];
      }
      const uint8_t* c = kind == 1 ? src : src + 8;
      uint16_t c0, c1;
      uint32_t bits;
      std::memcpy(&c0, c, 2);
      std::memcpy(&c1, c + 2, 2);
      std::memcpy(&bits, c + 4, 4);
      int p[4][3];
      Rgb565(c0, p[0]);
      Rgb565(c1, p[1]);
      const bool four = kind != 1 || c0 > c1;
      for (int k = 0; k < 3; k++) {
        p[2][k] = four ? (2 * p[0][k] + p[1][k]) / 3 : (p[0][k] + p[1][k]) / 2;
        p[3][k] = four ? (p[0][k] + 2 * p[1][k]) / 3 : 0;
      }
      for (int i = 0; i < 16; i++) {
        const int x = bx + i % 4, y = by + i / 4;
        if (x >= w || y >= h) continue;
        const int at = (bits >> (2 * i)) & 3;
        uint8_t* o = &im.rgba[(size_t(y) * size_t(w) + size_t(x)) * 4];
        for (int k = 0; k < 3; k++) o[k] = uint8_t(p[at][k]);
        o[3] = uint8_t(!four && at == 3 ? 0 : alpha[i]);
      }
    }
  return im;
}

// The textures of a dictionary by their short names in lower case, those
// `wanted` asks for.
std::map<std::string, Image> ReadTextures(const Bytes& raw, const std::function<bool(const std::string&)>& wanted) {
  std::map<std::string, Image> out;
  if (raw.size() < 14 || std::memcmp(raw.data(), "RSC\x05", 4) != 0) return out;
  const uint32_t flags = U32(raw, 8);
  const size_t sys = size_t(flags & 0x7FF) << (((flags >> 11) & 0xF) + 8);
  const size_t gfx = size_t((flags >> 15) & 0x7FF) << (((flags >> 26) & 0xF) + 8);
  if (sys + gfx > (size_t(64) << 20)) return out;
  Bytes data(sys + gfx);
  z_stream z{};
  if (inflateInit(&z) != Z_OK) return out;
  z.next_in = const_cast<Bytef*>(raw.data() + 12);
  z.avail_in = uInt(raw.size() - 12);
  z.next_out = data.data();
  z.avail_out = uInt(data.size());
  const int r = inflate(&z, Z_FINISH);
  const size_t got = z.total_out;
  inflateEnd(&z);
  if (r != Z_STREAM_END && got != data.size()) return out;

  // Pointers: 5xxxxxxx into the first part, 6xxxxxxx into the second.
  auto in_sys = [&](uint32_t p) { return p >> 28 == 5 && (p & 0x0FFFFFFF) < sys ? size_t(p & 0x0FFFFFFF) : size_t(0); };
  const size_t list = in_sys(U32(data, 0x18));
  const int n = list ? U16(data, 0x1C) : 0;
  for (int i = 0; i < n; i++) {
    const size_t t = in_sys(U32(data, list + 4 * size_t(i)));
    if (!t || t + 0x4C > sys) continue;
    std::string name;
    for (size_t at = in_sys(U32(data, t + 0x14)); at && at < sys && data[at]; at++) name += char(data[at]);
    if (const size_t cut = name.find_last_of("/:\\"); cut != name.npos) name.erase(0, cut + 1);
    if (const size_t dot = name.rfind('.'); dot != name.npos) name.erase(dot);
    for (char& c : name) c = char(std::tolower(static_cast<unsigned char>(c)));
    if (!wanted(name)) continue;
    const uint32_t p = U32(data, t + 0x48);
    const size_t at = sys + (p & 0x0FFFFFFF);
    if (p >> 28 != 6 || at >= data.size()) continue;
    const int w = U16(data, t + 0x1C), h = U16(data, t + 0x1E);
    const uint8_t* px = &data[at];
    const size_t left = data.size() - at;
    const uint32_t format = U32(data, t + 0x20);
    Image im;
    if (!std::memcmp(&format, "DXT1", 4)) im = DecodeDxt(px, left, w, h, 1);
    else if (!std::memcmp(&format, "DXT3", 4)) im = DecodeDxt(px, left, w, h, 3);
    else if (!std::memcmp(&format, "DXT5", 4)) im = DecodeDxt(px, left, w, h, 5);
    else if (format == 21 && w > 0 && h > 0 && w <= 4096 && h <= 4096 && size_t(w) * size_t(h) * 4 <= left) {  // A8R8G8B8
      im = {w, h, Bytes(px, px + size_t(w) * size_t(h) * 4)};
      for (size_t k = 0; k < im.rgba.size(); k += 4) std::swap(im.rgba[k], im.rgba[k + 2]);
    }
    if (im) out[name] = std::move(im);
  }
  return out;
}

// The picture without the empty space around it.
Image Trim(const Image& im) {
  int x0 = im.w, y0 = im.h, x1 = -1, y1 = -1;
  for (int y = 0; y < im.h; y++)
    for (int x = 0; x < im.w; x++)
      if (im.rgba[(size_t(y) * size_t(im.w) + size_t(x)) * 4 + 3] > 40) {
        x0 = std::min(x0, x);
        x1 = std::max(x1, x);
        y0 = std::min(y0, y);
        y1 = std::max(y1, y);
      }
  if (x1 < 0) return {};
  Image out{x1 - x0 + 1, y1 - y0 + 1, {}};
  for (int y = y0; y <= y1; y++) {
    const uint8_t* row = &im.rgba[(size_t(y) * size_t(im.w) + size_t(x0)) * 4];
    out.rgba.insert(out.rgba.end(), row, row + size_t(out.w) * 4);
  }
  return out;
}

// Halved until it is no wider than any screen shows it (a mod's can be 4096
// wide, which would take long to draw).
Image Smaller(Image im) {
  while (im.w > 1024) {
    Image half{im.w / 2, std::max(1, im.h / 2), {}};
    half.rgba.resize(size_t(half.w) * size_t(half.h) * 4);
    for (int y = 0; y < half.h; y++)
      for (int x = 0; x < half.w; x++) {
        int sum[3] = {}, alpha = 0;
        for (int i = 0; i < 4; i++) {
          const uint8_t* t =
              &im.rgba[(size_t(std::min(2 * y + i / 2, im.h - 1)) * size_t(im.w) + size_t(2 * x + i % 2)) * 4];
          for (int k = 0; k < 3; k++) sum[k] += t[k] * t[3];
          alpha += t[3];
        }
        uint8_t* o = &half.rgba[(size_t(y) * size_t(half.w) + size_t(x)) * 4];
        for (int k = 0; k < 3; k++) o[k] = uint8_t(alpha ? sum[k] / alpha : 0);
        o[3] = uint8_t(alpha / 4);
      }
    im = std::move(half);
  }
  return im;
}

// The coloured logos have no transparency but a black background, which the
// logos' dark grey edge closes off: the black that reaches the picture's edge
// goes. (One with transparency, a mod's say, stays as it is.)
void DropBackground(Image* im) {
  int border = 0, solid = 0;
  auto count = [&](int x, int y) {
    border++;
    solid += im->rgba[(size_t(y) * size_t(im->w) + size_t(x)) * 4 + 3] > 127;
  };
  for (int x = 0; x < im->w; x++) count(x, 0), count(x, im->h - 1);
  for (int y = 0; y < im->h; y++) count(0, y), count(im->w - 1, y);
  if (solid * 2 < border) return;
  std::vector<int> open;
  std::vector<bool> seen(size_t(im->w) * size_t(im->h));
  auto look = [&](int x, int y) {
    if (x < 0 || y < 0 || x >= im->w || y >= im->h) return;
    const size_t at = size_t(y) * size_t(im->w) + size_t(x);
    uint8_t* t = &im->rgba[at * 4];
    if (seen[at] || (t[3] && std::max({t[0], t[1], t[2]}) > 20)) return;
    seen[at] = true;
    std::memset(t, 0, 4);
    open.push_back(y * im->w + x);
  };
  for (int x = 0; x < im->w; x++) look(x, 0), look(x, im->h - 1);
  for (int y = 0; y < im->h; y++) look(0, y), look(im->w - 1, y);
  while (!open.empty()) {
    const int x = open.back() % im->w, y = open.back() / im->w;
    open.pop_back();
    look(x - 1, y), look(x + 1, y), look(x, y - 1), look(x, y + 1);
  }
}

// ---- archives: .img version 3, its table encrypted (AES-256, 16 times)

bool Decrypt(uint8_t* data, size_t size, const uint8_t key[32]) {
  size &= ~size_t(15);
  Bytes in(size);
  for (int i = 0; i < 16; i++) {
    std::memcpy(in.data(), data, size);
    size_t moved = 0;
    if (CCCrypt(kCCDecrypt, kCCAlgorithmAES, kCCOptionECBMode, key, 32, nullptr, in.data(), size, data, size, &moved) !=
        kCCSuccess)
      return false;
  }
  return true;
}

// The icons of the weapons.img at `path`, for the models in `models`.
void ReadIcons(const std::string& path, const uint8_t key[32], const std::set<std::string>& models,
               std::map<std::string, Image>* icons) {
  std::ifstream in(path, std::ios::binary);
  Bytes head(20);
  if (!in.read(reinterpret_cast<char*>(head.data()), 20)) return;
  constexpr uint32_t kMagic = 0xA94E2A52;
  const bool encrypted = U32(head, 0) != kMagic;
  if (encrypted && !Decrypt(head.data(), 16, key)) return;
  if (U32(head, 0) != kMagic || U32(head, 4) != 3) return;
  const uint32_t count = U32(head, 8), size = U32(head, 12);
  if (size > (1u << 24) || uint64_t(count) * 16 > size) return;
  Bytes table(size);
  if (!in.read(reinterpret_cast<char*>(table.data()), size)) return;
  if (encrypted && !Decrypt(table.data(), size, key)) return;
  size_t name_at = size_t(count) * 16;
  for (uint32_t i = 0; i < count; i++) {
    std::string name;
    while (name_at < table.size() && table[name_at]) name += char(std::tolower(table[name_at++]));
    name_at++;
    if (name.size() < 5 || name.compare(name.size() - 4, 4, ".wtd") != 0) continue;
    name.erase(name.size() - 4);
    if (!models.count(name)) continue;
    Bytes file(size_t(U16(table, size_t(i) * 16 + 12)) * 2048);
    in.clear();
    in.seekg(std::streamoff(U32(table, size_t(i) * 16 + 8)) * 2048);
    in.read(reinterpret_cast<char*>(file.data()), std::streamsize(file.size()));
    file.resize(size_t(std::max<std::streamsize>(in.gcount(), 0)));
    // (One is called w_cueicon; the others are all "icon".)
    for (auto& [texture, im] : ReadTextures(file, [](const std::string& t) {
           return t.size() >= 4 && t.compare(t.size() - 4, 4, "icon") == 0;
         }))
      if (Image cut = Trim(im)) (*icons)[name] = Smaller(std::move(cut));
  }
}

// ---- the typeface

// The numbers of a [SECTION] of fonts.dat, for its first font.
std::vector<int> Section(const std::string& dat, const std::string& name) {
  std::vector<int> v;
  const size_t at = dat.find("[" + name + "]"), end = dat.find("[/" + name + "]", at);
  if (at == dat.npos || end == dat.npos) return v;
  std::istringstream lines(dat.substr(at + name.size() + 2, end - at - name.size() - 2));
  for (std::string line; std::getline(lines, line);) {
    if (const size_t c = line.find('#'); c != line.npos && line.find_first_not_of(" \t") == c) continue;
    std::istringstream row(line);
    for (int x; row >> x;) v.push_back(x);
  }
  return v;
}

bool ReadFont(const std::string& dat_path, const std::string& wtd_path, Font* font) {
  const std::string dat = ReadText(dat_path);
  const std::vector<int> map = Section(dat, "MAP"), prop = Section(dat, "PROP");
  constexpr size_t kLetters = 134, kDigitsEnd = 150;  // the first font's two halves used here
  if (map.size() < kDigitsEnd || prop.size() < kDigitsEnd) return false;
  auto sheets = ReadTextures(ReadBytes(wtd_path), [](const std::string& t) { return t == "font1"; });
  Image& sheet = sheets["font1"];
  if (sheet.w < Font::kCellW * Font::kColumns / 2) return false;
  font->letters.clear();
  font->digits.clear();
  font->fine = float(sheet.w) / float(Font::kCellW * Font::kColumns);
  for (size_t i = 0; i < kDigitsEnd; i++) {
    if (float((int(i) / Font::kColumns + 1) * Font::kCellH) * font->fine > float(sheet.h) + 0.5f) break;
    auto& to = i < kLetters ? font->letters : font->digits;
    to.try_emplace(uint32_t(map[i]), std::array<int, 2>{int(i), std::clamp((32 - prop[i]) * 2, 0, Font::kCellW)});
  }
  font->sheet = std::move(sheet);
  return true;
}

// How opaque a picture is, with 1024 pixels a side and crisp: the radar's 256
// are blurred once drawn as large as the wheel. Smoothly between its pixels
// (Catmull-Rom), then what stands out from around it made to stand out more.
Image Finer(const Image& in) {
  const int k = std::max(1, 1024 / in.w), w = in.w * k, h = in.h * k;
  std::vector<float> side(size_t(w) * size_t(in.h)), fine(size_t(w) * size_t(h)), around(fine.size());
  auto between = [&](int to, int count, auto&& at) {
    const float x = (float(to) + 0.5f) / float(k) - 0.5f, f = x - std::floor(x);
    const int i = int(std::floor(x));
    auto p = [&](int n) { return float(at(std::clamp(i + n, 0, count - 1))); };
    const float a = p(-1), b = p(0), c = p(1), d = p(2);
    return b + 0.5f * f * (c - a + f * (2 * a - 5 * b + 4 * c - d + f * (3 * (b - c) + d - a)));
  };
  for (int y = 0; y < in.h; y++)
    for (int x = 0; x < w; x++)
      side[size_t(y) * size_t(w) + size_t(x)] =
          between(x, in.w, [&](int i) { return in.rgba[(size_t(y) * size_t(in.w) + size_t(i)) * 4 + 3]; });
  for (int y = 0; y < h; y++)
    for (int x = 0; x < w; x++)
      fine[size_t(y) * size_t(w) + size_t(x)] =
          between(y, in.h, [&](int i) { return side[size_t(i) * size_t(w) + size_t(x)]; });
  // The mean around each, a pixel and a half of the picture's own to every side.
  const int reach = k * 3 / 2;
  auto mean = [&](const std::vector<float>& from, std::vector<float>* to, int lines, int count, size_t line, size_t step) {
    for (int l = 0; l < lines; l++) {
      auto at = [&](int i) { return from[size_t(l) * line + size_t(std::clamp(i, 0, count - 1)) * step]; };
      float sum = 0;
      for (int i = -reach; i <= reach; i++) sum += at(i);
      for (int i = 0; i < count; i++) {
        (*to)[size_t(l) * line + size_t(i) * step] = sum / float(2 * reach + 1);
        sum += at(i + reach + 1) - at(i - reach);
      }
    }
  };
  std::vector<float> half(fine.size());
  mean(fine, &half, h, w, size_t(w), 1);
  mean(half, &around, w, h, 1, size_t(w));
  Image out{w, h, std::vector<uint8_t>(fine.size() * 4)};
  for (size_t i = 0; i < fine.size(); i++)
    out.rgba[i * 4 + 3] = uint8_t(std::clamp(fine[i] + 0.7f * (fine[i] - around[i]), 0.0f, 255.0f));
  return out;
}

}  // namespace

bool IsGameKey(const uint8_t key[32]) {
  static constexpr uint8_t kSha1[20] = {0xDE, 0xA3, 0x75, 0xEF, 0x1E, 0x6E, 0xF2, 0x22, 0x3A, 0x12,
                                        0x21, 0xC2, 0xC5, 0x75, 0xC4, 0x7B, 0xF1, 0x7E, 0xFA, 0x5E};
  uint8_t sum[CC_SHA1_DIGEST_LENGTH];
#pragma clang diagnostic push
#pragma clang diagnostic ignored "-Wdeprecated-declarations"
  CC_SHA1(key, 32, sum);
#pragma clang diagnostic pop
  return !std::memcmp(sum, kSha1, sizeof kSha1);
}

std::shared_ptr<const Files> ReadFiles(int episode, const std::function<std::string(const std::string&)>& read_path,
                                       const std::function<std::string(const std::string&)>& own_path,
                                       const std::vector<std::string>& added, const uint8_t game_key[32],
                                       std::string* error) {
  const std::string dir = episode == 1 ? "TLAD\\" : episode == 2 ? "TBoGT\\" : "";
  auto files = std::make_shared<Files>();
  // The game's own file first, then the one a mod puts in its place.
  auto each = [&](const std::string& rel, auto&& read) {
    const std::string own = own_path(rel), now = read_path(rel);
    if (own != now) read(own);
    read(now);
  };
  auto info = [&](const std::string& path) { ReadWeaponInfo(ReadText(path), &files->weapons); };
  each("common\\data\\WeaponInfo.xml", info);
  if (!dir.empty()) each(dir + "common\\data\\WeaponInfo.xml", info);
  if (files->weapons.empty()) {
    *error = "no weapons in WeaponInfo.xml";
    return nullptr;
  }
  auto font = [&](const std::string& in) {
    const std::string dat = in + "common\\data\\fonts.dat", wtd = in + "pc\\textures\\fonts.wtd";
    return ReadFont(read_path(dat), read_path(wtd), &files->font) || ReadFont(own_path(dat), own_path(wtd), &files->font);
  };
  if (!(!dir.empty() && font(dir)) && !font("")) {
    *error = "the HUD's typeface (fonts.dat, fonts.wtd) could not be read";
    return nullptr;
  }
  std::set<std::string> models;
  for (const auto& [number, w] : files->weapons)
    if (!w.model.empty()) models.insert(w.model);
  auto icons = [&](const std::string& path) { ReadIcons(path, game_key, models, &files->icons); };
  each("pc\\models\\cdimages\\weapons.img", icons);
  if (episode == 1) each("TLAD\\pc\\models\\cdimages\\weapons_e1.img", icons);
  if (episode == 2) each("TBoGT\\pc\\models\\cdimages\\weapons_e2.img", icons);
  for (const std::string& path : added) icons(path);
  if (files->icons.empty()) {
    *error = "no weapon icons in weapons.img";
    return nullptr;
  }
  each(dir + "pc\\textures\\hud.wtd", [&](const std::string& path) {
    auto hud = ReadTextures(ReadBytes(path), [](const std::string& t) {
      return t == "fist_icon" || t == "throw_icon" || t == "parachute" || t == "radarringfront";
    });
    if (Image im = Trim(hud["fist_icon"])) files->fists = Smaller(std::move(im));
    if (Image im = Trim(hud["throw_icon"])) files->thrown = Smaller(std::move(im));
    if (Image im = Trim(hud["parachute"])) files->parachute = Smaller(std::move(im));
    if (episode == 1 && hud["radarringfront"]) files->rough = Finer(hud["radarringfront"]);
  });
  // (Later ones over earlier ones, as the game has them.)
  for (const char* kind : {"colored", "noncolored", "colored_eflc", "noncolored_eflc"})
    each(dir + "pc\\textures\\radio_hud_" + kind + ".wtd", [&](const std::string& path) {
      for (auto& [name, im] : ReadTextures(ReadBytes(path), [](const std::string&) { return true; })) {
        im = Smaller(std::move(im));
        DropBackground(&im);
        if (Image cut = Trim(im)) files->logos[name] = std::move(cut);
      }
    });
  return files;
}

}  // namespace weapon_wheel
