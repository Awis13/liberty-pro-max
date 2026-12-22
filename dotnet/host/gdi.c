// What System.Drawing (../Drawing) needs from macOS: pictures as 32-bit
// bitmaps, shapes and letters drawn into them, picture files read and
// written. A shape is a list of numbers: 0 x y (move), 1 x y (line),
// 2 x y x y x y (curve), 3 (close). y grows downwards, as in Windows.
#include <CoreGraphics/CoreGraphics.h>
#include <CoreText/CoreText.h>
#include <ImageIO/ImageIO.h>
#include <stdlib.h>
#include <string.h>

#define EXPORT __attribute__((visibility("default")))

enum { AA = 1, COPY = 2, EVEN_ODD = 4 };

static CGColorSpaceRef Rgb(void) {
  static CGColorSpaceRef s;
  if (!s) s = CGColorSpaceCreateWithName(kCGColorSpaceSRGB);
  return s;
}

EXPORT void* lpm_gdi_new(int w, int h) {
  if (w <= 0 || h <= 0 || (int64_t)w * h > 1 << 26) return NULL;
  CGContextRef c = CGBitmapContextCreate(NULL, w, h, 8, (size_t)w * 4, Rgb(),
                                         (uint32_t)kCGImageAlphaPremultipliedFirst | (uint32_t)kCGBitmapByteOrder32Little);
  if (!c) return NULL;
  CGContextTranslateCTM(c, 0, h);
  CGContextScaleCTM(c, 1, -1);
  return c;
}
EXPORT void lpm_gdi_free(void* c) { CGContextRelease(c); }
EXPORT void* lpm_gdi_pixels(void* c) { return CGBitmapContextGetData(c); }
EXPORT int lpm_gdi_width(void* c) { return (int)CGBitmapContextGetWidth(c); }
EXPORT int lpm_gdi_height(void* c) { return (int)CGBitmapContextGetHeight(c); }

static CGMutablePathRef Path(const float* p, int n, const CGAffineTransform* m) {
  CGMutablePathRef path = CGPathCreateMutable();
  for (const float* e = p + n; p < e;) {
    const int op = (int)*p++;
    if (op == 0) CGPathMoveToPoint(path, m, p[0], p[1]), p += 2;
    else if (op == 3) CGPathCloseSubpath(path);
    else if (CGPathIsEmpty(path)) break;
    else if (op == 1) CGPathAddLineToPoint(path, m, p[0], p[1]), p += 2;
    else CGPathAddCurveToPoint(path, m, p[0], p[1], p[2], p[3], p[4], p[5]), p += 6;
  }
  return path;
}

// A clip is a list of areas to combine: mode (0 replace, 1 intersect,
// 2 union, 3 xor, 4 without), even-odd or not, how many numbers, the shape.
static void Clip(CGContextRef c, const float* p, int n) {
  if (!n) return;
  CGPathRef all = CGPathCreateWithRect(CGRectMake(-1e5, -1e5, 2e5, 2e5), NULL);
  for (const float* e = p + n; p < e;) {
    const int mode = (int)p[0], eo = (int)p[1], len = (int)p[2];
    CGPathRef a = Path(p + 3, len, NULL), r;
    p += 3 + len;
    if (mode == 1) r = CGPathCreateCopyByIntersectingPath(all, a, eo);
    else if (mode == 2) r = CGPathCreateCopyByUnioningPath(all, a, eo);
    else if (mode == 3) r = CGPathCreateCopyBySymmetricDifferenceOfPath(all, a, eo);
    else if (mode == 4) r = CGPathCreateCopyBySubtractingPath(all, a, eo);
    else r = CGPathCreateCopyByNormalizing(a, eo);
    CGPathRelease(a);
    if (!r) continue;
    CGPathRelease(all);
    all = r;
  }
  CGContextBeginPath(c);
  CGContextAddPath(c, all);
  if (CGPathIsEmpty(all)) CGContextClipToRect(c, CGRectZero);
  else CGContextClip(c);
  CGPathRelease(all);
}

static void Begin(CGContextRef c, const float* clip, int nclip, int flags) {
  CGContextSaveGState(c);
  CGContextSetShouldAntialias(c, flags & AA);
  Clip(c, clip, nclip);
  if (flags & COPY) CGContextSetBlendMode(c, kCGBlendModeCopy);
}

static void Upright(CGContextRef c, CGRect r, CGImageRef i) {
  CGContextTranslateCTM(c, r.origin.x, r.origin.y + r.size.height);
  CGContextScaleCTM(c, 1, -1);
  CGContextDrawImage(c, CGRectMake(0, 0, r.size.width, r.size.height), i);
}

// Fills a shape (width 0) or draws its outline, with a colour or, when
// `paint` is given, with that bitmap laid over the whole picture.
// pen: width, start cap, end cap, join (as CGLineCap/CGLineJoin), miter
// limit, dash offset, then the dashes.
EXPORT void lpm_gdi_shape(void* ctx, const float* clip, int nclip, const float* shape, int n, const float* m, int flags,
                          uint32_t argb, void* paint, const float* pen, int npen) {
  CGContextRef c = ctx;
  const CGAffineTransform t = CGAffineTransformMake(m[0], m[1], m[2], m[3], m[4], m[5]);
  Begin(c, clip, nclip, flags);
  CGPathRef path = Path(shape, n, NULL);
  if (npen) {
    CGPathRef line = path;
    CGFloat dash[16];
    const int nd = npen - 6 > 16 ? 16 : npen - 6;
    for (int i = 0; i < nd; i++) dash[i] = pen[6 + i];
    if (nd > 0) {
      line = CGPathCreateCopyByDashingPath(path, NULL, pen[5], dash, nd);
      CGPathRelease(path);
    }
    path = CGPathCreateCopyByStrokingPath(line, NULL, pen[0], (CGLineCap)pen[1], (CGLineJoin)pen[3], pen[4]);
    CGPathRelease(line);
    flags &= ~EVEN_ODD;
  }
  CGPathRef out = CGPathCreateCopyByTransformingPath(path, &t);
  CGPathRelease(path);
  if (out) {
    CGContextBeginPath(c);
    CGContextAddPath(c, out);
    if (paint) {
      if (flags & EVEN_ODD) CGContextEOClip(c);
      else CGContextClip(c);
      CGImageRef i = CGBitmapContextCreateImage(paint);
      CGContextSetInterpolationQuality(c, kCGInterpolationNone);
      Upright(c, CGRectMake(0, 0, CGImageGetWidth(i), CGImageGetHeight(i)), i);
      CGImageRelease(i);
    } else {
      const CGFloat v[4] = {(argb >> 16 & 255) / 255.0, (argb >> 8 & 255) / 255.0, (argb & 255) / 255.0,
                            (argb >> 24) / 255.0};
      CGContextSetFillColorSpace(c, Rgb());
      CGContextSetFillColor(c, v);
      if (flags & EVEN_ODD) CGContextEOFillPath(c);
      else CGContextFillPath(c);
    }
    CGPathRelease(out);
  }
  CGContextRestoreGState(c);
}

// Part `src` (x y w h) of a bitmap, into a rectangle before the transform m.
EXPORT void lpm_gdi_image(void* ctx, const float* clip, int nclip, void* from, const float* src, const float* dst,
                          const float* m, int flags, int quality, float alpha) {
  CGContextRef c = ctx;
  CGImageRef all = CGBitmapContextCreateImage(from);
  if (!all) return;
  CGImageRef part = CGImageCreateWithImageInRect(all, CGRectMake(src[0], src[1], src[2], src[3]));
  if (part) {
    Begin(c, clip, nclip, flags);
    CGContextSetInterpolationQuality(c, (CGInterpolationQuality)quality);
    CGContextSetAlpha(c, alpha);
    CGContextConcatCTM(c, CGAffineTransformMake(m[0], m[1], m[2], m[3], m[4], m[5]));
    Upright(c, CGRectMake(dst[0], dst[1], dst[2], dst[3]), part);
    CGContextRestoreGState(c);
    CGImageRelease(part);
  }
  CGImageRelease(all);
}

typedef struct {
  float* out;
  int n, cap;
  CGFloat x, y;
} Letters;

static void Put(void* info, const CGPathElement* e) {
  Letters* l = info;
  const int points = e->type == kCGPathElementAddCurveToPoint ? 3 : e->type == kCGPathElementAddQuadCurveToPoint ? 2
                     : e->type == kCGPathElementCloseSubpath ? 0 : 1;
  static const int ops[] = {0, 1, 2, 2, 3};
  CGPoint p[3];
  for (int i = 0; i < points; i++) p[i] = CGPointMake(l->x + e->points[i].x, l->y - e->points[i].y);
  int count = points;
  static __thread CGPoint at;
  if (points == 2) {  // one control point: the curve with two that is the same
    const CGPoint q = p[0], end = p[1];
    p[0] = CGPointMake(at.x + (q.x - at.x) * 2 / 3, at.y + (q.y - at.y) * 2 / 3);
    p[1] = CGPointMake(end.x + (q.x - end.x) * 2 / 3, end.y + (q.y - end.y) * 2 / 3);
    p[2] = end;
    count = 3;
  }
  if (count) at = p[count - 1];
  if (l->n + 1 + 2 * count <= l->cap) {
    l->out[l->n] = ops[e->type];
    for (int i = 0; i < count; i++) l->out[l->n + 1 + 2 * i] = p[i].x, l->out[l->n + 2 + 2 * i] = p[i].y;
  }
  l->n += 1 + 2 * count;
}

// One line of text as a shape, its first line's top left at 0 0. Returns how
// many numbers that is (they are only written if they fit). style: 1 bold,
// 2 italic. metrics: width, ascent, descent, leading.
EXPORT int lpm_gdi_text(const uint16_t* text, int len, const char* font, float size, int style, float* out, int cap,
                        float* metrics) {
  CFStringRef name = CFStringCreateWithCString(NULL, font, kCFStringEncodingUTF8);
  CTFontRef f = CTFontCreateWithName(name ? name : CFSTR("Arial"), size, NULL);
  if (name) CFRelease(name);
  const CTFontSymbolicTraits want = (style & 1 ? kCTFontTraitBold : 0) | (style & 2 ? kCTFontTraitItalic : 0);
  if (want) {
    CTFontRef b = CTFontCreateCopyWithSymbolicTraits(f, 0, NULL, want, want);
    if (b) CFRelease(f), f = b;
  }
  CFStringRef s = CFStringCreateWithCharacters(NULL, text, len);
  const void *k[] = {kCTFontAttributeName}, *v[] = {f};
  CFDictionaryRef d = CFDictionaryCreate(NULL, k, v, 1, &kCFTypeDictionaryKeyCallBacks, &kCFTypeDictionaryValueCallBacks);
  CFAttributedStringRef a = CFAttributedStringCreate(NULL, s, d);
  CTLineRef line = CTLineCreateWithAttributedString(a);
  metrics[0] = CTLineGetTypographicBounds(line, NULL, NULL, NULL);
  metrics[1] = CTFontGetAscent(f), metrics[2] = CTFontGetDescent(f), metrics[3] = CTFontGetLeading(f);
  Letters l = {out, 0, cap, 0, 0};
  CFArrayRef runs = CTLineGetGlyphRuns(line);
  for (CFIndex r = 0; out && r < CFArrayGetCount(runs); r++) {
    CTRunRef run = CFArrayGetValueAtIndex(runs, r);
    CTFontRef rf = CFDictionaryGetValue(CTRunGetAttributes(run), kCTFontAttributeName);
    for (CFIndex i = 0; i < CTRunGetGlyphCount(run); i++) {
      CGGlyph g;
      CGPoint at;
      CTRunGetGlyphs(run, CFRangeMake(i, 1), &g);
      CTRunGetPositions(run, CFRangeMake(i, 1), &at);
      CGPathRef p = CTFontCreatePathForGlyph(rf, g, NULL);
      if (!p) continue;
      l.x = at.x, l.y = metrics[1] - at.y;
      CGPathApply(p, &l, Put);
      CGPathRelease(p);
    }
  }
  CFRelease(line), CFRelease(a), CFRelease(d), CFRelease(s), CFRelease(f);
  return l.n;
}

EXPORT void* lpm_gdi_read(const void* bytes, int n) {
  CFDataRef d = CFDataCreate(NULL, bytes, n);
  CGImageSourceRef s = CGImageSourceCreateWithData(d, NULL);
  CGImageRef i = s ? CGImageSourceCreateImageAtIndex(s, 0, NULL) : NULL;
  CGContextRef c = i ? lpm_gdi_new((int)CGImageGetWidth(i), (int)CGImageGetHeight(i)) : NULL;
  if (c) {
    CGContextSaveGState(c);
    CGContextSetBlendMode(c, kCGBlendModeCopy);
    // Without colour matching: Windows takes the numbers as they are.
    CGImageRef plain = CGColorSpaceGetModel(CGImageGetColorSpace(i)) == kCGColorSpaceModelRGB
                           ? CGImageCreateCopyWithColorSpace(i, Rgb()) : NULL;
    Upright(c, CGRectMake(0, 0, CGImageGetWidth(i), CGImageGetHeight(i)), plain ? plain : i);
    if (plain) CGImageRelease(plain);
    CGContextRestoreGState(c);
  }
  if (i) CGImageRelease(i);
  if (s) CFRelease(s);
  CFRelease(d);
  return c;
}

// The picture as a file, `type` such as "public.png"; free() it.
EXPORT void* lpm_gdi_write(void* c, const char* type, int* n) {
  CGImageRef i = CGBitmapContextCreateImage(c);
  CFMutableDataRef d = CFDataCreateMutable(NULL, 0);
  CFStringRef t = CFStringCreateWithCString(NULL, type, kCFStringEncodingUTF8);
  CGImageDestinationRef out = CGImageDestinationCreateWithData(d, t, 1, NULL);
  void* r = NULL;
  *n = 0;
  if (out && i) {
    CGImageDestinationAddImage(out, i, NULL);
    if (CGImageDestinationFinalize(out) && (r = malloc(CFDataGetLength(d)))) {
      *n = (int)CFDataGetLength(d);
      memcpy(r, CFDataGetBytePtr(d), *n);
    }
  }
  if (out) CFRelease(out);
  CFRelease(t), CFRelease(d);
  if (i) CGImageRelease(i);
  return r;
}
EXPORT void lpm_gdi_release(void* p) { free(p); }
