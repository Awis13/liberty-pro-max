using System;
using System.IO;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.ComponentModel;
namespace GTA {
[System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Sequential,Pack=4)]
public partial struct Vector2 : System.IEquatable<Vector2> {
public float X;
public float Y;
public Vector2(float x, float y) {
X= x;
Y= y;
}
public static Vector2 ToGTA(System.Numerics.Vector2 value) {
return new Vector2(value.X, value.Y);
}
public System.Numerics.Vector2 ToNumerics() {
return new System.Numerics.Vector2(X, Y);
}
public float Length() {
return ((float)(Math.Sqrt((X*X)+(Y*Y))));
}
public void Normalize() {
float length= Length();
if(length== 0)return ;
float num= 1/length;
X*=num;
Y*=num;
}
public static Vector2 Add(Vector2 left, Vector2 right) {
return new Vector2(left.X+right.X, left.Y+right.Y);
}
public static Vector2 Subtract(Vector2 left, Vector2 right) {
return new Vector2(left.X-right.X, left.Y-right.Y);
}
public static Vector2 Multiply(Vector2 value, float scale) {
return new Vector2(value.X*scale, value.Y*scale);
}
public static Vector2 Modulate(Vector2 left, Vector2 right) {
return new Vector2(left.X*right.X, left.Y*right.Y);
}
public static Vector2 Divide(Vector2 value, float scale) {
return new Vector2(value.X/scale, value.Y/scale);
}
public static Vector2 Negate(Vector2 value) {
return new Vector2(-value.X, -value.Y);
}
public static Vector2 Clamp(Vector2 value, Vector2 min, Vector2 max) {
float x= value.X;
x= (x> max.X)? max.X: x;
x= (x<min.X)? min.X: x;
float y= value.Y;
y= (y> max.Y)? max.Y: y;
y= (y<min.Y)? min.Y: y;
return new Vector2(x, y);
}
public static Vector2 Lerp(Vector2 start, Vector2 end, float factor) {
Vector2 vector= default;
vector.X= start.X+((end.X-start.X)*factor);
vector.Y= start.Y+((end.Y-start.Y)*factor);
return vector;
}
public static float Distance(Vector2 value1, Vector2 value2) {
float x= value1.X-value2.X;
float y= value1.Y-value2.Y;
return ((float)(Math.Sqrt((x*x)+(y*y))));
}
public static float Dot(Vector2 left, Vector2 right) {
return (left.X*right.X+left.Y*right.Y);
}
public static Vector2 Normalize(Vector2 vector) {
vector.Normalize();
return vector;
}
public static Vector4 Transform(Vector2 vector, Matrix transform) {
Vector4 result= default;
result.X= (vector.X*transform.M11)+(vector.Y*transform.M21)+transform.M41;
result.Y= (vector.X*transform.M12)+(vector.Y*transform.M22)+transform.M42;
result.Z= (vector.X*transform.M13)+(vector.Y*transform.M23)+transform.M43;
result.W= (vector.X*transform.M14)+(vector.Y*transform.M24)+transform.M44;
return result;
}
public static Vector4 Transform(Vector2 value, Quaternion rotation) {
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
vector.X= ((value.X*((1.0f-yy)-zz))+(value.Y*(xy-wz)));
vector.Y= ((value.X*(xy+wz))+(value.Y*((1.0f-xx)-zz)));
vector.Z= ((value.X*(xz-wy))+(value.Y*(yz+wx)));
vector.W= 1.0f;
return vector;
}
public static Vector2 TransformCoordinate(Vector2 coord, Matrix transform) {
Vector4 vector= default;
vector.X= (coord.X*transform.M11)+(coord.Y*transform.M21)+transform.M41;
vector.Y= (coord.X*transform.M12)+(coord.Y*transform.M22)+transform.M42;
vector.Z= (coord.X*transform.M13)+(coord.Y*transform.M23)+transform.M43;
vector.W= 1/((coord.X*transform.M14)+(coord.Y*transform.M24)+transform.M44);
return new Vector2(vector.X*vector.W, vector.Y*vector.W);
}
public static Vector2 TransformNormal(Vector2 normal, Matrix transform) {
Vector2 vector= default;
vector.X= (normal.X*transform.M11)+(normal.Y*transform.M21);
vector.Y= (normal.X*transform.M12)+(normal.Y*transform.M22);
return vector;
}
public static Vector2 Minimize(Vector2 left, Vector2 right) {
Vector2 vector= default;
vector.X= (left.X<right.X)? left.X: right.X;
vector.Y= (left.Y<right.Y)? left.Y: right.Y;
return vector;
}
public static Vector2 Maximize(Vector2 left, Vector2 right) {
Vector2 vector= default;
vector.X= (left.X> right.X)? left.X: right.X;
vector.Y= (left.Y> right.Y)? left.Y: right.Y;
return vector;
}
public static Vector2 operator +(Vector2 left, Vector2 right) {
return new Vector2(left.X+right.X, left.Y+right.Y);
}
public static Vector2 operator -(Vector2 left, Vector2 right) {
return new Vector2(left.X-right.X, left.Y-right.Y);
}
public static Vector2 operator -(Vector2 value) {
return new Vector2(-value.X, -value.Y);
}
public static Vector2 operator *(Vector2 value, float scale) {
return new Vector2(value.X*scale, value.Y*scale);
}
public static Vector2 operator *(float scale, Vector2 vec) {
return vec*scale;
}
public static Vector2 operator /(Vector2 value, float scale) {
return new Vector2(value.X/scale, value.Y/scale);
}
public static bool operator ==(Vector2 left, Vector2 right) {
return left.Equals(right);
}
public static bool operator !=(Vector2 left, Vector2 right) {
return !left.Equals(right);
}
public override System.String ToString() {
return String.Format(System.Globalization.CultureInfo.CurrentCulture, "X:{0} Y:{1}", X.ToString(System.Globalization.CultureInfo.CurrentCulture), Y.ToString(System.Globalization.CultureInfo.CurrentCulture));
}
public override int GetHashCode() {
return X.GetHashCode()+Y.GetHashCode();
}
public override bool Equals(System.Object obj) => obj is Vector2 v && Equals(v);
public bool Equals(Vector2 value) {
return (X== value.X&& Y== value.Y);
}
public static bool Equals(ref Vector2 value1, ref Vector2 value2) {
return (value1.X== value2.X&& value1.Y== value2.Y);
}
}
}
