// How the windows and controls of GTA.Forms look, and where the mouse is on
// them.
using System;
using System.Drawing;
using System.Windows.Forms;

namespace GTA.Forms {

public abstract partial class Control {
  internal bool Focused;

  internal Rectangle ScreenRect =>
      Parent == null ? new Rectangle(Location, Size) : new Rectangle(Parent.PointToScreen(Location), Size);
  internal bool Inside(Point p) => Visible && ScreenRect.Contains(p);
  internal Control Under(Point p) {
    for (var i = Controls.Count - 1; i >= 0; i--)
      if (Controls[i].Inside(p)) return Controls[i].Under(p);
    return this;
  }
  internal void PaintAll(GraphicsEventArgs e) {
    if (!Visible) return;
    OnPaint(e);
    for (var i = 0; i < Controls.Count; i++) Controls[i].PaintAll(e);
  }
  protected virtual void OnPaint(GraphicsEventArgs e) {
    Back(e.Graphics, false);
    Paint?.Invoke(this, e);
  }
  internal virtual void OnDragging(MouseEventArgs e) {
  }

  internal void Back(Graphics g, bool border) {
    var r = ScreenRect;
    if (BackColor.A > 0) g.DrawRectangle(r, BackColor);
    if (border) Border3D(g, r, false);
  }
  internal void Border3D(Graphics g, Rectangle r, bool pressed) {
    var a = pressed ? BorderColorDark : BorderColorLight;
    var b = pressed ? BorderColorLight : BorderColorDark;
    g.DrawRectangle(new RectangleF(r.X, r.Y, r.Width, 1), a);
    g.DrawRectangle(new RectangleF(r.X, r.Y, 1, r.Height), a);
    g.DrawRectangle(new RectangleF(r.X, r.Bottom - 1, r.Width, 1), b);
    g.DrawRectangle(new RectangleF(r.Right - 1, r.Y, 1, r.Height), b);
  }
  internal void Write(Graphics g, string text, Rectangle r, TextAlignment align) =>
      g.DrawText(text, r, align, ForeColor, Font);
}

public partial class Form {
  internal void Dragging(Control c, MouseEventArgs e) {
    if (c == this && bDragTitle)
      Location = new Point(e.PixelLocation.X - pDragOffset.X, e.PixelLocation.Y - pDragOffset.Y);
    else c.OnDragging(e);
  }
  internal void Focus(Control was, Control now) {
    void Clear(Control c) {
      c.Focused = false;
      for (var i = 0; i < c.Controls.Count; i++) Clear(c.Controls[i]);
    }
    Clear(this);
    if (now == null) return;
    now.Focused = true;
    now.OnGotFocus(EventArgs.Empty);
  }
  static Control FocusedIn(Control c) {
    if (c.Focused) return c;
    for (var i = 0; i < c.Controls.Count; i++)
      if (FocusedIn(c.Controls[i]) is { } f) return f;
    return null;
  }
  internal void KeyInput(KeyEventArgs e, bool pressed) {
    var c = FocusedIn(this);
    if (pressed) {
      c?.OnKeyDown(e);
      OnKeyDown(e);
      var click = new MouseEventArgs(true, NetHook.Mouse.Position, MouseButtons.Left);
      if (e.Key == Keys.Enter && c is not Keybox) AcceptButton?.OnClick(click);
      else if (e.Key == Keys.Escape && c is not Keybox) CancelButton?.OnClick(click);
    } else {
      c?.OnKeyUp(e);
      OnKeyUp(e);
    }
  }
  protected override void OnPaint(GraphicsEventArgs e) {
    var g = e.Graphics;
    var r = ScreenRect;
    g.DrawRectangle(r, BackColor);
    var title = new Rectangle(r.X, r.Y, r.Width, TitleSize);
    g.DrawRectangle(title, TitleBackColor);
    Border3D(g, r, false);
    Write(g, Text, new Rectangle(r.X + 6, r.Y, r.Width - TitleSize - 6, TitleSize), TextAlignment.VerticalCenter);
    Write(g, "×", new Rectangle(r.Right - TitleSize, r.Y, TitleSize, TitleSize),
          TextAlignment.VerticalCenter | TextAlignment.Center);
    RaisePaint(e);
  }
}
public abstract partial class Control {
  internal void RaisePaint(GraphicsEventArgs e) => Paint?.Invoke(this, e);
}

public partial class Button {
  protected override void OnPaint(GraphicsEventArgs e) {
    base.OnPaint(e);
    var r = ScreenRect;
    var down = r.Contains(Bridge.Mouse) && Bridge.KeyDown(1);
    if (down) e.Graphics.DrawRectangle(r, pDownColor);
    Border3D(e.Graphics, r, down);
    Write(e.Graphics, Text, r, TextAlignment.VerticalCenter | TextAlignment.Center);
  }
}

public partial class Checkbox {
  protected internal override void OnClick(MouseEventArgs e) {
    if (e.Button == MouseButtons.Left) Checked = !Checked;
    base.OnClick(e);
  }
  protected override void OnPaint(GraphicsEventArgs e) {
    base.OnPaint(e);
    var r = ScreenRect;
    var box = new Rectangle(r.X + 4, r.Y + r.Height / 2 - 8, 16, 16);
    e.Graphics.DrawRectangle(box, Color.FromArgb(50, 255, 255, 255));
    Border3D(e.Graphics, box, true);
    if (Checked) e.Graphics.DrawRectangle(Rectangle.Inflate(box, -3, -3), CheckColor);
    Write(e.Graphics, Text, new Rectangle(r.X + 26, r.Y, r.Width - 26, r.Height), TextAlignment.VerticalCenter);
  }
}

public partial class Label {
  protected override void OnPaint(GraphicsEventArgs e) {
    base.OnPaint(e);
    Write(e.Graphics, Text, ScreenRect, TextAlignment.WordBreak);
  }
}

public partial class Imagebox {
  protected override void OnPaint(GraphicsEventArgs e) {
    Back(e.Graphics, Border != BorderType.None);
    if (Image != null) e.Graphics.DrawSprite(Image, ScreenRect);
    RaisePaint(e);
  }
}

public partial class Keybox {
  protected override void OnPaint(GraphicsEventArgs e) {
    base.OnPaint(e);
    Border3D(e.Graphics, ScreenRect, true);
    Write(e.Graphics, bAwaitKey ? "..." : SelectedKey.ToString(), Rectangle.Inflate(ScreenRect, -5, 0),
          TextAlignment.VerticalCenter);
  }
}

public partial class Textbox {
  protected internal override void OnKeyDown(KeyEventArgs e) {
    base.OnKeyDown(e);
    var t = Text ?? "";
    if (e.Key == Keys.Back) {
      if (t.Length > 0) Text = t[..^1];
      return;
    }
    var k = (int)e.Key;
    char c;
    if (k is >= 0x41 and <= 0x5A) c = (char)(e.Shift ? k : k + 32);
    else if (k is >= 0x30 and <= 0x39) c = e.Shift ? ")!@#$%^&*("[k - 0x30] : (char)k;
    else if (k is >= 0x60 and <= 0x69) c = (char)(k - 0x30);
    else
      c = e.Key switch {
        Keys.Space => ' ',
        Keys.Oemcomma => e.Shift ? '<' : ',',
        Keys.OemPeriod or Keys.Decimal => e.Shift ? '>' : '.',
        Keys.OemMinus or Keys.Subtract => e.Shift ? '_' : '-',
        Keys.Oemplus or Keys.Add => e.Shift || e.Key == Keys.Add ? '+' : '=',
        _ => '\0',
      };
    if (c == '\0' || e.Control || e.Alt || (MaxLength >= 0 && t.Length >= MaxLength)) return;
    Text = t + c;
  }
  protected override void OnPaint(GraphicsEventArgs e) {
    base.OnPaint(e);
    if (Border) Border3D(e.Graphics, ScreenRect, true);
    Write(e.Graphics, (pText ?? "") + (Focused && Environment.TickCount64 / 500 % 2 == 0 ? "|" : ""),
          Rectangle.Inflate(ScreenRect, -5, 0), TextAlignment.VerticalCenter);
  }
}

public partial class Listbox {
  int first;  // the row at the top
  int RowHeight => Math.Max((int)Font.GetLineHeight(FontScaling.Pixel) + 2, 10);
  int Rows => Math.Max(Size.Height / RowHeight, 1);
  Rectangle Bar => new(ScreenRect.Right - ScrollbarSize, ScreenRect.Y, ScrollbarSize, Size.Height);

  void Scroll(Point p) => first = Math.Clamp(
      (int)((p.Y - Bar.Y) / (float)Math.Max(Bar.Height, 1) * Items.Count) - Rows / 2, 0, Math.Max(Items.Count - Rows, 0));
  protected internal override void OnMouseDown(MouseEventArgs e) {
    var p = e.PixelLocation;
    if (Items.Count > Rows && Bar.Contains(p)) {
      Scroll(p);
    } else {
      var i = first + (p.Y - ScreenRect.Y) / RowHeight;
      if (i >= 0 && i < Items.Count) SelectedIndex = i;
    }
    base.OnMouseDown(e);
  }
  internal override void OnDragging(MouseEventArgs e) {
    if (Items.Count > Rows && e.PixelLocation.X >= Bar.X) Scroll(e.PixelLocation);
  }
  protected internal override void OnKeyDown(KeyEventArgs e) {
    base.OnKeyDown(e);
    var i = SelectedIndex + (e.Key == Keys.Down ? 1 : e.Key == Keys.Up ? -1 : 0);
    if (i == SelectedIndex || i < 0 || i >= Items.Count) return;
    SelectedIndex = i;
    first = Math.Clamp(first, Math.Max(i - Rows + 1, 0), i);
  }
  protected override void OnPaint(GraphicsEventArgs e) {
    base.OnPaint(e);
    var g = e.Graphics;
    var r = ScreenRect;
    first = Math.Clamp(first, 0, Math.Max(Items.Count - Rows, 0));
    var bar = Items.Count > Rows;
    var w = r.Width - (bar ? ScrollbarSize : 0);
    for (var i = 0; i < Rows && first + i < Items.Count; i++) {
      var row = new Rectangle(r.X, r.Y + i * RowHeight, w, RowHeight);
      if (first + i == SelectedIndex) g.DrawRectangle(row, SelectionColor);
      Write(g, Items[first + i].DisplayText, Rectangle.Inflate(row, -4, 0),
            TextAlignment.VerticalCenter | TextAlignment.SingleLine);
    }
    if (bar) {
      g.DrawRectangle(Bar, Color.FromArgb(60, 0, 0, 0));
      var h = Math.Max(Bar.Height * Rows / Items.Count, 8);
      var y = Bar.Y + (Bar.Height - h) * first / Math.Max(Items.Count - Rows, 1);
      g.DrawRectangle(new RectangleF(Bar.X + 2, y, Bar.Width - 4, h), Color.FromArgb(160, 255, 255, 255));
    }
    if (Border) Border3D(g, r, true);
  }
}

public partial class Scrollbar {
  internal override void OnDragging(MouseEventArgs e) {
    if (pDownOn != 1 || pHandleBarSize <= 0) return;
    var p = e.PixelLocation;
    var at = (bHorizontal ? p.X - pButtonRectMinus.Right : p.Y - pButtonRectMinus.Bottom) - pMouseOffset;
    var room = Math.Max(pHandleBarSize - pGrabHandleSize, 1);
    Value = MinValue + (int)Math.Round(at / (float)room * (MaxValue - MinValue));
  }
  protected override void OnPaint(GraphicsEventArgs e) {
    base.OnPaint(e);
    var g = e.Graphics;
    pButtonRectMinus.Location = ScreenRect.Location;
    UpdateBarLayout();
    void Part(Rectangle r, string text, int which) {
      g.DrawRectangle(r, Color.FromArgb(90, 255, 255, 255));
      if (pDownOn == which) g.DrawRectangle(r, pDownColor);
      Border3D(g, r, pDownOn == which);
      if (text != null) Write(g, text, r, TextAlignment.VerticalCenter | TextAlignment.Center);
    }
    Part(pButtonRectMinus, bHorizontal ? "<" : "˄", 2);
    Part(pButtonRectPlus, bHorizontal ? ">" : "˅", 3);
    if (pHasGrabHandle) Part(pButtonRectGrabHandle, null, 1);
  }
}

public partial class ColorDialog {
  protected override void OnPaint(GraphicsEventArgs e) {
    base.OnPaint(e);
    var g = e.Graphics;
    if (bSwatchesVisible)
      for (var i = 0; i < ColorIndex.colary.Length; i++) {
        var r = GetColorRect(i);
        r.Location = PointToScreen(r.Location);
        g.DrawRectangle(r, Color.FromArgb(unchecked((int)(ColorIndex.colary[i] | 0xFF000000))));
        if (i == SelectedColorID) Border3D(g, r, false);
      }
    var at = PointToScreen(new Point(ColCols * ColSize + 16, 8));
    g.DrawRectangle(new RectangleF(at.X, at.Y, 48, 48), SelectedColorRGB);
  }
}

}  // namespace GTA.Forms
