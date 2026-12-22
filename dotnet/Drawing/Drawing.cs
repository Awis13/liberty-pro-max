// System.Drawing without Windows: the colours, points and sizes are .NET's
// own, fonts are only names; Bitmap.cs and Graphics.cs do the drawing.
using System;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Runtime.CompilerServices;

[assembly: AssemblyVersion("10.0.0.0")]
[assembly: TypeForwardedTo(typeof(Color))]
[assembly: TypeForwardedTo(typeof(ColorTranslator))]
[assembly: TypeForwardedTo(typeof(KnownColor))]
[assembly: TypeForwardedTo(typeof(SystemColors))]
[assembly: TypeForwardedTo(typeof(Point))]
[assembly: TypeForwardedTo(typeof(PointF))]
[assembly: TypeForwardedTo(typeof(Rectangle))]
[assembly: TypeForwardedTo(typeof(RectangleF))]
[assembly: TypeForwardedTo(typeof(Size))]
[assembly: TypeForwardedTo(typeof(SizeF))]
[assembly: TypeForwardedTo(typeof(ColorConverter))]
[assembly: TypeForwardedTo(typeof(PointConverter))]
[assembly: TypeForwardedTo(typeof(RectangleConverter))]
[assembly: TypeForwardedTo(typeof(SizeConverter))]
[assembly: TypeForwardedTo(typeof(SizeFConverter))]

namespace System.Drawing {

[Flags]
public enum FontStyle { Regular = 0, Bold = 1, Italic = 2, Underline = 4, Strikeout = 8 }
public enum GraphicsUnit { World, Display, Pixel, Point, Inch, Document, Millimeter }

public sealed class FontFamily : IDisposable {
  public FontFamily(string name) => Name = name;
  public string Name { get; }
  public static FontFamily GenericSansSerif => new("Arial");
  public static FontFamily GenericSerif => new("Times New Roman");
  public static FontFamily GenericMonospace => new("Courier New");
  public void Dispose() {
  }
}

public static class SystemFonts {
  public static Font DefaultFont => new("Arial", 8.25f);
  public static Font MessageBoxFont => DefaultFont;
  public static Font CaptionFont => DefaultFont;
  public static Font MenuFont => DefaultFont;
}

public sealed class Font : IDisposable {
  public Font(Font prototype, FontStyle style) : this(prototype.FontFamily, prototype.Size, style, prototype.Unit) {
  }
  public Font(string familyName, float emSize, GraphicsUnit unit) : this(familyName, emSize, 0, unit) {
  }
  public Font(string familyName, float emSize, FontStyle style = 0, GraphicsUnit unit = GraphicsUnit.Point)
      : this(new FontFamily(familyName), emSize, style, unit) {
  }
  public Font(string familyName, float emSize) : this(familyName, emSize, 0, GraphicsUnit.Point) {
  }
  public Font(string familyName, float emSize, FontStyle style) : this(familyName, emSize, style, GraphicsUnit.Point) {
  }
  public Font(FontFamily family, float emSize, FontStyle style = 0, GraphicsUnit unit = GraphicsUnit.Point) =>
      (FontFamily, Size, Style, Unit) = (family, emSize, style, unit);
  public FontFamily FontFamily { get; }
  public string Name => FontFamily.Name;
  public float Size { get; }
  public FontStyle Style { get; }
  public GraphicsUnit Unit { get; }
  public bool Bold => (Style & FontStyle.Bold) != 0;
  public bool Italic => (Style & FontStyle.Italic) != 0;
  public float SizeInPoints => Unit switch {
    GraphicsUnit.Pixel or GraphicsUnit.World or GraphicsUnit.Display => Size * 0.75f,
    GraphicsUnit.Inch => Size * 72, GraphicsUnit.Document => Size * 0.24f, GraphicsUnit.Millimeter => Size * 72 / 25.4f,
    _ => Size,
  };
  internal float Pixels => SizeInPoints / 0.75f;
  public float GetHeight() => Letters.Measure("x", this).line;
  public float GetHeight(Graphics g) => GetHeight();
  public int Height => (int)Math.Ceiling(SizeInPoints / 0.75f * 1.15f);
  public void Dispose() {
  }
}

}  // namespace System.Drawing
