using System;
using System.IO;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.ComponentModel;
namespace GTA {
public sealed partial class Vehicle : @base.HandleObject, @base.iComplexObject, @base.iMissionObject {
// The game's memory is not a mod's to use here (MemoryStream).
public int MemoryAddress => 0;
private Dictionary<GTA.VehicleDoor, GTA.value.VehicleDoor> pDoorCache;
private Dictionary<int, GTA.value.VehicleExtra> pExtraCache;
private static Vehicle pAnyVehicle= new Vehicle(0);
public Vehicle(int handle) : base(handle, HandleType.Vehicle) {
}
internal static Vehicle AnyVehicle {
get {
return pAnyVehicle;
}
}
internal override bool InternalCheckExists() {
if(pHandle== 0)return false;
return Nat.DOES_VEHICLE_EXIST(pHandle);
}
public Vector3 Position {
get {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
float x= default, y= default, z= default;
Nat.GET_CAR_COORDINATES(pHandle, ref x, ref y, ref z);
return new Vector3(x, y, z);
}
set {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
Nat.SET_CAR_COORDINATES(pHandle, value.X, value.Y, value.Z);
}
}
public float Heading {
get {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
float val= default;
Nat.GET_CAR_HEADING(pHandle, ref val);
return (int)val;
}
set {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
Nat.SET_CAR_HEADING(pHandle, value);
}
}
public Vector3 Direction {
get {
return Game.HeadingToDirection(Heading);
}
}
public Vector3 Rotation {
get {
return RotationQuaternion.ToRotation();
}
set {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
RotationQuaternion= Quaternion.FromRotation(value);
}
}
public Quaternion RotationQuaternion {
get {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
float x= default, y= default, z= default, w= default;
Nat.GET_VEHICLE_QUATERNION(pHandle, ref x, ref y, ref z, ref w);
return new Quaternion(x, y, z, w);
}
set {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
Nat.SET_VEHICLE_QUATERNION(pHandle, value.X, value.Y, value.Z, value.W);
}
}
public Room CurrentRoom {
get {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
int ii= 0;
uint rk= 0;
Nat.GET_INTERIOR_FROM_CAR(pHandle, ref ii);
Nat.GET_KEY_FOR_CAR_IN_ROOM(pHandle, ref rk);
return new Room(unchecked((int)(rk)), ii);
}
set {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
Nat.SET_ROOM_FOR_CAR_BY_KEY(pHandle, value.InteriorID);
}
}
public float CurrentRPM {
get {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
return Nat.GET_VEHICLE_ENGINE_REVS(pHandle);
}
}
public GTA.Model Model {
get {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
uint model= default;
Nat.GET_CAR_MODEL(pHandle, ref model);
return new GTA.Model(model);
}
}
public bool Visible {
set {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
Nat.SET_CAR_VISIBLE(pHandle, value);
}
}
public bool isOnFire {
get {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
return Nat.IS_CAR_ON_FIRE(pHandle);
}
set {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
if(value){
int fire= Nat.START_CAR_FIRE(pHandle);
if(fire== 0)return ;
ContentCache.GetFire(fire, true);
}
else {
Nat.EXTINGUISH_CAR_FIRE(pHandle);
}
}
}
public bool isRequiredForMission {
get {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
return Nat.IS_CAR_A_MISSION_CAR(pHandle);
}
set {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
if(value)Nat.SET_CAR_AS_MISSION_CAR(pHandle);
else NoLongerNeeded();
}
}
public bool FreezePosition {
set {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
Nat.FREEZE_CAR_POSITION(pHandle, value);
}
}
public Vector3 Velocity {
get {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
return Direction*Speed;
}
set {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
ApplyForce(value);
}
}
public void ApplyForce(Vector3 Direction, Vector3 Rotation) {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
Nat.APPLY_FORCE_TO_CAR(pHandle, 3, Direction.X, Direction.Y, Direction.Z, Rotation.X, Rotation.Y, Rotation.Z, 0, 0, 1, 1);
}
public void ApplyForce(Vector3 Direction) {
ApplyForce(Direction, new Vector3());
}
public void ApplyForceRelative(Vector3 Direction, Vector3 Rotation) {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
Nat.APPLY_FORCE_TO_CAR(pHandle, 3, Direction.X, Direction.Y, Direction.Z, Rotation.X, Rotation.Y, Rotation.Z, 0, 1, 1, 1);
}
public void ApplyForceRelative(Vector3 Direction) {
ApplyForceRelative(Direction, new Vector3());
}
public bool AllowSirenWithoutDriver {
set {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
Nat.SET_SIREN_WITH_NO_DRIVER(pHandle, value);
}
}
public bool CanBeDamaged {
set {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
Nat.SET_CAR_CAN_BE_DAMAGED(pHandle, value);
}
}
public bool CanBeVisiblyDamaged {
set {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
Nat.SET_CAR_CAN_BE_VISIBLY_DAMAGED(pHandle, value);
}
}
public bool CanTiresBurst {
set {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
Nat.SET_CAN_BURST_CAR_TYRES(pHandle, value);
}
}
public float Dirtyness {
get {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
float res= default;
Nat.GET_VEHICLE_DIRT_LEVEL(pHandle, ref res);
return res;
}
set {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
Nat.SET_VEHICLE_DIRT_LEVEL(pHandle, value);
}
}
public GTA.DoorLock DoorLock {
get {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
uint value= default;
Nat.GET_CAR_DOOR_LOCK_STATUS(pHandle, ref value);
return (GTA.DoorLock)value;
}
set {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
Nat.LOCK_CAR_DOORS(pHandle, (uint)value);
}
}
public float EngineHealth {
get {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
return Nat.GET_ENGINE_HEALTH(pHandle);
}
set {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
Nat.SET_ENGINE_HEALTH(pHandle, value);
if(value<=0.0F)Nat.SET_CAR_ENGINE_ON(pHandle, false, true);
}
}
public bool EngineRunning {
get {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
return (CurrentRPM> 0.0f);
}
set {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
if(value)Nat.SET_CAR_ENGINE_ON(pHandle, true, false);
else Nat.SET_CAR_ENGINE_ON(pHandle, false, false);
}
}
public bool HazardLightsOn {
set {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
Nat.SET_VEH_HAZARDLIGHTS(pHandle, value);
}
}
public bool InteriorLightOn {
set {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
Nat.SET_VEH_INTERIORLIGHT(pHandle, value);
}
}
public int Health {
get {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
uint val= default;
Nat.GET_CAR_HEALTH(pHandle, ref val);
return (int)val;
}
set {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
Nat.SET_CAR_HEALTH(pHandle, value);
}
}
public bool isDriveable {
get {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
return Nat.IS_VEH_DRIVEABLE(pHandle);
}
}
public bool isOnAllWheels {
get {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
return Nat.IS_VEHICLE_ON_ALL_WHEELS(pHandle);
}
}
public bool isOnScreen {
get {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
return Nat.IS_CAR_ON_SCREEN(pHandle);
}
}
public bool isAlive {
get {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
return !Nat.IS_CAR_DEAD(pHandle);
}
}
public bool isUpright {
get {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
return Nat.IS_CAR_UPRIGHT(pHandle);
}
}
public bool isUpsideDown {
get {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
return Nat.IS_CAR_UPSIDEDOWN(pHandle);
}
}
public String Name {
get {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
uint model= default;
Nat.GET_CAR_MODEL(pHandle, ref model);
return Nat.GET_DISPLAY_NAME_FROM_VEHICLE_MODEL(model);
}
}
public bool LightsOn {
get {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
return false;
}
}
public bool NeedsToBeHotwired {
set {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
Nat.SET_NEEDS_TO_BE_HOTWIRED(pHandle, value);
}
}
public int PassengerSeats {
get {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
int val= default;
Nat.GET_MAXIMUM_NUMBER_OF_PASSENGERS(pHandle, ref val);
return (int)val;
}
}
public float PetrolTankHealth {
get {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
return Nat.GET_PETROL_TANK_HEALTH(pHandle);
}
set {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
Nat.SET_PETROL_TANK_HEALTH(pHandle, value);
}
}
public bool PreviouslyOwnedByPlayer {
set {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
Nat.SET_HAS_BEEN_OWNED_BY_PLAYER(pHandle, value);
}
}
public bool SirenActive {
get {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
return Nat.IS_CAR_SIREN_ON(pHandle);
}
set {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
Nat.SWITCH_CAR_SIREN(pHandle, value);
}
}
public float Speed {
get {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
float s= default;
Nat.GET_CAR_SPEED(pHandle, ref s);
return s;
}
set {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
if(Model.isTrain){
Nat.SET_TRAIN_SPEED(pHandle, value);
Nat.SET_TRAIN_CRUISE_SPEED(pHandle, value);
}
else {
Nat.SET_CAR_FORWARD_SPEED(pHandle, value);
}
}
}
public GTA.ColorIndex Color {
get {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
int c1= default, c2= default;
Nat.GET_CAR_COLOURS(pHandle, ref c1, ref c2);
return new GTA.ColorIndex((int)c1);
}
set {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
int c1= default, c2= default;
Nat.GET_CAR_COLOURS(pHandle, ref c1, ref c2);
c1= value.Index;
Nat.CHANGE_CAR_COLOUR(pHandle, c1, c2);
}
}
public GTA.ColorIndex SpecularColor {
get {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
int c1= default, c2= default;
Nat.GET_EXTRA_CAR_COLOURS(pHandle, ref c1, ref c2);
return new GTA.ColorIndex((int)c1);
}
set {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
int c1= default, c2= default;
Nat.GET_EXTRA_CAR_COLOURS(pHandle, ref c1, ref c2);
c1= value.Index;
Nat.SET_EXTRA_CAR_COLOURS(pHandle, c1, c2);
}
}
public GTA.ColorIndex FeatureColor1 {
get {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
int c1= default, c2= default;
Nat.GET_CAR_COLOURS(pHandle, ref c1, ref c2);
return new GTA.ColorIndex((int)c2);
}
set {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
int c1= default, c2= default;
Nat.GET_CAR_COLOURS(pHandle, ref c1, ref c2);
c2= value.Index;
Nat.CHANGE_CAR_COLOUR(pHandle, c1, c2);
}
}
public GTA.ColorIndex FeatureColor2 {
get {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
int c1= default, c2= default;
Nat.GET_EXTRA_CAR_COLOURS(pHandle, ref c1, ref c2);
return new GTA.ColorIndex((int)c2);
}
set {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
int c1= default, c2= default;
Nat.GET_EXTRA_CAR_COLOURS(pHandle, ref c1, ref c2);
c2= value.Index;
Nat.SET_EXTRA_CAR_COLOURS(pHandle, c1, c2);
}
}
public Blip AttachBlip() {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
return Blip.AddBlip(this);
}
public value.VehicleDoor Door(GTA.VehicleDoor index) {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
GTA.value.VehicleDoor res= default;
if(((object)(pDoorCache)== null)){
pDoorCache= new Dictionary<GTA.VehicleDoor, GTA.value.VehicleDoor>();
}
else {
if(pDoorCache.TryGetValue(index, out res))return res;
}
res= new GTA.value.VehicleDoor(this, index);
pDoorCache.Add(index, res);
return res;
}
public value.VehicleExtra Extras(int index) {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
GTA.value.VehicleExtra res= default;
if(((object)(pExtraCache)== null)){
pExtraCache= new Dictionary<int, GTA.value.VehicleExtra>();
}
else {
if(pExtraCache.TryGetValue(index, out res))return res;
}
res= new GTA.value.VehicleExtra(this, index);
pExtraCache.Add(index, res);
return res;
}
public GTA.Ped CreatePedOnSeat(VehicleSeat Seat) {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
if(Seat<=VehicleSeat.None)return null;
if(!isSeatFree(Seat))return null;
int ped= default;
if(Seat== VehicleSeat.Driver)Nat.CREATE_RANDOM_CHAR_AS_DRIVER(pHandle, ref ped);
else Nat.CREATE_RANDOM_CHAR_AS_PASSENGER(pHandle, (int)Seat, ref ped);
if(ped== 0)return null;
return ContentCache.GetPed(ped, true);
}
public GTA.Ped CreatePedOnSeat(VehicleSeat Seat, GTA.Model model, RelationshipGroup Type) {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
if(Seat<=VehicleSeat.None)return null;
if(!isSeatFree(Seat))return null;
model.LoadToMemoryNow();
int ped= default;
if(Seat== VehicleSeat.Driver)Nat.CREATE_CHAR_INSIDE_CAR(pHandle, (uint)Type, model.Hash, ref ped);
else Nat.CREATE_CHAR_AS_PASSENGER(pHandle, (uint)Type, model.Hash, (uint)Seat, ref ped);
model.AllowDisposeFromMemory();
if(ped== 0)return null;
return ContentCache.GetPed(ped, true);
}
public GTA.Ped CreatePedOnSeat(VehicleSeat Seat, GTA.Model model) {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
GTA.Ped res= CreatePedOnSeat(Seat, model, RelationshipGroup.Civillian_Male);
if(((object)(res)== null))return null;
if(res.Gender== Gender.Female)res.RelationshipGroup= RelationshipGroup.Civillian_Female;
return res;
}
public GTA.Ped GetPedOnSeat(VehicleSeat Seat) {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
int ped= default;
if(Seat<=VehicleSeat.None)return null;
if(Seat== VehicleSeat.Driver)Nat.GET_DRIVER_OF_CAR(pHandle, ref ped);
else if(Nat.IS_CAR_PASSENGER_SEAT_FREE(pHandle, (uint)Seat))return null;
else Nat.GET_CHAR_IN_CAR_PASSENGER_SEAT(pHandle, (uint)Seat, ref ped);
if(ped== 0)return null;
return ContentCache.GetPed(ped, false);
}
public bool isSeatFree(VehicleSeat Seat) {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
if(Seat<=VehicleSeat.None)return false;
if(Seat== VehicleSeat.AnyPassengerSeat){
for(int i= 0; i<PassengerSeats; i++){
if(isSeatFree((VehicleSeat)i))return true;
}
return false;
}
else if(Seat== VehicleSeat.Driver){
int ped= default;
Nat.GET_DRIVER_OF_CAR(pHandle, ref ped);
return (ped== 0);
}
else {
return Nat.IS_CAR_PASSENGER_SEAT_FREE(pHandle, (uint)Seat);
}
}
public bool isTouching(Vehicle vehicle) {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
if(!vehicle.Exists()){
Manager.ThrowNonExisting(vehicle);
}
return Nat.IS_CAR_TOUCHING_CAR(pHandle, vehicle.Handle);
}
public VehicleSeat GetFreeSeat() {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
if(isSeatFree(VehicleSeat.Driver))return VehicleSeat.Driver;
return GetFreePassengerSeat();
}
public VehicleSeat GetFreePassengerSeat() {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
int count= PassengerSeats;
for(int i= 0; i<count; i++){
if(isSeatFree((VehicleSeat)i))return (VehicleSeat)i;
}
return VehicleSeat.None;
}
public GTA.Vector3 GetOffsetPosition(GTA.Vector3 Offset) {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
float x= 0.0f;
float y= 0.0f;
float z= 0.0f;
Nat.GET_OFFSET_FROM_CAR_IN_WORLD_COORDS(pHandle, Offset.X, Offset.Y, Offset.Z, ref x, ref y, ref z);
return new GTA.Vector3(x, y, z);
}
public GTA.Vector3 GetOffset(GTA.Vector3 Position) {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
float x= 0.0f;
float y= 0.0f;
float z= 0.0f;
Nat.GET_OFFSET_FROM_CAR_GIVEN_WORLD_COORDS(pHandle, Position.X, Position.Y, Position.Z, ref x, ref y, ref z);
return new GTA.Vector3(x, y, z);
}
public bool IsTireBurst(GTA.VehicleWheel wheel) {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
return Nat.IS_CAR_TYRE_BURST(pHandle, (uint)wheel);
}
public void BurstTire(GTA.VehicleWheel wheel) {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
Nat.BURST_CAR_TYRE(pHandle, (uint)wheel);
}
public void FixTire(GTA.VehicleWheel wheel) {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
uint offset= 0;
switch(wheel){
case GTA.VehicleWheel.FrontLeft: offset= 0x1680;
break;
case GTA.VehicleWheel.FrontRight: offset= 0x1960;
break;
case GTA.VehicleWheel.CenterLeft: offset= 0x1C40;
break;
case GTA.VehicleWheel.CenterRight: offset= 0x1DB0;
break;
case GTA.VehicleWheel.RearLeft: offset= 0x17F0;
break;
case GTA.VehicleWheel.RearRight: offset= 0x1AD0;
break;
}
if(offset== 0)return ;
Nat.FIX_CAR_TYRE(pHandle, (uint)wheel);
}
public void CloseAllDoors() {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
Nat.CLOSE_ALL_CAR_DOORS(pHandle);
}
public void Delete() {
if(!this.Exists())return ;
SetExistsFalse();
if(pHandle== 0)return ;
int car= pHandle;
Nat.DELETE_CAR(ref car);
}
public void EveryoneLeaveVehicle() {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
Nat._TASK_EVERYONE_LEAVE_CAR(pHandle);
}
public void PassengersLeaveVehicle(bool Immediately) {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
Ped p= default;
int seats= PassengerSeats;
for(int seat= 0; seat<seats; seat++){
p= GetPedOnSeat((VehicleSeat)seat);
if(((object)(p)!= null)){
if(Immediately)p.Task.LeaveVehicleImmediately(this);
else p.Task.LeaveVehicle(this, true);
}
}
}
public void PassengersLeaveVehicle() {
PassengersLeaveVehicle(false);
}
public void Explode() {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
Nat.EXPLODE_CAR(pHandle, true, false);
}
public void NoLongerNeeded() {
if(!this.Exists())return ;
Nat.MARK_CAR_AS_NO_LONGER_NEEDED(ref pHandle);
}
public void PlaceOnGroundProperly() {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
Nat.SET_CAR_ON_GROUND_PROPERLY(pHandle);
}
public void PlaceOnNextStreetProperly() {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
float tX= default, tY= default, tZ= default, tH= default;
Vector3 p= Position;
for(int i= 1; i<40; i++){
Nat.GET_NTH_CLOSEST_CAR_NODE_WITH_HEADING(p.X, p.Y, p.Z, i, ref tX, ref tY, ref tZ, ref tH);
if(!Nat.IS_POINT_OBSCURED_BY_A_MISSION_ENTITY(tX, tY, tZ, 5.0f, 5.0f, 5.0f)){
Heading= tH;
Position= new Vector3(tX, tY, tZ);
PlaceOnGroundProperly();
return ;
}
}
}
public void Repair() {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
Nat.FIX_CAR(pHandle);
}
public void MakeProofTo(bool Bullets, bool Fire, bool Explosions, bool Collisions, bool MeleeAttacks) {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
Nat.SET_CAR_PROOFS(pHandle, Bullets, Fire, Explosions, Collisions, MeleeAttacks);
}
public void SoundHorn(int duration) {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
Nat.SOUND_CAR_HORN(pHandle, duration);
}
public void Wash() {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
Dirtyness= 0.0f;
Nat.WASH_VEHICLE_TEXTURES(pHandle, 255);
}
}
}
