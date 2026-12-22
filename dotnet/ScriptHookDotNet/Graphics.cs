/*
* Copyright (c) 2009-2011 Hazard (hazard_x@gmx.net / twitter.com/HazardX)
* (licence: LICENSE-ScriptHookDotNet)
*/
// Drawing on the screen: written down here, painted by the game's process
// (src/dotnet_mods_draw.mm).
using System;
using System.Drawing;
using System.IO;
using System.Text;

namespace GTA {

[Serializable]
public sealed class Font : @base.iD3DObject, IDisposable {
  string family = "Arial";
  float height = 0.5f;
  bool bold = true, italic;
  Color color = Color.White, effectColor = Color.Black;
  FontEffect effect = FontEffect.Edge;
  int effectSize = 1;
  FontScaling scaling = FontScaling.FontSize;
  [NonSerialized] Font inherited;

  public Font() {
  }
  public Font(Font inheritedFont) => inherited = inheritedFont;
  public Font(string FontFamily, float Height, FontScaling Scaling, bool Bold, bool Italic)
      : this(FontFamily, Height, Scaling) {
    bold = Bold;
    italic = Italic;
  }
  public Font(string FontFamily, float Height, FontScaling Scaling) : this(Height, Scaling) => family = FontFamily;
  public Font(float Height, FontScaling Scaling, bool Bold, bool Italic) : this("Arial", Height, Scaling, Bold, Italic) {
  }
  public Font(float Height, FontScaling Scaling) {
    height = Height;
    scaling = Scaling;
  }
  public Font(System.Drawing.Font WindowsFont)
      : this(WindowsFont.FontFamily.Name, WindowsFont.Height, FontScaling.Pixel, WindowsFont.Bold, WindowsFont.Italic) {
  }
  public Font(Font BaseFont, float NewHeight, FontScaling NewScaling) {
    inherited = BaseFont;
    DestroyInheritance();
    height = NewHeight;
    scaling = NewScaling;
  }
  public void Dispose() {
  }
  public int GetD3DObjectID(bool retrieveNew) => -1;
  public int GetInternalPointer(bool retrieveNew) => 0;
  public void Unload(bool permanent) {
  }
  public void Reload() {
  }
  public void DestroyInheritance() {
    if (inherited is not { } f) return;
    family = f.FontFamily;
    height = f.Height;
    scaling = f.Scaling;
    bold = f.Bold;
    italic = f.Italic;
    color = f.Color;
    effect = f.Effect;
    effectSize = f.EffectSize;
    effectColor = f.EffectColor;
    inherited = null;
  }

  public System.Drawing.Font WindowsFont =>
      new(FontFamily, Graphics.ConvertY(Height, Scaling, FontScaling.Pixel),
          (Bold ? FontStyle.Bold : 0) | (Italic ? FontStyle.Italic : 0), GraphicsUnit.Pixel);
  public bool Bold => inherited?.Bold ?? bold;
  public bool Italic => inherited?.Italic ?? italic;
  public string FontFamily => inherited?.FontFamily ?? family;
  public float Height => inherited?.Height ?? height;
  public FontScaling Scaling => inherited?.Scaling ?? scaling;
  public Color Color {
    get => inherited?.Color ?? color;
    set {
      DestroyInheritance();
      color = value;
    }
  }
  public FontEffect Effect {
    get => inherited?.Effect ?? effect;
    set {
      DestroyInheritance();
      effect = value;
    }
  }
  public int EffectSize {
    get => inherited?.EffectSize ?? effectSize;
    set {
      DestroyInheritance();
      effectSize = value;
    }
  }
  public Color EffectColor {
    get => inherited?.EffectColor ?? effectColor;
    set {
      DestroyInheritance();
      effectColor = value;
    }
  }
  public float GetLineHeight(FontScaling Scaling) => Graphics.ConvertY(Height * 1.1f, this.Scaling, Scaling);
}

// A picture: written to a temporary file the game's process reads once.
[Serializable]
public sealed class Texture : @base.iD3DObject, IDisposable {
  static int s_last;
  readonly byte[] data;
  internal readonly uint Id = (uint)System.Threading.Interlocked.Increment(ref s_last);
  internal byte[] File;

  public Texture(byte[] ImageData) {
    if (ImageData == null || ImageData.Length == 0) throw new Exception("ImageData for Texture is empty!");
    data = ImageData;
    try {
      var path = System.IO.Path.Combine(System.IO.Path.GetTempPath(), $"lpm-mods-{Environment.ProcessId}-{Id}.img");
      System.IO.File.WriteAllBytes(path, data);
      File = Encoding.UTF8.GetBytes(path);
      AppDomain.CurrentDomain.ProcessExit += (_, _) => System.IO.File.Delete(path);
    } catch (Exception e) {
      Log.Line("a picture could not be kept: " + e.Message);
    }
  }
  public void Dispose() {
  }
  public int GetD3DObjectID(bool retrieveNew) => -1;
  public void Unload(bool permanent) {
  }
  public void Reload() {
  }
}

public sealed class Graphics {
  static readonly Font s_font = new();

  internal Graphics() {
  }
  internal void InitFrame() {
    var t = 0f;
    Nat.GET_FRAME_TIME(ref t);
    FrameTime = t;
  }
  public float FrameTime { get; private set; }
  public FontScaling Scaling { get; set; } = FontScaling.Pixel;

  // --- What is written down: everything in pixels.
  const uint kRect = 1, kLine = 2, kText = 3, kSprite = 4, kPicture = 5;
  static uint F(float v) => Bridge.F(v);

  internal static void Text(string text, float x, float y, float w, float h, TextAlignment align, Color color,
                            string family, float height, bool bold, bool italic, FontEffect effect, float effectSize,
                            Color effectColor) {
    if (string.IsNullOrEmpty(text)) return;
    var f = Encoding.UTF8.GetBytes(family ?? "Arial");
    var t = Encoding.UTF8.GetBytes(text);
    // Direct3D's font height is the line's, about 1.15 of the letters' size.
    Bridge.Draw(kText,
                stackalloc uint[] { F(x), F(y), F(w), F(h), (uint)align, (uint)color.ToArgb(), F(height / 1.15f),
                                    (bold ? 1u : 0) | (italic ? 2u : 0), (uint)effect, F(effectSize),
                                    (uint)effectColor.ToArgb(), (uint)f.Length, (uint)t.Length },
                f, t);
  }
  static void Write(string text, float x, float y, float w, float h, TextAlignment align, Color color, Font font) {
    font ??= s_font;
    Text(text, x, y, w, h, align, color, font.FontFamily, ConvertY(font.Height, font.Scaling, FontScaling.Pixel),
         font.Bold, font.Italic, font.Effect, font.EffectSize, font.EffectColor);
  }

  public void DrawText(string Text, float X, float Y, Color Color, Font Font) =>
      Write(Text, ToPixelX(X), ToPixelY(Y), 0, 0, TextAlignment.Left, Color, Font);
  public void DrawText(string Text, float X, float Y, Font Font) => DrawText(Text, X, Y, Font.Color, Font);
  public void DrawText(string Text, float X, float Y, Color Color) => DrawText(Text, X, Y, Color, s_font);
  public void DrawText(string Text, float X, float Y) => DrawText(Text, X, Y, s_font.Color, s_font);
  public void DrawText(string Text, RectangleF Area, TextAlignment Alignment, Color Color, Font Font) {
    var a = ConvertToPixelF(Area);
    Write(Text, a.X, a.Y, a.Width, a.Height, Alignment, Color, Font);
  }
  public void DrawText(string Text, RectangleF Area, TextAlignment Alignment, Font Font) =>
      DrawText(Text, Area, Alignment, Font.Color, Font);
  public void DrawText(string Text, RectangleF Area, TextAlignment Alignment, Color Color) =>
      DrawText(Text, Area, Alignment, Color, s_font);
  public void DrawText(string Text, RectangleF Area, TextAlignment Alignment) =>
      DrawText(Text, Area, Alignment, s_font.Color, s_font);
  public void DrawText(string Text, RectangleF Area) => DrawText(Text, Area, TextAlignment.WordBreak);

  public void DrawRectangle(RectangleF rect, Color Color) {
    var r = ConvertToPixelF(rect);
    Bridge.Draw(kRect, stackalloc uint[] { F(r.X), F(r.Y), F(r.Width), F(r.Height), (uint)Color.ToArgb() });
  }
  public void DrawRectangle(float CenterX, float CenterY, float Width, float Height, Color Color) =>
      DrawRectangle(new RectangleF(CenterX - Width * 0.5f, CenterY - Height * 0.5f, Width, Height), Color);
  public void DrawLine(float X1, float Y1, float X2, float Y2, float Width, Color Color) =>
      Bridge.Draw(kLine, stackalloc uint[] { F(ToPixelX(X1)), F(ToPixelY(Y1)), F(ToPixelX(X2)), F(ToPixelY(Y2)),
                                             F(ToPixelY(Width)), (uint)Color.ToArgb() });
  public void DrawLine(PointF Point1, PointF Point2, float Width, Color Color) =>
      DrawLine(Point1.X, Point1.Y, Point2.X, Point2.Y, Width, Color);

  void Quad(Texture t, Vector2 a, Vector2 b, Vector2 c, Vector2 d, Color color) {
    if (t?.File == null) return;
    Bridge.Draw(kPicture, stackalloc uint[] { t.Id, (uint)t.File.Length }, t.File);
    Bridge.Draw(kSprite,
                stackalloc uint[] { t.Id, F(ToPixelX(a.X)), F(ToPixelY(a.Y)), F(ToPixelX(b.X)), F(ToPixelY(b.Y)),
                                    F(ToPixelX(c.X)), F(ToPixelY(c.Y)), F(ToPixelX(d.X)), F(ToPixelY(d.Y)),
                                    (uint)color.ToArgb() });
  }
  public void DrawSprite(Texture Texture, Matrix Matrix, Color Color) =>
      Quad(Texture, Vector2.TransformCoordinate(new Vector2(0, 0), Matrix),
           Vector2.TransformCoordinate(new Vector2(1, 0), Matrix), Vector2.TransformCoordinate(new Vector2(1, 1), Matrix),
           Vector2.TransformCoordinate(new Vector2(0, 1), Matrix), Color);
  public void DrawSprite(Texture Texture, Matrix Matrix) => DrawSprite(Texture, Matrix, Color.White);
  public void DrawSprite(Texture Texture, RectangleF Rectangle, Color Color) {
    var r = Rectangle;
    Quad(Texture, new Vector2(r.Left, r.Top), new Vector2(r.Right, r.Top), new Vector2(r.Right, r.Bottom),
         new Vector2(r.Left, r.Bottom), Color);
  }
  public void DrawSprite(Texture Texture, RectangleF Rectangle) => DrawSprite(Texture, Rectangle, Color.White);
  public void DrawSprite(Texture Texture, float CenterX, float CenterY, float Width, float Height, float Rotation,
                         Color Color) {
    var (sin, cos) = MathF.SinCos(Rotation);
    Vector2 At(float x, float y) => new(CenterX + x * Width * cos - y * Height * sin,
                                        CenterY + x * Width * sin + y * Height * cos);
    Quad(Texture, At(-0.5f, -0.5f), At(0.5f, -0.5f), At(0.5f, 0.5f), At(-0.5f, 0.5f), Color);
  }
  public void DrawSprite(Texture Texture, float CenterX, float CenterY, float Width, float Height, float Rotation) =>
      DrawSprite(Texture, CenterX, CenterY, Width, Height, Rotation, Color.White);

  public RectangleF GetRadarRectangle(FontScaling Scaling) {
    float w = Game.Resolution.Width, h = Game.Resolution.Height;
    var pixel = Math.Min(w * 0.156f, h * 0.2f);
    var y = w >= h ? h * 0.75f : h - pixel - h * 0.05f;
    return Convert(new RectangleF(pixel * 0.45f, y, pixel, pixel), FontScaling.Pixel, Scaling);
  }

  // --- Units: the screen is 1 by 1, or a font size of 20 high.
  internal static float ConvertUnitsToPixelX(float v) => v * Game.Resolution.Width;
  internal static float ConvertUnitsToPixelY(float v) => v * Game.Resolution.Height;
  internal static float ConvertPixelToUnitsX(float v) => v / Math.Max(Game.Resolution.Width, 1);
  internal static float ConvertPixelToUnitsY(float v) => v / Math.Max(Game.Resolution.Height, 1);
  static float Convert(float v, FontScaling from, FontScaling to, float size) {
    if (from == to) return v;
    var units = from switch { FontScaling.Pixel => v / Math.Max(size, 1), FontScaling.FontSize => v * 0.05f, _ => v };
    return to switch { FontScaling.Pixel => units * size, FontScaling.FontSize => units / 0.05f, _ => units };
  }
  public static float ConvertX(float value, FontScaling SourceScaling, FontScaling TargetScaling) =>
      Convert(value, SourceScaling, TargetScaling, Game.Resolution.Width);
  public static float ConvertY(float value, FontScaling SourceScaling, FontScaling TargetScaling) =>
      Convert(value, SourceScaling, TargetScaling, Game.Resolution.Height);
  public static RectangleF Convert(RectangleF rect, FontScaling SourceScaling, FontScaling TargetScaling) =>
      new(ConvertX(rect.X, SourceScaling, TargetScaling), ConvertY(rect.Y, SourceScaling, TargetScaling),
          ConvertX(rect.Width, SourceScaling, TargetScaling), ConvertY(rect.Height, SourceScaling, TargetScaling));
  public static PointF Convert(PointF pt, FontScaling SourceScaling, FontScaling TargetScaling) =>
      new(ConvertX(pt.X, SourceScaling, TargetScaling), ConvertY(pt.Y, SourceScaling, TargetScaling));
  public static SizeF Convert(SizeF sz, FontScaling SourceScaling, FontScaling TargetScaling) =>
      new(ConvertX(sz.Width, SourceScaling, TargetScaling), ConvertY(sz.Height, SourceScaling, TargetScaling));
  internal float ToPixelX(float v) => ConvertX(v, Scaling, FontScaling.Pixel);
  internal float ToPixelY(float v) => ConvertY(v, Scaling, FontScaling.Pixel);
  internal RectangleF ConvertToPixelF(RectangleF r) => Convert(r, Scaling, FontScaling.Pixel);
}

}  // namespace GTA
