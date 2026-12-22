using System;
using System.IO;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.ComponentModel;
namespace GTA {
public sealed partial class Pickup : @base.HandleObject, @base.iPositioned, @base.iInteriorObject, @base.iDeletable {
public Pickup(int Handle) : base(Handle, HandleType.Pickup) {
}
internal override bool InternalCheckExists() {
if(pHandle== 0)return false;
return Nat.DOES_PICKUP_EXIST(pHandle);
}
public Vector3 Position {
get {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
float x= default, y= default, z= default;
Nat.GET_PICKUP_COORDINATES(pHandle, ref x, ref y, ref z);
return new Vector3(x, y, z);
}
set {
throw new NotImplementedException("It is not possible to change a pickup position");
}
}
public Room CurrentRoom {
get {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
uint rk= default;
Nat.GET_ROOM_KEY_FROM_PICKUP(pHandle, ref rk);
return new Room(unchecked((int)(rk)), 0);
}
set {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
Nat.ADD_PICKUP_TO_INTERIOR_ROOM_BY_KEY(pHandle, unchecked((uint)(value.RoomKey)));
}
}
public bool CollectableByCar {
set {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
Nat.SET_PICKUP_COLLECTABLE_BY_CAR(pHandle, value);
}
}
public bool HasBeenCollected {
get {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
return Nat.HAS_PICKUP_BEEN_COLLECTED(pHandle);
}
}
public void GiveToPed(Ped ped) {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
if(!ped.Exists()){
Manager.ThrowNonExisting(ped);
}
Nat.GIVE_PED_PICKUP_OBJECT(ped.Handle, pHandle, true);
}
public Blip AttachBlip() {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
return Blip.AddBlip(this);
}
public void Delete() {
if(!this.Exists())return ;
SetExistsFalse();
if(pHandle== 0)return ;
Nat.REMOVE_PICKUP(pHandle);
}
public static GTA.Pickup CreatePickup(Vector3 Position, GTA.Model Model, PickupType Type, Vector3 Rotation) {
if(!Model.LoadToMemoryNow())return null;
int res= 0;
Nat.CREATE_PICKUP_ROTATE(Model.Hash, (int)Type, 0, Position.X, Position.Y, Position.Z, Rotation.X, Rotation.Y, Rotation.Z, ref res);
Model.AllowDisposeFromMemory();
if(res== 0)return null;
return ContentCache.GetPickup(res, true);
}
public static GTA.Pickup CreatePickup(Vector3 Position, GTA.Model Model, PickupType Type) {
if(!Model.LoadToMemoryNow())return null;
int res= 0;
Nat.CREATE_PICKUP(Model.Hash, (int)Type, Position.X, Position.Y, Position.Z, ref res, false);
Model.AllowDisposeFromMemory();
if(res== 0)return null;
return ContentCache.GetPickup(res, true);
}
public static GTA.Pickup CreateWeaponPickup(Vector3 Position, GTA.Weapon Weapon, int Ammo, Vector3 Rotation) {
GTA.Model model= Model.GetWeaponModel(Weapon);
if(!model.LoadToMemoryNow())return null;
int res= 0;
Nat.CREATE_PICKUP_ROTATE(model.Hash, (int)PickupType.Weapon, Ammo, Position.X, Position.Y, Position.Z, Rotation.X, Rotation.Y, Rotation.Z, ref res);
model.AllowDisposeFromMemory();
if(res== 0)return null;
return ContentCache.GetPickup(res, true);
}
public static GTA.Pickup CreateWeaponPickup(Vector3 Position, GTA.Weapon Weapon, int Ammo) {
GTA.Model model= Model.GetWeaponModel(Weapon);
if(!model.LoadToMemoryNow())return null;
int res= 0;
Nat.CREATE_PICKUP_WITH_AMMO(model.Hash, (int)PickupType.Weapon, Ammo, Position.X, Position.Y, Position.Z, ref res);
model.AllowDisposeFromMemory();
if(res== 0)return null;
return ContentCache.GetPickup(res, true);
}
public static GTA.Pickup CreateMoneyPickup(Vector3 Position, int MoneyAmount) {
int res= 0;
Nat.CREATE_MONEY_PICKUP(Position.X, Position.Y, Position.Z, MoneyAmount, true, ref res);
if(res== 0)return null;
return ContentCache.GetPickup(res, true);
}
}
}
