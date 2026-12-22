using System;
using System.IO;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.ComponentModel;
namespace GTA {
namespace value {
public sealed partial class WeaponCollection {
private Ped ped;
private Dictionary<GTA.Weapon, GTA.value.Weapon> pWeaponCache;
internal WeaponCollection(Ped ped) {
this.ped= ped;
}
internal int[] GetAmmoArray() {
if(!ped.Exists()){
Manager.ThrowNonExisting(ped);
}
int[] ammo= new int[19];
int amount= default;
ammo[0]= 0;
for(int i= 1; i<19; i++){
if(Nat.HAS_CHAR_GOT_WEAPON(ped.Handle, i)){
amount= 0;
if(i> 3)Nat.GET_AMMO_IN_CHAR_WEAPON(ped.Handle, i, ref amount);
ammo[i]= amount;
}
else {
ammo[i]= -1;
}
}
return ammo;
}
internal void SetAmmoArray(int[] ammo) {
if(((object)(ammo)== null)|| (ammo.Length<19))return ;
if(!ped.Exists()){
Manager.ThrowNonExisting(ped);
}
for(int i= 1; i<19; i++){
if(ammo[i]>=0)Nat.GIVE_WEAPON_TO_CHAR(ped.Handle, i, ammo[i], 0);
}
}
public value.Weapon FromType(GTA.Weapon weapon) {
GTA.value.Weapon w= default;
if(((object)(pWeaponCache)== null)){
pWeaponCache= new Dictionary<GTA.Weapon, GTA.value.Weapon>();
}
else {
if(pWeaponCache.TryGetValue(weapon, out w))return w;
}
w= new GTA.value.Weapon(ped, weapon);
pWeaponCache.Add(weapon, w);
return w;
}
public value.Weapon inSlot(GTA.WeaponSlot WeaponSlot) {
if(WeaponSlot== GTA.WeaponSlot.Unarmed)return Unarmed;
if(!ped.Exists()){
Manager.ThrowNonExisting(ped);
}
int w= default;
int p4= default, p5= default;
Nat.GET_CHAR_WEAPON_IN_SLOT(ped.Handle, (int)WeaponSlot, ref w, ref p4, ref p5);
if(((int)(w))<=0)return FromType(GTA.Weapon.None);
return FromType((GTA.Weapon)w);
}
public value.Weapon this[GTA.Weapon weapon] {
get {
return FromType(weapon);
}
}
public value.Weapon Current {
get {
return FromType(CurrentType);
}
}
public GTA.Weapon CurrentType {
get {
if(!ped.Exists()){
Manager.ThrowNonExisting(ped);
}
int w= default;
Nat.GET_CURRENT_CHAR_WEAPON(ped.Handle, ref w);
return (GTA.Weapon)w;
}
}
public void Select(GTA.Weapon weapon) {
FromType(weapon).Select();
}
public void RemoveAll() {
if(!ped.Exists()){
Manager.ThrowNonExisting(ped);
}
Nat.REMOVE_ALL_CHAR_WEAPONS(ped.Handle);
}
public value.Weapon Unarmed {
get {
return FromType(GTA.Weapon.Unarmed);
}
}
public value.Weapon BaseballBat {
get {
return FromType(GTA.Weapon.Melee_BaseballBat);
}
}
public value.Weapon Knife {
get {
return FromType(GTA.Weapon.Melee_Knife);
}
}
public value.Weapon Grenades {
get {
return FromType(GTA.Weapon.Thrown_Grenade);
}
}
public value.Weapon MolotovCocktails {
get {
return FromType(GTA.Weapon.Thrown_Molotov);
}
}
public value.Weapon Glock {
get {
return FromType(GTA.Weapon.Handgun_Glock);
}
}
public value.Weapon DesertEagle {
get {
return FromType(GTA.Weapon.Handgun_DesertEagle);
}
}
public value.Weapon BasicShotgun {
get {
return FromType(GTA.Weapon.Shotgun_Basic);
}
}
public value.Weapon BarettaShotgun {
get {
return FromType(GTA.Weapon.Shotgun_Baretta);
}
}
public value.Weapon Uzi {
get {
return FromType(GTA.Weapon.SMG_Uzi);
}
}
public value.Weapon MP5 {
get {
return FromType(GTA.Weapon.SMG_MP5);
}
}
public value.Weapon AssaultRifle_AK47 {
get {
return FromType(GTA.Weapon.Rifle_AK47);
}
}
public value.Weapon AssaultRifle_M4 {
get {
return FromType(GTA.Weapon.Rifle_M4);
}
}
public value.Weapon BasicSniperRifle {
get {
return FromType(GTA.Weapon.SniperRifle_Basic);
}
}
public value.Weapon SniperRifle_M40A1 {
get {
return FromType(GTA.Weapon.SniperRifle_M40A1);
}
}
public value.Weapon RocketLauncher {
get {
return FromType(GTA.Weapon.Heavy_RocketLauncher);
}
}
public value.Weapon AnyMelee {
get {
return inSlot(GTA.WeaponSlot.Melee);
}
}
public value.Weapon AnyHandgun {
get {
return inSlot(GTA.WeaponSlot.Handgun);
}
}
public value.Weapon AnyShotgun {
get {
return inSlot(GTA.WeaponSlot.Shotgun);
}
}
public value.Weapon AnySMG {
get {
return inSlot(GTA.WeaponSlot.SMG);
}
}
public value.Weapon AnyAssaultRifle {
get {
return inSlot(GTA.WeaponSlot.Rifle);
}
}
public value.Weapon AnySniperRifle {
get {
return inSlot(GTA.WeaponSlot.Sniper);
}
}
public value.Weapon AnyHeavyWeapon {
get {
return inSlot(GTA.WeaponSlot.Heavy);
}
}
public value.Weapon AnyThrown {
get {
return inSlot(GTA.WeaponSlot.Thrown);
}
}
public static implicit operator GTA.Weapon(WeaponCollection source) {
if(!source.ped.Exists()){
Manager.ThrowNonExisting(source.ped);
}
int w= default;
Nat.GET_CURRENT_CHAR_WEAPON(source.ped.Handle, ref w);
return (GTA.Weapon)w;
}
public static implicit operator GTA.value.Weapon(WeaponCollection source) {
return source.Current;
}
}
}
}
