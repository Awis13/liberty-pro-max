// Pictures: a file's bytes until something looks at or draws into them, then
// a bitmap of host/gdi.c (blue, green, red, alpha; colours times alpha).
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Numerics;
using System.Runtime.InteropServices;

namespace System.Drawing.Imaging {

public enum PixelFormat {
  Undefined = 0, DontCare = 0, Format24bppRgb = 0x21808, Format32bppRgb = 0x22009, Format32bppArgb = 0x26200A,
  Format32bppPArgb = 0xE200B, Format8bppIndexed = 0x30803, Format16bppRgb565 = 0x21006, Canonical = 0x200000,
}
public enum ImageLockMode { ReadOnly = 1, WriteOnly = 2, ReadWrite = 3, UserInputBuffer = 4 }
public enum ColorAdjustType { Default, Bitmap, Brush, Pen, Text, Count, Any }
public enum ColorMatrixFlag { Default, SkipGrays, AltGrays }

public sealed class ImageFormat {
  internal readonly string Type;
  ImageFormat(string type) => Type = type;
  public static ImageFormat Png { get; } = new("public.png");
  public static ImageFormat Jpeg { get; } = new("public.jpeg");
  public static ImageFormat Bmp { get; } = new("com.microsoft.bmp");
  public static ImageFormat Gif { get; } = new("com.compuserve.gif");
  public static ImageFormat Tiff { get; } = new("public.tiff");
  public static ImageFormat MemoryBmp => Bmp;
}

public sealed class BitmapData {
  public int Width { get; set; }
  public int Height { get; set; }
  public int Stride { get; set; }
  public PixelFormat PixelFormat { get; set; }
  public IntPtr Scan0 { get; set; }
  internal Rectangle Area;
  internal bool Writes;
}

public sealed class ColorMatrix {
  readonly float[][] m;
  public ColorMatrix() {
    m = new float[5][];
    for (var i = 0; i < 5; i++) (m[i] = new float[5])[i] = 1;
  }
  public ColorMatrix(float[][] newColorMatrix) => m = newColorMatrix;
  public float this[int row, int column] {
    get => m[row][column];
    set => m[row][column] = value;
  }
  public float Matrix00 { get => m[0][0]; set => m[0][0] = value; }
  public float Matrix11 { get => m[1][1]; set => m[1][1] = value; }
  public float Matrix22 { get => m[2][2]; set => m[2][2] = value; }
  public float Matrix33 { get => m[3][3]; set => m[3][3] = value; }
  public float Matrix40 { get => m[4][0]; set => m[4][0] = value; }
  public float Matrix41 { get => m[4][1]; set => m[4][1] = value; }
  public float Matrix42 { get => m[4][2]; set => m[4][2] = value; }
  public float Matrix43 { get => m[4][3]; set => m[4][3] = value; }
  internal Color Apply(Color c) {
    Span<float> v = stackalloc float[] { c.R / 255f, c.G / 255f, c.B / 255f, c.A / 255f, 1 };
    Span<int> r = stackalloc int[4];
    for (var j = 0; j < 4; j++) {
      var s = 0f;
      for (var i = 0; i < 5; i++) s += v[i] * m[i][j];
      r[j] = (int)Math.Clamp(s * 255 + .5f, 0, 255);
    }
    return Color.FromArgb(r[3], r[0], r[1], r[2]);
  }
}

public sealed class ImageAttributes : IDisposable {
  internal ColorMatrix Matrix;
  internal (Color low, Color high)? Key;
  public void SetColorMatrix(ColorMatrix newColorMatrix) => Matrix = newColorMatrix;
  public void SetColorMatrix(ColorMatrix newColorMatrix, ColorMatrixFlag flags) => Matrix = newColorMatrix;
  public void SetColorMatrix(ColorMatrix newColorMatrix, ColorMatrixFlag mode, ColorAdjustType type) => Matrix = newColorMatrix;
  public void ClearColorMatrix() => Matrix = null;
  public void SetColorKey(Color colorLow, Color colorHigh) => Key = (colorLow, colorHigh);
  public void SetWrapMode(WrapMode mode) {
  }
  public void Dispose() {
  }
}

}  // namespace System.Drawing.Imaging

namespace System.Drawing {

public enum RotateFlipType {
  RotateNoneFlipNone, Rotate90FlipNone, Rotate180FlipNone, Rotate270FlipNone,
  RotateNoneFlipX, Rotate90FlipX, Rotate180FlipX, Rotate270FlipX,
  RotateNoneFlipY = 6, Rotate90FlipY = 7, Rotate180FlipY = 4, Rotate270FlipY = 5,
  RotateNoneFlipXY = 2, Rotate90FlipXY = 3, Rotate180FlipXY = 0, Rotate270FlipXY = 1,
}

static unsafe class Native {
  const string Lib = "lpm-bridge";
  [DllImport(Lib)] internal static extern IntPtr lpm_gdi_new(int w, int h);
  [DllImport(Lib)] internal static extern void lpm_gdi_free(IntPtr c);
  [DllImport(Lib)] internal static extern uint* lpm_gdi_pixels(IntPtr c);
  [DllImport(Lib)] internal static extern int lpm_gdi_width(IntPtr c);
  [DllImport(Lib)] internal static extern int lpm_gdi_height(IntPtr c);
  [DllImport(Lib)] internal static extern IntPtr lpm_gdi_read(byte[] bytes, int n);
  [DllImport(Lib)] internal static extern IntPtr lpm_gdi_write(IntPtr c, string type, out int n);
  [DllImport(Lib)] internal static extern void lpm_gdi_release(IntPtr p);
  [DllImport(Lib)] internal static extern void lpm_gdi_shape(IntPtr c, float[] clip, int nclip, float[] shape, int n,
      in Matrix3x2 m, int flags, uint argb, IntPtr paint, float[] pen, int npen);
  [DllImport(Lib)] internal static extern void lpm_gdi_image(IntPtr c, float[] clip, int nclip, IntPtr from,
      in RectangleF src, in RectangleF dst, in Matrix3x2 m, int flags, int quality, float alpha);
  [DllImport(Lib, CharSet = CharSet.Unicode)] internal static extern int lpm_gdi_text(string text, int len,
      [MarshalAs(UnmanagedType.LPUTF8Str)] string font, float size, int style, float[] @out, int cap, float[] metrics);
}

public abstract class Image : IDisposable, ICloneable {
  internal byte[] Data;  // the file, while the picture is as it was
  IntPtr bits;
  public int Width { get; private protected set; }
  public int Height { get; private protected set; }
  public Size Size => new(Width, Height);
  public SizeF PhysicalDimension => new(Width, Height);
  public float HorizontalResolution => 96;
  public float VerticalResolution => 96;
  public PixelFormat PixelFormat { get; private protected set; } = PixelFormat.Format32bppArgb;
  public ImageFormat RawFormat => Data is { Length: > 1 } d
      ? d[0] == 0xFF ? ImageFormat.Jpeg : d[0] == 'B' ? ImageFormat.Bmp : d[0] == 'G' ? ImageFormat.Gif : ImageFormat.Png
      : ImageFormat.MemoryBmp;
  public object Tag { get; set; }
  public static Image FromFile(string filename) => new Bitmap(filename);
  public static Image FromStream(Stream stream) => new Bitmap(stream);

  // The bitmap to look at, or, with `write`, to change.
  internal IntPtr Bits(bool write = false) {
    if (bits == 0) {
      if (Width == 0) throw new ArgumentException("Parameter is not valid.");
      bits = Data != null ? Native.lpm_gdi_read(Data, Data.Length) : Native.lpm_gdi_new(Width, Height);
      if (bits == 0) throw new ArgumentException("Parameter is not valid.");
      (Width, Height) = (Native.lpm_gdi_width(bits), Native.lpm_gdi_height(bits));
    }
    if (write) Data = null;
    return bits;
  }
  private protected void Take(Image other) {
    if (bits != 0) Native.lpm_gdi_free(bits);
    (bits, Data, Width, Height) = (other.Bits(), null, other.Width, other.Height);
    other.bits = 0;
    GC.SuppressFinalize(other);
  }

  public void Save(string filename) {
    if (Data != null) File.WriteAllBytes(filename, Data);
    else Save(filename, ImageFormat.Png);
  }
  public void Save(string filename, ImageFormat format) => File.WriteAllBytes(filename, Encode(format));
  public void Save(Stream stream, ImageFormat format) => stream.Write(Encode(format));
  byte[] Encode(ImageFormat format) {
    if (Data != null && RawFormat == format) return Data;
    var p = Native.lpm_gdi_write(Bits(), format.Type, out var n);
    if (p == 0) throw new ExternalException("A generic error occurred in GDI+.");
    var b = new byte[n];
    Marshal.Copy(p, b, 0, n);
    Native.lpm_gdi_release(p);
    return b;
  }
  public Image GetThumbnailImage(int thumbWidth, int thumbHeight, GetThumbnailImageAbort callback, IntPtr callbackData) =>
      new Bitmap(this, thumbWidth, thumbHeight);
  public delegate bool GetThumbnailImageAbort();
  public RectangleF GetBounds(ref GraphicsUnit pageUnit) {
    pageUnit = GraphicsUnit.Pixel;
    return new(0, 0, Width, Height);
  }
  public object Clone() => new Bitmap(this);
  public void RotateFlip(RotateFlipType rotateFlipType) {
    var t = (int)rotateFlipType;
    var side = (t & 1) != 0;
    using var b = new Bitmap(side ? Height : Width, side ? Width : Height);
    using (var g = Graphics.FromImage(b)) {
      g.InterpolationMode = InterpolationMode.NearestNeighbor;
      g.TranslateTransform(b.Width / 2f, b.Height / 2f);
      if ((t & 4) != 0) g.ScaleTransform(-1, 1);
      g.RotateTransform((t & 3) * 90);
      g.DrawImage(this, -Width / 2f, -Height / 2f, Width, Height);
    }
    Take(b);
  }
  public void Dispose() {
    if (bits != 0) Native.lpm_gdi_free(bits);
    bits = 0;
    Data = null;
    GC.SuppressFinalize(this);
  }
  ~Image() {
    if (bits != 0) Native.lpm_gdi_free(bits);
  }
}

public sealed unsafe class Bitmap : Image {
  public Bitmap(string filename) => Read(File.ReadAllBytes(filename));
  public Bitmap(Stream stream) {
    using var m = new MemoryStream();
    stream.CopyTo(m);
    Read(m.ToArray());
  }
  public Bitmap(Type type, string resource) : this(type.Assembly.GetManifestResourceStream(type, resource)) {
  }
  public Bitmap(int width, int height) {
    if (width <= 0 || height <= 0) throw new ArgumentException("Parameter is not valid.");
    (Width, Height) = (width, height);
  }
  public Bitmap(int width, int height, PixelFormat format) : this(width, height) {
    PixelFormat = format;
    if (format is not (PixelFormat.Format24bppRgb or PixelFormat.Format32bppRgb)) return;
    using var g = Graphics.FromImage(this);
    g.Clear(Color.Black);
  }
  public Bitmap(int width, int height, Graphics g) : this(width, height) {
  }
  public Bitmap(int width, int height, int stride, PixelFormat format, IntPtr scan0) : this(width, height) =>
      UnlockBits(new() { Width = width, Height = height, Stride = stride, PixelFormat = format, Scan0 = scan0,
                         Area = new(0, 0, width, height), Writes = true }, false);
  public Bitmap(Image original) : this(original, original.Width, original.Height) {
  }
  public Bitmap(Image original, Size newSize) : this(original, newSize.Width, newSize.Height) {
  }
  public Bitmap(Image original, int width, int height) : this(width, height) {
    using var g = Graphics.FromImage(this);
    g.CompositingMode = CompositingMode.SourceCopy;
    g.DrawImage(original, 0, 0, width, height);
  }

  // Only the size is read here: most pictures go on to the game as they are.
  void Read(byte[] b) {
    Data = b;
    int Big(int at) => b[at] << 24 | b[at + 1] << 16 | b[at + 2] << 8 | b[at + 3];
    if (b.Length > 24 && b[0] == 0x89) (Width, Height) = (Big(16), Big(20));
    else if (b.Length > 26 && b[0] == 'B' && b[1] == 'M')
      (Width, Height) = (BitConverter.ToInt32(b, 18), Math.Abs(BitConverter.ToInt32(b, 22)));
    else if (b.Length > 10 && b[0] == 'G') (Width, Height) = (b[6] | b[7] << 8, b[8] | b[9] << 8);
    else {
      Width = Height = 1;
      Bits();
    }
  }

  public Color GetPixel(int x, int y) {
    var p = Native.lpm_gdi_pixels(Bits());
    if ((uint)x >= Width || (uint)y >= Height) throw new ArgumentOutOfRangeException(nameof(x));
    return Color.FromArgb((int)Plain(p[y * Width + x]));
  }
  public void SetPixel(int x, int y, Color color) {
    var p = Native.lpm_gdi_pixels(Bits(true));
    if ((uint)x >= Width || (uint)y >= Height) throw new ArgumentOutOfRangeException(nameof(x));
    p[y * Width + x] = Times((uint)color.ToArgb());
  }
  internal static uint Times(uint c) {
    var a = c >> 24;
    uint M(int s) => ((c >> s & 255) * a + 127) / 255 << s;
    return a << 24 | M(16) | M(8) | M(0);
  }
  internal static uint Plain(uint c) {
    var a = c >> 24;
    if (a is 0 or 255) return a == 0 ? 0 : c;
    uint D(int s) => Math.Min(255, ((c >> s & 255) * 255 + a / 2) / a) << s;
    return a << 24 | D(16) | D(8) | D(0);
  }

  public void MakeTransparent() => MakeTransparent(GetPixel(0, Height - 1));
  public void MakeTransparent(Color transparentColor) {
    var p = Native.lpm_gdi_pixels(Bits(true));
    var c = (uint)transparentColor.ToArgb();
    for (var i = 0; i < Width * Height; i++)
      if (p[i] == c) p[i] = 0;
  }
  public void SetResolution(float xDpi, float yDpi) {
  }
  public Bitmap Clone(Rectangle rect, PixelFormat format) => Clone((RectangleF)rect, format);
  public Bitmap Clone(RectangleF rect, PixelFormat format) {
    var b = new Bitmap((int)rect.Width, (int)rect.Height);
    using var g = Graphics.FromImage(b);
    g.CompositingMode = CompositingMode.SourceCopy;
    g.DrawImage(this, new RectangleF(0, 0, b.Width, b.Height), rect, GraphicsUnit.Pixel);
    return b;
  }

  static int Bytes(PixelFormat f) => f switch {
    PixelFormat.Format24bppRgb => 3,
    PixelFormat.Format32bppArgb or PixelFormat.Format32bppRgb or PixelFormat.Format32bppPArgb => 4,
    _ => throw new ArgumentException("Parameter is not valid."),
  };
  // A copy, put back by UnlockBits.
  public BitmapData LockBits(Rectangle rect, ImageLockMode flags, PixelFormat format) {
    if (rect.X < 0 || rect.Y < 0 || rect.Right > Width || rect.Bottom > Height) throw new ArgumentException("Parameter is not valid.");
    var size = Bytes(format);
    var d = new BitmapData { Width = rect.Width, Height = rect.Height, Stride = (rect.Width * size + 3) & ~3, PixelFormat = format,
                             Area = rect, Writes = (flags & ImageLockMode.WriteOnly) != 0 };
    d.Scan0 = Marshal.AllocHGlobal(d.Stride * d.Height);
    var p = Native.lpm_gdi_pixels(Bits());
    for (var y = 0; y < d.Height; y++) {
      var to = (byte*)d.Scan0 + y * d.Stride;
      for (var x = 0; x < d.Width; x++, to += size) {
        var c = p[(rect.Y + y) * Width + rect.X + x];
        if (format != PixelFormat.Format32bppPArgb) c = Plain(c);
        (to[0], to[1], to[2]) = ((byte)c, (byte)(c >> 8), (byte)(c >> 16));
        if (size == 4) to[3] = format == PixelFormat.Format32bppRgb ? (byte)255 : (byte)(c >> 24);
      }
    }
    return d;
  }
  public void UnlockBits(BitmapData bitmapdata) => UnlockBits(bitmapdata, true);
  void UnlockBits(BitmapData d, bool free) {
    if (d.Writes) {
      var size = Bytes(d.PixelFormat);
      var p = Native.lpm_gdi_pixels(Bits(true));
      for (var y = 0; y < d.Height; y++) {
        var from = (byte*)d.Scan0 + y * d.Stride;
        for (var x = 0; x < d.Width; x++, from += size) {
          var c = from[0] | (uint)from[1] << 8 | (uint)from[2] << 16;
          c |= d.PixelFormat is PixelFormat.Format24bppRgb or PixelFormat.Format32bppRgb ? 0xFF000000 : (uint)from[3] << 24;
          p[(d.Area.Y + y) * Width + d.Area.X + x] = d.PixelFormat == PixelFormat.Format32bppPArgb ? c : Times(c);
        }
      }
    }
    if (free) Marshal.FreeHGlobal(d.Scan0);
    d.Scan0 = 0;
  }
}

}  // namespace System.Drawing
