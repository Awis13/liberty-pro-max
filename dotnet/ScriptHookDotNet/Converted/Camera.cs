using System;
using System.IO;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.ComponentModel;
namespace GTA {
public sealed partial class Camera : @base.HandleObject, @base.iPositioned, @base.iRotatable, @base.iDeletable {
public Camera(int Handle) : base(Handle, HandleType.Camera) {
}
internal override bool InternalCheckExists() {
if(pHandle== 0)return false;
return Nat.DOES_CAM_EXIST(pHandle);
}
public Camera() : base(0, HandleType.Camera) {
int c= default;
Nat.CREATE_CAM(14, ref c);
pHandle= c;
ContentCache.AddCamera(this, true);
Deactivate();
}
public Vector3 Position {
get {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
float x= default, y= default, z= default;
Nat.GET_CAM_POS(pHandle, ref x, ref y, ref z);
return new Vector3(x, y, z);
}
set {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
Nat.SET_CAM_POS(pHandle, value.X, value.Y, value.Z);
}
}
public Vector3 Rotation {
get {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
float x= default, y= default, z= default;
Nat.GET_CAM_ROT(pHandle, ref x, ref y, ref z);
return new Vector3(x, y, z);
}
set {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
Nat.SET_CAM_ROT(pHandle, value.X, value.Y, value.Z);
}
}
public Vector3 Direction {
get {
return Helper.RotationToDirection(Rotation);
}
set {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
Rotation= Helper.DirectionToRotation(value, Rotation.Y);
}
}
public float Heading {
get {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
return Rotation.Z;
}
set {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
Vector3 rot= Rotation;
rot.Z= value;
Rotation= rot;
}
}
public float Roll {
get {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
return Rotation.Y;
}
set {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
Vector3 rot= Rotation;
rot.Y= value;
Rotation= rot;
}
}
public float FOV {
get {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
float fov= default;
Nat.GET_CAM_FOV(pHandle, ref fov);
return fov;
}
set {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
Nat.SET_CAM_FOV(pHandle, value);
}
}
public bool isActive {
get {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
return Nat.IS_CAM_ACTIVE(pHandle);
}
set {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
if(value)Activate();
else Deactivate();
}
}
public float DrunkEffectIntensity {
set {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
if(value<=0.0001f)Nat.SET_DRUNK_CAM(pHandle, 0.0f, 0);
else Nat.SET_DRUNK_CAM(pHandle, value, int.MaxValue);
}
}
public void Activate() {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
Nat.ACTIVATE_SCRIPTED_CAMS(true, true);
Nat.SET_CAM_ACTIVE(pHandle, true);
Nat.SET_CAM_PROPAGATE(pHandle, true);
}
public void Deactivate() {
if(!this.Exists())return ;
Nat.SET_CAM_ACTIVE(pHandle, false);
Nat.SET_CAM_PROPAGATE(pHandle, false);
Nat.ACTIVATE_SCRIPTED_CAMS(false, false);
}
public void Delete() {
if(!this.Exists())return ;
SetExistsFalse();
if(pHandle== 0)return ;
if(isActive)Deactivate();
Nat.DESTROY_CAM(pHandle);
}
public bool isSphereVisible(Vector3 Position, float Radius) {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
return Nat.CAM_IS_SPHERE_VISIBLE(pHandle, Position.X, Position.Y, Position.Z, Radius);
}
public void TargetPed(Ped ped) {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
if(!ped.Exists()){
Manager.ThrowNonExisting(ped);
}
Nat.SET_CAM_TARGET_PED(pHandle, ped.Handle);
}
public void LookAt(GTA.Object @object) {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
if(!@object.Exists()){
Manager.ThrowNonExisting(@object);
}
Nat.POINT_CAM_AT_OBJECT(pHandle, @object.Handle);
}
public void LookAt(Vehicle vehicle) {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
if(!vehicle.Exists()){
Manager.ThrowNonExisting(vehicle);
}
Nat.POINT_CAM_AT_VEHICLE(pHandle, vehicle.Handle);
}
public void LookAt(Ped ped) {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
if(!ped.Exists()){
Manager.ThrowNonExisting(ped);
}
Nat.POINT_CAM_AT_PED(pHandle, ped.Handle);
}
public void LookAt(Vector3 Position) {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
Nat.POINT_CAM_AT_COORD(pHandle, Position.X, Position.Y, Position.Z);
}
}
}
