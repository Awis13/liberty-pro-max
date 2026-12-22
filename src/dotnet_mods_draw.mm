// What .NET mods draw (ScriptHookDotNet's Graphics: text, rectangles,
// lines, pictures), painted with Core Graphics into one picture that the
// present lays over the frame, as it does the achievements' toast. A
// drawing that has not changed is not painted again.
//
// The list is records of 32-bit words: what it is, how many bytes follow,
// then its fields (floats in the script's pixels; colours ARGB).

#import <CoreGraphics/CoreGraphics.h>
#import <CoreText/CoreText.h>
#import <Foundation/Foundation.h>
#import <ImageIO/ImageIO.h>

#include <algorithm>
#include <cmath>
#include <cstring>
#include <map>
#include <mutex>
#include <string>
#include <vector>

#include "achievement_overlay.h"
#include "dotnet_mods_draw.h"

namespace {

enum { kRect = 1, kLine = 2, kText = 3, kSprite = 4, kPicture = 5 };

std::mutex g_mu;
std::vector<uint8_t> g_list;
uint32_t g_w = 0, g_h = 0;
uint64_t g_serial = 0;

struct Reader {
  const uint8_t* p;
  const uint8_t* end;
  uint32_t U() {
    uint32_t v = 0;
    if (end - p >= 4) std::memcpy(&v, p, 4), p += 4;
    else p = end;
    return v;
  }
  CGFloat F() {
    const uint32_t v = U();
    float f;
    std::memcpy(&f, &v, 4);
    return std::isfinite(f) ? std::clamp(f, -100000.f, 100000.f) : 0;
  }
  std::string S(uint32_t n) {
    n = std::min<uint32_t>(n, uint32_t(end - p));
    std::string s(reinterpret_cast<const char*>(p), n);
    p += std::min<size_t>((size_t(n) + 3) & ~size_t(3), size_t(end - p));
    return s;
  }
};

// The pictures mods made, by their number.
std::map<uint32_t, CGImageRef> g_pictures;

CTFontRef FontFor(const std::string& family, CGFloat size, uint32_t style) {
  struct Key {
    std::string family;
    CGFloat size;
    uint32_t style;
    bool operator<(const Key& o) const {
      return std::tie(family, size, style) < std::tie(o.family, o.size, o.style);
    }
  };
  static std::map<Key, CTFontRef> fonts;
  if (fonts.size() > 200) {
    for (auto& [k, f] : fonts) CFRelease(f);
    fonts.clear();
  }
  CTFontRef& font = fonts[{family, size, style}];
  if (font) return font;
  CTFontRef base = CTFontCreateWithName((__bridge CFStringRef) @(family.c_str()) ?: CFSTR("Arial"), size, nullptr);
  const CTFontSymbolicTraits want = (style & 1 ? kCTFontBoldTrait : 0) | (style & 2 ? kCTFontItalicTrait : 0);
  font = want ? CTFontCreateCopyWithSymbolicTraits(base, size, nullptr, want, want) : nullptr;
  if (font) CFRelease(base);
  else font = base;
  return font;
}

void SetColour(CGContextRef ctx, uint32_t argb) {
  CGContextSetRGBFillColor(ctx, (argb >> 16 & 255) / 255.0, (argb >> 8 & 255) / 255.0, (argb & 255) / 255.0,
                           (argb >> 24) / 255.0);
}

struct Box {
  CGRect r = CGRectNull;
  void Add(CGRect a) { r = CGRectUnion(r, a); }
};

// Alignments are the bits of Direct3D's DrawText: 1 centre, 2 right,
// 4 middle, 8 bottom, 16 word break.
void Text(CGContextRef ctx, Box* box, Reader& in, CGFloat kx, CGFloat ky) {
  const CGFloat x = in.F() * kx, y = in.F() * ky, w = in.F() * kx, h = in.F() * ky;
  const uint32_t align = in.U(), argb = in.U();
  const CGFloat size = std::clamp<CGFloat>(in.F() * ky, 1, 400);
  const uint32_t style = in.U(), effect = in.U();
  const CGFloat effect_size = std::clamp<CGFloat>(in.F(), 0, 20) * ky;
  const uint32_t effect_argb = in.U();
  const uint32_t nf = in.U(), nt = in.U();
  const std::string family = in.S(nf), text = in.S(nt);
  NSString* str = [[NSString alloc] initWithBytes:text.data() length:text.size() encoding:NSUTF8StringEncoding];
  if (!str.length) return;
  CTFontRef font = FontFor(family, size, style);
  // Its own context colour, so one layout serves the edge and the text.
  NSDictionary* attrs = @{
    (__bridge id)kCTFontAttributeName : (__bridge id)font,
    (__bridge id)kCTForegroundColorFromContextAttributeName : @YES,
  };
  NSAttributedString* as = [[NSAttributedString alloc] initWithString:str attributes:attrs];
  CTTypesetterRef setter = CTTypesetterCreateWithAttributedString((__bridge CFAttributedStringRef)as);
  std::vector<CTLineRef> lines;
  const CFIndex n = CFIndex(str.length);
  for (CFIndex at = 0; at < n && lines.size() < 200;) {
    NSRange nl = [str rangeOfCharacterFromSet:NSCharacterSet.newlineCharacterSet
                                      options:0
                                        range:NSMakeRange(NSUInteger(at), NSUInteger(n - at))];
    const CFIndex stop = nl.location == NSNotFound ? n : CFIndex(nl.location);
    CFIndex len = stop - at;
    if ((align & 16) && w > 1) len = std::min(len, std::max<CFIndex>(1, CTTypesetterSuggestLineBreak(setter, at, w)));
    if (len > 0 || stop == at) lines.push_back(CTTypesetterCreateLine(setter, CFRangeMake(at, std::max<CFIndex>(len, 0))));
    at += len;
    if (at == stop && at < n) at += ([str characterAtIndex:NSUInteger(at)] == '\r' && at + 1 < n &&
                                     [str characterAtIndex:NSUInteger(at + 1)] == '\n') ? 2 : 1;
  }
  const CGFloat ascent = CTFontGetAscent(font), line = ascent + CTFontGetDescent(font) + CTFontGetLeading(font);
  const CGFloat total = line * CGFloat(lines.size());
  CGFloat top = y;
  if (align & 4) top = y + (h - total) / 2;
  else if (align & 8) top = y + h - total;
  for (CTLineRef l : lines) {
    const CGFloat width = CTLineGetTypographicBounds(l, nullptr, nullptr, nullptr);
    CGFloat left = x;
    if (align & 1) left = x + (w - width) / 2;
    else if (align & 2) left = x + w - width;
    if (box) {
      box->Add(CGRectInset(CGRectMake(left, top, width, line), -effect_size - size * 0.3, -effect_size - 2));
    } else {
      auto draw = [&](CGFloat dx, CGFloat dy, uint32_t colour) {
        SetColour(ctx, colour);
        CGContextSetTextPosition(ctx, left + dx, top + ascent + dy);
        CTLineDraw(l, ctx);
      };
      if (effect == 2 && effect_size > 0)
        for (int dx = -1; dx <= 1; dx++)
          for (int dy = -1; dy <= 1; dy++)
            if (dx || dy) draw(dx * effect_size, dy * effect_size, effect_argb);
      if (effect == 1 && effect_size > 0) draw(effect_size, effect_size, effect_argb);
      draw(0, 0, argb);
    }
    top += line;
    CFRelease(l);
  }
  CFRelease(setter);
}

void Picture(Reader& in) {
  const uint32_t id = in.U(), n = in.U();
  const std::string path = in.S(n);
  if (g_pictures.count(id)) return;
  CGImageRef image = nullptr;
  if (CGImageSourceRef src = CGImageSourceCreateWithURL(
          (__bridge CFURLRef)[NSURL fileURLWithPath:@(path.c_str())], nullptr)) {
    image = CGImageSourceCreateImageAtIndex(src, 0, nullptr);
    CFRelease(src);
  }
  g_pictures[id] = image;  // null: not a picture ImageIO reads
}

// Paints the list, or with no context only finds where it paints.
void Run(const std::vector<uint8_t>& list, CGContextRef ctx, Box* box, CGFloat kx, CGFloat ky) {
  Reader all{list.data(), list.data() + list.size()};
  while (all.end - all.p >= 8) {
    const uint32_t kind = all.U(), bytes = all.U();
    if (bytes > size_t(all.end - all.p)) return;
    Reader in{all.p, all.p + bytes};
    all.p += bytes;
    switch (kind) {
      case kRect: {
        const CGFloat x = in.F() * kx, y = in.F() * ky, w = in.F() * kx, h = in.F() * ky;
        const CGRect r = CGRectMake(x, y, w, h);
        if (box) {
          box->Add(r);
        } else {
          SetColour(ctx, in.U());
          CGContextFillRect(ctx, r);
        }
        break;
      }
      case kLine: {
        const CGFloat x1 = in.F() * kx, y1 = in.F() * ky, x2 = in.F() * kx, y2 = in.F() * ky;
        const CGFloat width = std::max<CGFloat>(in.F() * ky, 0.5);
        const uint32_t c = in.U();
        if (box) {
          box->Add(CGRectInset(CGRectStandardize(CGRectMake(x1, y1, x2 - x1, y2 - y1)), -width, -width));
        } else {
          CGContextSetRGBStrokeColor(ctx, (c >> 16 & 255) / 255.0, (c >> 8 & 255) / 255.0, (c & 255) / 255.0,
                                     (c >> 24) / 255.0);
          CGContextSetLineWidth(ctx, width);
          CGContextMoveToPoint(ctx, x1, y1);
          CGContextAddLineToPoint(ctx, x2, y2);
          CGContextStrokePath(ctx);
        }
        break;
      }
      case kText: Text(ctx, box, in, kx, ky); break;
      case kPicture:
        if (box) Picture(in);
        break;
      case kSprite: {
        const uint32_t id = in.U();
        CGPoint at[4];  // top left, top right, bottom right, bottom left
        for (CGPoint& p : at) p.x = in.F() * kx, p.y = in.F() * ky;
        const uint32_t argb = in.U();
        const auto it = g_pictures.find(id);
        if (it == g_pictures.end() || !it->second) break;
        if (box) {
          for (const CGPoint& p : at) box->Add(CGRectMake(p.x, p.y, 1, 1));
          break;
        }
        CGContextSaveGState(ctx);
        // The unit square, y up as Core Graphics draws pictures, onto it.
        CGContextConcatCTM(ctx, CGAffineTransformMake(at[2].x - at[3].x, at[2].y - at[3].y, at[0].x - at[3].x,
                                                      at[0].y - at[3].y, at[3].x, at[3].y));
        const CGRect unit = CGRectMake(0, 0, 1, 1);
        CGContextSetAlpha(ctx, (argb >> 24) / 255.0);
        if ((argb & 0xFFFFFF) == 0xFFFFFF) {
          CGContextDrawImage(ctx, unit, it->second);
        } else {  // the picture times the colour
          CGContextBeginTransparencyLayer(ctx, nullptr);
          CGContextDrawImage(ctx, unit, it->second);
          CGContextSetBlendMode(ctx, kCGBlendModeMultiply);
          CGContextClipToMask(ctx, unit, it->second);
          SetColour(ctx, argb | 0xFF000000u);
          CGContextFillRect(ctx, unit);
          CGContextEndTransparencyLayer(ctx);
        }
        CGContextRestoreGState(ctx);
        break;
      }
      default: break;
    }
  }
}

}  // namespace

void GtaivDotnetSetDraw(const uint8_t* data, uint32_t bytes, uint32_t w, uint32_t h) {
  std::lock_guard<std::mutex> l(g_mu);
  if (g_list.size() == bytes && g_w == w && g_h == h && (!bytes || !std::memcmp(g_list.data(), data, bytes))) return;
  g_list.assign(data, data + bytes);
  g_w = w;
  g_h = h;
  g_serial++;
}

bool GtaivDotnetOverlay(int view_px_w, int view_px_h, GtaivToastBitmap* out) {
  static std::vector<uint8_t> pixels;
  static uint64_t painted = 0, paints = 0;
  static int pw = 0, ph = 0, bx = 0, by = 0, bw = 0, bh = 0;
  std::vector<uint8_t> list;
  uint64_t serial;
  uint32_t w, h;
  {
    std::lock_guard<std::mutex> l(g_mu);
    if (g_list.empty() || !g_w || !g_h) return false;
    serial = g_serial;
    w = g_w;
    h = g_h;
    if (serial != painted || pw != view_px_w || ph != view_px_h) list = g_list;
  }
  if (!list.empty()) {
    @autoreleasepool {
      painted = serial;
      paints++;
      pw = view_px_w;
      ph = view_px_h;
      const CGFloat kx = CGFloat(pw) / w, ky = CGFloat(ph) / h;
      Box box;
      Run(list, nullptr, &box, kx, ky);
      const CGRect r = CGRectIntersection(CGRectIntegral(box.r), CGRectMake(0, 0, pw, ph));
      bw = bh = 0;
      if (!CGRectIsNull(r) && r.size.width >= 1 && r.size.height >= 1) {
        bx = int(r.origin.x);
        by = int(r.origin.y);
        bw = int(r.size.width);
        bh = int(r.size.height);
        pixels.assign(size_t(bw) * size_t(bh) * 4, 0);
        CGColorSpaceRef space = CGColorSpaceCreateWithName(kCGColorSpaceSRGB);
        CGContextRef ctx =
            CGBitmapContextCreate(pixels.data(), size_t(bw), size_t(bh), 8, size_t(bw) * 4, space,
                                  uint32_t(kCGImageAlphaPremultipliedLast) | uint32_t(kCGBitmapByteOrder32Big));
        CGColorSpaceRelease(space);
        if (ctx) {
          // Top row first, y down.
          CGContextTranslateCTM(ctx, -bx, bh + by);
          CGContextScaleCTM(ctx, 1, -1);
          CGContextSetTextMatrix(ctx, CGAffineTransformMakeScale(1, -1));
          Run(list, ctx, nullptr, kx, ky);
          CGContextRelease(ctx);
        } else {
          bw = bh = 0;
        }
      }
    }
  }
  if (!bw || !bh) return false;
  out->rgba = pixels.data();
  out->width = bw;
  out->height = bh;
  out->x = bx;
  out->y = by;
  // Apart from the toasts' numbers, which start from 0.
  out->serial = paints | (uint64_t(1) << 62);
  return true;
}
