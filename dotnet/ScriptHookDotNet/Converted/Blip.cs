using System;
using System.IO;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.ComponentModel;
namespace GTA {
public sealed partial class Blip : @base.HandleObject, @base.iPositioned, @base.iDeletable, @base.iAddressableObject {
public Blip(int Handle) : base(Handle, HandleType.Blip) {
}
internal override bool InternalCheckExists() {
if(pHandle== 0)return false;
return Nat.DOES_BLIP_EXIST(pHandle);
}
public int MemoryAddress {
get {
return 0;
}
}
public GTA.Vector3 Position {
get {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
switch(Type){
case BlipType.Vehicle: {
int id= Nat.GET_BLIP_INFO_ID_CAR_INDEX(pHandle);
float x= default, y= default, z= default;
if(!Nat.DOES_VEHICLE_EXIST(id))return new GTA.Vector3();
Nat.GET_CAR_COORDINATES(id, ref x, ref y, ref z);
return new GTA.Vector3(x, y, z);
}
case BlipType.Ped: {
int id= Nat.GET_BLIP_INFO_ID_PED_INDEX(pHandle);
float x= default, y= default, z= default;
if(!Nat.DOES_CHAR_EXIST(id))return new GTA.Vector3();
Nat.GET_CHAR_COORDINATES(id, ref x, ref y, ref z);
return new GTA.Vector3(x, y, z);
}
case BlipType.Object: {
int id= Nat.GET_BLIP_INFO_ID_OBJECT_INDEX(pHandle);
float x= default, y= default, z= default;
if(!Nat.DOES_OBJECT_EXIST(id))return new GTA.Vector3();
Nat.GET_OBJECT_COORDINATES(id, ref x, ref y, ref z);
return new GTA.Vector3(x, y, z);
}
case BlipType.Coordinate: case BlipType.Contact: {
if(!Nat.DOES_BLIP_EXIST(pHandle))return new GTA.Vector3();
GTA.Vector3 pos= default;
Nat.GET_BLIP_COORDS(pHandle, ref pos);
return pos;
}
case BlipType.Pickup: {
int id= Nat.GET_BLIP_INFO_ID_PICKUP_INDEX(pHandle);
float x= default, y= default, z= default;
if(!Nat.DOES_PICKUP_EXIST(id))return new GTA.Vector3();
Nat.GET_PICKUP_COORDINATES(id, ref x, ref y, ref z);
return new GTA.Vector3(x, y, z);
}
}
return new GTA.Vector3();
}
set {
throw new Exception("Blip position can't be set");
}
}
public BlipColor Color {
get {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
uint c= default;
Nat.GET_BLIP_COLOUR(pHandle, ref c);
return (BlipColor)c;
}
set {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
Nat.CHANGE_BLIP_COLOUR(pHandle, (int)value);
}
}
public BlipDisplay Display {
get {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
return (BlipDisplay)Nat.GET_BLIP_INFO_ID_DISPLAY(pHandle);
}
set {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
Nat.CHANGE_BLIP_DISPLAY(pHandle, (uint)value);
}
}
public int Priority {
set {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
Nat.CHANGE_BLIP_PRIORITY(pHandle, (uint)value);
}
}
public bool Friendly {
set {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
Nat.SET_BLIP_AS_FRIENDLY(pHandle, value);
}
}
public float Scale {
set {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
Nat.CHANGE_BLIP_SCALE(pHandle, value);
}
}
public float Transparency {
set {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
Nat.CHANGE_BLIP_ALPHA(pHandle, value);
}
}
public BlipIcon Icon {
get {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
return (BlipIcon)Nat.GET_BLIP_SPRITE(pHandle);
}
set {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
Nat.CHANGE_BLIP_SPRITE(pHandle, (uint)value);
}
}
public bool ShowOnlyWhenNear {
get {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
return Nat.IS_BLIP_SHORT_RANGE(pHandle);
}
set {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
Nat.SET_BLIP_AS_SHORT_RANGE(pHandle, value);
}
}
public String Name {
get {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
throw new System.NotImplementedException("Blip::Name::get");
}
set {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
Nat.CHANGE_BLIP_NAME_FROM_ASCII(pHandle, value);
}
}
public bool RouteActive {
set {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
Nat.SET_ROUTE(pHandle, value);
}
}
public BlipType Type {
get {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
return (BlipType)Nat.GET_BLIP_INFO_ID_TYPE(pHandle);
}
}
public @base.Object GetAttachedItem() {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
switch(Type){
case BlipType.Vehicle: {
int id= Nat.GET_BLIP_INFO_ID_CAR_INDEX(pHandle);
if(!Nat.DOES_VEHICLE_EXIST(id))return null;
return ContentCache.GetVehicle(id, false);
}
case BlipType.Ped: {
int id= Nat.GET_BLIP_INFO_ID_PED_INDEX(pHandle);
if(!Nat.DOES_CHAR_EXIST(id))return null;
return ContentCache.GetPed(id, false);
}
case BlipType.Object: {
int id= Nat.GET_BLIP_INFO_ID_OBJECT_INDEX(pHandle);
if(!Nat.DOES_OBJECT_EXIST(id))return null;
return ContentCache.GetObject(id, false);
}
case BlipType.Pickup: {
int id= Nat.GET_BLIP_INFO_ID_PICKUP_INDEX(pHandle);
if(!Nat.DOES_PICKUP_EXIST(id))return null;
return ContentCache.GetPickup(id, false);
}
}
return null;
}
public void SetColorRGB(System.Drawing.Color color) {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
Nat.CHANGE_BLIP_COLOUR(pHandle, color.ToArgb());
}
public void Delete() {
if(!this.Exists())return ;
SetExistsFalse();
if(pHandle== 0)return ;
Nat.REMOVE_BLIP(pHandle);
}
public static Blip AddBlip(GTA.Pickup Target) {
if(!Target.Exists()){
Manager.ThrowNonExisting(Target);
}
int b= default;
Nat.ADD_BLIP_FOR_PICKUP(Target.Handle, ref b);
if(b== 0)return null;
return ContentCache.GetBlip(b, true);
}
public static Blip AddBlip(GTA.Object Target) {
if(!Target.Exists()){
Manager.ThrowNonExisting(Target);
}
int b= default;
Nat.ADD_BLIP_FOR_OBJECT(Target.Handle, ref b);
if(b== 0)return null;
return ContentCache.GetBlip(b, true);
}
public static Blip AddBlip(GTA.Vector3 Target) {
int b= default;
Nat.ADD_BLIP_FOR_COORD(Target.X, Target.Y, Target.Z, ref b);
if(b== 0)return null;
return ContentCache.GetBlip(b, true);
}
public static Blip AddBlip(GTA.Vehicle Target) {
if(!Target.Exists()){
Manager.ThrowNonExisting(Target);
}
int b= default;
Nat.ADD_BLIP_FOR_CAR(Target.Handle, ref b);
if(b== 0)return null;
return ContentCache.GetBlip(b, true);
}
public static Blip AddBlip(GTA.Ped Target) {
if(!Target.Exists()){
Manager.ThrowNonExisting(Target);
}
int b= default;
Nat.ADD_BLIP_FOR_CHAR(Target.Handle, ref b);
if(b== 0)return null;
return ContentCache.GetBlip(b, true);
}
public static Blip AddBlipContact(GTA.Vector3 Target) {
int b= default;
Nat.ADD_BLIP_FOR_CONTACT(Target.X, Target.Y, Target.Z, ref b);
if(b== 0)return null;
return ContentCache.GetBlip(b, true);
}
public static Blip[] GetAllBlipsOfType(BlipType type) {
int t= (int)type;
List<Blip> res= new List<Blip>();
int b= Nat.GET_FIRST_BLIP_INFO_ID(t);
while(b!= 0){
if(Nat.DOES_BLIP_EXIST(b))res.Add(ContentCache.GetBlip(b, false));
b= Nat.GET_NEXT_BLIP_INFO_ID(t);
}
return res.ToArray();
}
}
}
