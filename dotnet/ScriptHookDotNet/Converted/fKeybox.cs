using System;
using System.IO;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.ComponentModel;
namespace GTA {
namespace Forms {
public partial class Keybox : GTA.Forms.Control {
private System.Windows.Forms.Keys pSelectedKey;
private System.Windows.Forms.Keys pCurrentKey;
private bool bAwaitKey;
public event GTA.KeyEventHandler SelectedKeyChanged;
protected internal override void OnClick(GTA.MouseEventArgs e) {
if(bAwaitKey)return ;
if(e.Button== System.Windows.Forms.MouseButtons.Left){
bAwaitKey= true;
pCurrentKey= System.Windows.Forms.Keys.None;
}
else if(e.Button== System.Windows.Forms.MouseButtons.Right){
SelectedKey= System.Windows.Forms.Keys.None;
}
}
protected internal override void OnKeyDown(GTA.KeyEventArgs e) {
if(bAwaitKey){
pCurrentKey= e.KeyWithModifiers;
}
base.OnKeyDown(e);
}
protected internal override void OnKeyUp(GTA.KeyEventArgs e) {
if(bAwaitKey&& (pCurrentKey!= System.Windows.Forms.Keys.None)){
SelectedKey= pCurrentKey;
bAwaitKey= false;
}
base.OnKeyDown(e);
}
protected virtual void OnSelectedKeyChanged(GTA.KeyEventArgs e) {
SelectedKeyChanged?.Invoke(this, e);
}
protected override System.Drawing.Size DefaultSize {
get {
return new System.Drawing.Size(192, 32);
}
}
public Keybox() {
BackColor= System.Drawing.Color.FromArgb(50, 255, 255, 255);
pSelectedKey= System.Windows.Forms.Keys.None;
bAwaitKey= false;
}
public System.Windows.Forms.Keys SelectedKey {
get {
return pSelectedKey;
}
set {
if(pSelectedKey== value)return ;
pSelectedKey= value;
OnSelectedKeyChanged(new GTA.KeyEventArgs(value));
}
}
}
}
}
