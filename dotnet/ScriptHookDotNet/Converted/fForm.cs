using System;
using System.IO;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.ComponentModel;
namespace GTA {
namespace Forms {
public partial class Form : GTA.Forms.Control {
private GTA.Script pScript;
private System.Drawing.Color pTitleBackColor;
private GTA.Font pSymbolFont;
private int pTitleSize;
private int pBorder;
private System.Windows.Forms.DialogResult pDialogResult;
private bool pBlockVisibleChanged;
private FormStartPosition pStartPosition;
private bool bDragClose;
private bool bDragTitle;
private System.Drawing.Point pDragOffset;
private System.Drawing.Color pDisabledBackColor;
private System.Drawing.Color pDisabledTitleColor;
private System.Drawing.Color pDisabledFontColor;
private Button pAcceptButton;
private Button pCancelButton;
private void AcceptButton_Click(System.Object sender, MouseEventArgs e) {
DialogResult= System.Windows.Forms.DialogResult.OK;
Close();
}
private void CancelButton_Click(System.Object sender, MouseEventArgs e) {
DialogResult= System.Windows.Forms.DialogResult.Cancel;
Close();
}
public event EventHandler Closed;
public event EventHandler Opened;
internal override void InitEarlyValues() {
base.InitEarlyValues();
pTitleBackColor= System.Drawing.Color.FromArgb(150, 77, 109, 243);
BackColor= System.Drawing.Color.FromArgb(150, 200, 200, 200);
pSymbolFont= new GTA.Font(DefaultFont);
TitleSize= 24;
pBorder= 2;
}
internal GTA.Script Script {
get {
return pScript;
}
}
protected override void OnVisibleChanged(EventArgs e) {
if(pBlockVisibleChanged)return ;
base.OnVisibleChanged(e);
GTA.Forms.FormHost fh= pScript?.FormHost;
if(((object)(fh)== null))return ;
if(Visible){
switch(StartPosition){
case FormStartPosition.CenterScreen: {
Location= new System.Drawing.Point((GTA.Game.Resolution.Width-Size.Width)/2, (GTA.Game.Resolution.Height-Size.Height)/2);
break;
}
case FormStartPosition.Random: {
System.Drawing.Point max= new System.Drawing.Point(GTA.Game.Resolution.Width-Size.Width, GTA.Game.Resolution.Height-Size.Height);
if(max.X> 0)max.X= Random.Shared.Next(0, max.X);
else max.X= 0;
if(max.Y> 0)max.Y= Random.Shared.Next(0, max.Y);
else max.Y= 0;
Location= max;
break;
}
default: {
break;
}
}
pDialogResult= System.Windows.Forms.DialogResult.None;
fh.Add(this);
Opened?.Invoke(this, e);
}
else {
bDragClose= false;
bDragTitle= false;
fh.Remove(this);
Closed?.Invoke(this, e);
}
}
protected virtual void OnClosed(EventArgs e) {
Closed?.Invoke(this, e);
}
protected virtual void OnOpened(EventArgs e) {
Opened?.Invoke(this, e);
}
protected override System.Drawing.Size DefaultSize {
get {
return new System.Drawing.Size(640, 480);
}
}
protected value.Resources Resources {
get {
return pScript.Resources;
}
}
protected internal override void OnMouseDown(GTA.MouseEventArgs e) {
System.Drawing.Point pos= PointToClient(e.PixelLocation);
if(pos.Y<0){
if(pos.X>(Width-TitleSize)){
bDragClose= true;
bDragTitle= false;
}
else {
bDragClose= false;
bDragTitle= true;
pDragOffset= Helper.SubtractPoint(e.PixelLocation, Location);
}
return ;
}
else {
bDragClose= false;
bDragTitle= false;
}
base.OnMouseDown(e);
}
protected internal override void OnDragRelease(GTA.MouseEventArgs e) {
System.Drawing.Point pos= PointToClient(e.PixelLocation);
if(pos.Y<=0){
if(pos.X>(Width-TitleSize)){
if(bDragClose){
Close();
return ;
}
}
}
bDragClose= false;
bDragTitle= false;
base.OnDragRelease(e);
}
public Form() {
pDialogResult= System.Windows.Forms.DialogResult.None;
pBlockVisibleChanged= true;
Visible= false;
pBlockVisibleChanged= false;
pStartPosition= FormStartPosition.Random;
bDragClose= false;
bDragTitle= false;
pDisabledBackColor= System.Drawing.Color.FromArgb(150, 0, 0, 0);
pDisabledTitleColor= System.Drawing.Color.FromArgb(200, 0, 0, 0);
pDisabledFontColor= System.Drawing.Color.FromArgb(255, 128, 128, 128);
Name= this.GetType().Name;
pScript= Manager.CurrentScript;
}
public System.Drawing.Color TitleBackColor {
get {
return pTitleBackColor;
}
set {
pTitleBackColor= value;
}
}
public int TitleSize {
get {
return pTitleSize;
}
set {
pTitleSize= value;
if(value> 4)pSymbolFont= new GTA.Font(pSymbolFont, ((float)(value-4)), FontScaling.Pixel);
}
}
public FormStartPosition StartPosition {
get {
return pStartPosition;
}
set {
pStartPosition= value;
}
}
public System.Windows.Forms.DialogResult DialogResult {
get {
return pDialogResult;
}
set {
pDialogResult= value;
}
}
public override System.Drawing.Rectangle ClientRectangle {
get {
return new System.Drawing.Rectangle(pBorder, pTitleSize+pBorder, Size.Width-pBorder-pBorder, Size.Height-pTitleSize-pBorder-pBorder);
}
}
public Button AcceptButton {
get {
return pAcceptButton;
}
set {
if(System.Object.ReferenceEquals(pAcceptButton, value))return ;
if(((object)(pAcceptButton)!= null))pAcceptButton.Click-=new MouseEventHandler(this.AcceptButton_Click);
pAcceptButton= value;
if(((object)(pAcceptButton)!= null))pAcceptButton.Click+=new MouseEventHandler(this.AcceptButton_Click);
}
}
public Button CancelButton {
get {
return pCancelButton;
}
set {
if(System.Object.ReferenceEquals(pCancelButton, value))return ;
if(((object)(pCancelButton)!= null))pCancelButton.Click-=new MouseEventHandler(this.CancelButton_Click);
pCancelButton= value;
if(((object)(pCancelButton)!= null))pCancelButton.Click+=new MouseEventHandler(this.CancelButton_Click);
}
}
public void Close() {
if(DialogResult== System.Windows.Forms.DialogResult.None)DialogResult= System.Windows.Forms.DialogResult.Cancel;
Visible= false;
}
public void Show() {
Visible= true;
}
public System.Windows.Forms.DialogResult ShowDialog() {
GTA.Forms.FormHost fh= pScript?.FormHost;
if(((object)(fh)== null))return System.Windows.Forms.DialogResult.None;
Show();
while(Visible){
GTA.Game.WaitInCurrentScript(0);
}
return DialogResult;
}
}
}
}
