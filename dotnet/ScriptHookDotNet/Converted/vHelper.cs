using System;
using System.IO;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.ComponentModel;
namespace GTA {
public sealed partial class Helper {
private Helper() {
}
internal static String vbCr= new String((char)13, 1);
internal static String vbLf= new String((char)10, 1);
internal static System.Globalization.CultureInfo CultureIV= System.Globalization.CultureInfo.InvariantCulture;
internal static System.Random Random= new System.Random();
// Numbers with a point, whatever the Mac's language is.
internal static void EnforceCulture() {
System.Threading.Thread.CurrentThread.CurrentCulture= new System.Globalization.CultureInfo("en-US");
System.Threading.Thread.CurrentThread.CurrentUICulture= System.Threading.Thread.CurrentThread.CurrentCulture;
}
// The game's hash of a name (Jenkins' one-at-a-time, of the lower case).
internal static int HashOf(String Name) {
uint h= 0;
foreach(char c in (Name?? "").ToLowerInvariant()){
h+= (byte)(c== '\\'? '/': c);
h+= h<<10;
h^= h>>6;
}
h+= h<<3;
h^= h>>11;
return unchecked((int)(h+(h<<15)));
}
internal static System.Drawing.Point SubtractPoint(System.Drawing.Point left, System.Drawing.Point right) {
return new System.Drawing.Point(left.X-right.X, left.Y-right.Y);
}
internal static System.Drawing.PointF SubtractPoint(System.Drawing.PointF left, System.Drawing.PointF right) {
return new System.Drawing.PointF(left.X-right.X, left.Y-right.Y);
}
internal static System.Drawing.Point AddPoint(System.Drawing.Point left, System.Drawing.Point right) {
return new System.Drawing.Point(left.X+right.X, left.Y+right.Y);
}
internal static System.Drawing.PointF AddPoint(System.Drawing.PointF left, System.Drawing.PointF right) {
return new System.Drawing.PointF(left.X+right.X, left.Y+right.Y);
}
internal static bool PointInRect(System.Drawing.Point pt, System.Drawing.Rectangle rect) {
if((pt.X<rect.X)|| (pt.Y<rect.Y))return false;
if((pt.X> rect.Right)|| (pt.Y> rect.Bottom))return false;
return true;
}
internal static bool PointInRect(System.Drawing.PointF pt, System.Drawing.RectangleF rect) {
if((pt.X<rect.X)|| (pt.Y<rect.Y))return false;
if((pt.X> rect.Right)|| (pt.Y> rect.Bottom))return false;
return true;
}
internal static bool isKeyPressedAsync(System.Windows.Forms.Keys key) {
return Bridge.KeyDown((int)key);
}
internal static String[] StringToLines(String Input) {
if(((object)(Input)== null)|| (Input.Length== 0))return new String[0];
return Input.Replace(vbCr, String.Empty).Split(new String[]{
vbLf}
, StringSplitOptions.RemoveEmptyEntries);
}
internal static String[] GetResourceNames(System.Type SameNamespaceAs) {
return SameNamespaceAs.Assembly.GetManifestResourceNames();
}
internal static System.IO.Stream GetResourceStream(String ResourceName, System.Type SameNamespaceAs) {
String dotted= "."+ResourceName;
String[] items= GetResourceNames(SameNamespaceAs);
for(int i= 0; i<items.Length; i++){
String resourceFullName= items[i];
if((resourceFullName.Equals(ResourceName, StringComparison.InvariantCultureIgnoreCase))|| (resourceFullName.EndsWith(dotted, StringComparison.InvariantCultureIgnoreCase)))return SameNamespaceAs.Assembly.GetManifestResourceStream(resourceFullName);
}
NetHook.Log("Resource '"+ResourceName+"' not found in Namespace '"+SameNamespaceAs.FullName+"'!");
return null;
}
internal static byte[] GetResourceData(String ResourceName, System.Type SameNamespaceAs) {
System.IO.Stream s= GetResourceStream(ResourceName, SameNamespaceAs);
if(((object)(s)== null)|| (s.Length== 0))return new byte[0];
byte[] Data= new byte[(int)s.Length];
s.Read(Data, 0, (int)s.Length);
return Data;
}
internal static String GetResourceString(String ResourceName, System.Type SameNamespaceAs, System.Text.Encoding optEncoding) {
if(((object)(optEncoding)== null))optEncoding= System.Text.Encoding.ASCII;
return optEncoding.GetString(GetResourceData(ResourceName, SameNamespaceAs));
}
internal static String CleanPhoneNumber(String PhoneNumber) {
return PhoneNumber.ToUpper().Replace(" ", String.Empty).Replace("-", String.Empty).Replace("+", "0").Replace("A", "2").Replace("B", "2").Replace("C", "2").Replace("D", "3").Replace("E", "3").Replace("F", "3").Replace("G", "4").Replace("H", "4").Replace("I", "4").Replace("J", "5").Replace("K", "5").Replace("L", "5").Replace("M", "6").Replace("N", "6").Replace("O", "6").Replace("P", "7").Replace("Q", "7").Replace("R", "7").Replace("S", "7").Replace("T", "8").Replace("U", "8").Replace("V", "8").Replace("W", "9").Replace("X", "9").Replace("Y", "9").Replace("Z", "9");
}
internal static System.Windows.Forms.Keys RemoveRedundantKeyModifiers(System.Windows.Forms.Keys key) {
switch(key&System.Windows.Forms.Keys.KeyCode){
case System.Windows.Forms.Keys.ShiftKey: case System.Windows.Forms.Keys.LShiftKey: case System.Windows.Forms.Keys.RShiftKey: return key&~System.Windows.Forms.Keys.Shift;
case System.Windows.Forms.Keys.ControlKey: case System.Windows.Forms.Keys.LControlKey: case System.Windows.Forms.Keys.RControlKey: return key&~System.Windows.Forms.Keys.Control;
case System.Windows.Forms.Keys.Menu: case System.Windows.Forms.Keys.LMenu: case System.Windows.Forms.Keys.RMenu: return key&~System.Windows.Forms.Keys.Alt;
}
return key;
}
internal static String ToHex(int Input, int Digits) {
return Input.ToString("X"+Digits.ToString());
}
internal static String ToHex(int Input) {
return ToHex(Input, 8);
}
internal static String ToShortestHex(int Input) {
if(Input<0)return ToHex(Input, 8);
if(Input<256)return ToHex(Input, 2);
if(Input<65536)return ToHex(Input, 4);
if(Input<16777216)return ToHex(Input, 6);
return ToHex(Input, 8);
}
internal static int HexToInteger(String hex) {
return Convert.ToInt32(hex, 16);
}
internal static float Vector2Length(float X, float Y) {
return (float)System.Math.Sqrt((X*X)+(Y*Y));
}
public static GTA.Model StringToModel(String Input, GTA.Model DefaultValue) {
if(((object)(Input)== null)|| (Input.Length== 0))return DefaultValue;
if(Input.StartsWith("&H", StringComparison.InvariantCultureIgnoreCase)|| Input.StartsWith("0x", StringComparison.InvariantCultureIgnoreCase)){
if(Input.Length<3)return DefaultValue;
try{
return new Model(HexToInteger(Input.Substring(2)));
}
catch{
return DefaultValue;
}
}
int num= 0;
if(int.TryParse(Input, System.Globalization.NumberStyles.Integer, CultureIV, out num))return new Model(num);
return new Model(Input);
}
public static System.Windows.Forms.Keys StringToKey(String Input, System.Windows.Forms.Keys DefaultValue) {
if(((object)(Input)== null)|| (Input.Length== 0))return DefaultValue;
System.Windows.Forms.Keys res= DefaultValue;
try{
res= (System.Windows.Forms.Keys)System.Enum.Parse(typeof(System.Windows.Forms.Keys), Input.Trim(), true);
}
catch{
return DefaultValue;
}
return res;
}
public static Vector3 StringToVector3(String Input, Vector3 DefaultValue) {
if(((object)(Input)== null)|| (Input.Length== 0))return DefaultValue;
String[] words= Input.Split(new String[]{
",", " "}
, StringSplitOptions.RemoveEmptyEntries);
if(words.Length<3)return DefaultValue;
Vector3 res= DefaultValue;
float f= 0.0F;
if(!float.TryParse(words[0], System.Globalization.NumberStyles.Float, CultureIV, out f))return DefaultValue;
res.X= f;
if(!float.TryParse(words[1], System.Globalization.NumberStyles.Float, CultureIV, out f))return DefaultValue;
res.Y= f;
if(!float.TryParse(words[2], System.Globalization.NumberStyles.Float, CultureIV, out f))return DefaultValue;
res.Z= f;
return res;
}
public static float StringToFloat(String Input, float DefaultValue) {
if(((object)(Input)== null)|| (Input.Length== 0))return DefaultValue;
float res= DefaultValue;
if(!float.TryParse(Input, System.Globalization.NumberStyles.Float, CultureIV, out res))return DefaultValue;
return res;
}
public static int StringToInteger(String Input, int DefaultValue) {
if(((object)(Input)== null)|| (Input.Length== 0))return DefaultValue;
if(Input.StartsWith("&H", StringComparison.InvariantCultureIgnoreCase)|| Input.StartsWith("0x", StringComparison.InvariantCultureIgnoreCase)){
if(Input.Length<3)return DefaultValue;
try{
return HexToInteger(Input.Substring(2));
}
catch{
return DefaultValue;
}
}
int res= DefaultValue;
if(!int.TryParse(Input, System.Globalization.NumberStyles.Integer, CultureIV, out res))return DefaultValue;
return res;
}
public static bool StringToBoolean(String Input, bool DefaultValue) {
if(((object)(Input)== null)|| (Input.Length== 0))return DefaultValue;
Input= Input.ToLower();
if(Input== "true")return true;
if(Input== "false")return false;
if(Input== "yes")return true;
if(Input== "no")return false;
if(Input== "on")return true;
if(Input== "off")return false;
if(Input== "1")return true;
if(Input== "0")return false;
return DefaultValue;
}
public static String FloatToString(float Input, int Digits) {
return Input.ToString("F"+Digits.ToString(), CultureIV);
}
public static String FloatToString(float Input) {
return FloatToString(Input, 2);
}
public static byte[] FileToData(String Filename) {
try{
if(!System.IO.File.Exists(Filename))return new byte[0];
System.IO.FileStream fs= new System.IO.FileStream(Filename, System.IO.FileMode.Open, System.IO.FileAccess.Read, System.IO.FileShare.Read);
byte[] inbytes= new byte[(int)fs.Length];
fs.Read(inbytes, 0, inbytes.Length);
fs.Close();
return inbytes;
}
catch{
return new byte[0];
}
}
public static String FileToString(String Filename, System.Text.Encoding Encoding) {
if(((object)(Encoding)== null))Encoding= System.Text.Encoding.Default;
return Encoding.GetString(FileToData(Filename));
}
public static bool DataToFile(String Filename, byte[] Data) {
try{
System.IO.FileStream fs= new System.IO.FileStream(Filename, System.IO.FileMode.Create, System.IO.FileAccess.Write);
fs.Write(Data, 0, Data.Length);
fs.Close();
return true;
}
catch{
return false;
}
}
public static bool StringToFile(String Filename, String Data, System.Text.Encoding Encoding) {
if(((object)(Encoding)== null))Encoding= System.Text.Encoding.Default;
return DataToFile(Filename, Encoding.GetBytes(Data));
}
public static float RadianToDegree(float radians) {
return radians*((float)(180.0/System.Math.PI));
}
public static float RadianToDegree(double radians) {
return ((float)(radians*(180.0/System.Math.PI)));
}
public static float DegreeToRadian(float degrees) {
return degrees*((float)(System.Math.PI/180.0));
}
public static GTA.Vector3 HeadingToDirection(float Heading) {
Heading= DegreeToRadian(Heading);
GTA.Vector3 res= default;
res.X= (float)-Math.Sin(Heading);
res.Y= (float)Math.Cos(Heading);
res.Z= 0.0f;
return res;
}
public static GTA.Vector3 RotationToDirection(GTA.Vector3 Rotation) {
float rotZ= DegreeToRadian(Rotation.Z);
float rotX= DegreeToRadian(Rotation.X);
float multXY= System.Math.Abs((float)Math.Cos(rotX));
GTA.Vector3 res= default;
res.X= ((float)(-Math.Sin(rotZ)))*multXY;
res.Y= ((float)(Math.Cos(rotZ)))*multXY;
res.Z= ((float)(Math.Sin(rotX)));
return res;
}
public static float DirectionToHeading(GTA.Vector3 dir) {
dir.Z= 0.0f;
dir.Normalize();
return RadianToDegree(-System.Math.Atan2(dir.X, dir.Y));
}
public static GTA.Vector3 DirectionToRotation(GTA.Vector3 dir, float roll) {
dir= Vector3.Normalize(dir);
GTA.Vector3 rotval= default;
rotval.Z= -RadianToDegree(System.Math.Atan2(dir.X, dir.Y));
GTA.Vector3 rotpos= Vector3.Normalize(new Vector3(dir.Z, new Vector3(dir.X, dir.Y, 0.0f).Length(), 0.0f));
rotval.X= RadianToDegree(System.Math.Atan2(rotpos.X, rotpos.Y));
rotval.Y= roll;
return rotval;
}
public static GTA.WeaponSlot GetSlotUsedByWeapon(GTA.Weapon Weapon) {
if(Weapon<=GTA.Weapon.Unarmed)return GTA.WeaponSlot.Unarmed;
int slot= 0;
Nat.GET_WEAPONTYPE_SLOT((int)Weapon, ref slot);
return (GTA.WeaponSlot)slot;
}
}
}
