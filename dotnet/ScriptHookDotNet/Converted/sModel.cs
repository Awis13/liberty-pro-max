using System;
using System.IO;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.ComponentModel;
namespace GTA {
public partial struct Model {
private int pHash;
private String pName;
internal void LoadToMemory() {
if(pHash== 0)return ;
Nat.REQUEST_MODEL(pHash);
}
internal bool LoadToMemoryNow(int timeout) {
if(pHash== 0)return false;
Nat.REQUEST_MODEL(pHash);
if(isInMemory)return true;
DateTime maxtime= default;
if(timeout>=0)maxtime= DateTime.Now+TimeSpan.FromMilliseconds(timeout);
else maxtime= DateTime.MaxValue;
while(!isInMemory){
Game.WaitInCurrentScript(0);
Nat.REQUEST_MODEL(pHash);
if(DateTime.Now> maxtime){
Nat.LOAD_ALL_OBJECTS_NOW();
return isInMemory;
}
}
return true;
}
internal bool LoadToMemoryNow() {
return LoadToMemoryNow(1000);
}
internal void LoadCollisionDataToMemory() {
if(pHash== 0)return ;
Nat.REQUEST_COLLISION_FOR_MODEL((uint)pHash);
}
internal bool LoadCollisionDataToMemoryNow(int timeout) {
if(pHash== 0)return false;
Nat.REQUEST_COLLISION_FOR_MODEL((uint)pHash);
if(isCollisionDataInMemory)return true;
DateTime maxtime= default;
if(timeout>=0)maxtime= DateTime.Now+TimeSpan.FromMilliseconds(timeout);
else maxtime= DateTime.MaxValue;
while(!isCollisionDataInMemory){
Game.WaitInCurrentScript(0);
Nat.REQUEST_COLLISION_FOR_MODEL((uint)pHash);
if(DateTime.Now> maxtime)return false;
}
return true;
}
internal bool LoadCollisionDataToMemoryNow() {
return LoadCollisionDataToMemoryNow(1000);
}
internal void AllowDisposeFromMemory() {
if(pHash== 0)return ;
Nat.MARK_MODEL_AS_NO_LONGER_NEEDED(pHash);
}
internal bool isCollisionDataInMemory {
get {
return Nat.HAS_COLLISION_FOR_MODEL_LOADED((uint)pHash);
}
}
public Model(int Hash) {
pHash= Hash;
pName= String.Empty;
}
public Model(uint Hash) {
pHash= unchecked((int)(Hash));
pName= String.Empty;
}
public Model(String ModelName) {
pName= ModelName;
pHash= Helper.HashOf(ModelName);
}
public static Model Null {
get {
return new Model(0);
}
}
public uint Handle {
get {
return unchecked((uint)(pHash));
}
}
public int Hash {
get {
return pHash;
}
}
public bool isInMemory {
get {
return Nat.HAS_MODEL_LOADED(pHash);
}
}
public bool isValid {
get {
if(pHash== 0)return false;
return Nat.IS_MODEL_IN_CDIMAGE((uint)pHash);
}
}
public bool isBike {
get {
if(pHash== 0)return false;
return Nat.IS_THIS_MODEL_A_BIKE((uint)pHash);
}
}
public bool isBoat {
get {
if(pHash== 0)return false;
return Nat.IS_THIS_MODEL_A_BOAT((uint)pHash);
}
}
public bool isCar {
get {
if(pHash== 0)return false;
return Nat.IS_THIS_MODEL_A_CAR((uint)pHash);
}
}
public bool isHelicopter {
get {
if(pHash== 0)return false;
return Nat.IS_THIS_MODEL_A_HELI((uint)pHash);
}
}
public bool isPed {
get {
if(pHash== 0)return false;
return Nat.IS_THIS_MODEL_A_PED((uint)pHash);
}
}
public bool isPlane {
get {
if(pHash== 0)return false;
return Nat.IS_THIS_MODEL_A_PLANE((uint)pHash);
}
}
public bool isTrain {
get {
if(pHash== 0)return false;
return Nat.IS_THIS_MODEL_A_TRAIN((uint)pHash);
}
}
public bool isVehicle {
get {
if(pHash== 0)return false;
return Nat.IS_THIS_MODEL_A_VEHICLE((uint)pHash);
}
}
public void GetDimensions(ref GTA.Vector3 MinVector, ref GTA.Vector3 MaxVector) {
GTA.Vector3 vec1= default;
GTA.Vector3 vec2= default;
Nat.GET_MODEL_DIMENSIONS((uint)pHash, ref vec1, ref vec2);
MinVector= vec1;
MaxVector= vec2;
}
public GTA.Vector3 GetDimensions() {
GTA.Vector3 vec1= default;
GTA.Vector3 vec2= default;
Nat.GET_MODEL_DIMENSIONS((uint)pHash, ref vec1, ref vec2);
return new GTA.Vector3(vec2.X-vec1.X, vec2.Y-vec1.Y, vec2.Z-vec1.Z);
}
public static Model BasicCopModel {
get {
uint val= default;
Nat.GET_CURRENT_BASIC_COP_MODEL(ref val);
return new Model((int)val);
}
}
public static Model CurrentCopModel {
get {
uint val= default;
Nat.GET_CURRENT_COP_MODEL(ref val);
return new Model((int)val);
}
}
public static Model BasicPoliceCarModel {
get {
uint val= default;
Nat.GET_CURRENT_BASIC_POLICE_CAR_MODEL(ref val);
return new Model((int)val);
}
}
public static Model CurrentPoliceCarModel {
get {
uint val= default;
Nat.GET_CURRENT_POLICE_CAR_MODEL(ref val);
return new Model((int)val);
}
}
public static Model TaxiCarModel {
get {
uint val= default;
Nat.GET_CURRENT_TAXI_CAR_MODEL(ref val);
return new Model((int)val);
}
}
public static Model GetWeaponModel(GTA.Weapon weapon) {
uint val= default;
Nat.GET_WEAPONTYPE_MODEL((int)weapon, ref val);
return new Model((int)val);
}
public static bool operator ==(Model left, Model right) {
return (left.pHash== right.pHash);
}
public static bool operator !=(Model left, Model right) {
return !(left== right);
}
public static implicit operator Model(String source) {
return new Model(source);
}
public static implicit operator Model(int source) {
return new Model(source);
}
public static implicit operator Model(uint source) {
return new Model(source);
}
public static Model FromString(String @string) {
return Helper.StringToModel(@string, new Model(0));
}
public override System.String ToString() {
if(((object)(pName)== null)|| (pName.Length== 0))return ("0x"+Helper.ToHex(pHash));
else return pName;
}
}
}
