using System;
using System.IO;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.ComponentModel;
namespace GTA {
namespace @base {
public abstract partial class Mouse {
internal Mouse() {
}
public abstract bool Enabled {
get;
set;
}
public abstract System.Drawing.PointF Position {
get;
}
public abstract System.Drawing.PointF Movement {
get;
}
public System.Drawing.Point PositionPixel {
get {
System.Drawing.PointF p= Position;
return new System.Drawing.Point((int)Graphics.ConvertUnitsToPixelX(p.X), (int)Graphics.ConvertUnitsToPixelY(p.Y));
}
}
public System.Drawing.Point MovementPixel {
get {
System.Drawing.PointF m= Movement;
return new System.Drawing.Point((int)Graphics.ConvertUnitsToPixelX(m.X), (int)Graphics.ConvertUnitsToPixelY(m.Y));
}
}
public abstract System.Windows.Forms.MouseButtons PressedButtons {
get;
}
public abstract bool isButtonDown(System.Windows.Forms.MouseButtons Button);
}
}
}
