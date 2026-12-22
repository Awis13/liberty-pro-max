using System;
using System.IO;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.ComponentModel;
namespace GTA {
namespace Forms {
public partial class Scrollbar : GTA.Forms.Control {
private System.Drawing.Color pDownColor;
private int pValue;
private int pMinValue;
private int pMaxContentValue;
private int pContentSize;
private int pDownOn;
private int pWasDownOn;
private int pMouseOffset;
private bool bHorizontal;
private bool pHasGrabHandle;
private int pLongSideSize;
private int pShortSideSize;
private int pButtonSize;
private int pHandleBarSize;
private int pGrabHandleSize;
private int pGrabHandleOffset;
private static int pGrabHandleMargin= 2;
private System.Drawing.Rectangle pButtonRectMinus;
private System.Drawing.Rectangle pButtonRectPlus;
private System.Drawing.Rectangle pButtonRectGrabHandle;
private System.Drawing.Rectangle pSpaceRectMinus;
private System.Drawing.Rectangle pSpaceRectPlus;
public Scrollbar() {
pDownColor= System.Drawing.Color.FromArgb(30, 0, 0, 0);
pDownOn= 0;
pValue= 1;
pMinValue= 1;
pMaxContentValue= 100;
pContentSize= 10;
}
public int MinValue {
get {
return pMinValue;
}
set {
pMinValue= value;
if(pValue<value)Value= value;
}
}
public int MaxContentValue {
get {
return pMaxContentValue;
}
set {
pMaxContentValue= value;
if(pValue> MaxValue)Value= MaxValue;
}
}
public int MaxValue {
get {
return pMaxContentValue-pContentSize+1;
}
set {
pMaxContentValue= value+pContentSize-1;
if(pValue> value)Value= value;
}
}
public int ContentSize {
get {
return pContentSize;
}
set {
if(value<1)value= 1;
pContentSize= value;
if(pValue> MaxValue)Value= MaxValue;
}
}
public int Value {
get {
return pValue;
}
set {
if(value<pMinValue)value= pMinValue;
if(value> MaxValue)value= MaxValue;
if(pValue== value)return ;
pValue= value;
OnValueChanged(EventArgs.Empty);
}
}
public event EventHandler ValueChanged;
protected internal override void OnMouseDown(GTA.MouseEventArgs e) {
if(e.Button== System.Windows.Forms.MouseButtons.Left){
System.Drawing.Point pos= e.PixelLocation;
if(pButtonRectMinus.Contains(pos)){
pDownOn= 2;
pWasDownOn= 2;
}
else if(pButtonRectPlus.Contains(pos)){
pDownOn= 3;
pWasDownOn= 3;
}
else if(pHasGrabHandle){
if(pButtonRectGrabHandle.Contains(pos)){
pDownOn= 1;
pWasDownOn= 1;
if(bHorizontal)pMouseOffset= pos.X-pButtonRectGrabHandle.X;
else pMouseOffset= pos.Y-pButtonRectGrabHandle.Y;
}
else if(pSpaceRectMinus.Contains(pos)){
Value-=LargeChange;
}
else if(pSpaceRectPlus.Contains(pos)){
Value+=LargeChange;
}
}
}
base.OnMouseDown(e);
}
protected internal override void OnDragRelease(GTA.MouseEventArgs e) {
pDownOn= 0;
base.OnDragRelease(e);
}
protected internal override void OnClick(GTA.MouseEventArgs e) {
if(e.Button== System.Windows.Forms.MouseButtons.Left){
System.Drawing.Point pos= e.PixelLocation;
if((pWasDownOn== 2)&& pButtonRectMinus.Contains(pos)){
Value-=SmallChange;
}
else if((pWasDownOn== 3)&& pButtonRectPlus.Contains(pos)){
Value+=SmallChange;
}
}
base.OnClick(e);
}
protected virtual void OnValueChanged(EventArgs e) {
ValueChanged?.Invoke(this, e);
}
protected override System.Drawing.Size DefaultSize {
get {
return new System.Drawing.Size(16, 128);
}
}
private bool HasSpaceRectMinus {
get {
if(!pHasGrabHandle)return false;
if(bHorizontal)return (pSpaceRectMinus.Width> 0);
else return (pSpaceRectMinus.Height> 0);
}
}
private bool HasSpaceRectPlus {
get {
if(!pHasGrabHandle)return false;
if(bHorizontal)return (pSpaceRectPlus.Width> 0);
else return (pSpaceRectPlus.Height> 0);
}
}
private int SmallChange {
get {
return 1;
}
}
private int LargeChange {
get {
if(pContentSize<=1)return 1;
return (pContentSize-1);
}
}
private void UpdateBarLayout() {
bHorizontal= Size.Width> Size.Height;
if(bHorizontal){
pLongSideSize= Size.Width;
pShortSideSize= Size.Height;
}
else {
pLongSideSize= Size.Height;
pShortSideSize= Size.Width;
}
pHasGrabHandle= (pLongSideSize>(pShortSideSize*2));
if(pHasGrabHandle){
pButtonSize= pShortSideSize;
pHandleBarSize= pLongSideSize-(pButtonSize*2);
pGrabHandleSize= ((int)((((float)(ContentSize))/((float)(MaxContentValue-MinValue)))*((float)(pHandleBarSize-pGrabHandleMargin*2))));
if(pGrabHandleSize<8)pGrabHandleSize= 8;
pGrabHandleOffset= pGrabHandleMargin+((int)((((float)(Value-MinValue))/((float)(MaxValue-MinValue)))*((float)(pHandleBarSize-pGrabHandleSize-pGrabHandleMargin*2))));
}
else {
pButtonSize= pLongSideSize/2;
pHandleBarSize= 0;
pButtonRectGrabHandle= new System.Drawing.Rectangle();
pSpaceRectMinus= new System.Drawing.Rectangle();
pSpaceRectPlus= new System.Drawing.Rectangle();
pGrabHandleSize= 0;
pGrabHandleOffset= 0;
}
if(bHorizontal){
pButtonRectMinus.Height= pShortSideSize;
pButtonRectMinus.Width= pButtonSize;
pButtonRectPlus.Y= pButtonRectMinus.Y;
pButtonRectPlus.X= pButtonRectMinus.X+(pLongSideSize-pButtonSize);
pButtonRectPlus.Height= pShortSideSize;
pButtonRectPlus.Width= pButtonSize;
if(pHasGrabHandle){
pButtonRectGrabHandle.Height= pShortSideSize;
pButtonRectGrabHandle.Width= pGrabHandleSize;
pButtonRectGrabHandle.Y= pButtonRectMinus.Y;
pButtonRectGrabHandle.X= pButtonRectMinus.Right+pGrabHandleOffset;
pSpaceRectMinus.Y= pButtonRectMinus.Y;
pSpaceRectMinus.X= pButtonRectMinus.Right;
pSpaceRectMinus.Height= pShortSideSize;
pSpaceRectMinus.Width= pButtonRectGrabHandle.X-pSpaceRectMinus.X;
pSpaceRectPlus.Y= pButtonRectMinus.Y;
pSpaceRectPlus.X= pButtonRectGrabHandle.Right;
pSpaceRectPlus.Height= pShortSideSize;
pSpaceRectPlus.Width= pButtonRectPlus.X-pSpaceRectPlus.X;
}
}
else {
pButtonRectMinus.Width= pShortSideSize;
pButtonRectMinus.Height= pButtonSize;
pButtonRectPlus.X= pButtonRectMinus.X;
pButtonRectPlus.Y= pButtonRectMinus.Y+(pLongSideSize-pButtonSize);
pButtonRectPlus.Width= pShortSideSize;
pButtonRectPlus.Height= pButtonSize;
if(pHasGrabHandle){
pButtonRectGrabHandle.Width= pShortSideSize;
pButtonRectGrabHandle.Height= pGrabHandleSize;
pButtonRectGrabHandle.X= pButtonRectMinus.X;
pButtonRectGrabHandle.Y= pButtonRectMinus.Bottom+pGrabHandleOffset;
pSpaceRectMinus.X= pButtonRectMinus.X;
pSpaceRectMinus.Y= pButtonRectMinus.Bottom;
pSpaceRectMinus.Width= pShortSideSize;
pSpaceRectMinus.Height= pButtonRectGrabHandle.Y-pSpaceRectMinus.Y;
pSpaceRectPlus.X= pButtonRectMinus.X;
pSpaceRectPlus.Y= pButtonRectGrabHandle.Bottom;
pSpaceRectPlus.Width= pShortSideSize;
pSpaceRectPlus.Height= pButtonRectPlus.Y-pSpaceRectPlus.Y;
}
}
}
}
}
}
