using System;
using System.IO;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.ComponentModel;
namespace GTA {
namespace Forms {
public abstract partial class Control : System.ComponentModel.Component {
private String pName;
private GTA.Font pFont;
private System.Drawing.Point pLocation;
private System.Drawing.Size pSize;
private ControlCollection pControls;
private Control pParent;
private System.Drawing.Color pBackColor;
private System.Drawing.Color pBorderColorLight;
private System.Drawing.Color pBorderColorDark;
private System.Drawing.Color pForeColor;
private static GTA.Font pDefaultFont;
protected static GTA.Font DefaultFont {
get {
if(((object)(pDefaultFont)== null))pDefaultFont= new GTA.Font(16.0f, FontScaling.Pixel);
return pDefaultFont;
}
}
internal String pText;
internal bool bVisible;
internal System.Drawing.Color BorderColorLight {
get {
return pBorderColorLight;
}
set {
pBorderColorLight= value;
}
}
internal System.Drawing.Color BorderColorDark {
get {
return pBorderColorDark;
}
set {
pBorderColorDark= value;
}
}
internal virtual void InitEarlyValues() {
}
public event EventHandler VisibleChanged;
public event EventHandler GotFocus;
public event GTA.GraphicsEventHandler Paint;
public event GTA.MouseEventHandler MouseDown;
public event GTA.MouseEventHandler MouseUp;
public event GTA.MouseEventHandler Click;
public event GTA.KeyEventHandler KeyDown;
public event GTA.KeyEventHandler KeyUp;
protected virtual void OnVisibleChanged(EventArgs e) {
VisibleChanged?.Invoke(this, e);
}
protected virtual void OnResize(EventArgs e) {
}
protected virtual void OnTextChanged(EventArgs e) {
}
protected virtual System.Drawing.Size DefaultSize {
get {
return new System.Drawing.Size(64, 64);
}
}
protected internal virtual void OnMouseDown(GTA.MouseEventArgs e) {
MouseDown?.Invoke(this, e);
}
protected internal virtual void OnMouseUp(GTA.MouseEventArgs e) {
MouseUp?.Invoke(this, e);
}
protected internal virtual void OnClick(GTA.MouseEventArgs e) {
Click?.Invoke(this, e);
}
protected internal virtual void OnDragRelease(GTA.MouseEventArgs e) {
}
protected internal virtual void OnKeyDown(GTA.KeyEventArgs e) {
KeyDown?.Invoke(this, e);
}
protected internal virtual void OnKeyUp(GTA.KeyEventArgs e) {
KeyUp?.Invoke(this, e);
}
protected internal virtual void OnGotFocus(EventArgs e) {
GotFocus?.Invoke(this, e);
}
public Control() {
bVisible= true;
pName= String.Empty;
pControls= new ControlCollection(this);
pBackColor= System.Drawing.Color.FromArgb(0, 200, 200, 200);
pForeColor= System.Drawing.Color.FromArgb(255, 255, 255, 255);
pLocation= new System.Drawing.Point(0, 0);
pBorderColorLight= System.Drawing.Color.FromArgb(100, 255, 255, 255);
pBorderColorDark= System.Drawing.Color.FromArgb(100, 0, 0, 0);
InitEarlyValues();
pSize= DefaultSize;
}
public String Name {
get {
return pName;
}
set {
pName= value;
}
}
public String Text {
get {
if(((object)(pText)== null))return Name;
return pText;
}
set {
if((Text== value)&& (((object)(Text)== null)== ((object)(value)== null)))return ;
pText= value;
OnTextChanged(EventArgs.Empty);
}
}
public bool Visible {
get {
return bVisible;
}
set {
if(bVisible== value)return ;
bVisible= value;
OnVisibleChanged(EventArgs.Empty);
}
}
public System.Drawing.Point Location {
get {
return pLocation;
}
set {
pLocation= value;
}
}
public System.Drawing.Size Size {
get {
return pSize;
}
set {
pSize= value;
OnResize(EventArgs.Empty);
}
}
public int Width {
get {
return pSize.Width;
}
set {
Size= new System.Drawing.Size(value, pSize.Height);
}
}
public int Height {
get {
return pSize.Height;
}
set {
Size= new System.Drawing.Size(pSize.Width, value);
}
}
public virtual System.Drawing.Rectangle ClientRectangle {
get {
return new System.Drawing.Rectangle(0, 0, pSize.Width, pSize.Height);
}
}
public ControlCollection Controls {
get {
return pControls;
}
}
public Control Parent {
get {
return pParent;
}
set {
if(System.Object.ReferenceEquals(value, pParent))return ;
if(((object)(pParent)!= null))pParent.Controls.Remove(this);
pParent= value;
pParent.Controls.Add(this);
}
}
public Form ParentForm {
get {
return null;
}
}
public GTA.Font Font {
get {
if(((object)(pFont)== null)){
if(((object)(pParent)!= null)){
pFont= new GTA.Font(pParent.Font);
}
else {
pFont= new GTA.Font(DefaultFont);
}
}
return pFont;
}
set {
pFont= value;
}
}
public System.Drawing.Color BackColor {
get {
return pBackColor;
}
set {
pBackColor= value;
}
}
public float Transparency {
get {
return (((float)(255-pBackColor.A))/255.0f);
}
set {
if(value<0.0f)value= 0.0f;
if(value> 1.0f)value= 1.0f;
pBackColor= System.Drawing.Color.FromArgb((255-((int)(value*255.0f))), pBackColor);
}
}
public System.Drawing.Color ForeColor {
get {
return pForeColor;
}
set {
pForeColor= value;
}
}
public System.Drawing.Point PointToClient(System.Drawing.Point ScreenPoint) {
if(((object)(Parent)!= null))ScreenPoint= Parent.PointToClient(ScreenPoint);
return Helper.SubtractPoint(Helper.SubtractPoint(ScreenPoint, Location), ClientRectangle.Location);
}
public System.Drawing.Point PointToScreen(System.Drawing.Point ClientPoint) {
System.Drawing.Point loc= Helper.AddPoint(Helper.AddPoint(Location, ClientRectangle.Location), ClientPoint);
if(((object)(Parent)== null))return loc;
return Parent.PointToScreen(loc);
}
public System.Drawing.Rectangle RectangleToClient(System.Drawing.Rectangle ScreenRect) {
return new System.Drawing.Rectangle(PointToClient(ScreenRect.Location), ScreenRect.Size);
}
public System.Drawing.Rectangle RectangleToScreen(System.Drawing.Rectangle ClientRect) {
return new System.Drawing.Rectangle(PointToScreen(ClientRect.Location), ClientRect.Size);
}
public bool isPointInside(System.Drawing.Point ScreenPoint, bool NotWhenInSubcontrol) {
return true;
}
public Control GetControlAt(System.Drawing.Point ScreenPoint) {
return this;
}
}
public partial class ControlCollection : @base.ReadOnlyCollection<Control> {
private Control pParent;
private bool ContainsName(String Name) {
for(int i= 0; i<Count; i++){
if(Name.Equals(this[i].Name, StringComparison.InvariantCultureIgnoreCase))return true;
}
return false;
}
private String GetDefaultName(String TypeName) {
int id= 0;
String NewName= default;
do{
id++;
NewName= TypeName+id.ToString();
}
while(ContainsName(NewName));
return NewName;
}
private void AfterAdd(Control item) {
item.Parent= pParent;
if(item.Name.Length== 0)item.Name= GetDefaultName(item.GetType().Name);
}
internal ControlCollection(Control Parent) {
pParent= Parent;
}
protected override bool isReadOnly() {
return false;
}
public Control Parent {
get {
return pParent;
}
}
public void Add(Control item) {
if(((object)(item)== null))return ;
if(Contains(item))return ;
pAdd(item);
AfterAdd(item);
}
public void AddRange(System.Collections.Generic.IEnumerable<Control> collection) {
foreach(Control c in collection){
Add(c);
}
}
public void Insert(int index, Control item) {
if(((object)(item)== null))return ;
if(Contains(item))return ;
pInsert(index, item);
AfterAdd(item);
}
public bool Remove(Control item) {
if(((object)(item)== null))return false;
if(!pRemove(item))return false;
item.Parent= null;
return true;
}
public void RemoveAt(int index) {
Remove(this[index]);
}
public void Clear() {
for(int i= Count-1; i>=0; i--){
Remove(this[i]);
}
pClear();
}
}
}
}
