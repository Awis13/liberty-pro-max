using System;
using System.IO;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.ComponentModel;
namespace GTA {
namespace value {
public sealed partial class Weapon {
private Ped pOwner;
private GTA.Weapon pID;
internal Weapon(Ped Owner, GTA.Weapon ID) {
pOwner= Owner;
pID= ID;
}
public GTA.Weapon Type {
get {
return pID;
}
}
public GTA.WeaponSlot Slot {
get {
if(pID<=GTA.Weapon.Unarmed)return GTA.WeaponSlot.Unarmed;
int slot= 0;
Nat.GET_WEAPONTYPE_SLOT((int)pID, ref slot);
return (GTA.WeaponSlot)slot;
}
}
public bool isPresent {
get {
if(pID== GTA.Weapon.None)return false;
if(pID== GTA.Weapon.Unarmed)return true;
if(!pOwner.Exists()){
Manager.ThrowNonExisting(pOwner);
}
return Nat.HAS_CHAR_GOT_WEAPON(pOwner.Handle, (int)pID);
}
}
public int Ammo {
get {
if(pID== GTA.Weapon.None)return 0;
if(pID== GTA.Weapon.Unarmed)return 1;
if(!pOwner.Exists()){
Manager.ThrowNonExisting(pOwner);
}
if(isPresent){
int ammo= 0;
Nat.GET_AMMO_IN_CHAR_WEAPON(pOwner.Handle, (int)pID, ref ammo);
return ammo;
}
return 0;
}
set {
if(pID<=GTA.Weapon.Unarmed)return ;
if(!pOwner.Exists()){
Manager.ThrowNonExisting(pOwner);
}
if(isPresent)Nat.SET_CHAR_AMMO(pOwner.Handle, (int)pID, value);
else Nat.GIVE_WEAPON_TO_CHAR(pOwner.Handle, (int)pID, value, 0);
}
}
public int AmmoInClip {
get {
if(pID== GTA.Weapon.None)return 0;
if(pID== GTA.Weapon.Unarmed)return 1;
if(!pOwner.Exists()){
Manager.ThrowNonExisting(pOwner);
}
if(Nat.HAS_CHAR_GOT_WEAPON(pOwner.Handle, (int)pID)){
int ammo= 0;
Nat.GET_AMMO_IN_CLIP(pOwner.Handle, (int)pID, ref ammo);
return ammo;
}
return 0;
}
set {
if(pID<=GTA.Weapon.Unarmed)return ;
if(!pOwner.Exists()){
Manager.ThrowNonExisting(pOwner);
}
if(!Nat.HAS_CHAR_GOT_WEAPON(pOwner.Handle, (int)pID)){
Nat.GIVE_WEAPON_TO_CHAR(pOwner.Handle, (int)pID, 1, 0);
}
Nat.SET_AMMO_IN_CLIP(pOwner.Handle, (int)pID, value);
}
}
public int MaxAmmo {
get {
if(pID== GTA.Weapon.None)return 0;
if(pID== GTA.Weapon.Unarmed)return 1;
if(!pOwner.Exists()){
Manager.ThrowNonExisting(pOwner);
}
int ammo= 0;
Nat.GET_MAX_AMMO(pOwner.Handle, (int)pID, ref ammo);
return ammo;
}
}
public int MaxAmmoInClip {
get {
if(pID== GTA.Weapon.None)return 0;
if(pID== GTA.Weapon.Unarmed)return 1;
if(!pOwner.Exists()){
Manager.ThrowNonExisting(pOwner);
}
int ammo= 0;
Nat.GET_MAX_AMMO_IN_CLIP(pOwner.Handle, (int)pID, ref ammo);
return ammo;
}
}
public void Select() {
if(pID== GTA.Weapon.None)return ;
if(!pOwner.Exists()){
Manager.ThrowNonExisting(pOwner);
}
int w= (int)pID;
if(!Nat.HAS_CHAR_GOT_WEAPON(pOwner.Handle, w))Nat.GIVE_WEAPON_TO_CHAR(pOwner.Handle, w, 1, 0);
Nat.SET_CURRENT_CHAR_WEAPON(pOwner.Handle, w, true);
}
public void Remove() {
if(pID<=GTA.Weapon.Unarmed)return ;
if(!pOwner.Exists()){
Manager.ThrowNonExisting(pOwner);
}
Nat.REMOVE_WEAPON_FROM_CHAR(pOwner.Handle, (int)pID);
}
public static implicit operator GTA.Weapon(Weapon source) {
return source.pID;
}
public static bool operator ==(Weapon left, Weapon right) {
if(((object)(left)== null))return ((object)(right)== null);
if(((object)(right)== null))return false;
return (left.pID== right.pID);
}
public static bool operator !=(Weapon left, Weapon right) {
return !(left== right);
}
public static bool operator ==(GTA.Weapon left, Weapon right) {
if(((object)(right)== null))return (left== GTA.Weapon.Unarmed);
return (left== right.pID);
}
public static bool operator !=(GTA.Weapon left, Weapon right) {
return !(left== right);
}
public static bool operator ==(Weapon left, GTA.Weapon right) {
if(((object)(left)== null))return (right== GTA.Weapon.Unarmed);
return (right== left.pID);
}
public static bool operator !=(Weapon left, GTA.Weapon right) {
return !(left== right);
}
}
}
}
