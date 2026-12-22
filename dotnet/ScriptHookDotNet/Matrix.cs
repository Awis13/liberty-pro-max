// A 4x4 matrix with Direct3D's conventions, which are those of
// System.Numerics too.
using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using N = System.Numerics;

namespace GTA {

[Serializable]
[StructLayout(LayoutKind.Sequential, Pack = 4)]
public struct Matrix : IEquatable<Matrix> {
  public float M11, M12, M13, M14, M21, M22, M23, M24, M31, M32, M33, M34, M41, M42, M43, M44;

  static Matrix G(N.Matrix4x4 m) => Unsafe.As<N.Matrix4x4, Matrix>(ref m);
  static N.Matrix4x4 M(Matrix m) => Unsafe.As<Matrix, N.Matrix4x4>(ref m);
  static N.Vector3 V(Vector3 v) => new(v.X, v.Y, v.Z);
  static N.Quaternion Q(Quaternion q) => new(q.X, q.Y, q.Z, q.W);
  static Matrix Each(Matrix a, Matrix b, Func<float, float, float> f) {
    float[] x = a.ToArray(), y = b.ToArray();
    for (var i = 0; i < 16; i++) x[i] = f(x[i], y[i]);
    return MemoryMarshal.Read<Matrix>(MemoryMarshal.AsBytes(x.AsSpan()));
  }

  public static Matrix Identity => G(N.Matrix4x4.Identity);
  public bool IsIdentity => M(this).IsIdentity;
  public float[] ToArray() => new[] { M11, M12, M13, M14, M21, M22, M23, M24, M31, M32, M33, M34, M41, M42, M43, M44 };
  public void Invert() => this = Invert(this);
  public float Determinant() => M(this).GetDeterminant();

  public static Matrix Add(Matrix left, Matrix right) => left + right;
  public static Matrix Subtract(Matrix left, Matrix right) => left - right;
  public static Matrix Multiply(Matrix left, Matrix right) => left * right;
  public static Matrix Multiply(Matrix left, float right) => left * right;
  public static Matrix Divide(Matrix left, Matrix right) => left / right;
  public static Matrix Divide(Matrix left, float right) => left / right;
  public static Matrix Negate(Matrix matrix) => -matrix;
  public static Matrix Lerp(Matrix value1, Matrix value2, float amount) =>
      G(N.Matrix4x4.Lerp(M(value1), M(value2), amount));
  public static Matrix Billboard(Vector3 objectPosition, Vector3 cameraPosition, Vector3 cameraUpVector,
                                 Vector3 cameraForwardVector) =>
      G(N.Matrix4x4.CreateBillboard(V(objectPosition), V(cameraPosition), V(cameraUpVector), V(cameraForwardVector)));
  public static Matrix RotationX(float angle) => G(N.Matrix4x4.CreateRotationX(angle));
  public static Matrix RotationY(float angle) => G(N.Matrix4x4.CreateRotationY(angle));
  public static Matrix RotationZ(float angle) => G(N.Matrix4x4.CreateRotationZ(angle));
  public static Matrix RotationAxis(Vector3 axis, float angle) =>
      G(N.Matrix4x4.CreateFromAxisAngle(N.Vector3.Normalize(V(axis)), angle));
  public static Matrix RotationQuaternion(Quaternion quaternion) => G(N.Matrix4x4.CreateFromQuaternion(Q(quaternion)));
  public static Matrix RotationYawPitchRoll(float yaw, float pitch, float roll) =>
      G(N.Matrix4x4.CreateFromYawPitchRoll(yaw, pitch, roll));
  public static Matrix LookAtLH(Vector3 eye, Vector3 target, Vector3 up) =>
      G(N.Matrix4x4.CreateLookAtLeftHanded(V(eye), V(target), V(up)));
  public static Matrix LookAtRH(Vector3 eye, Vector3 target, Vector3 up) =>
      G(N.Matrix4x4.CreateLookAt(V(eye), V(target), V(up)));
  public static Matrix OrthoLH(float width, float height, float znear, float zfar) =>
      G(N.Matrix4x4.CreateOrthographicLeftHanded(width, height, znear, zfar));
  public static Matrix OrthoRH(float width, float height, float znear, float zfar) =>
      G(N.Matrix4x4.CreateOrthographic(width, height, znear, zfar));
  public static Matrix PerspectiveLH(float width, float height, float znear, float zfar) =>
      G(N.Matrix4x4.CreatePerspectiveLeftHanded(width, height, znear, zfar));
  public static Matrix PerspectiveRH(float width, float height, float znear, float zfar) =>
      G(N.Matrix4x4.CreatePerspective(width, height, znear, zfar));
  public static Matrix Scaling(float x, float y, float z) => G(N.Matrix4x4.CreateScale(x, y, z));
  public static Matrix Scaling(Vector3 scaling) => Scaling(scaling.X, scaling.Y, scaling.Z);
  public static Matrix Translation(float x, float y, float z) => G(N.Matrix4x4.CreateTranslation(x, y, z));
  public static Matrix Translation(Vector3 translation) => Translation(translation.X, translation.Y, translation.Z);
  public static Matrix Invert(Matrix mat) => N.Matrix4x4.Invert(M(mat), out var r) ? G(r) : mat;
  public static Matrix Transpose(Matrix mat) => G(N.Matrix4x4.Transpose(M(mat)));
  static Matrix About(Matrix m, Vector3 centre) =>
      Translation(-centre.X, -centre.Y, -centre.Z) * m * Translation(centre);
  static Vector3 Flat(Vector2 v) => new(v.X, v.Y, 0);
  public static Matrix AffineTransformation(float scaling, Vector3 rotationCenter, Quaternion rotation,
                                            Vector3 translation) =>
      Scaling(scaling, scaling, scaling) * About(RotationQuaternion(rotation), rotationCenter) * Translation(translation);
  public static Matrix AffineTransformation2D(float scaling, Vector2 rotationCenter, float rotation,
                                              Vector2 translation) =>
      Scaling(scaling, scaling, 1) * About(RotationZ(rotation), Flat(rotationCenter)) * Translation(Flat(translation));
  static Matrix Whole(Vector3 scalingCenter, Matrix scalingRotation, Vector3 scaling, Vector3 rotationCenter,
                      Matrix rotation, Vector3 translation) =>
      About(Invert(scalingRotation) * Scaling(scaling) * scalingRotation, scalingCenter) *
      About(rotation, rotationCenter) * Translation(translation);
  public static Matrix Transformation(Vector3 scalingCenter, Quaternion scalingRotation, Vector3 scaling,
                                      Vector3 rotationCenter, Quaternion rotation, Vector3 translation) =>
      Whole(scalingCenter, RotationQuaternion(scalingRotation), scaling, rotationCenter, RotationQuaternion(rotation),
            translation);
  public static Matrix Transformation2D(Vector2 scalingCenter, float scalingRotation, Vector2 scaling,
                                        Vector2 rotationCenter, float rotation, Vector2 translation) =>
      Whole(Flat(scalingCenter), RotationZ(scalingRotation), new Vector3(scaling.X, scaling.Y, 1), Flat(rotationCenter),
            RotationZ(rotation), Flat(translation));

  public static Matrix operator -(Matrix matrix) => G(-M(matrix));
  public static Matrix operator +(Matrix left, Matrix right) => G(M(left) + M(right));
  public static Matrix operator -(Matrix left, Matrix right) => G(M(left) - M(right));
  public static Matrix operator /(Matrix left, Matrix right) => Each(left, right, (a, b) => a / b);
  public static Matrix operator /(Matrix left, float right) => left * (1 / right);
  public static Matrix operator *(Matrix left, Matrix right) => G(M(left) * M(right));
  public static Matrix operator *(Matrix left, float right) => G(M(left) * right);
  public static Matrix operator *(float right, Matrix left) => left * right;
  public static bool operator ==(Matrix left, Matrix right) => left.Equals(right);
  public static bool operator !=(Matrix left, Matrix right) => !left.Equals(right);
  public override string ToString() => M(this).ToString();
  public override int GetHashCode() => M(this).GetHashCode();
  public override bool Equals(object obj) => obj is Matrix m && Equals(m);
  public bool Equals(Matrix value) => M(this) == M(value);
  public static bool Equals(ref Matrix value1, ref Matrix value2) => value1.Equals(value2);
}

}  // namespace GTA
