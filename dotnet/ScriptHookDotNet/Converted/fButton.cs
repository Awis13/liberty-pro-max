using System;
using System.IO;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.ComponentModel;
namespace GTA {
namespace Forms {
public partial class Button : GTA.Forms.Control {
private System.Drawing.Color pDownColor;
public Button() {
pDownColor= System.Drawing.Color.FromArgb(50, 0, 0, 0);
}
protected internal override void OnMouseDown(GTA.MouseEventArgs e) {
base.OnMouseDown(e);
}
protected internal override void OnDragRelease(GTA.MouseEventArgs e) {
base.OnDragRelease(e);
}
protected internal override void OnClick(GTA.MouseEventArgs e) {
if(e.Button!= System.Windows.Forms.MouseButtons.Left)return ;
base.OnClick(e);
}
protected override System.Drawing.Size DefaultSize {
get {
return new System.Drawing.Size(128, 32);
}
}
}
}
}
