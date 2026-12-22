using System;
using System.IO;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.ComponentModel;
namespace GTA {
[System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Sequential,Pack=4)]
public partial struct Vector4 : System.IEquatable<Vector4> {
public float X;
public float Y;
public float Z;
public float W;
public Vector4(Vector2 value, float z, float w) {
X= value.X;
Y= value.Y;
Z= z;
W= w;
}
public Vector4(Vector3 value, float w) {
X= value.X;
Y= value.Y;
Z= value.Z;
W= w;
}
public Vector4(float x, float y, float z, float w) {
X= x;
Y= y;
Z= z;
W= w;
}
public static Vector4 ToGTA(System.Numerics.Vector4 value) {
return new Vector4(value.X, value.Y, value.Z, value.W);
}
public System.Numerics.Vector4 ToNumerics() {
return new System.Numerics.Vector4(X, Y, Z, W);
}
public float Length() {
return ((float)(Math.Sqrt((X*X)+(Y*Y)+(Z*Z)+(W*W))));
}
public void Normalize() {
float length= Length();
if(length== 0)return ;
float num= 1/length;
X*=num;
Y*=num;
Z*=num;
W*=num;
}
public static Vector4 Add(Vector4 left, Vector4 right) {
return new Vector4(left.X+right.X, left.Y+right.Y, left.Z+right.Z, left.W+right.W);
}
public static Vector4 Subtract(Vector4 left, Vector4 right) {
return new Vector4(left.X-right.X, left.Y-right.Y, left.Z-right.Z, left.W-right.W);
}
public static Vector4 Multiply(Vector4 value, float scale) {
return new Vector4(value.X*scale, value.Y*scale, value.Z*scale, value.W*scale);
}
public static Vector4 Modulate(Vector4 left, Vector4 right) {
return new Vector4(left.X*right.X, left.Y*right.Y, left.Z*right.Z, left.W*right.W);
}
public static Vector4 Divide(Vector4 value, float scale) {
return new Vector4(value.X/scale, value.Y/scale, value.Z/scale, value.W/scale);
}
public static Vector4 Negate(Vector4 value) {
return new Vector4(-value.X, -value.Y, -value.Z, -value.W);
}
public static Vector4 Clamp(Vector4 value, Vector4 min, Vector4 max) {
float x= value.X;
x= (x> max.X)? max.X: x;
x= (x<min.X)? min.X: x;
float y= value.Y;
y= (y> max.Y)? max.Y: y;
y= (y<min.Y)? min.Y: y;
float z= value.Z;
z= (z> max.Z)? max.Z: z;
z= (z<min.Z)? min.Z: z;
float w= value.W;
w= (w> max.W)? max.W: w;
w= (w<min.W)? min.W: w;
return new Vector4(x, y, z, w);
}
public static Vector4 Lerp(Vector4 start, Vector4 end, float factor) {
Vector4 vector= default;
vector.X= start.X+((end.X-start.X)*factor);
vector.Y= start.Y+((end.Y-start.Y)*factor);
vector.Z= start.Z+((end.Z-start.Z)*factor);
vector.W= start.W+((end.W-start.W)*factor);
return vector;
}
public static float Distance(Vector4 value1, Vector4 value2) {
float x= value1.X-value2.X;
float y= value1.Y-value2.Y;
float z= value1.Z-value2.Z;
float w= value1.W-value2.W;
return ((float)(Math.Sqrt((x*x)+(y*y)+(z*z)+(w*w))));
}
public static float Dot(Vector4 left, Vector4 right) {
return (left.X*right.X+left.Y*right.Y+left.Z*right.Z+left.W*right.W);
}
public static Vector4 Normalize(Vector4 vector) {
vector.Normalize();
return vector;
}
public static Vector4 Transform(Vector4 vector, Matrix transform) {
Vector4 result= default;
result.X= (vector.X*transform.M11)+(vector.Y*transform.M21)+(vector.Z*transform.M31)+(vector.W*transform.M41);
result.Y= (vector.X*transform.M12)+(vector.Y*transform.M22)+(vector.Z*transform.M32)+(vector.W*transform.M42);
result.Z= (vector.X*transform.M13)+(vector.Y*transform.M23)+(vector.Z*transform.M33)+(vector.W*transform.M43);
result.W= (vector.X*transform.M14)+(vector.Y*transform.M24)+(vector.Z*transform.M34)+(vector.W*transform.M44);
return result;
}
public static Vector4 Transform(Vector4 value, Quaternion rotation) {
Vector4 vector= default;
float x= rotation.X+rotation.X;
float y= rotation.Y+rotation.Y;
float z= rotation.Z+rotation.Z;
float wx= rotation.W*x;
float wy= rotation.W*y;
float wz= rotation.W*z;
float xx= rotation.X*x;
float xy= rotation.X*y;
float xz= rotation.X*z;
float yy= rotation.Y*y;
float yz= rotation.Y*z;
float zz= rotation.Z*z;
vector.X= ((value.X*((1.0f-yy)-zz))+(value.Y*(xy-wz)))+(value.Z*(xz+wy));
vector.Y= ((value.X*(xy+wz))+(value.Y*((1.0f-xx)-zz)))+(value.Z*(yz-wx));
vector.Z= ((value.X*(xz-wy))+(value.Y*(yz+wx)))+(value.Z*((1.0f-xx)-yy));
vector.W= value.W;
return vector;
}
public static Vector4 Minimize(Vector4 left, Vector4 right) {
Vector4 vector= default;
vector.X= (left.X<right.X)? left.X: right.X;
vector.Y= (left.Y<right.Y)? left.Y: right.Y;
vector.Z= (left.Z<right.Z)? left.Z: right.Z;
vector.W= (left.W<right.W)? left.W: right.W;
return vector;
}
public static Vector4 Maximize(Vector4 left, Vector4 right) {
Vector4 vector= default;
vector.X= (left.X> right.X)? left.X: right.X;
vector.Y= (left.Y> right.Y)? left.Y: right.Y;
vector.Z= (left.Z> right.Z)? left.Z: right.Z;
vector.W= (left.W> right.W)? left.W: right.W;
return vector;
}
public static Vector4 operator +(Vector4 left, Vector4 right) {
return new Vector4(left.X+right.X, left.Y+right.Y, left.Z+right.Z, left.W+right.W);
}
public static Vector4 operator -(Vector4 left, Vector4 right) {
return new Vector4(left.X-right.X, left.Y-right.Y, left.Z-right.Z, left.W-right.W);
}
public static Vector4 operator -(Vector4 value) {
return new Vector4(-value.X, -value.Y, -value.Z, -value.W);
}
public static Vector4 operator *(Vector4 value, float scale) {
return new Vector4(value.X*scale, value.Y*scale, value.Z*scale, value.W*scale);
}
public static Vector4 operator *(float scale, Vector4 vec) {
return vec*scale;
}
public static Vector4 operator /(Vector4 value, float scale) {
return new Vector4(value.X/scale, value.Y/scale, value.Z/scale, value.W/scale);
}
public static bool operator ==(Vector4 left, Vector4 right) {
return left.Equals(right);
}
public static bool operator !=(Vector4 left, Vector4 right) {
return !left.Equals(right);
}
public override System.String ToString() {
return String.Format(System.Globalization.CultureInfo.CurrentCulture, "X:{0} Y:{1} Z:{2} W:{3}", X.ToString(System.Globalization.CultureInfo.CurrentCulture), Y.ToString(System.Globalization.CultureInfo.CurrentCulture), Z.ToString(System.Globalization.CultureInfo.CurrentCulture), W.ToString(System.Globalization.CultureInfo.CurrentCulture));
}
public override int GetHashCode() {
return X.GetHashCode()+Y.GetHashCode()+Z.GetHashCode()+W.GetHashCode();
}
public override bool Equals(System.Object obj) => obj is Vector4 v && Equals(v);
public bool Equals(Vector4 value) {
return (X== value.X&& Y== value.Y&& Z== value.Z&& W== value.W);
}
public static bool Equals(ref Vector4 value1, ref Vector4 value2) {
return (value1.X== value2.X&& value1.Y== value2.Y&& value1.Z== value2.Z&& value1.W== value2.W);
}
}
}
