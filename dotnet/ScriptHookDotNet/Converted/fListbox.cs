using System;
using System.IO;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.ComponentModel;
namespace GTA {
namespace Forms {
public partial struct ListboxItem : System.IEquatable<ListboxItem> {
private System.Object pValue;
private String pDisplayText;
public ListboxItem(System.Object Value, String DisplayText) {
pValue= Value;
pDisplayText= DisplayText;
}
public ListboxItem(System.Object Value) {
pValue= Value;
pDisplayText= String.Empty;
}
public System.Object Value {
get {
return pValue;
}
}
public String DisplayText {
get {
if(((object)(pDisplayText)!= null)&& (pDisplayText.Length> 0))return pDisplayText;
if(((object)(pValue)== null))return "{NULL}";
return pValue.ToString();
}
}
public bool Equals(ListboxItem other) {
if(((object)(other)== null))return false;
if(((object)(pValue)== null))return ((object)(other.pValue)== null);
if(((object)(other.pValue)== null))return false;
return pValue.Equals(other.pValue);
}
}
public partial class Listbox : GTA.Forms.Control {
public partial class ItemCollection : @base.Collection<ListboxItem> {
public void Add(System.Object Value, String DisplayText) {
base.Add(new ListboxItem(Value, DisplayText));
}
public void Add(System.Object Value) {
base.Add(new ListboxItem(Value));
}
public void Remove(System.Object Value) {
for(int i= Count-1; i>=0; i--){
if(((object)(this[i].Value)== null))if(((object)(Value)== null))RemoveAt(i);
else if(this[i].Value.Equals(Value))RemoveAt(i);
}
}
public int IndexOf(System.Object Value) {
if(((object)(Value)== null)){
for(int i= 0; i<Count; i++){
if(((object)(this[i].Value)== null))return i;
}
}
else {
for(int i= 0; i<Count; i++){
if(Value.Equals(this[i].Value))return i;
}
}
return -1;
}
}
private ItemCollection pItems;
private bool pBorder;
private int pSelectedIndex;
private int pScrollbarSize;
private System.Drawing.Color pSelectionColor;
public Listbox() {
BackColor= System.Drawing.Color.FromArgb(50, 255, 255, 255);
pSelectionColor= System.Drawing.Color.FromArgb(127, 48, 64, 192);
pBorder= true;
pSelectedIndex= -1;
pScrollbarSize= 16;
}
public event EventHandler SelectedIndexChanged;
protected override void OnResize(EventArgs e) {
base.OnResize(e);
}
protected virtual void OnSelectedIndexChanged(EventArgs e) {
SelectedIndexChanged?.Invoke(this, e);
}
protected override System.Drawing.Size DefaultSize {
get {
return new System.Drawing.Size(128, 128);
}
}
public ItemCollection Items {
get {
if(((object)(pItems)== null))pItems= new ItemCollection();
return pItems;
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
public int ScrollbarSize {
get {
return pScrollbarSize;
}
set {
if(pScrollbarSize== value)return ;
pScrollbarSize= value;
}
}
public System.Drawing.Color SelectionColor {
get {
return pSelectionColor;
}
set {
pSelectionColor= value;
}
}
public int SelectedIndex {
get {
return pSelectedIndex;
}
set {
if(pSelectedIndex== value)return ;
pSelectedIndex= value;
OnSelectedIndexChanged(EventArgs.Empty);
}
}
public ListboxItem SelectedItem {
get {
if((pSelectedIndex<0)|| (pSelectedIndex>=Items.Count))return new ListboxItem();
return Items[pSelectedIndex];
}
}
public System.Object SelectedValue {
get {
return SelectedItem.Value;
}
set {
SelectedIndex= Items.IndexOf(value);
}
}
}
}
}
