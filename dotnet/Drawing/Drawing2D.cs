// Shapes, transforms and brushes. A shape is the list of numbers host/gdi.c
// describes. Brushes other than one colour paint a bitmap as large as the
// picture, which the shape then cuts out.
using System.Collections.Generic;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Numerics;

namespace System.Drawing.Drawing2D {

public enum SmoothingMode { Invalid = -1, Default, HighSpeed, HighQuality, None, AntiAlias }
public enum PixelOffsetMode { Invalid = -1, Default, HighSpeed, HighQuality, None, Half }
public enum CompositingQuality { Invalid = -1, Default, HighSpeed, HighQuality, GammaCorrected, AssumeLinear }
public enum CompositingMode { SourceOver, SourceCopy }
public enum InterpolationMode {
  Invalid = -1, Default, Low, High, Bilinear, Bicubic, NearestNeighbor, HighQualityBilinear, HighQualityBicubic
}
public enum LineCap {
  Flat, Square, Round, Triangle, NoAnchor = 16, SquareAnchor, RoundAnchor, DiamondAnchor, ArrowAnchor, AnchorMask = 240,
  Custom = 255
}
public enum LineJoin { Miter, Bevel, Round, MiterClipped }
public enum DashStyle { Solid, Dash, Dot, DashDot, DashDotDot, Custom }
public enum DashCap { Flat = 0, Round = 2, Triangle = 3 }
public enum PenAlignment { Center, Inset, Outset, Left, Right }
public enum FillMode { Alternate, Winding }
public enum CombineMode { Replace, Intersect, Union, Xor, Exclude, Complement }
public enum MatrixOrder { Prepend, Append }
public enum WrapMode { Tile, TileFlipX, TileFlipY, TileFlipXY, Clamp }
public enum LinearGradientMode { Horizontal, Vertical, ForwardDiagonal, BackwardDiagonal }

public sealed class GraphicsState {
  internal Matrix3x2 M;
  internal Region Clip;
  internal SmoothingMode Smoothing;
  internal PixelOffsetMode Offset;
  internal CompositingMode Compositing;
  internal InterpolationMode Interpolation;
}

public sealed class Matrix : IDisposable {
  internal Matrix3x2 M = Matrix3x2.Identity;
  public Matrix() {
  }
  internal Matrix(Matrix3x2 m) => M = m;
  public Matrix(float m11, float m12, float m21, float m22, float dx, float dy) => M = new(m11, m12, m21, m22, dx, dy);
  public float[] Elements => new[] { M.M11, M.M12, M.M21, M.M22, M.M31, M.M32 };
  public float OffsetX => M.M31;
  public float OffsetY => M.M32;
  public bool IsIdentity => M.IsIdentity;
  public bool IsInvertible => M.GetDeterminant() != 0;
  internal static Matrix3x2 Join(Matrix3x2 m, Matrix3x2 with, MatrixOrder order) => order == 0 ? with * m : m * with;
  internal static Matrix3x2 Turn(float degrees) => Matrix3x2.CreateRotation(degrees * MathF.PI / 180);
  public void Reset() => M = Matrix3x2.Identity;
  public void Multiply(Matrix matrix, MatrixOrder order = 0) => M = Join(M, matrix.M, order);
  public void Multiply(Matrix matrix) => Multiply(matrix, 0);
  public void Translate(float x, float y) => Translate(x, y, 0);
  public void Translate(float x, float y, MatrixOrder order) => M = Join(M, Matrix3x2.CreateTranslation(x, y), order);
  public void Scale(float x, float y) => Scale(x, y, 0);
  public void Scale(float x, float y, MatrixOrder order) => M = Join(M, Matrix3x2.CreateScale(x, y), order);
  public void Rotate(float angle) => Rotate(angle, 0);
  public void Rotate(float angle, MatrixOrder order) => M = Join(M, Turn(angle), order);
  public void RotateAt(float angle, PointF p) => RotateAt(angle, p, 0);
  public void RotateAt(float angle, PointF p, MatrixOrder order) =>
      M = Join(M, Matrix3x2.CreateRotation(angle * MathF.PI / 180, new(p.X, p.Y)), order);
  public void Shear(float x, float y) => M = Join(M, new(1, y, x, 1, 0, 0), 0);
  public void Invert() {
    if (!Matrix3x2.Invert(M, out M)) throw new ArgumentException("Parameter is not valid.");
  }
  public void TransformPoints(PointF[] pts) {
    for (var i = 0; i < pts.Length; i++) pts[i] = new(Vector2.Transform(pts[i].ToVector2(), M));
  }
  public void TransformPoints(Point[] pts) {
    for (var i = 0; i < pts.Length; i++) pts[i] = Point.Round(new PointF(Vector2.Transform(new(pts[i].X, pts[i].Y), M)));
  }
  public Matrix Clone() => new(M);
  public void Dispose() {
  }
}

public sealed class GraphicsPath : IDisposable, ICloneable {
  internal readonly List<float> Ops = new();
  bool open;     // the next line goes on from the last point
  Vector2 last;
  int points;
  public GraphicsPath() {
  }
  public GraphicsPath(FillMode fillMode) => FillMode = fillMode;
  public FillMode FillMode { get; set; }
  public int PointCount => points;

  internal void To(float x, float y) {
    if (open && last == new Vector2(x, y)) return;
    Ops.AddRange(new[] { open ? 1 : 0, x, y });
    (open, last) = (true, new(x, y));
    points++;
  }
  void Curve(float a, float b, float c, float d, float x, float y) {
    Ops.AddRange(new[] { 2, a, b, c, d, x, y });
    last = new(x, y);
    points += 3;
  }
  public void StartFigure() => open = false;
  public void CloseFigure() {
    if (open) Ops.Add(3);
    open = false;
  }
  public void CloseAllFigures() {
    var old = Ops.ToArray();
    Ops.Clear();
    var closed = true;
    for (var i = 0; i < old.Length;) {
      if (old[i] == 0 && !closed) Ops.Add(3);
      closed = old[i] == 3;
      var n = Length(old[i]);
      Ops.AddRange(old[i..(i + n)]);
      i += n;
    }
    if (!closed) Ops.Add(3);
    open = false;
  }
  public void Reset() {
    Ops.Clear();
    (open, points, FillMode) = (false, 0, 0);
  }
  internal static int Length(float op) => op switch { 2 => 7, 3 => 1, _ => 3 };

  public void AddLine(float x1, float y1, float x2, float y2) {
    To(x1, y1);
    To(x2, y2);
  }
  public void AddLine(int x1, int y1, int x2, int y2) => AddLine((float)x1, y1, x2, y2);
  public void AddLine(PointF pt1, PointF pt2) => AddLine(pt1.X, pt1.Y, pt2.X, pt2.Y);
  public void AddLine(Point pt1, Point pt2) => AddLine((float)pt1.X, pt1.Y, pt2.X, pt2.Y);
  public void AddLines(PointF[] p) {
    foreach (var q in p) To(q.X, q.Y);
  }
  public void AddLines(Point[] points) => AddLines(F(points));
  internal static PointF[] F(Point[] p) => Array.ConvertAll(p, q => (PointF)q);

  public void AddBezier(float x1, float y1, float x2, float y2, float x3, float y3, float x4, float y4) {
    To(x1, y1);
    Curve(x2, y2, x3, y3, x4, y4);
  }
  public void AddBezier(int x1, int y1, int x2, int y2, int x3, int y3, int x4, int y4) =>
      AddBezier((float)x1, y1, x2, y2, x3, y3, x4, y4);
  public void AddBezier(PointF a, PointF b, PointF c, PointF d) => AddBezier(a.X, a.Y, b.X, b.Y, c.X, c.Y, d.X, d.Y);
  public void AddBezier(Point a, Point b, Point c, Point d) => AddBezier((PointF)a, b, c, d);
  public void AddBeziers(params PointF[] p) {
    To(p[0].X, p[0].Y);
    for (var i = 1; i + 2 < p.Length; i += 3) Curve(p[i].X, p[i].Y, p[i + 1].X, p[i + 1].Y, p[i + 2].X, p[i + 2].Y);
  }
  public void AddBeziers(params Point[] points) => AddBeziers(F(points));

  // Through all points, `tension` as in Windows.
  public void AddCurve(PointF[] p, float tension) => Spline(p, tension, false);
  public void AddCurve(PointF[] points) => AddCurve(points, .5f);
  public void AddCurve(Point[] points) => AddCurve(F(points), .5f);
  public void AddCurve(Point[] points, float tension) => AddCurve(F(points), tension);
  public void AddClosedCurve(PointF[] p, float tension) {
    StartFigure();
    Spline(p, tension, true);
    CloseFigure();
  }
  public void AddClosedCurve(PointF[] points) => AddClosedCurve(points, .5f);
  public void AddClosedCurve(Point[] points) => AddClosedCurve(F(points), .5f);
  void Spline(PointF[] p, float tension, bool closed) {
    var n = p.Length;
    Vector2 P(int i) => p[closed ? (i + n) % n : Math.Clamp(i, 0, n - 1)].ToVector2();
    To(p[0].X, p[0].Y);
    for (var i = 0; i < (closed ? n : n - 1); i++) {
      var a = P(i) + (P(i + 1) - P(i - 1)) * tension / 3;
      var b = P(i + 1) - (P(i + 2) - P(i)) * tension / 3;
      Curve(a.X, a.Y, b.X, b.Y, P(i + 1).X, P(i + 1).Y);
    }
  }

  public void AddArc(float x, float y, float width, float height, float startAngle, float sweepAngle) {
    float rx = width / 2, ry = height / 2, cx = x + rx, cy = y + ry;
    sweepAngle = Math.Clamp(sweepAngle, -360, 360);
    // The angle on the circle the ellipse is a squeezed one of.
    double On(double degrees) {
      var r = degrees * Math.PI / 180;
      var t = Math.Atan2(Math.Sin(r) * Math.Abs(rx), Math.Cos(r) * Math.Abs(ry));
      return t + Math.Round((r - t) / (2 * Math.PI)) * 2 * Math.PI;
    }
    double from = On(startAngle), sweep = On(startAngle + sweepAngle) - from;
    var n = Math.Max(1, (int)Math.Ceiling(Math.Abs(sweep) / (Math.PI / 2) - 1e-6));
    var step = sweep / n;
    var k = 4 / 3d * Math.Tan(step / 4);
    To((float)(cx + rx * Math.Cos(from)), (float)(cy + ry * Math.Sin(from)));
    for (var i = 0; i < n; i++, from += step) {
      double c = Math.Cos(from), s = Math.Sin(from), c2 = Math.Cos(from + step), s2 = Math.Sin(from + step);
      Curve((float)(cx + rx * (c - k * s)), (float)(cy + ry * (s + k * c)), (float)(cx + rx * (c2 + k * s2)),
            (float)(cy + ry * (s2 - k * c2)), (float)(cx + rx * c2), (float)(cy + ry * s2));
    }
  }
  public void AddArc(int x, int y, int width, int height, float startAngle, float sweepAngle) =>
      AddArc((float)x, y, width, height, startAngle, sweepAngle);
  public void AddArc(RectangleF r, float startAngle, float sweepAngle) => AddArc(r.X, r.Y, r.Width, r.Height, startAngle, sweepAngle);
  public void AddArc(Rectangle rect, float startAngle, float sweepAngle) => AddArc((RectangleF)rect, startAngle, sweepAngle);
  public void AddPie(float x, float y, float width, float height, float startAngle, float sweepAngle) {
    StartFigure();
    To(x + width / 2, y + height / 2);
    AddArc(x, y, width, height, startAngle, sweepAngle);
    CloseFigure();
  }
  public void AddPie(int x, int y, int width, int height, float startAngle, float sweepAngle) =>
      AddPie((float)x, y, width, height, startAngle, sweepAngle);
  public void AddPie(Rectangle r, float startAngle, float sweepAngle) => AddPie((float)r.X, r.Y, r.Width, r.Height, startAngle, sweepAngle);
  public void AddEllipse(float x, float y, float width, float height) {
    StartFigure();
    AddArc(x, y, width, height, 0, 360);
    CloseFigure();
  }
  public void AddEllipse(int x, int y, int width, int height) => AddEllipse((float)x, y, width, height);
  public void AddEllipse(RectangleF rect) => AddEllipse(rect.X, rect.Y, rect.Width, rect.Height);
  public void AddEllipse(Rectangle rect) => AddEllipse((RectangleF)rect);
  public void AddRectangle(RectangleF r) =>
      AddPolygon(new PointF[] { new(r.X, r.Y), new(r.Right, r.Y), new(r.Right, r.Bottom), new(r.X, r.Bottom) });
  public void AddRectangle(Rectangle rect) => AddRectangle((RectangleF)rect);
  public void AddRectangles(RectangleF[] rects) => Array.ForEach(rects, AddRectangle);
  public void AddRectangles(Rectangle[] rects) => Array.ForEach(rects, AddRectangle);
  public void AddPolygon(PointF[] points) {
    StartFigure();
    AddLines(points);
    CloseFigure();
  }
  public void AddPolygon(Point[] points) => AddPolygon(F(points));
  public void AddPath(GraphicsPath addingPath, bool connect) {
    var from = Ops.Count;
    Ops.AddRange(addingPath.Ops);
    if (connect && open && from < Ops.Count) Ops[from] = 1;
    (open, last) = (addingPath.open, addingPath.last);
    points += addingPath.points;
  }
  public void AddString(string s, FontFamily family, int style, float emSize, RectangleF layoutRect, StringFormat format) {
    using var f = new Font(family, emSize, (FontStyle)style, GraphicsUnit.Pixel);
    Letters.Shape(s, f, layoutRect, format, this);
    open = false;
  }
  public void AddString(string s, FontFamily family, int style, float emSize, PointF origin, StringFormat format) =>
      AddString(s, family, style, emSize, new RectangleF(origin, default), format);
  public void AddString(string s, FontFamily family, int style, float emSize, Point origin, StringFormat format) =>
      AddString(s, family, style, emSize, (PointF)origin, format);
  public void AddString(string s, FontFamily family, int style, float emSize, Rectangle layoutRect, StringFormat format) =>
      AddString(s, family, style, emSize, (RectangleF)layoutRect, format);

  internal static float[] Moved(List<float> ops, Matrix3x2 m) {
    var r = ops.ToArray();
    for (var i = 0; i < r.Length; i += Length(r[i]))
      for (var j = i + 1; j < i + Length(r[i]); j += 2) (r[j], r[j + 1]) = Vector2.Transform(new(r[j], r[j + 1]), m) is var v ? (v.X, v.Y) : default;
    return r;
  }
  public void Transform(Matrix matrix) {
    var r = Moved(Ops, matrix.M);
    Ops.Clear();
    Ops.AddRange(r);
    last = Vector2.Transform(last, matrix.M);
  }
  // As straight lines, a list for each figure.
  internal static List<List<Vector2>> Lines(float[] ops) {
    var all = new List<List<Vector2>>();
    List<Vector2> f = null;
    for (var i = 0; i < ops.Length; i += Length(ops[i])) {
      Vector2 P(int j) => new(ops[i + 1 + 2 * j], ops[i + 2 + 2 * j]);
      if (ops[i] == 3) continue;
      if (ops[i] == 0) all.Add(f = new());
      if (ops[i] == 2) {
        Vector2 a = f[^1], b = P(0), c = P(1), d = P(2);
        for (var k = 1; k <= 16; k++) {
          float t = k / 16f, u = 1 - t;
          f.Add(a * (u * u * u) + b * (3 * u * u * t) + c * (3 * u * t * t) + d * (t * t * t));
        }
      } else {
        f.Add(P(0));
      }
    }
    return all;
  }
  internal static RectangleF Bounds(float[] ops) {
    var p = Lines(ops).SelectMany(f => f).ToArray();
    if (p.Length == 0) return default;
    var a = p.Aggregate(Vector2.Min);
    var b = p.Aggregate(Vector2.Max);
    return new(a.X, a.Y, b.X - a.X, b.Y - a.Y);
  }
  public void Flatten() {
    var closed = Ops.Contains(3);
    var lines = Lines(Ops.ToArray());
    Reset();
    foreach (var f in lines) {
      StartFigure();
      foreach (var p in f) To(p.X, p.Y);
      if (closed) CloseFigure();
    }
  }
  public RectangleF GetBounds() => Bounds(Ops.ToArray());
  public RectangleF GetBounds(Matrix matrix) => Bounds(Moved(Ops, matrix.M));
  public PointF GetLastPoint() => new(last);
  public PointF[] PathPoints {
    get {
      var r = new List<PointF>();
      for (var i = 0; i < Ops.Count; i += Length(Ops[i]))
        for (var j = i + 1; j < i + Length(Ops[i]); j += 2) r.Add(new(Ops[j], Ops[j + 1]));
      return r.ToArray();
    }
  }
  internal static bool Inside(float[] ops, FillMode mode, Vector2 p) {
    var n = 0;
    foreach (var f in Lines(ops))
      for (var i = 0; i < f.Count; i++) {
        Vector2 a = f[i], b = f[(i + 1) % f.Count];
        if (a.Y <= p.Y == b.Y <= p.Y) continue;
        if (a.X + (p.Y - a.Y) / (b.Y - a.Y) * (b.X - a.X) > p.X) n += mode == 0 ? 1 : a.Y < b.Y ? 1 : -1;
      }
    return mode == 0 ? (n & 1) != 0 : n != 0;
  }
  public bool IsVisible(float x, float y) => Inside(Ops.ToArray(), FillMode, new(x, y));
  public bool IsVisible(PointF point) => IsVisible(point.X, point.Y);
  public bool IsVisible(Point point) => IsVisible(point.X, (float)point.Y);
  public object Clone() {
    var p = new GraphicsPath(FillMode);
    p.AddPath(this, false);
    return p;
  }
  public void Dispose() {
  }
}

public sealed class Blend {
  public Blend() : this(1) {
  }
  public Blend(int count) => (Factors, Positions) = (new float[count], new float[count]);
  public float[] Factors { get; set; }
  public float[] Positions { get; set; }
}
public sealed class ColorBlend {
  public ColorBlend() : this(1) {
  }
  public ColorBlend(int count) => (Colors, Positions) = (new Color[count], new float[count]);
  public Color[] Colors { get; set; }
  public float[] Positions { get; set; }
}

public sealed class LinearGradientBrush : Brush {
  readonly Vector2 from, to;
  public LinearGradientBrush(PointF point1, PointF point2, Color color1, Color color2) =>
      (from, to, LinearColors) = (point1.ToVector2(), point2.ToVector2(), new[] { color1, color2 });
  public LinearGradientBrush(Point point1, Point point2, Color color1, Color color2)
      : this((PointF)point1, point2, color1, color2) {
  }
  public LinearGradientBrush(RectangleF rect, Color color1, Color color2, float angle) {
    var d = Vector2.TransformNormal(Vector2.UnitX, Matrix.Turn(angle));
    var c = new Vector2(rect.X + rect.Width / 2, rect.Y + rect.Height / 2);
    d *= (Math.Abs(d.X) * rect.Width + Math.Abs(d.Y) * rect.Height) / 2;
    (from, to, LinearColors) = (c - d, c + d, new[] { color1, color2 });
  }
  public LinearGradientBrush(RectangleF rect, Color color1, Color color2, float angle, bool isAngleScaleable)
      : this(rect, color1, color2, angle) {
  }
  public LinearGradientBrush(Rectangle rect, Color color1, Color color2, float angle) : this((RectangleF)rect, color1, color2, angle) {
  }
  public LinearGradientBrush(RectangleF rect, Color color1, Color color2, LinearGradientMode mode)
      : this(rect, color1, color2, mode switch {
          LinearGradientMode.Horizontal => 0, LinearGradientMode.Vertical => 90, LinearGradientMode.ForwardDiagonal => 45, _ => 135 }) {
  }
  public LinearGradientBrush(Rectangle rect, Color color1, Color color2, LinearGradientMode mode)
      : this((RectangleF)rect, color1, color2, mode) {
  }
  public Color[] LinearColors { get; set; }
  public Blend Blend { get; set; }
  public ColorBlend InterpolationColors { get; set; }
  public bool GammaCorrection { get; set; }
  public WrapMode WrapMode { get; set; }
  public Matrix Transform { get; set; } = new();
  public void SetSigmaBellShape(float focus) => SetBlendTriangularShape(focus);
  public void SetBlendTriangularShape(float focus) =>
      Blend = new() { Factors = new[] { 0f, 1, 0 }, Positions = new[] { 0, focus, 1 } };
  internal override Matrix3x2 Own => Transform.M;
  internal override Func<Vector2, uint> Paint() {
    var d = to - from;
    var ramp = Ramp(LinearColors[0], LinearColors[^1], Blend, InterpolationColors);
    return p => {
      var t = Vector2.Dot(p - from, d) / d.LengthSquared();
      var k = (int)MathF.Floor(t);
      t -= k;
      if ((WrapMode is WrapMode.TileFlipX or WrapMode.TileFlipXY) && (k & 1) != 0) t = 1 - t;
      return ramp[(int)(t * 255 + .5f)];
    };
  }
}

public sealed class PathGradientBrush : Brush {
  readonly List<Vector2> edge = new();
  public PathGradientBrush(GraphicsPath path) => Init(GraphicsPath.Lines(path.Ops.ToArray()).SelectMany(f => f));
  public PathGradientBrush(PointF[] points) => Init(points.Select(p => p.ToVector2()));
  public PathGradientBrush(PointF[] points, WrapMode wrapMode) : this(points) => WrapMode = wrapMode;
  public PathGradientBrush(Point[] points) : this(GraphicsPath.F(points)) {
  }
  void Init(IEnumerable<Vector2> p) {
    foreach (var q in p)
      if (edge.Count == 0 || edge[^1] != q) edge.Add(q);
    if (edge.Count > 1 && edge[0] == edge[^1]) edge.RemoveAt(edge.Count - 1);
    var c = edge.Aggregate(Vector2.Zero, (a, b) => a + b) / Math.Max(1, edge.Count);
    CenterPoint = new(c);
  }
  public PointF CenterPoint { get; set; }
  public Color CenterColor { get; set; } = Color.Black;
  public Color[] SurroundColors { get; set; } = { Color.White };
  public PointF FocusScales { get; set; }
  public Blend Blend { get; set; }
  public ColorBlend InterpolationColors { get; set; }
  public WrapMode WrapMode { get; set; } = WrapMode.Clamp;
  public Matrix Transform { get; set; } = new();
  public RectangleF Rectangle {
    get {
      var a = edge.Aggregate(Vector2.Min);
      var b = edge.Aggregate(Vector2.Max);
      return new(a.X, a.Y, b.X - a.X, b.Y - a.Y);
    }
  }
  internal override Matrix3x2 Own => Transform.M;
  internal override Func<Vector2, uint> Paint() {
    var c = CenterPoint.ToVector2();
    // From the edge (0) to the middle (1), one for each corner's colour.
    var ramps = SurroundColors.Select(s => Ramp(s, CenterColor, Blend, InterpolationColors)).ToArray();
    var focus = Math.Clamp(FocusScales.X, 0, .999f);
    static float Cross(Vector2 a, Vector2 b) => a.X * b.Y - a.Y * b.X;
    return p => {
      var d = p - c;
      if (d.LengthSquared() < 1e-9f) return ramps[0][255];
      for (var i = 0; i < edge.Count; i++) {
        Vector2 a = edge[i] - c, b = edge[(i + 1) % edge.Count] - c, e = b - a;
        // c + d * s is on this side
        var det = Cross(d, e);
        if (det == 0) continue;
        float s = Cross(a, e) / det, u = Cross(a, d) / det;
        if (s <= 0 || u < 0 || u > 1) continue;
        var t = 1 / s;
        if (t > 1) return 0;
        var at = (int)(Math.Clamp((1 - t) / (1 - focus), 0, 1) * 255 + .5f);
        return ramps[Math.Min(u < .5f ? i : (i + 1) % edge.Count, ramps.Length - 1)][at];
      }
      return 0;
    };
  }
}

public enum HatchStyle { Horizontal, Vertical, ForwardDiagonal, BackwardDiagonal, Cross, DiagonalCross, Percent50 = 12 }
public sealed class HatchBrush : Brush {
  public HatchBrush(HatchStyle hatchstyle, Color foreColor) : this(hatchstyle, foreColor, Color.Black) {
  }
  public HatchBrush(HatchStyle hatchstyle, Color foreColor, Color backColor) =>
      (HatchStyle, ForegroundColor, BackgroundColor) = (hatchstyle, foreColor, backColor);
  public HatchStyle HatchStyle { get; }
  public Color ForegroundColor { get; }
  public Color BackgroundColor { get; }
  internal override Func<Vector2, uint> Paint() {
    uint f = Bitmap.Times((uint)ForegroundColor.ToArgb()), b = Bitmap.Times((uint)BackgroundColor.ToArgb());
    return p => {
      int x = (int)MathF.Floor(p.X) & 7, y = (int)MathF.Floor(p.Y) & 7;
      return HatchStyle switch {
        HatchStyle.Horizontal => y == 0, HatchStyle.Vertical => x == 0, HatchStyle.ForwardDiagonal => x == y,
        HatchStyle.BackwardDiagonal => x + y == 7, HatchStyle.Cross => x == 0 || y == 0,
        HatchStyle.DiagonalCross => x == y || x + y == 7, _ => (x + y & 1) == 0 } ? f : b;
    };
  }
}

}  // namespace System.Drawing.Drawing2D

namespace System.Drawing {

public abstract class Brush : IDisposable, ICloneable {
  // The colour (times alpha) at a point, before the transform.
  internal virtual Func<Vector2, uint> Paint() => null;
  internal virtual Matrix3x2 Own => Matrix3x2.Identity;
  public virtual object Clone() => MemberwiseClone();
  public void Dispose() {
  }

  private protected static uint[] Ramp(Color a, Color b, Blend blend, ColorBlend colors) {
    static Color Mix(Color a, Color b, float t) {
      int M(int x, int y) => (int)(x + (y - x) * t + .5f);
      return Color.FromArgb(M(a.A, b.A), M(a.R, b.R), M(a.G, b.G), M(a.B, b.B));
    }
    static (int i, float t) Find(float[] at, float x) {
      var i = 1;
      while (i < at.Length - 1 && at[i] < x) i++;
      if (at.Length < 2) return (0, 0);
      var w = at[i] - at[i - 1];
      return (i - 1, w <= 0 ? 1 : Math.Clamp((x - at[i - 1]) / w, 0, 1));
    }
    var r = new uint[256];
    for (var k = 0; k < 256; k++) {
      var x = k / 255f;
      Color c;
      if (colors is { Colors.Length: > 1 }) {
        var (i, t) = Find(colors.Positions, x);
        c = Mix(colors.Colors[i], colors.Colors[i + 1], t);
      } else {
        if (blend is { Factors.Length: > 1 }) {
          var (i, t) = Find(blend.Positions, x);
          x = blend.Factors[i] + (blend.Factors[i + 1] - blend.Factors[i]) * t;
        }
        c = Mix(a, b, Math.Clamp(x, 0, 1));
      }
      r[k] = Bitmap.Times((uint)c.ToArgb());
    }
    return r;
  }
}

public sealed class SolidBrush : Brush {
  public SolidBrush(Color color) => Color = color;
  public Color Color { get; set; }
}

public sealed unsafe class TextureBrush : Brush {
  readonly Image image;
  public TextureBrush(Image bitmap) : this(bitmap, WrapMode.Tile) {
  }
  public TextureBrush(Image image, WrapMode wrapMode) => (this.image, WrapMode) = ((Image)image.Clone(), wrapMode);
  public WrapMode WrapMode { get; set; }
  public Matrix Transform { get; set; } = new();
  public void TranslateTransform(float dx, float dy) => Transform.Translate(dx, dy);
  public void ScaleTransform(float sx, float sy) => Transform.Scale(sx, sy);
  public void RotateTransform(float angle) => Transform.Rotate(angle);
  internal override Matrix3x2 Own => Transform.M;
  internal override Func<Vector2, uint> Paint() {
    var p = Native.lpm_gdi_pixels(image.Bits());
    int w = image.Width, h = image.Height;
    static int In(float v, int n, bool flip) {
      var i = (int)MathF.Floor(v);
      int k = (int)MathF.Floor((float)i / n), r = i - k * n;
      return flip && (k & 1) != 0 ? n - 1 - r : r;
    }
    return q => {
      if (WrapMode == WrapMode.Clamp && (q.X < 0 || q.Y < 0 || q.X >= w || q.Y >= h)) return 0;
      return p[In(q.Y, h, WrapMode is WrapMode.TileFlipY or WrapMode.TileFlipXY) * w +
               In(q.X, w, WrapMode is WrapMode.TileFlipX or WrapMode.TileFlipXY)];
    };
  }
}

public sealed class Pen : IDisposable, ICloneable {
  public Pen(Color color) : this(new SolidBrush(color), 1) {
  }
  public Pen(Color color, float width) : this(new SolidBrush(color), width) {
  }
  public Pen(Brush brush) : this(brush, 1) {
  }
  public Pen(Brush brush, float width) => (Brush, Width) = (brush, width);
  public Brush Brush { get; set; }
  public Color Color {
    get => Brush is SolidBrush b ? b.Color : Color.Empty;
    set => Brush = new SolidBrush(value);
  }
  public float Width { get; set; }
  public LineCap StartCap { get; set; }
  public LineCap EndCap { get; set; }
  public LineJoin LineJoin { get; set; }
  public float MiterLimit { get; set; } = 10;
  public PenAlignment Alignment { get; set; }
  public DashStyle DashStyle { get; set; }
  public DashCap DashCap { get; set; }
  public float DashOffset { get; set; }
  float[] pattern;
  public float[] DashPattern {
    get => pattern;
    set => (pattern, DashStyle) = (value, DashStyle.Custom);
  }
  public void SetLineCap(LineCap startCap, LineCap endCap, DashCap dashCap) => (StartCap, EndCap, DashCap) = (startCap, endCap, dashCap);
  internal float[] Numbers() {
    var w = Math.Max(Width, 1);
    var dash = DashStyle switch {
      DashStyle.Dash => new[] { 3f, 1 }, DashStyle.Dot => new[] { 1f, 1 }, DashStyle.DashDot => new[] { 3f, 1, 1, 1 },
      DashStyle.DashDotDot => new[] { 3f, 1, 1, 1, 1, 1 }, DashStyle.Custom => pattern ?? Array.Empty<float>(), _ => Array.Empty<float>(),
    };
    // Core Graphics: 0 butt, 1 round, 2 square; 0 miter, 1 round, 2 bevel.
    static float Cap(LineCap c) => c switch { LineCap.Round or LineCap.RoundAnchor or LineCap.Triangle => 1, LineCap.Square => 2, _ => 0 };
    var cap = Math.Max(Cap(StartCap), Cap(EndCap));
    if (dash.Length > 0) cap = DashCap == DashCap.Flat ? 0 : 1;
    var join = LineJoin switch { LineJoin.Round => 1, LineJoin.Bevel => 2, _ => 0 };
    return new[] { w, cap, cap, join, MiterLimit, DashOffset * w }.Concat(dash.Select(d => d * w)).ToArray();
  }
  public object Clone() => MemberwiseClone();
  public void Dispose() {
  }
}

public sealed class Region : IDisposable {
  // Areas put together one after the other: mode, fill mode, shape.
  internal readonly List<(CombineMode mode, FillMode fill, float[] ops)> Parts = new();
  static readonly float[] kAll = All();
  static float[] All() {
    using var p = new GraphicsPath();
    p.AddRectangle(new RectangleF(-1e5f, -1e5f, 2e5f, 2e5f));
    return p.Ops.ToArray();
  }
  public Region() {
  }
  public Region(RectangleF rect) => Combine(0, rect);
  public Region(Rectangle rect) : this((RectangleF)rect) {
  }
  public Region(GraphicsPath path) => Combine(0, path);
  internal void Combine(CombineMode mode, GraphicsPath p) => Add(mode, p.FillMode, p.Ops.ToArray());
  void Combine(CombineMode mode, RectangleF r) {
    using var p = new GraphicsPath();
    p.AddRectangle(r);
    Combine(mode, p);
  }
  void Add(CombineMode mode, FillMode fill, float[] ops) {
    if (mode == CombineMode.Replace) Parts.Clear();
    Parts.Add((mode, fill, ops));
  }
  // Another region counts as a whole; one made of several parts can only be
  // intersected or put in place of this one.
  internal void Combine(CombineMode mode, Region r) {
    if (mode == CombineMode.Replace) Parts.Clear();
    if (r.Parts.Count == 0) {
      if (mode is CombineMode.Union) MakeInfinite();
      else if (mode is CombineMode.Exclude) MakeEmpty();
    } else if (r.Parts.Count == 1 || Parts.Count == 0) {
      foreach (var p in r.Parts) Add(r.Parts.Count == 1 ? mode : p.mode, p.fill, p.ops);
    } else {
      foreach (var p in r.Parts) Add(p.mode == 0 ? mode : p.mode, p.fill, p.ops);
    }
  }
  public void MakeInfinite() => Parts.Clear();
  public void MakeEmpty() {
    Parts.Clear();
    Parts.Add((CombineMode.Exclude, 0, kAll));
  }
  public void Intersect(RectangleF rect) => Combine(CombineMode.Intersect, rect);
  public void Intersect(Rectangle rect) => Combine(CombineMode.Intersect, (RectangleF)rect);
  public void Intersect(GraphicsPath path) => Combine(CombineMode.Intersect, path);
  public void Intersect(Region region) => Combine(CombineMode.Intersect, region);
  public void Union(RectangleF rect) => Combine(CombineMode.Union, rect);
  public void Union(Rectangle rect) => Combine(CombineMode.Union, (RectangleF)rect);
  public void Union(GraphicsPath path) => Combine(CombineMode.Union, path);
  public void Union(Region region) => Combine(CombineMode.Union, region);
  public void Xor(RectangleF rect) => Combine(CombineMode.Xor, rect);
  public void Xor(GraphicsPath path) => Combine(CombineMode.Xor, path);
  public void Exclude(RectangleF rect) => Combine(CombineMode.Exclude, rect);
  public void Exclude(Rectangle rect) => Combine(CombineMode.Exclude, (RectangleF)rect);
  public void Exclude(GraphicsPath path) => Combine(CombineMode.Exclude, path);
  public void Exclude(Region region) => Combine(CombineMode.Exclude, region);
  public void Translate(float dx, float dy) => Transform(new Matrix(1, 0, 0, 1, dx, dy));
  public void Transform(Matrix matrix) {
    for (var i = 0; i < Parts.Count; i++)
      Parts[i] = (Parts[i].mode, Parts[i].fill, GraphicsPath.Moved(Parts[i].ops.ToList(), matrix.M));
  }
  public bool IsInfinite(Graphics g) => Parts.Count == 0;
  public bool IsVisible(float x, float y) {
    var v = true;
    foreach (var (mode, fill, ops) in Parts) {
      var i = GraphicsPath.Inside(ops, fill, new(x, y));
      v = mode switch { CombineMode.Intersect => v && i, CombineMode.Union => v || i, CombineMode.Xor => v != i,
                        CombineMode.Exclude => v && !i, CombineMode.Complement => i && !v, _ => i };
    }
    return v;
  }
  public bool IsVisible(PointF point) => IsVisible(point.X, point.Y);
  internal float[] Numbers() {
    var r = new List<float>();
    foreach (var (mode, fill, ops) in Parts) {
      r.AddRange(new[] { (float)mode, fill == 0 ? 1 : 0, ops.Length });
      r.AddRange(ops);
    }
    return r.ToArray();
  }
  public Region Clone() {
    var r = new Region();
    r.Parts.AddRange(Parts);
    return r;
  }
  public void Dispose() {
  }
}

}  // namespace System.Drawing
