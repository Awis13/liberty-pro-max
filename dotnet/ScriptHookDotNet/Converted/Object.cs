using System;
using System.IO;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.ComponentModel;
namespace GTA {
public sealed partial class Object : @base.HandleObject, @base.iComplexObject {
// The game's memory is not a mod's to use here (MemoryStream).
public int MemoryAddress => 0;
public Object(int Handle) : base(Handle, HandleType.Object) {
}
internal bool RecordCollisions {
set {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
Nat.SET_OBJECT_RECORDS_COLLISIONS(pHandle, value);
}
}
internal bool Dynamic {
set {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
Nat.SET_OBJECT_DYNAMIC(pHandle, value);
}
}
internal override bool InternalCheckExists() {
if(pHandle== 0)return false;
return Nat.DOES_OBJECT_EXIST(pHandle);
}
public Vector3 Position {
get {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
float x= default, y= default, z= default;
Nat.GET_OBJECT_COORDINATES(pHandle, ref x, ref y, ref z);
return new Vector3(x, y, z);
}
set {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
Nat.SET_OBJECT_COORDINATES(pHandle, value.X, value.Y, value.Z);
}
}
public Vector3 Rotation {
get {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
return RotationQuaternion.ToRotation();
}
set {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
Nat.SET_OBJECT_ROTATION(pHandle, value.X, value.Y, value.Z);
}
}
public Quaternion RotationQuaternion {
get {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
float x= default, y= default, z= default, w= default;
Nat.GET_OBJECT_QUATERNION(pHandle, ref x, ref y, ref z, ref w);
return new Quaternion(x, y, z, w);
}
set {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
Nat.SET_OBJECT_QUATERNION(pHandle, value.X, value.Y, value.Z, value.W);
}
}
public float Heading {
get {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
float val= default;
Nat.GET_OBJECT_HEADING(pHandle, ref val);
return val;
}
set {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
Nat.SET_OBJECT_HEADING(pHandle, value);
}
}
public Vector3 Direction {
get {
return Game.HeadingToDirection(Heading);
}
}
public Room CurrentRoom {
get {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
uint rk= default;
Nat.GET_ROOM_KEY_FROM_OBJECT(pHandle, ref rk);
return new Room(unchecked((int)(rk)), 0);
}
set {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
Nat.ADD_OBJECT_TO_INTERIOR_ROOM_BY_KEY(pHandle, (uint)value.RoomKey);
}
}
public GTA.Model Model {
get {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
uint model= default;
Nat.GET_OBJECT_MODEL(pHandle, ref model);
return new GTA.Model(model);
}
}
public bool Visible {
set {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
Nat.SET_OBJECT_VISIBLE(pHandle, value);
}
}
public bool isOnFire {
get {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
return Nat.IS_OBJECT_ON_FIRE(pHandle);
}
set {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
if(value){
int fire= Nat.START_OBJECT_FIRE(pHandle);
if(fire== 0)return ;
ContentCache.GetFire(fire, true);
}
else {
Nat.EXTINGUISH_OBJECT_FIRE(pHandle);
}
}
}
public bool FreezePosition {
set {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
Nat.FREEZE_OBJECT_POSITION(pHandle, value);
}
}
public Vector3 Velocity {
get {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
float x= default, y= default, z= default;
Nat.GET_OBJECT_VELOCITY(pHandle, ref x, ref y, ref z);
return new Vector3(x, y, z);
}
set {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
ApplyForce(value, Velocity);
}
}
public void ApplyForce(Vector3 Direction, Vector3 Rotation) {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
Nat.APPLY_FORCE_TO_OBJECT(pHandle, 3, Direction.X, Direction.Y, Direction.Z, Rotation.X, Rotation.Y, Rotation.Z, 0, 0, 1, 1);
}
public void ApplyForce(Vector3 Direction) {
ApplyForce(Direction, new Vector3());
}
public void ApplyForceRelative(Vector3 Direction, Vector3 Rotation) {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
Nat.APPLY_FORCE_TO_OBJECT(pHandle, 3, Direction.X, Direction.Y, Direction.Z, Rotation.X, Rotation.Y, Rotation.Z, 0, 1, 1, 1);
}
public void ApplyForceRelative(Vector3 Direction) {
ApplyForceRelative(Direction, new Vector3());
}
public bool isAttachedSomewhere {
get {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
return Nat.IS_OBJECT_ATTACHED(pHandle);
}
}
public bool Collision {
set {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
Nat.SET_OBJECT_COLLISION(pHandle, value);
}
}
public GTA.Vector3 GetOffsetPosition(GTA.Vector3 Offset) {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
float x= 0.0f;
float y= 0.0f;
float z= 0.0f;
Nat.GET_OFFSET_FROM_OBJECT_IN_WORLD_COORDS(pHandle, Offset.X, Offset.Y, Offset.Z, ref x, ref y, ref z);
return new GTA.Vector3(x, y, z);
}
public Blip AttachBlip() {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
return Blip.AddBlip(this);
}
public void AttachToPed(Ped ped, Bone bone, Vector3 PositionOffset, Vector3 Rotation) {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
if(!ped.Exists()){
Manager.ThrowNonExisting(ped);
}
CurrentRoom= ped.CurrentRoom;
if(isAttachedSomewhere)Detach();
Nat.ATTACH_OBJECT_TO_PED(pHandle, ped.Handle, (uint)bone, PositionOffset.X, PositionOffset.Y, PositionOffset.Z, Rotation.X, Rotation.Y, Rotation.Z, 0);
}
public void AttachToVehicle(Vehicle vehicle, Vector3 PositionOffset, Vector3 Rotation) {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
if(!vehicle.Exists()){
Manager.ThrowNonExisting(vehicle);
}
if(isAttachedSomewhere)Detach();
Nat.ATTACH_OBJECT_TO_CAR(pHandle, vehicle.Handle, 0, PositionOffset.X, PositionOffset.Y, PositionOffset.Z, Rotation.X, Rotation.Y, Rotation.Z);
}
public void Delete() {
if(!this.Exists())return ;
SetExistsFalse();
if(pHandle== 0)return ;
int obj= pHandle;
Nat.DELETE_OBJECT(ref obj);
}
public void Detach() {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
Nat.DETACH_OBJECT(pHandle, true);
}
public void NoLongerNeeded() {
if(!this.Exists())return ;
Nat.MARK_OBJECT_AS_NO_LONGER_NEEDED(ref pHandle);
}
}
}
