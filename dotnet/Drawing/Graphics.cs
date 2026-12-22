// Drawing into a Bitmap: every call becomes a shape or a picture for
// host/gdi.c, with the clip and the transform kept here.
using System.Collections.Generic;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Linq;
using System.Numerics;

namespace System.Drawing.Text {
public enum TextRenderingHint { SystemDefault, SingleBitPerPixelGridFit, SingleBitPerPixel, AntiAliasGridFit, AntiAlias, ClearTypeGridFit }
public enum HotkeyPrefix { None, Show, Hide }
}

namespace System.Drawing {

public enum StringAlignment { Near, Center, Far }
public enum StringTrimming { None, Character, Word, EllipsisCharacter, EllipsisWord, EllipsisPath }
[Flags]
public enum StringFormatFlags {
  DirectionRightToLeft = 1, DirectionVertical = 2, FitBlackBox = 4, DisplayFormatControl = 32, NoFontFallback = 1024,
  MeasureTrailingSpaces = 2048, NoWrap = 4096, LineLimit = 8192, NoClip = 16384
}
public sealed class StringFormat : IDisposable {
  internal bool Tight;
  public StringFormat() {
  }
  public StringFormat(StringFormatFlags options) => FormatFlags = options;
  public StringFormat(StringFormat f) =>
      (FormatFlags, Alignment, LineAlignment, Trimming, Tight) = (f.FormatFlags, f.Alignment, f.LineAlignment, f.Trimming, f.Tight);
  public static StringFormat GenericDefault => new();
  public static StringFormat GenericTypographic => new() { Tight = true };
  public StringFormatFlags FormatFlags { get; set; }
  public StringAlignment Alignment { get; set; }
  public StringAlignment LineAlignment { get; set; }
  public StringTrimming Trimming { get; set; }
  public HotkeyPrefix HotkeyPrefix { get; set; }
  public void Dispose() {
  }
}

static class Letters {
  static int Style(Font f) => (int)f.Style & 3;
  internal static (float width, float ascent, float line) Measure(string s, Font f) {
    var m = new float[4];
    Native.lpm_gdi_text(s, s.Length, f.Name, f.Pixels, Style(f), null, 0, m);
    return (m[0], m[1], m[1] + m[2] + m[3]);
  }
  static List<string> Lines(string s, Font f, float width, StringFormat format) {
    var r = new List<string>();
    var wrap = width > 0 && ((format?.FormatFlags ?? 0) & StringFormatFlags.NoWrap) == 0;
    foreach (var line in s.Replace("\r", "").Split('\n')) {
      var now = "";
      if (wrap && Measure(line, f).width > width) {
        foreach (var word in line.Split(' ')) {
          var longer = now == "" ? word : now + " " + word;
          if (now != "" && Measure(longer, f).width > width) {
            r.Add(now);
            now = word;
          } else {
            now = longer;
          }
        }
        r.Add(now);
      } else {
        r.Add(line);
      }
    }
    return r;
  }
  static float Pad(Font f, StringFormat format) => format is { Tight: true } ? 0 : f.Pixels / 6;
  internal static SizeF Size(string s, Font f, float width, StringFormat format) {
    if (string.IsNullOrEmpty(s)) return default;
    var pad = Pad(f, format);
    var lines = Lines(s, f, width > 0 ? width - 2 * pad : 0, format);
    return new(lines.Max(l => Measure(l, f).width) + 2 * pad, lines.Count * Measure("x", f).line);
  }
  // Adds the letters' outlines. A rectangle without a size: a point.
  internal static void Shape(string s, Font f, RectangleF area, StringFormat format, GraphicsPath to) {
    if (string.IsNullOrEmpty(s)) return;
    var pad = Pad(f, format);
    var lines = Lines(s, f, area.Width > 0 ? area.Width - 2 * pad : 0, format);
    var high = Measure("x", f).line;
    float Place(StringAlignment a, float room, float need, float inset) =>
        a == StringAlignment.Near ? inset : a == StringAlignment.Center ? (room - need) / 2 : room - need - inset;
    var y = area.Y + Place(format?.LineAlignment ?? 0, area.Height, lines.Count * high, 0);
    var m = new float[4];
    foreach (var line in lines) {
      var n = Native.lpm_gdi_text(line, line.Length, f.Name, f.Pixels, Style(f), new float[1], 0, m);
      var ops = new float[Math.Max(1, n)];
      Native.lpm_gdi_text(line, line.Length, f.Name, f.Pixels, Style(f), ops, n, m);
      var x = area.X + Place(format?.Alignment ?? 0, area.Width, m[0], pad);
      if (n > 0) to.Ops.AddRange(GraphicsPath.Moved(ops.ToList(), Matrix3x2.CreateTranslation(x, y)));
      void Rule(float at) => to.AddRectangle(new RectangleF(x, at, m[0], Math.Max(1, f.Pixels / 14)));
      if ((f.Style & FontStyle.Underline) != 0) Rule(y + m[1] + m[2] / 3);
      if ((f.Style & FontStyle.Strikeout) != 0) Rule(y + m[1] * .68f);
      y += high;
    }
  }
}

public sealed unsafe class Graphics : IDisposable {
  readonly Image image;
  Matrix3x2 m = Matrix3x2.Identity;
  Region clip = new();
  float[] clipNumbers = Array.Empty<float>();
  Graphics(Image image) => this.image = image;
  public static Graphics FromImage(Image image) => new(image ?? throw new ArgumentNullException(nameof(image)));

  public SmoothingMode SmoothingMode { get; set; }
  public PixelOffsetMode PixelOffsetMode { get; set; }
  public CompositingQuality CompositingQuality { get; set; }
  public CompositingMode CompositingMode { get; set; }
  public InterpolationMode InterpolationMode { get; set; } = InterpolationMode.Bilinear;
  public TextRenderingHint TextRenderingHint { get; set; }
  public int TextContrast { get; set; } = 4;
  public GraphicsUnit PageUnit { get; set; } = GraphicsUnit.Display;
  public float PageScale { get; set; } = 1;
  public float DpiX => 96;
  public float DpiY => 96;
  public Point RenderingOrigin { get; set; }
  public RectangleF VisibleClipBounds => new(0, 0, image.Width, image.Height);

  public Matrix Transform {
    get => new(m);
    set => m = value.M;
  }
  public void ResetTransform() => m = Matrix3x2.Identity;
  public void TranslateTransform(float dx, float dy) => TranslateTransform(dx, dy, 0);
  public void TranslateTransform(float dx, float dy, MatrixOrder order) => m = Matrix.Join(m, Matrix3x2.CreateTranslation(dx, dy), order);
  public void ScaleTransform(float sx, float sy) => ScaleTransform(sx, sy, 0);
  public void ScaleTransform(float sx, float sy, MatrixOrder order) => m = Matrix.Join(m, Matrix3x2.CreateScale(sx, sy), order);
  public void RotateTransform(float angle) => RotateTransform(angle, 0);
  public void RotateTransform(float angle, MatrixOrder order) => m = Matrix.Join(m, Matrix.Turn(angle), order);
  public void MultiplyTransform(Matrix matrix) => MultiplyTransform(matrix, 0);
  public void MultiplyTransform(Matrix matrix, MatrixOrder order) => m = Matrix.Join(m, matrix.M, order);

  public GraphicsState Save() => new() { M = m, Clip = clip.Clone(), Smoothing = SmoothingMode, Offset = PixelOffsetMode,
                                         Compositing = CompositingMode, Interpolation = InterpolationMode };
  public void Restore(GraphicsState gstate) {
    (m, SmoothingMode, PixelOffsetMode, CompositingMode, InterpolationMode) =
        (gstate.M, gstate.Smoothing, gstate.Offset, gstate.Compositing, gstate.Interpolation);
    clip = gstate.Clip.Clone();
    clipNumbers = clip.Numbers();
  }

  // The clip is kept as it is in the picture; mods see it untransformed.
  public Region Clip {
    get {
      var r = clip.Clone();
      if (Matrix3x2.Invert(m, out var back)) r.Transform(new(back));
      return r;
    }
    set => SetClip(value, CombineMode.Replace);
  }
  public RectangleF ClipBounds {
    get {
      using var r = Clip;
      return r.Parts.Count == 0 ? new(-4194304, -4194304, 8388608, 8388608) : GraphicsPath.Bounds(r.Parts[^1].ops);
    }
  }
  public void SetClip(Region region, CombineMode combineMode) {
    var r = region.Clone();
    r.Transform(new(m));
    clip.Combine(combineMode, r);
    clipNumbers = clip.Numbers();
  }
  public void SetClip(GraphicsPath path, CombineMode combineMode) => SetClip(new Region(path), combineMode);
  public void SetClip(GraphicsPath path) => SetClip(path, 0);
  public void SetClip(RectangleF rect, CombineMode combineMode) => SetClip(new Region(rect), combineMode);
  public void SetClip(RectangleF rect) => SetClip(rect, 0);
  public void SetClip(Rectangle rect, CombineMode combineMode) => SetClip((RectangleF)rect, combineMode);
  public void SetClip(Rectangle rect) => SetClip((RectangleF)rect, 0);
  public void IntersectClip(Region region) => SetClip(region, CombineMode.Intersect);
  public void IntersectClip(RectangleF rect) => SetClip(rect, CombineMode.Intersect);
  public void IntersectClip(Rectangle rect) => SetClip(rect, CombineMode.Intersect);
  public void ExcludeClip(Region region) => SetClip(region, CombineMode.Exclude);
  public void ExcludeClip(Rectangle rect) => SetClip(rect, CombineMode.Exclude);
  public void ResetClip() {
    clip = new();
    clipNumbers = Array.Empty<float>();
  }
  public bool IsVisible(float x, float y) => clip.IsVisible(new PointF(Vector2.Transform(new(x, y), m)));

  bool Smooth => SmoothingMode is SmoothingMode.AntiAlias or SmoothingMode.HighQuality;
  bool Half => PixelOffsetMode is PixelOffsetMode.Half or PixelOffsetMode.HighQuality;

  void Draw(GraphicsPath p, Brush brush, float[] pen = null, bool smooth = false) {
    ArgumentNullException.ThrowIfNull(brush);
    if (p.Ops.Count == 0) return;
    var at = m;
    // Windows' lines run through the middle of pixels, unless told otherwise.
    if (pen != null && !Half) at *= Matrix3x2.CreateTranslation(.5f, .5f);
    var flags = (Smooth || smooth ? 1 : 0) | (CompositingMode == CompositingMode.SourceCopy ? 2 : 0) | (p.FillMode == 0 ? 4 : 0);
    var ops = p.Ops.ToArray();
    var bits = image.Bits(true);
    var paint = IntPtr.Zero;
    uint colour = 0;
    if (brush is SolidBrush s) {
      colour = (uint)s.Color.ToArgb();
    } else {
      if (!Matrix3x2.Invert(brush.Own * m, out var back)) return;
      int w = image.Width, h = image.Height;
      var room = GraphicsPath.Bounds(GraphicsPath.Moved(p.Ops, at));
      var more = pen == null ? 2 : 2 + pen[0] * 2 * MathF.Sqrt(Math.Abs(m.GetDeterminant()));
      room.Inflate(more, more);
      room.Intersect(new(0, 0, w, h));
      if (room.Width <= 0 || room.Height <= 0) return;
      paint = Native.lpm_gdi_new(w, h);
      var to = Native.lpm_gdi_pixels(paint);
      var f = brush.Paint();
      for (var y = (int)room.Top; y < Math.Min(h, room.Bottom); y++)
        for (var x = (int)room.Left; x < Math.Min(w, room.Right); x++) to[y * w + x] = f(Vector2.Transform(new(x + .5f, y + .5f), back));
    }
    Native.lpm_gdi_shape(bits, clipNumbers, clipNumbers.Length, ops, ops.Length, at, flags, colour, paint,
                         pen ?? Array.Empty<float>(), pen?.Length ?? 0);
    if (paint != 0) Native.lpm_gdi_free(paint);
    GC.KeepAlive(image);
  }
  void Make(Action<GraphicsPath> shape, Pen pen, Brush brush, FillMode mode = 0) {
    using var p = new GraphicsPath(mode);
    shape(p);
    if (pen != null) Draw(p, pen.Brush, pen.Numbers());
    else Draw(p, brush);
  }

  public void Clear(Color color) {
    var p = Native.lpm_gdi_pixels(image.Bits(true));
    var c = Bitmap.Times((uint)color.ToArgb());
    if (clip.Parts.Count == 0) {
      new Span<uint>(p, image.Width * image.Height).Fill(c);
      return;
    }
    var old = Save();
    (m, CompositingMode) = (Matrix3x2.Identity, CompositingMode.SourceCopy);
    FillRectangle(new SolidBrush(color), 0, 0, image.Width, image.Height);
    Restore(old);
  }

  public void DrawPath(Pen pen, GraphicsPath path) => Draw(path, pen.Brush, pen.Numbers());
  public void FillPath(Brush brush, GraphicsPath path) => Draw(path, brush);
  public void FillRegion(Brush brush, Region region) {
    var old = Save();
    IntersectClip(region);
    m = Matrix3x2.Identity;
    FillRectangle(brush, 0, 0, image.Width, image.Height);
    Restore(old);
  }
  public void DrawLine(Pen pen, float x1, float y1, float x2, float y2) => Make(p => p.AddLine(x1, y1, x2, y2), pen, null);
  public void DrawLine(Pen pen, int x1, int y1, int x2, int y2) => DrawLine(pen, (float)x1, y1, x2, y2);
  public void DrawLine(Pen pen, PointF pt1, PointF pt2) => DrawLine(pen, pt1.X, pt1.Y, pt2.X, pt2.Y);
  public void DrawLine(Pen pen, Point pt1, Point pt2) => DrawLine(pen, (PointF)pt1, pt2);
  public void DrawLines(Pen pen, PointF[] points) => Make(p => p.AddLines(points), pen, null);
  public void DrawLines(Pen pen, Point[] points) => Make(p => p.AddLines(points), pen, null);
  public void DrawArc(Pen pen, float x, float y, float width, float height, float startAngle, float sweepAngle) =>
      Make(p => p.AddArc(x, y, width, height, startAngle, sweepAngle), pen, null);
  public void DrawArc(Pen pen, int x, int y, int width, int height, int startAngle, int sweepAngle) =>
      DrawArc(pen, (float)x, y, width, height, startAngle, sweepAngle);
  public void DrawArc(Pen pen, RectangleF r, float startAngle, float sweepAngle) => DrawArc(pen, r.X, r.Y, r.Width, r.Height, startAngle, sweepAngle);
  public void DrawArc(Pen pen, Rectangle rect, float startAngle, float sweepAngle) => DrawArc(pen, (RectangleF)rect, startAngle, sweepAngle);
  public void DrawBezier(Pen pen, float x1, float y1, float x2, float y2, float x3, float y3, float x4, float y4) =>
      Make(p => p.AddBezier(x1, y1, x2, y2, x3, y3, x4, y4), pen, null);
  public void DrawBezier(Pen pen, PointF a, PointF b, PointF c, PointF d) => Make(p => p.AddBezier(a, b, c, d), pen, null);
  public void DrawBezier(Pen pen, Point a, Point b, Point c, Point d) => Make(p => p.AddBezier(a, b, c, d), pen, null);
  public void DrawBeziers(Pen pen, PointF[] points) => Make(p => p.AddBeziers(points), pen, null);
  public void DrawCurve(Pen pen, PointF[] points) => Make(p => p.AddCurve(points), pen, null);
  public void DrawCurve(Pen pen, Point[] points) => Make(p => p.AddCurve(points), pen, null);
  public void DrawCurve(Pen pen, PointF[] points, float tension) => Make(p => p.AddCurve(points, tension), pen, null);
  public void DrawClosedCurve(Pen pen, PointF[] points) => Make(p => p.AddClosedCurve(points), pen, null);
  public void FillClosedCurve(Brush brush, PointF[] points) => Make(p => p.AddClosedCurve(points), null, brush);
  public void DrawEllipse(Pen pen, float x, float y, float width, float height) => Make(p => p.AddEllipse(x, y, width, height), pen, null);
  public void DrawEllipse(Pen pen, int x, int y, int width, int height) => DrawEllipse(pen, (float)x, y, width, height);
  public void DrawEllipse(Pen pen, RectangleF rect) => DrawEllipse(pen, rect.X, rect.Y, rect.Width, rect.Height);
  public void DrawEllipse(Pen pen, Rectangle rect) => DrawEllipse(pen, (RectangleF)rect);
  public void FillEllipse(Brush brush, float x, float y, float width, float height) => Make(p => p.AddEllipse(x, y, width, height), null, brush);
  public void FillEllipse(Brush brush, int x, int y, int width, int height) => FillEllipse(brush, (float)x, y, width, height);
  public void FillEllipse(Brush brush, RectangleF rect) => FillEllipse(brush, rect.X, rect.Y, rect.Width, rect.Height);
  public void FillEllipse(Brush brush, Rectangle rect) => FillEllipse(brush, (RectangleF)rect);
  public void DrawPie(Pen pen, float x, float y, float width, float height, float startAngle, float sweepAngle) =>
      Make(p => p.AddPie(x, y, width, height, startAngle, sweepAngle), pen, null);
  public void DrawPie(Pen pen, Rectangle r, float startAngle, float sweepAngle) => DrawPie(pen, r.X, r.Y, r.Width, r.Height, startAngle, sweepAngle);
  public void FillPie(Brush brush, float x, float y, float width, float height, float startAngle, float sweepAngle) =>
      Make(p => p.AddPie(x, y, width, height, startAngle, sweepAngle), null, brush);
  public void FillPie(Brush brush, int x, int y, int width, int height, int startAngle, int sweepAngle) =>
      FillPie(brush, (float)x, y, width, height, startAngle, sweepAngle);
  public void FillPie(Brush brush, Rectangle r, float startAngle, float sweepAngle) => FillPie(brush, r.X, r.Y, r.Width, r.Height, startAngle, sweepAngle);
  public void DrawPolygon(Pen pen, PointF[] points) => Make(p => p.AddPolygon(points), pen, null);
  public void DrawPolygon(Pen pen, Point[] points) => Make(p => p.AddPolygon(points), pen, null);
  public void FillPolygon(Brush brush, PointF[] points) => FillPolygon(brush, points, 0);
  public void FillPolygon(Brush brush, Point[] points) => FillPolygon(brush, GraphicsPath.F(points), 0);
  public void FillPolygon(Brush brush, PointF[] points, FillMode fillMode) => Make(p => p.AddPolygon(points), null, brush, fillMode);
  public void DrawRectangle(Pen pen, float x, float y, float width, float height) =>
      Make(p => p.AddRectangle(new RectangleF(x, y, width, height)), pen, null);
  public void DrawRectangle(Pen pen, int x, int y, int width, int height) => DrawRectangle(pen, (float)x, y, width, height);
  public void DrawRectangle(Pen pen, Rectangle rect) => DrawRectangle(pen, (float)rect.X, rect.Y, rect.Width, rect.Height);
  public void DrawRectangles(Pen pen, RectangleF[] rects) => Make(p => p.AddRectangles(rects), pen, null);
  public void FillRectangle(Brush brush, float x, float y, float width, float height) =>
      Make(p => p.AddRectangle(new RectangleF(x, y, width, height)), null, brush);
  public void FillRectangle(Brush brush, int x, int y, int width, int height) => FillRectangle(brush, (float)x, y, width, height);
  public void FillRectangle(Brush brush, RectangleF rect) => FillRectangle(brush, rect.X, rect.Y, rect.Width, rect.Height);
  public void FillRectangle(Brush brush, Rectangle rect) => FillRectangle(brush, (RectangleF)rect);
  public void FillRectangles(Brush brush, RectangleF[] rects) => Array.ForEach(rects, r => FillRectangle(brush, r));

  public void DrawString(string s, Font font, Brush brush, RectangleF layoutRectangle, StringFormat format) {
    using var p = new GraphicsPath(FillMode.Winding);
    Letters.Shape(s, font, layoutRectangle, format, p);
    Draw(p, brush, null, TextRenderingHint is not (TextRenderingHint.SingleBitPerPixel or TextRenderingHint.SingleBitPerPixelGridFit));
  }
  public void DrawString(string s, Font font, Brush brush, RectangleF layoutRectangle) => DrawString(s, font, brush, layoutRectangle, null);
  public void DrawString(string s, Font font, Brush brush, float x, float y, StringFormat format) =>
      DrawString(s, font, brush, new RectangleF(x, y, 0, 0), format);
  public void DrawString(string s, Font font, Brush brush, float x, float y) => DrawString(s, font, brush, x, y, null);
  public void DrawString(string s, Font font, Brush brush, PointF point) => DrawString(s, font, brush, point.X, point.Y, null);
  public void DrawString(string s, Font font, Brush brush, PointF point, StringFormat format) => DrawString(s, font, brush, point.X, point.Y, format);
  public SizeF MeasureString(string text, Font font) => Letters.Size(text, font, 0, null);
  public SizeF MeasureString(string text, Font font, int width) => Letters.Size(text, font, width, null);
  public SizeF MeasureString(string text, Font font, SizeF layoutArea) => Letters.Size(text, font, layoutArea.Width, null);
  public SizeF MeasureString(string text, Font font, SizeF layoutArea, StringFormat stringFormat) => Letters.Size(text, font, layoutArea.Width, stringFormat);
  public SizeF MeasureString(string text, Font font, int width, StringFormat format) => Letters.Size(text, font, width, format);
  public SizeF MeasureString(string text, Font font, PointF origin, StringFormat stringFormat) => Letters.Size(text, font, 0, stringFormat);

  void Picture(Image i, RectangleF to, RectangleF from, ImageAttributes how, Matrix3x2 extra) {
    ArgumentNullException.ThrowIfNull(i);
    Bitmap other = null;
    if (how is { Matrix: not null } or { Key: not null }) {
      other = new Bitmap(i.Width, i.Height);
      uint* a = Native.lpm_gdi_pixels(i.Bits()), b = Native.lpm_gdi_pixels(other.Bits(true));
      for (var k = 0; k < i.Width * i.Height; k++) {
        var c = Color.FromArgb((int)Bitmap.Plain(a[k]));
        if (how.Key is var (low, high) && c.R >= low.R && c.R <= high.R && c.G >= low.G && c.G <= high.G && c.B >= low.B && c.B <= high.B) continue;
        b[k] = Bitmap.Times((uint)(how.Matrix?.Apply(c) ?? c).ToArgb());
      }
    }
    var quality = InterpolationMode switch {
      InterpolationMode.NearestNeighbor => 1, InterpolationMode.High or InterpolationMode.HighQualityBicubic or InterpolationMode.HighQualityBilinear => 3,
      InterpolationMode.Bicubic => 4, _ => 2 };
    var flags = (Smooth ? 1 : 0) | (CompositingMode == CompositingMode.SourceCopy ? 2 : 0);
    var own = other ?? (i == image ? new Bitmap(i) : i);
    Native.lpm_gdi_image(image.Bits(true), clipNumbers, clipNumbers.Length, own.Bits(), from, to, extra * m, flags, quality, 1);
    GC.KeepAlive(own);
    if (own != i) own.Dispose();
  }
  static RectangleF Whole(Image i) => new(0, 0, i.Width, i.Height);
  public void DrawImage(Image image, RectangleF destRect, RectangleF srcRect, GraphicsUnit srcUnit) =>
      Picture(image, destRect, srcRect, null, Matrix3x2.Identity);
  public void DrawImage(Image image, Rectangle destRect, Rectangle srcRect, GraphicsUnit srcUnit) =>
      DrawImage(image, (RectangleF)destRect, srcRect, srcUnit);
  public void DrawImage(Image image, float x, float y, float width, float height) =>
      Picture(image, new(x, y, width, height), Whole(image), null, Matrix3x2.Identity);
  public void DrawImage(Image image, int x, int y, int width, int height) => DrawImage(image, (float)x, y, width, height);
  public void DrawImage(Image image, float x, float y) => DrawImage(image, x, y, image.Width, image.Height);
  public void DrawImage(Image image, int x, int y) => DrawImage(image, (float)x, y);
  public void DrawImage(Image image, PointF point) => DrawImage(image, point.X, point.Y);
  public void DrawImage(Image image, Point point) => DrawImage(image, (float)point.X, point.Y);
  public void DrawImage(Image image, RectangleF rect) => DrawImage(image, rect.X, rect.Y, rect.Width, rect.Height);
  public void DrawImage(Image image, Rectangle rect) => DrawImage(image, (RectangleF)rect);
  public void DrawImage(Image image, float x, float y, RectangleF srcRect, GraphicsUnit srcUnit) =>
      DrawImage(image, new RectangleF(x, y, srcRect.Width, srcRect.Height), srcRect, srcUnit);
  public void DrawImage(Image image, int x, int y, Rectangle srcRect, GraphicsUnit srcUnit) =>
      DrawImage(image, (float)x, y, (RectangleF)srcRect, srcUnit);
  public void DrawImage(Image image, Rectangle destRect, float srcX, float srcY, float srcWidth, float srcHeight, GraphicsUnit srcUnit,
                        ImageAttributes imageAttrs) =>
      Picture(image, destRect, new(srcX, srcY, srcWidth, srcHeight), imageAttrs, Matrix3x2.Identity);
  public void DrawImage(Image image, Rectangle destRect, int srcX, int srcY, int srcWidth, int srcHeight, GraphicsUnit srcUnit,
                        ImageAttributes imageAttr) =>
      DrawImage(image, destRect, (float)srcX, srcY, srcWidth, srcHeight, srcUnit, imageAttr);
  public void DrawImage(Image image, Rectangle destRect, int srcX, int srcY, int srcWidth, int srcHeight, GraphicsUnit srcUnit) =>
      DrawImage(image, destRect, (float)srcX, srcY, srcWidth, srcHeight, srcUnit, null);
  // Onto a parallelogram: where the top left, top right and bottom left go.
  public void DrawImage(Image image, PointF[] p) {
    var from = Whole(image);
    Picture(image, from, from, null, new((p[1].X - p[0].X) / from.Width, (p[1].Y - p[0].Y) / from.Width,
                                         (p[2].X - p[0].X) / from.Height, (p[2].Y - p[0].Y) / from.Height, p[0].X, p[0].Y));
  }
  public void DrawImageUnscaled(Image image, int x, int y) => DrawImage(image, x, y);
  public void DrawImageUnscaled(Image image, Point point) => DrawImage(image, point);

  public void Flush() {
  }
  public void Dispose() {
  }
}

}  // namespace System.Drawing
