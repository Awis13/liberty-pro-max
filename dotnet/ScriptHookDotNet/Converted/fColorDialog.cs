using System;
using System.IO;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.ComponentModel;
namespace GTA {
namespace Forms {
public partial class ColorDialog : GTA.Forms.Form {
private System.Drawing.Color pSelectedColorRGB;
private int pSelectedColorID;
private bool pBlockChange;
private bool bSwatchesVisible;
private bool pAllowScrollbars;
private bool pAllowAlpha;
private int GetColorIdAt(System.Drawing.Point pt) {
pt.X-=8;
pt.Y-=8;
if((pt.X<0)|| (pt.X>(ColSize*ColCols))|| (pt.Y<0))return -1;
int ID= ((pt.Y/ColSize)*ColCols)+(pt.X/ColSize);
if(ID>=GTA.ColorIndex.colary.Length)return -1;
return ID;
}
private System.Drawing.Rectangle GetColorRect(int ID) {
if(ID<0)return new System.Drawing.Rectangle();
System.Drawing.Rectangle rect= default;
rect.X= 8+(ID%ColCols)*ColSize;
rect.Y= 8+(ID/ColCols)*ColSize;
rect.Width= ColSize;
rect.Height= ColSize;
return rect;
}
private static int ColSize= 16;
private static int ColCols= 16;
private static int ColRows= 9;
private Scrollbar scrR;
private Scrollbar scrG;
private Scrollbar scrB;
private Scrollbar scrA;
private Button butOK;
private Button butCancel;
private Button butSwitch;
private void InitializeComponent() {
int x= ColCols*ColSize+8*2;
int y= 24+56+8;
scrR= new GTA.Forms.Scrollbar();
scrR.Location= new System.Drawing.Point(32, 8);
scrR.Size= new System.Drawing.Size(ColCols*ColSize-24, 24);
scrR.ContentSize= 25;
scrR.MinValue= 0;
scrR.MaxValue= 255;
scrR.Value= pSelectedColorRGB.R;
scrR.BackColor= System.Drawing.Color.FromArgb(64, 255, 0, 0);
scrR.Visible= false;
Controls.Add(scrR);
scrR.ValueChanged+=new EventHandler(this.ScrollbarChanged);
scrG= new GTA.Forms.Scrollbar();
scrG.Location= new System.Drawing.Point(32, 8+32);
scrG.Size= new System.Drawing.Size(ColCols*ColSize-24, 24);
scrG.ContentSize= 25;
scrG.MinValue= 0;
scrG.MaxValue= 255;
scrG.Value= pSelectedColorRGB.G;
scrG.BackColor= System.Drawing.Color.FromArgb(64, 0, 255, 0);
scrG.Visible= false;
Controls.Add(scrG);
scrG.ValueChanged+=new EventHandler(this.ScrollbarChanged);
scrB= new GTA.Forms.Scrollbar();
scrB.Location= new System.Drawing.Point(32, 8+32*2);
scrB.Size= new System.Drawing.Size(ColCols*ColSize-24, 24);
scrB.ContentSize= 25;
scrB.MinValue= 0;
scrB.MaxValue= 255;
scrB.Value= pSelectedColorRGB.B;
scrB.BackColor= System.Drawing.Color.FromArgb(64, 0, 0, 255);
scrB.Visible= false;
Controls.Add(scrB);
scrB.ValueChanged+=new EventHandler(this.ScrollbarChanged);
scrA= new GTA.Forms.Scrollbar();
scrA.Location= new System.Drawing.Point(32, 8+32*3);
scrA.Size= new System.Drawing.Size(ColCols*ColSize-24, 24);
scrA.ContentSize= 25;
scrA.MinValue= 0;
scrA.MaxValue= 255;
scrA.Value= pSelectedColorRGB.A;
scrA.Visible= false;
Controls.Add(scrA);
scrA.ValueChanged+=new EventHandler(this.ScrollbarChanged);
butCancel= new Button();
butCancel.Text= "Cancel";
butCancel.Size= new System.Drawing.Size(80, 24);
butCancel.Location= new System.Drawing.Point(ClientRectangle.Size-butCancel.Size-new System.Drawing.Size(8, 8));
Controls.Add(butCancel);
butOK= new Button();
butOK.Text= "OK";
butOK.Size= new System.Drawing.Size(80, 24);
butOK.Location= new System.Drawing.Point(butCancel.Location.X-8-butOK.Size.Width, butCancel.Location.Y);
Controls.Add(butOK);
butSwitch= new Button();
butSwitch.Text= "Scrollbars";
butSwitch.Size= new System.Drawing.Size(butOK.Location.X-16, 24);
butSwitch.Location= new System.Drawing.Point(8, butCancel.Location.Y);
Controls.Add(butSwitch);
butSwitch.Click+=new GTA.MouseEventHandler(this.butSwitch_Click);
AcceptButton= butOK;
CancelButton= butCancel;
}
private void ScrollbarChanged(System.Object sender, EventArgs e) {
if(pBlockChange)return ;
if(bSwatchesVisible)return ;
System.Drawing.Color newcol= System.Drawing.Color.FromArgb(scrA.Value, scrR.Value, scrG.Value, scrB.Value);
if(newcol== pSelectedColorRGB)return ;
pSelectedColorID= -1;
pSelectedColorRGB= newcol;
OnSelectedColorChanged(EventArgs.Empty);
}
private void AdjustScrollbars() {
pBlockChange= true;
scrR.Value= pSelectedColorRGB.R;
scrG.Value= pSelectedColorRGB.G;
scrB.Value= pSelectedColorRGB.B;
pBlockChange= false;
}
private void butSwitch_Click(System.Object sender, GTA.MouseEventArgs e) {
if(bSwatchesVisible)SwitchToScrollbars();
else SwitchToPredefined();
}
public event EventHandler SelectedColorChanged;
protected virtual void OnSelectedColorChanged(EventArgs e) {
SelectedColorChanged?.Invoke(this, e);
}
protected override System.Drawing.Size DefaultSize {
get {
return new System.Drawing.Size(ColCols*ColSize+64+8*3, TitleSize+ColRows*ColSize+28+8*3);
}
}
protected int SelectedColorID {
get {
return pSelectedColorID;
}
set {
if(pSelectedColorID== value)return ;
if((value<0)|| (value>=GTA.ColorIndex.colary.Length))return ;
pSelectedColorID= value;
pSelectedColorRGB= System.Drawing.Color.FromArgb(unchecked((int)(GTA.ColorIndex.colary[value]|0xFF000000)));
AdjustScrollbars();
OnSelectedColorChanged(EventArgs.Empty);
}
}
protected internal override void OnMouseDown(GTA.MouseEventArgs e) {
if(pBlockChange)return ;
if(bSwatchesVisible){
System.Drawing.Point pos= PointToClient(e.PixelLocation);
int ID= GetColorIdAt(pos);
if(ID>=0)SelectedColorID= ID;
}
base.OnMouseDown(e);
}
public ColorDialog() {
pBlockChange= true;
pSelectedColorID= 0;
pSelectedColorRGB= System.Drawing.Color.FromArgb(unchecked((int)(GTA.ColorIndex.colary[pSelectedColorID]|0xFF000000)));
Text= "Select a color...";
InitializeComponent();
pBlockChange= false;
bSwatchesVisible= true;
pAllowScrollbars= true;
pAllowAlpha= true;
}
public System.Drawing.Color SelectedColorRGB {
get {
return pSelectedColorRGB;
}
set {
if(pSelectedColorRGB== value)return ;
pSelectedColorRGB= value;
OnSelectedColorChanged(EventArgs.Empty);
}
}
public GTA.ColorIndex SelectedColorGTA {
get {
return new GTA.ColorIndex(SelectedColorID);
}
set {
SelectedColorID= value.Index;
}
}
public bool AllowScrollbars {
get {
return pAllowScrollbars;
}
set {
pAllowScrollbars= value;
if(!value&& !bSwatchesVisible)SwitchToPredefined();
butSwitch.Visible= value;
}
}
public bool AllowAlpha {
get {
return pAllowAlpha;
}
set {
pAllowAlpha= value;
if(!value)scrA.Value= 255;
scrA.Visible= value;
}
}
public void SwitchToScrollbars() {
if(!bSwatchesVisible)return ;
butSwitch.Text= "Predefined";
bSwatchesVisible= false;
scrR.Visible= true;
scrG.Visible= true;
scrB.Visible= true;
if(pAllowAlpha)scrA.Visible= true;
}
public void SwitchToPredefined() {
if(bSwatchesVisible)return ;
butSwitch.Text= "Scrollbars";
bSwatchesVisible= true;
scrR.Visible= false;
scrG.Visible= false;
scrB.Visible= false;
scrA.Visible= false;
}
}
}
}
