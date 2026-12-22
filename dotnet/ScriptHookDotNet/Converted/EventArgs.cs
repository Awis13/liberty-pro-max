using System;
using System.IO;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.ComponentModel;
namespace GTA {
public partial class SerializableEventArgs : EventArgs {

}
public delegate void SerializableEventHandler(System.Object sender, SerializableEventArgs e);
public partial class KeyEventArgs : SerializableEventArgs {
private System.Windows.Forms.Keys pKey;
public KeyEventArgs(System.Windows.Forms.Keys Key) {
pKey= Key;
}
public System.Windows.Forms.Keys Key {
get {
return (pKey&System.Windows.Forms.Keys.KeyCode);
}
}
public System.Windows.Forms.Keys KeyWithModifiers {
get {
return pKey;
}
}
public bool Shift {
get {
return ((pKey&System.Windows.Forms.Keys.Shift)!= System.Windows.Forms.Keys.None);
}
}
public bool Control {
get {
return ((pKey&System.Windows.Forms.Keys.Control)!= System.Windows.Forms.Keys.None);
}
}
public bool Alt {
get {
return ((pKey&System.Windows.Forms.Keys.Alt)!= System.Windows.Forms.Keys.None);
}
}
public bool isModifier {
get {
switch(Key){
case System.Windows.Forms.Keys.ShiftKey: return true;
case System.Windows.Forms.Keys.LShiftKey: return true;
case System.Windows.Forms.Keys.RShiftKey: return true;
case System.Windows.Forms.Keys.ControlKey: return true;
case System.Windows.Forms.Keys.LControlKey: return true;
case System.Windows.Forms.Keys.RControlKey: return true;
case System.Windows.Forms.Keys.Menu: return true;
case System.Windows.Forms.Keys.LMenu: return true;
case System.Windows.Forms.Keys.RMenu: return true;
}
return false;
}
}
public System.Windows.Forms.MouseButtons MouseButton {
get {
switch(Key){
case System.Windows.Forms.Keys.LButton: return System.Windows.Forms.MouseButtons.Left;
case System.Windows.Forms.Keys.RButton: return System.Windows.Forms.MouseButtons.Right;
case System.Windows.Forms.Keys.MButton: return System.Windows.Forms.MouseButtons.Middle;
case System.Windows.Forms.Keys.XButton1: return System.Windows.Forms.MouseButtons.XButton1;
case System.Windows.Forms.Keys.XButton2: return System.Windows.Forms.MouseButtons.XButton2;
}
return System.Windows.Forms.MouseButtons.None;
}
}
public bool isMouseButton {
get {
return (MouseButton!= System.Windows.Forms.MouseButtons.None);
}
}
}
public delegate void KeyEventHandler(System.Object sender, KeyEventArgs e);
public partial class MouseEventArgs : SerializableEventArgs {
private bool bMouseVisible;
private System.Windows.Forms.MouseButtons pButton;
private System.Drawing.PointF pLocation;
public MouseEventArgs(bool isMouseVisible, System.Drawing.PointF Location, System.Windows.Forms.MouseButtons Button) {
bMouseVisible= isMouseVisible;
pLocation= Location;
pButton= Button;
}
public bool isMouseVisible {
get {
return bMouseVisible;
}
}
public System.Windows.Forms.MouseButtons Button {
get {
return pButton;
}
}
public System.Drawing.PointF Location {
get {
return pLocation;
}
}
public float X {
get {
return pLocation.X;
}
}
public float Y {
get {
return pLocation.Y;
}
}
public System.Drawing.Point PixelLocation {
get {
return new System.Drawing.Point((int)Graphics.ConvertUnitsToPixelX(pLocation.X), (int)Graphics.ConvertUnitsToPixelY(pLocation.Y));
}
}
}
public delegate void MouseEventHandler(System.Object sender, MouseEventArgs e);
public partial class ParameterCollection : @base.ReadOnlyCollection<String> {
public ParameterCollection(String[] Parameters) {
pAddRange(Parameters);
}
public int ToInteger(int index) {
if((index<0)|| (index>=Count))return 0;
return Helper.StringToInteger(this[index], 0);
}
public float ToFloat(int index) {
if((index<0)|| (index>=Count))return 0.0f;
return Helper.StringToFloat(this[index], 0.0f);
}
public Vector3 ToVector3(int firstIndex) {
Vector3 val= default;
val.X= ToFloat(firstIndex);
val.Y= ToFloat(firstIndex+1);
val.Z= ToFloat(firstIndex+2);
return val;
}
public GTA.Model ToModel(int index) {
if((index<0)|| (index>=Count))return 0;
return Helper.StringToModel(this[index], new Model(0));
}
public String ToString(int index) {
if((index<0)|| (index>=Count))return String.Empty;
return this[index];
}
}
public partial class ObjectCollection : @base.ReadOnlyCollection<System.Object> {
public ObjectCollection(System.Object[] Objects) {
pAddRange(Objects);
}
public T Convert<T>(int index) {
if((index<0)|| (index>=Count))return default(T);
try{
return ((T)(object)(this[index]));
}
catch{
return default(T);
}
}
}
public partial class ConsoleEventArgs : SerializableEventArgs {
private String pCommand;
private ParameterCollection pParameter;
internal ConsoleEventArgs(String Command, String[] Parameter) {
pCommand= Command;
pParameter= new ParameterCollection(Parameter);
}
public String Command {
get {
return pCommand;
}
}
public ParameterCollection Parameter {
get {
return pParameter;
}
}
public int ParameterCount {
get {
return pParameter.Count;
}
}
public override String ToString() {
if(pParameter.Count> 0)return pCommand+" _ "+String.Join(" _ ", pParameter.ToArray());
else return pCommand;
}
}
public delegate void ConsoleEventHandler(System.Object sender, ConsoleEventArgs e);
public partial class ScriptCommandEventArgs : SerializableEventArgs {
private Script pSender;
private String pCommand;
private ObjectCollection pParameters;
public ScriptCommandEventArgs(Script sender, String Command, System.Object[] Parameter) {
pSender= sender;
pCommand= Command;
pParameters= new ObjectCollection(Parameter);
}
public Script sender {
get {
return pSender;
}
}
public String Command {
get {
return pCommand;
}
}
public ObjectCollection Parameters {
get {
return pParameters;
}
}
public int ParameterCount {
get {
return pParameters.Count;
}
}
public override String ToString() {
if(pParameters.Count> 0)return pCommand+" ("+ParameterCount.ToString()+" Parameters)";
else return pCommand;
}
}
public delegate void ScriptCommandEventHandler(System.Object sender, ScriptCommandEventArgs e);
public partial class PhoneDialEventArgs : SerializableEventArgs {
private String pPhoneNumber;
internal PhoneDialEventArgs(String PhoneNumber) {
pPhoneNumber= PhoneNumber;
}
public String PhoneNumber {
get {
return pPhoneNumber;
}
}
}
public delegate void PhoneDialEventHandler(System.Object sender, PhoneDialEventArgs e);
public partial class GraphicsEventArgs : SerializableEventArgs {
private GTA.Graphics pGraphics;
public GraphicsEventArgs(GTA.Graphics Graphics) {
pGraphics= Graphics;
}
public GTA.Graphics Graphics {
get {
return pGraphics;
}
}
}
public delegate void GraphicsEventHandler(System.Object sender, GraphicsEventArgs e);
public partial class ObjectEventArgs : SerializableEventArgs {
private System.Object pObject;
internal ObjectEventArgs(System.Object @object) {
pObject= @object;
}
public System.Object Object {
get {
return pObject;
}
}
}
public delegate void ObjectEventHandler(System.Object sender, ObjectEventArgs e);
public delegate void KeyPressDelegate();
public delegate void ConsoleCommandDelegate(ParameterCollection Parameter);
public delegate void ScriptCommandDelegate(Script sender, ObjectCollection Parameter);
public delegate void PhoneDialDelegate();
public partial struct BoundKeyItem {
public System.Windows.Forms.Keys Key;
public KeyPressDelegate Delegate;
public BoundKeyItem(System.Windows.Forms.Keys key, KeyPressDelegate deleg) {
Key= key;
Delegate= deleg;
}
public override String ToString() {
return Key.ToString();
}
}
public partial struct BoundCommandItem {
public String Command;
public String CommandPretty;
public ConsoleCommandDelegate Delegate;
public BoundCommandItem(String command, ConsoleCommandDelegate deleg) {
CommandPretty= command;
Command= command.ToLower();
Delegate= deleg;
}
public override String ToString() {
if(String.IsNullOrEmpty(CommandPretty))return GetType().Name;
return CommandPretty;
}
}
public partial struct BoundScriptCommandItem {
public String Command;
public ScriptCommandDelegate Delegate;
public BoundScriptCommandItem(String command, ScriptCommandDelegate deleg) {
Command= command.ToLower();
Delegate= deleg;
}
public override String ToString() {
if(String.IsNullOrEmpty(Command))return GetType().Name;
return Command;
}
}
public partial class NonExistingObjectException : System.Exception {
internal static System.String DEFAULT_MESSAGE= "Invalid call to an object that doesn't exist anymore!";
public NonExistingObjectException() : base(DEFAULT_MESSAGE) {
}
public NonExistingObjectException(System.String message) : base(message) {
}
}
}
