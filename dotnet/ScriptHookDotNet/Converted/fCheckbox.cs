using System;
using System.IO;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.ComponentModel;
namespace GTA {
namespace Forms {
public partial class Checkbox : GTA.Forms.Control {
private System.Drawing.Color pCheckColor;
private bool bChecked;
public event EventHandler CheckedChanged;
protected internal override void OnMouseDown(GTA.MouseEventArgs e) {
base.OnMouseDown(e);
}
internal virtual void OnCheckedChanged(EventArgs e) {
CheckedChanged?.Invoke(this, e);
}
protected override System.Drawing.Size DefaultSize {
get {
return new System.Drawing.Size(128, 32);
}
}
public Checkbox() {
pCheckColor= System.Drawing.Color.FromArgb(240, 48, 64, 192);
bChecked= false;
}
public System.Drawing.Color CheckColor {
get {
return pCheckColor;
}
set {
pCheckColor= value;
}
}
public bool Checked {
get {
return bChecked;
}
set {
if(bChecked== value)return ;
bChecked= value;
OnCheckedChanged(EventArgs.Empty);
}
}
}
}
}
