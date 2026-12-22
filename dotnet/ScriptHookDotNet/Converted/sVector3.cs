using System;
using System.IO;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.ComponentModel;
namespace GTA {
[System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Sequential,Pack=4)]
public partial struct Vector3 {
internal float LengthSquared() {
return (X*X)+(Y*Y)+(Z*Z);
}
public float X;
public float Y;
public float Z;
public Vector3(Vector2 value, float z) {
X= value.X;
Y= value.Y;
Z= z;
}
public Vector3(float x, float y, float z) {
X= x;
Y= y;
Z= z;
}
public static Vector3 ToGTA(System.Numerics.Vector3 value) {
return new Vector3(value.X, value.Y, value.Z);
}
public System.Numerics.Vector3 ToNumerics() {
return new System.Numerics.Vector3(X, Y, Z);
}
public float Length() {
return ((float)(Math.Sqrt((X*X)+(Y*Y)+(Z*Z))));
}
public void Normalize() {
float length= Length();
if(length== 0)return ;
float num= 1/length;
X*=num;
Y*=num;
Z*=num;
}
public static Vector3 Add(Vector3 left, Vector3 right) {
return new Vector3(left.X+right.X, left.Y+right.Y, left.Z+right.Z);
}
public static Vector3 Subtract(Vector3 left, Vector3 right) {
return new Vector3(left.X-right.X, left.Y-right.Y, left.Z-right.Z);
}
public static Vector3 Multiply(Vector3 value, float scale) {
return new Vector3(value.X*scale, value.Y*scale, value.Z*scale);
}
public static Vector3 Modulate(Vector3 left, Vector3 right) {
return new Vector3(left.X*right.X, left.Y*right.Y, left.Z*right.Z);
}
public static Vector3 Divide(Vector3 value, float scale) {
return new Vector3(value.X/scale, value.Y/scale, value.Z/scale);
}
public static Vector3 Negate(Vector3 value) {
return new Vector3(-value.X, -value.Y, -value.Z);
}
public static Vector3 Clamp(Vector3 value, Vector3 min, Vector3 max) {
float x= value.X;
x= (x> max.X)? max.X: x;
x= (x<min.X)? min.X: x;
float y= value.Y;
y= (y> max.Y)? max.Y: y;
y= (y<min.Y)? min.Y: y;
float z= value.Z;
z= (z> max.Z)? max.Z: z;
z= (z<min.Z)? min.Z: z;
return new Vector3(x, y, z);
}
public static Vector3 Lerp(Vector3 start, Vector3 end, float factor) {
Vector3 vector= default;
vector.X= start.X+((end.X-start.X)*factor);
vector.Y= start.Y+((end.Y-start.Y)*factor);
vector.Z= start.Z+((end.Z-start.Z)*factor);
return vector;
}
public static Vector3 Normalize(Vector3 vector) {
vector.Normalize();
return vector;
}
public static float Dot(Vector3 left, Vector3 right) {
return (left.X*right.X+left.Y*right.Y+left.Z*right.Z);
}
public static Vector3 Cross(Vector3 left, Vector3 right) {
Vector3 result= default;
result.X= left.Y*right.Z-left.Z*right.Y;
result.Y= left.Z*right.X-left.X*right.Z;
result.Z= left.X*right.Y-left.Y*right.X;
return result;
}
public static Vector3 Reflect(Vector3 vector, Vector3 normal) {
Vector3 result= default;
float dot= ((vector.X*normal.X)+(vector.Y*normal.Y))+(vector.Z*normal.Z);
result.X= vector.X-((2.0f*dot)*normal.X);
result.Y= vector.Y-((2.0f*dot)*normal.Y);
result.Z= vector.Z-((2.0f*dot)*normal.Z);
return result;
}
public static Vector4 Transform(Vector3 vector, Matrix transform) {
Vector4 result= default;
result.X= (((vector.X*transform.M11)+(vector.Y*transform.M21))+(vector.Z*transform.M31))+transform.M41;
result.Y= (((vector.X*transform.M12)+(vector.Y*transform.M22))+(vector.Z*transform.M32))+transform.M42;
result.Z= (((vector.X*transform.M13)+(vector.Y*transform.M23))+(vector.Z*transform.M33))+transform.M43;
result.W= (((vector.X*transform.M14)+(vector.Y*transform.M24))+(vector.Z*transform.M34))+transform.M44;
return result;
}
public static Vector4 Transform(Vector3 value, Quaternion rotation) {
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
vector.W= 1.0f;
return vector;
}
public static Vector3 TransformCoordinate(Vector3 coord, Matrix transform) {
Vector4 vector= default;
vector.X= (((coord.X*transform.M11)+(coord.Y*transform.M21))+(coord.Z*transform.M31))+transform.M41;
vector.Y= (((coord.X*transform.M12)+(coord.Y*transform.M22))+(coord.Z*transform.M32))+transform.M42;
vector.Z= (((coord.X*transform.M13)+(coord.Y*transform.M23))+(coord.Z*transform.M33))+transform.M43;
vector.W= 1/((((coord.X*transform.M14)+(coord.Y*transform.M24))+(coord.Z*transform.M34))+transform.M44);
return new Vector3(vector.X*vector.W, vector.Y*vector.W, vector.Z*vector.W);
}
public static Vector3 TransformNormal(Vector3 normal, Matrix transform) {
Vector3 vector= default;
vector.X= ((normal.X*transform.M11)+(normal.Y*transform.M21))+(normal.Z*transform.M31);
vector.Y= ((normal.X*transform.M12)+(normal.Y*transform.M22))+(normal.Z*transform.M32);
vector.Z= ((normal.X*transform.M13)+(normal.Y*transform.M23))+(normal.Z*transform.M33);
return vector;
}
public static Vector3 Project(Vector3 vector, int x, int y, int width, int height, float minZ, float maxZ, Matrix worldViewProjection) {
vector= Vector3.TransformCoordinate(vector, worldViewProjection);
return new Vector3(((1.0f+vector.X)*0.5f*width)+x, ((1.0f-vector.Y)*0.5f*height)+y, (vector.Z*(maxZ-minZ))+minZ);
}
public static Vector3 Unproject(Vector3 vector, int x, int y, int width, int height, float minZ, float maxZ, Matrix worldViewProjection) {
Vector3 v= default;
Matrix matrix= Matrix.Invert(worldViewProjection);
v.X= (((vector.X-x)/width)*2.0f)-1.0f;
v.Y= -((((vector.Y-y)/height)*2.0f)-1.0f);
v.Z= (vector.Z-minZ)/(maxZ-minZ);
return Vector3.TransformCoordinate(v, matrix);
}
public static Vector3 Minimize(Vector3 left, Vector3 right) {
Vector3 vector= default;
vector.X= (left.X<right.X)? left.X: right.X;
vector.Y= (left.Y<right.Y)? left.Y: right.Y;
vector.Z= (left.Z<right.Z)? left.Z: right.Z;
return vector;
}
public static Vector3 Maximize(Vector3 left, Vector3 right) {
Vector3 vector= default;
vector.X= (left.X> right.X)? left.X: right.X;
vector.Y= (left.Y> right.Y)? left.Y: right.Y;
vector.Z= (left.Z> right.Z)? left.Z: right.Z;
return vector;
}
public static Vector3 operator +(Vector3 left, Vector3 right) {
return new Vector3(left.X+right.X, left.Y+right.Y, left.Z+right.Z);
}
public static Vector3 operator -(Vector3 left, Vector3 right) {
return new Vector3(left.X-right.X, left.Y-right.Y, left.Z-right.Z);
}
public static Vector3 operator -(Vector3 value) {
return new Vector3(-value.X, -value.Y, -value.Z);
}
public static Vector3 operator *(Vector3 value, float scale) {
return new Vector3(value.X*scale, value.Y*scale, value.Z*scale);
}
public static Vector3 operator *(float scale, Vector3 vec) {
return vec*scale;
}
public static Vector3 operator /(Vector3 value, float scale) {
return new Vector3(value.X/scale, value.Y/scale, value.Z/scale);
}
public static bool operator ==(Vector3 left, Vector3 right) {
return left.Equals(right);
}
public static bool operator !=(Vector3 left, Vector3 right) {
return !left.Equals(right);
}
public override System.String ToString() {
return String.Format(System.Globalization.CultureInfo.InvariantCulture, "X:{0} Y:{1} Z:{2}", Helper.FloatToString(X), Helper.FloatToString(Y), Helper.FloatToString(Z));
}
public override int GetHashCode() {
return X.GetHashCode()+Y.GetHashCode()+Z.GetHashCode();
}
public override bool Equals(System.Object obj) => obj is Vector3 v && Equals(v);
public bool Equals(Vector3 value) {
return (X== value.X&& Y== value.Y&& Z== value.Z);
}
public static bool Equals(ref Vector3 value1, ref Vector3 value2) {
return (value1.X== value2.X&& value1.Y== value2.Y&& value1.Z== value2.Z);
}
public Vector3 Around(float Distance) {
return new Vector3(X, Y, Z)+Vector3.RandomXY()*Distance;
}
public Vector3 ToGround() {
return World.GetGroundPosition(new Vector3(X, Y, Z));
}
public float ToHeading() {
return Helper.DirectionToHeading(new Vector3(X, Y, Z));
}
public float DistanceTo(Vector3 Position) {
return (Position-new Vector3(X, Y, Z)).Length();
}
public float DistanceTo2D(Vector3 Position) {
Position.Z= 0.0f;
return (Position-new Vector3(X, Y, 0.0f)).Length();
}
public static Vector3 RandomXYZ() {
Vector3 v= default;
v.X= (float)(Helper.Random.NextDouble()-0.5);
v.Y= (float)(Helper.Random.NextDouble()-0.5);
v.Z= (float)(Helper.Random.NextDouble()-0.5);
v.Normalize();
return v;
}
public static Vector3 RandomXY() {
Vector3 v= default;
v.X= (float)(Helper.Random.NextDouble()-0.5);
v.Y= (float)(Helper.Random.NextDouble()-0.5);
v.Z= 0.0f;
v.Normalize();
return v;
}
public System.String ToString(String Seperator, int Digits) {
return String.Format(System.Globalization.CultureInfo.InvariantCulture, "{0}{3}{1}{3}{2}", Helper.FloatToString(X, Digits), Helper.FloatToString(Y, Digits), Helper.FloatToString(Z, Digits), Seperator);
}
public static Vector3 Zero {
get {
return new Vector3(0.0f, 0.0f, 0.0f);
}
}
public static Vector3 WorldUp {
get {
return new Vector3(0.0f, 0.0f, 1.0f);
}
}
public static Vector3 WorldDown {
get {
return new Vector3(0.0f, 0.0f, -1.0f);
}
}
public static Vector3 WorldNorth {
get {
return new Vector3(0.0f, 1.0f, 0.0f);
}
}
public static Vector3 WorldSouth {
get {
return new Vector3(0.0f, -1.0f, 0.0f);
}
}
public static Vector3 WorldEast {
get {
return new Vector3(1.0f, 0.0f, 0.0f);
}
}
public static Vector3 WorldWest {
get {
return new Vector3(-1.0f, 0.0f, 0.0f);
}
}
public static Vector3 RelativeRight {
get {
return new Vector3(1.0f, 0.0f, 0.0f);
}
}
public static Vector3 RelativeLeft {
get {
return new Vector3(-1.0f, 0.0f, 0.0f);
}
}
public static Vector3 RelativeFront {
get {
return new Vector3(0.0f, 1.0f, 0.0f);
}
}
public static Vector3 RelativeBack {
get {
return new Vector3(0.0f, -1.0f, 0.0f);
}
}
public static Vector3 RelativeTop {
get {
return new Vector3(0.0f, 0.0f, 1.0f);
}
}
public static Vector3 RelativeBottom {
get {
return new Vector3(0.0f, 0.0f, -1.0f);
}
}
}
}
