using System;
using System.IO;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.ComponentModel;
namespace GTA {
[System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Sequential,Pack=4)]
public partial struct Quaternion {
public float X;
public float Y;
public float Z;
public float W;
public Quaternion(float x, float y, float z, float w) {
X= x;
Y= y;
Z= z;
W= w;
}
public Quaternion(Vector3 value, float w) {
X= value.X;
Y= value.Y;
Z= value.Z;
W= w;
}
public static Quaternion ToGTA(System.Numerics.Quaternion value) {
return new Quaternion(value.X, value.Y, value.Z, value.W);
}
public System.Numerics.Quaternion ToNumerics() {
return new System.Numerics.Quaternion(X, Y, Z, W);
}
public static Quaternion Identity {
get {
Quaternion result= default;
result.X= 0.0f;
result.Y= 0.0f;
result.Z= 0.0f;
result.W= 1.0f;
return result;
}
}
public Vector3 Axis {
get {
return new Vector3(X, Y, Z);
}
}
public float Angle {
get {
return 2.0f*(float)Math.Acos(Math.Clamp(W, -1.0f, 1.0f));
}
}
public float Length() {
return ((float)(Math.Sqrt((X*X)+(Y*Y)+(Z*Z)+(W*W))));
}
public void Normalize() {
float length= 1.0f/Length();
X*=length;
Y*=length;
Z*=length;
W*=length;
}
public void Conjugate() {
X= -X;
Y= -Y;
Z= -Z;
}
public void Invert() {
float lengthSq= 1.0f/((X*X)+(Y*Y)+(Z*Z)+(W*W));
X= -X*lengthSq;
Y= -Y*lengthSq;
Z= -Z*lengthSq;
W= W*lengthSq;
}
public static Quaternion Add(Quaternion left, Quaternion right) {
Quaternion result= default;
result.X= left.X+right.X;
result.Y= left.Y+right.Y;
result.Z= left.Z+right.Z;
result.W= left.W+right.W;
return result;
}
public static Quaternion Divide(Quaternion left, Quaternion right) {
Quaternion result= default;
result.X= left.X/right.X;
result.Y= left.Y/right.Y;
result.Z= left.Z/right.Z;
result.W= left.W/right.W;
return result;
}
public static float Dot(Quaternion left, Quaternion right) {
return (left.X*right.X)+(left.Y*right.Y)+(left.Z*right.Z)+(left.W*right.W);
}
public static Quaternion Invert(Quaternion quaternion) {
Quaternion result= default;
float lengthSq= 1.0f/((quaternion.X*quaternion.X)+(quaternion.Y*quaternion.Y)+(quaternion.Z*quaternion.Z)+(quaternion.W*quaternion.W));
result.X= -quaternion.X*lengthSq;
result.Y= -quaternion.Y*lengthSq;
result.Z= -quaternion.Z*lengthSq;
result.W= quaternion.W*lengthSq;
return result;
}
public static Quaternion Lerp(Quaternion left, Quaternion right, float amount) {
Quaternion result= default;
float inverse= 1.0f-amount;
float dot= (left.X*right.X)+(left.Y*right.Y)+(left.Z*right.Z)+(left.W*right.W);
if(dot>=0.0f){
result.X= (inverse*left.X)+(amount*right.X);
result.Y= (inverse*left.Y)+(amount*right.Y);
result.Z= (inverse*left.Z)+(amount*right.Z);
result.W= (inverse*left.W)+(amount*right.W);
}
else {
result.X= (inverse*left.X)-(amount*right.X);
result.Y= (inverse*left.Y)-(amount*right.Y);
result.Z= (inverse*left.Z)-(amount*right.Z);
result.W= (inverse*left.W)-(amount*right.W);
}
float invLength= 1.0f/result.Length();
result.X*=invLength;
result.Y*=invLength;
result.Z*=invLength;
result.W*=invLength;
return result;
}
public static Quaternion Multiply(Quaternion left, Quaternion right) {
Quaternion quaternion= default;
float lx= left.X;
float ly= left.Y;
float lz= left.Z;
float lw= left.W;
float rx= right.X;
float ry= right.Y;
float rz= right.Z;
float rw= right.W;
quaternion.X= (lx*rw+rx*lw)+(ly*rz)-(lz*ry);
quaternion.Y= (ly*rw+ry*lw)+(lz*rx)-(lx*rz);
quaternion.Z= (lz*rw+rz*lw)+(lx*ry)-(ly*rx);
quaternion.W= (lw*rw)-(lx*rx+ly*ry+lz*rz);
return quaternion;
}
public static Quaternion Multiply(Quaternion quaternion, float scale) {
Quaternion result= default;
result.X= quaternion.X*scale;
result.Y= quaternion.Y*scale;
result.Z= quaternion.Z*scale;
result.W= quaternion.W*scale;
return result;
}
public static Quaternion Negate(Quaternion quat) {
Quaternion result= default;
result.X= -quat.X;
result.Y= -quat.Y;
result.Z= -quat.Z;
result.W= -quat.W;
return result;
}
public static Quaternion Normalize(Quaternion quat) {
quat.Normalize();
return quat;
}
public static Quaternion RotationAxis(Vector3 axis, float angle) {
Quaternion result= default;
axis= Vector3.Normalize(axis);
float half= angle*0.5f;
float sin= ((float)(Math.Sin(((double)(half)))));
float cos= ((float)(Math.Cos(((double)(half)))));
result.X= axis.X*sin;
result.Y= axis.Y*sin;
result.Z= axis.Z*sin;
result.W= cos;
return result;
}
public static Quaternion RotationMatrix(Matrix matrix) {
Quaternion result= default;
float sqrt= default, half= default;
float scale= matrix.M11+matrix.M22+matrix.M33;
if(scale> 0.0f){
sqrt= ((float)(Math.Sqrt(((double)(scale+1.0f)))));
result.W= sqrt*0.5f;
sqrt= 0.5f/sqrt;
result.X= (matrix.M23-matrix.M32)*sqrt;
result.Y= (matrix.M31-matrix.M13)*sqrt;
result.Z= (matrix.M12-matrix.M21)*sqrt;
return result;
}
if((matrix.M11>=matrix.M22)&& (matrix.M11>=matrix.M33)){
sqrt= ((float)(Math.Sqrt(((double)(1.0f+matrix.M11-matrix.M22-matrix.M33)))));
half= 0.5f/sqrt;
result.X= 0.5f*sqrt;
result.Y= (matrix.M12+matrix.M21)*half;
result.Z= (matrix.M13+matrix.M31)*half;
result.W= (matrix.M23-matrix.M32)*half;
return result;
}
if(matrix.M22> matrix.M33){
sqrt= ((float)(Math.Sqrt(((double)(1.0f+matrix.M22-matrix.M11-matrix.M33)))));
half= 0.5f/sqrt;
result.X= (matrix.M21+matrix.M12)*half;
result.Y= 0.5f*sqrt;
result.Z= (matrix.M32+matrix.M23)*half;
result.W= (matrix.M31-matrix.M13)*half;
return result;
}
sqrt= ((float)(Math.Sqrt(((double)(1.0f+matrix.M33-matrix.M11-matrix.M22)))));
half= 0.5f/sqrt;
result.X= (matrix.M31+matrix.M13)*half;
result.Y= (matrix.M32+matrix.M23)*half;
result.Z= 0.5f*sqrt;
result.W= (matrix.M12-matrix.M21)*half;
return result;
}
public static Quaternion RotationYawPitchRoll(float yaw, float pitch, float roll) {
Quaternion result= default;
float halfRoll= roll*0.5f;
float sinRoll= ((float)(Math.Sin(((double)(halfRoll)))));
float cosRoll= ((float)(Math.Cos(((double)(halfRoll)))));
float halfPitch= pitch*0.5f;
float sinPitch= ((float)(Math.Sin(((double)(halfPitch)))));
float cosPitch= ((float)(Math.Cos(((double)(halfPitch)))));
float halfYaw= yaw*0.5f;
float sinYaw= ((float)(Math.Sin(((double)(halfYaw)))));
float cosYaw= ((float)(Math.Cos(((double)(halfYaw)))));
result.X= (cosYaw*sinPitch*cosRoll)+(sinYaw*cosPitch*sinRoll);
result.Y= (sinYaw*cosPitch*cosRoll)-(cosYaw*sinPitch*sinRoll);
result.Z= (cosYaw*cosPitch*sinRoll)-(sinYaw*sinPitch*cosRoll);
result.W= (cosYaw*cosPitch*cosRoll)+(sinYaw*sinPitch*sinRoll);
return result;
}
public static Quaternion Subtract(Quaternion left, Quaternion right) {
Quaternion result= default;
result.X= left.X-right.X;
result.Y= left.Y-right.Y;
result.Z= left.Z-right.Z;
result.W= left.W-right.W;
return result;
}
public static Quaternion operator *(Quaternion left, Quaternion right) {
Quaternion quaternion= default;
float lx= left.X;
float ly= left.Y;
float lz= left.Z;
float lw= left.W;
float rx= right.X;
float ry= right.Y;
float rz= right.Z;
float rw= right.W;
quaternion.X= (lx*rw+rx*lw)+(ly*rz)-(lz*ry);
quaternion.Y= (ly*rw+ry*lw)+(lz*rx)-(lx*rz);
quaternion.Z= (lz*rw+rz*lw)+(lx*ry)-(ly*rx);
quaternion.W= (lw*rw)-(lx*rx+ly*ry+lz*rz);
return quaternion;
}
public static Quaternion operator *(Quaternion quaternion, float scale) {
Quaternion result= default;
result.X= quaternion.X*scale;
result.Y= quaternion.Y*scale;
result.Z= quaternion.Z*scale;
result.W= quaternion.W*scale;
return result;
}
public static Quaternion operator *(float scale, Quaternion quaternion) {
Quaternion result= default;
result.X= quaternion.X*scale;
result.Y= quaternion.Y*scale;
result.Z= quaternion.Z*scale;
result.W= quaternion.W*scale;
return result;
}
public static Quaternion operator /(Quaternion lhs, float rhs) {
Quaternion result= default;
result.X= lhs.X/rhs;
result.Y= lhs.Y/rhs;
result.Z= lhs.Z/rhs;
result.W= lhs.W/rhs;
return result;
}
public static Quaternion operator +(Quaternion lhs, Quaternion rhs) {
Quaternion result= default;
result.X= lhs.X+rhs.X;
result.Y= lhs.Y+rhs.Y;
result.Z= lhs.Z+rhs.Z;
result.W= lhs.W+rhs.W;
return result;
}
public static Quaternion operator -(Quaternion lhs, Quaternion rhs) {
Quaternion result= default;
result.X= lhs.X-rhs.X;
result.Y= lhs.Y-rhs.Y;
result.Z= lhs.Z-rhs.Z;
result.W= lhs.W-rhs.W;
return result;
}
public static Quaternion operator -(Quaternion quaternion) {
Quaternion result= default;
result.X= -quaternion.X;
result.Y= -quaternion.Y;
result.Z= -quaternion.Z;
result.W= -quaternion.W;
return result;
}
public static bool operator ==(Quaternion left, Quaternion right) {
return left.Equals(right);
}
public static bool operator !=(Quaternion left, Quaternion right) {
return !left.Equals(right);
}
public override System.String ToString() {
return String.Format(System.Globalization.CultureInfo.InvariantCulture, "X:{0} Y:{1} Z:{2} W:{2}", Helper.FloatToString(X), Helper.FloatToString(Y), Helper.FloatToString(Z), Helper.FloatToString(W));
}
public override int GetHashCode() {
return X.GetHashCode()+Y.GetHashCode()+Z.GetHashCode()+W.GetHashCode();
}
public override bool Equals(System.Object obj) => obj is Quaternion v && Equals(v);
public bool Equals(Quaternion value) {
return (X== value.X&& Y== value.Y&& Z== value.Z&& W== value.W);
}
public static bool Equals(ref Quaternion value1, ref Quaternion value2) {
return (value1.X== value2.X&& value1.Y== value2.Y&& value1.Z== value2.Z&& value1.W== value2.W);
}
public static Quaternion FromRotation(Vector3 Rotation) {
float rotX= Helper.DegreeToRadian(Rotation.X);
float rotY= Helper.DegreeToRadian(Rotation.Y);
float rotZ= Helper.DegreeToRadian(Rotation.Z);
Quaternion qyaw= Quaternion.RotationAxis(Vector3.WorldUp, rotZ);
qyaw.Normalize();
Quaternion qpitch= Quaternion.RotationAxis(Vector3.WorldEast, rotX);
qpitch.Normalize();
Quaternion qroll= Quaternion.RotationAxis(Vector3.WorldNorth, rotY);
qroll.Normalize();
Quaternion yawpitch= qyaw*qpitch*qroll;
yawpitch.Normalize();
return yawpitch;
}
public Vector3 ToRotation() {
float pitch= (float)System.Math.Atan2(2.0f*(Y*Z+W*X), W*W-X*X-Y*Y+Z*Z);
float yaw= (float)System.Math.Atan2(2.0f*(X*Y+W*Z), W*W+X*X-Y*Y-Z*Z);
float roll= (float)System.Math.Asin(-2.0f*(X*Z-W*Y));
return new Vector3(Helper.RadianToDegree(pitch), Helper.RadianToDegree(roll), Helper.RadianToDegree(yaw));
}
public System.String ToString(String Seperator, int Digits) {
return String.Format(System.Globalization.CultureInfo.InvariantCulture, "{0}{4}{1}{4}{2}{4}{3}", Helper.FloatToString(X, Digits), Helper.FloatToString(Y, Digits), Helper.FloatToString(Z, Digits), Helper.FloatToString(W, Digits), Seperator);
}
}
}
