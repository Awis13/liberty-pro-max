using System;
using System.IO;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.ComponentModel;
namespace GTA {
namespace Forms {
public partial class Textbox : GTA.Forms.Control {
private int pMaxLength;
private bool pBorder;
public Textbox() {
BackColor= System.Drawing.Color.FromArgb(50, 255, 255, 255);
pMaxLength= -1;
pBorder= true;
}
protected override System.Drawing.Size DefaultSize {
get {
return new System.Drawing.Size(128, 32);
}
}
public bool Border {
get {
return pBorder;
}
set {
pBorder= value;
}
}
public int MaxLength {
get {
return pMaxLength;
}
set {
pMaxLength= value;
}
}
}
}
}
