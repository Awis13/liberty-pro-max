using System;
using System.IO;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.ComponentModel;
namespace GTA {
public sealed partial class Ped : @base.HandleObject, @base.iComplexObject, @base.iMissionObject {
// The game's memory is not a mod's to use here (MemoryStream).
public int MemoryAddress => 0;
private value.PedAnimation pAnimation;
private value.PedSkin pSkin;
private value.PedTasks pTasks;
private value.WeaponCollection pWeapons;
private value.Euphoria pEuphoria;
public Ped(int Handle) : base(Handle, HandleType.Ped) {
}
internal void SetHandle(int newHandle, String callerFunctionName) {
ContentCache.RemovePed(this);
SetInternalHandle(newHandle);
ResetExists();
ContentCache.AddPed(this);
}
internal override bool InternalCheckExists() {
if(pHandle== 0)return false;
return Nat.DOES_CHAR_EXIST(pHandle);
}
public Vector3 Position {
get {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
float x= default, y= default, z= default;
Nat.GET_CHAR_COORDINATES(pHandle, ref x, ref y, ref z);
return new Vector3(x, y, z);
}
set {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
Nat.SET_CHAR_COORDINATES(pHandle, value.X, value.Y, value.Z);
}
}
public float Heading {
get {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
float val= default;
Nat.GET_CHAR_HEADING(pHandle, ref val);
return val;
}
set {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
Nat.SET_CHAR_HEADING(pHandle, value);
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
int ii= 0;
uint rk= default;
Nat.GET_INTERIOR_FROM_CHAR(pHandle, ref ii);
Nat.GET_KEY_FOR_CHAR_IN_ROOM(pHandle, ref rk);
return new Room(unchecked((int)(rk)), ii);
}
set {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
Nat.SET_ROOM_FOR_CHAR_BY_KEY(pHandle, (uint)value.RoomKey);
}
}
public GTA.Model Model {
get {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
uint model= 0;
Nat.GET_CHAR_MODEL(pHandle, ref model);
return new GTA.Model(model);
}
}
public bool Visible {
set {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
Nat.SET_CHAR_VISIBLE(pHandle, value);
}
}
public bool isOnFire {
get {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
return Nat.IS_CHAR_ON_FIRE(pHandle);
}
set {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
if(value){
int fire= Nat.START_CHAR_FIRE(pHandle);
if(fire== 0)return ;
ContentCache.GetFire(fire, true);
}
else {
Nat.EXTINGUISH_CHAR_FIRE(pHandle);
}
}
}
public bool isRequiredForMission {
get {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
return Nat.IS_PED_A_MISSION_PED(pHandle);
}
set {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
if(value)Nat.SET_CHAR_AS_MISSION_CHAR(pHandle);
else NoLongerNeeded();
}
}
public bool FreezePosition {
set {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
Nat.FREEZE_CHAR_POSITION(pHandle, value);
}
}
public Vector3 Velocity {
get {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
float x= default, y= default, z= default;
Nat.GET_CHAR_VELOCITY(pHandle, ref x, ref y, ref z);
return new Vector3(x, y, z);
}
set {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
Nat.SET_CHAR_VELOCITY(pHandle, value.X, value.Y, value.Z);
}
}
public void ApplyForce(Vector3 Direction, Vector3 Rotation) {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
Nat.APPLY_FORCE_TO_PED(pHandle, 3, Direction.X, Direction.Y, Direction.Z, Rotation.X, Rotation.Y, Rotation.Z, 0, 0, 1, 1);
}
public void ApplyForce(Vector3 Direction) {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
ApplyForce(Direction, new Vector3());
}
public void ApplyForceRelative(Vector3 Direction, Vector3 Rotation) {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
Nat.APPLY_FORCE_TO_PED(pHandle, 3, Direction.X, Direction.Y, Direction.Z, Rotation.X, Rotation.Y, Rotation.Z, 0, 1, 1, 1);
}
public void ApplyForceRelative(Vector3 Direction) {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
ApplyForceRelative(Direction, new Vector3());
}
public GTA.Gender Gender {
get {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
if(Nat.IS_CHAR_MALE(pHandle))return GTA.Gender.Male;
return GTA.Gender.Female;
}
}
public String Voice {
set {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
if(((object)(value)== null)|| (value.Length== 0)|| value.Equals("default", StringComparison.InvariantCultureIgnoreCase)){
SetDefaultVoice();
return ;
}
Nat.SET_AMBIENT_VOICE_NAME(pHandle, value);
}
}
public GTA.value.PedSkin Skin {
get {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
if(((object)(pSkin)== null))pSkin= new GTA.value.PedSkin(this);
return pSkin;
}
}
public int Health {
get {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
uint val= default;
Nat.GET_CHAR_HEALTH(pHandle, ref val);
return ((int)val)-100;
}
set {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
Nat.SET_CHAR_HEALTH(pHandle, value+100);
}
}
public int MaxHealth {
set {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
Nat.SET_CHAR_MAX_HEALTH(pHandle, value+100);
}
}
public int Armor {
get {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
uint val= default;
Nat.GET_CHAR_ARMOUR(pHandle, ref val);
return (int)val;
}
set {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
int diff= value-Armor;
if(diff== 0)return ;
Nat.ADD_ARMOUR_TO_CHAR(pHandle, diff);
}
}
public int Money {
get {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
return (int)Nat.GET_CHAR_MONEY(pHandle);
}
set {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
Nat.SET_CHAR_MONEY(pHandle, value);
}
}
public float HeightAboveGround {
get {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
float value= 0.0f;
Nat.GET_CHAR_HEIGHT_ABOVE_GROUND(pHandle, ref value);
return value;
}
}
public bool isAlive {
get {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
return !isDead;
}
}
public bool isAliveAndWell {
get {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
return ((Exists())&& (isAlive)&& (!isInjured));
}
}
public bool isDead {
get {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
return Nat.IS_CHAR_DEAD(pHandle);
}
}
public bool isGettingIntoAVehicle {
get {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
return Nat.IS_CHAR_GETTING_IN_TO_A_CAR(pHandle);
}
}
public bool isGettingUp {
get {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
return Nat.IS_CHAR_GETTING_UP(pHandle);
}
}
public bool isIdle {
get {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
if(Nat.IS_CHAR_INJURED(pHandle))return false;
if(Nat.IS_PED_RAGDOLL(pHandle))return false;
if(Nat.IS_CHAR_IN_AIR(pHandle))return false;
if(Nat.IS_CHAR_ON_FIRE(pHandle))return false;
if(Nat.IS_CHAR_DUCKING(pHandle))return false;
if(Nat.IS_CHAR_GESTURING(pHandle))return false;
if(Nat.IS_CHAR_GETTING_IN_TO_A_CAR(pHandle))return false;
if(Nat.IS_AMBIENT_SPEECH_PLAYING(pHandle))return false;
if(Nat.IS_SCRIPTED_SPEECH_PLAYING(pHandle))return false;
if(Nat.IS_CHAR_IN_MELEE_COMBAT(pHandle))return false;
if(Nat.IS_PED_IN_COMBAT(pHandle))return false;
if((Nat.IS_CHAR_IN_ANY_CAR(pHandle))&& (!Nat.IS_CHAR_SITTING_IN_ANY_CAR(pHandle)))return false;
return true;
}
}
public bool isInAir {
get {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
return Nat.IS_CHAR_IN_AIR(pHandle);
}
}
public bool isInCombat {
get {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
return Nat.IS_PED_IN_COMBAT(pHandle);
}
}
public bool isInGroup {
get {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
return Nat.IS_PED_IN_GROUP(pHandle);
}
}
public bool isInjured {
get {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
return Nat.IS_CHAR_INJURED(pHandle);
}
}
public bool isInMeleeCombat {
get {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
return Nat.IS_CHAR_IN_MELEE_COMBAT(pHandle);
}
}
public bool isInWater {
get {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
return Nat.IS_CHAR_IN_WATER(pHandle);
}
}
[System.Obsolete("Please use the property isRequiredForMission instead!")]
public bool isMissionCharacter {
get {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
return Nat.IS_PED_A_MISSION_PED(pHandle);
}
}
public bool isOnScreen {
get {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
return Nat.IS_CHAR_ON_SCREEN(pHandle);
}
}
public bool isRagdoll {
get {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
return Nat.IS_PED_RAGDOLL(pHandle);
}
set {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
if(value){
PreventRagdoll= false;
Nat.SWITCH_PED_TO_RAGDOLL(pHandle, 10000, -1, 0, 1, 1, 0);
}
else {
Nat.SWITCH_PED_TO_ANIMATED(pHandle, false);
}
}
}
public bool isShooting {
get {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
return Nat.IS_CHAR_SHOOTING(pHandle);
}
}
public bool isSwimming {
get {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
return Nat.IS_CHAR_SWIMMING(pHandle);
}
}
public value.PedTasks Task {
get {
if(((object)(pTasks)== null))pTasks= new value.PedTasks(this);
return pTasks;
}
}
public value.PedAnimation Animation {
get {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
if(((object)(pAnimation)== null))pAnimation= new value.PedAnimation(this);
return pAnimation;
}
}
public value.WeaponCollection Weapons {
get {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
if(((object)(pWeapons)== null))pWeapons= new value.WeaponCollection(this);
return pWeapons;
}
}
public value.Euphoria Euphoria {
get {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
if(((object)(pEuphoria)== null))pEuphoria= new value.Euphoria(this);
return pEuphoria;
}
}
public GTA.Vehicle CurrentVehicle {
get {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
int car= default;
Nat.GET_CAR_CHAR_IS_USING(pHandle, ref car);
if(car== 0)return null;
return ContentCache.GetVehicle(car, false);
}
}
public int Accuracy {
set {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
Nat.SET_CHAR_ACCURACY(pHandle, value);
}
}
public bool AlwaysDiesOnLowHealth {
set {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
Nat.SET_CHAR_WILL_MOVE_WHEN_INJURED(pHandle, !value);
Nat.SET_PED_DIES_WHEN_INJURED(pHandle, value);
}
}
public bool BlockPermanentEvents {
set {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
Nat.SET_BLOCKING_OF_NON_TEMPORARY_EVENTS(pHandle, value);
}
}
public bool BlockWeaponSwitching {
set {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
Nat.BLOCK_PED_WEAPON_SWITCHING(pHandle, value);
}
}
public bool BlockGestures {
set {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
Nat.BLOCK_CHAR_GESTURE_ANIMS(pHandle, value);
}
}
public bool CanBeDraggedOutOfVehicle {
set {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
Nat.SET_CHAR_CANT_BE_DRAGGED_OUT(pHandle, !value);
}
}
public bool CanBeKnockedOffBike {
set {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
Nat.SET_CHAR_CAN_BE_KNOCKED_OFF_BIKE(pHandle, value);
}
}
public bool CanSwitchWeapons {
set {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
Nat.BLOCK_PED_WEAPON_SWITCHING(pHandle, !value);
}
}
public bool CowerInsteadOfFleeing {
set {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
Nat.SET_CHAR_WILL_COWER_INSTEAD_OF_FLEEING(pHandle, value);
}
}
public bool DuckWhenAimedAtByGroupMember {
set {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
Nat.SET_GROUP_CHAR_DUCKS_WHEN_AIMED_AT(pHandle, value);
}
}
public bool Enemy {
set {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
Nat.SET_CHAR_AS_ENEMY(pHandle, value);
}
}
public float FireDamageMultiplier {
set {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
Nat.SET_CHAR_FIRE_DAMAGE_MULTIPLIER(pHandle, value);
}
}
public float GravityMultiplier {
set {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
Nat.SET_CHAR_GRAVITY(pHandle, value);
}
}
public bool Invincible {
set {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
Nat.SET_CHAR_INVINCIBLE(pHandle, value);
}
}
public bool PreventRagdoll {
set {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
Nat.UNLOCK_RAGDOLL(pHandle, !value);
}
}
public bool PriorityTargetForEnemies {
set {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
Nat.SET_CHAR_IS_TARGET_PRIORITY(pHandle, value);
}
}
public float SenseRange {
set {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
Nat.SET_SENSE_RANGE(pHandle, value);
}
}
public bool WantedByPolice {
set {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
Nat.SET_CHAR_WANTED_BY_POLICE(pHandle, value);
}
}
public bool WillDoDrivebys {
set {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
Nat.SET_CHAR_WILL_DO_DRIVEBYS(pHandle, value);
}
}
public bool WillFlyThroughWindscreen {
set {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
Nat.SET_CHAR_WILL_FLY_THROUGH_WINDSCREEN(pHandle, value);
}
}
public bool WillUseCarsInCombat {
set {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
Nat.SET_CHAR_WILL_USE_CARS_IN_COMBAT(pHandle, value);
}
}
public GTA.PedType PedType {
get {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
uint t= default;
Nat.GET_PED_TYPE(pHandle, ref t);
return (GTA.PedType)t;
}
}
public GTA.RelationshipGroup RelationshipGroup {
get {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
return GTA.RelationshipGroup.Civillian_Male;
}
set {
var group=value;
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
Nat.SET_CHAR_RELATIONSHIP_GROUP(pHandle, (int)group);
}
}
public void ChangeRelationship(GTA.RelationshipGroup group, Relationship level) {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
Nat.SET_CHAR_RELATIONSHIP(pHandle, (uint)level, (int)group);
}
public void CantBeDamagedByRelationshipGroup(GTA.RelationshipGroup group, bool value) {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
Nat.SET_CHAR_NOT_DAMAGED_BY_RELATIONSHIP_GROUP(pHandle, (int)group, value);
}
public Blip AttachBlip() {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
return Blip.AddBlip(this);
}
public void AttachTo(Vehicle vehicle, GTA.Vector3 Offset) {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
if(!vehicle.Exists()){
Manager.ThrowNonExisting(vehicle);
}
Nat.ATTACH_PED_TO_CAR(pHandle, vehicle.Handle, 0, Offset.X, Offset.Y, Offset.Z, 0.0f, 0.0f, 0, 0);
}
public void Detach() {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
Nat.DETACH_PED(pHandle, true);
}
public bool isAttachedToVehicle() {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
return Nat.IS_PED_ATTACHED_TO_ANY_CAR(pHandle);
}
public bool HasBeenDamagedBy(GTA.Weapon weapon) {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
return Nat.HAS_CHAR_BEEN_DAMAGED_BY_WEAPON(pHandle, (uint)weapon);
}
public bool HasBeenDamagedBy(Vehicle vehicle) {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
if(!vehicle.Exists()){
Manager.ThrowNonExisting(vehicle);
}
return Nat.HAS_CHAR_BEEN_DAMAGED_BY_CAR(pHandle, vehicle.Handle);
}
public bool HasBeenDamagedBy(Ped ped) {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
if(!ped.Exists()){
Manager.ThrowNonExisting(ped);
}
return Nat.HAS_CHAR_BEEN_DAMAGED_BY_CHAR(pHandle, ped.Handle, false);
}
public bool isInVehicle(Vehicle vehicle) {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
if(!vehicle.Exists()){
Manager.ThrowNonExisting(vehicle);
}
return Nat.IS_CHAR_IN_CAR(pHandle, vehicle.Handle);
}
public bool isInVehicle() {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
return Nat.IS_CHAR_IN_ANY_CAR(pHandle);
}
public bool isSittingInVehicle(Vehicle vehicle) {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
if(!vehicle.Exists()){
Manager.ThrowNonExisting(vehicle);
}
return Nat.IS_CHAR_SITTING_IN_CAR(pHandle, vehicle.Handle);
}
public bool isSittingInVehicle() {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
return Nat.IS_CHAR_SITTING_IN_ANY_CAR(pHandle);
}
public bool isTouching(GTA.Object @object) {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
if(!@object.Exists()){
Manager.ThrowNonExisting(@object);
}
return Nat.IS_CHAR_TOUCHING_OBJECT(pHandle, @object.Handle);
}
public bool isTouching(Vehicle vehicle) {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
if(!vehicle.Exists()){
Manager.ThrowNonExisting(vehicle);
}
return Nat.IS_CHAR_TOUCHING_VEHICLE(pHandle, vehicle.Handle);
}
public bool isTouching(Ped ped) {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
if(!ped.Exists()){
Manager.ThrowNonExisting(ped);
}
return Nat.IS_CHAR_TOUCHING_CHAR(pHandle, ped.Handle);
}
public bool isInArea(Vector3 Corner1, Vector3 Corner2, bool IgnoreHeight) {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
if(IgnoreHeight)return Nat.IS_CHAR_IN_AREA_2D(pHandle, Corner1.X, Corner1.Y, Corner2.X, Corner2.Y, false);
else return Nat.IS_CHAR_IN_AREA_3D(pHandle, Corner1.X, Corner1.Y, Corner1.Z, Corner2.X, Corner2.Y, Corner2.Z, false);
}
public GTA.Vector3 GetBonePosition(GTA.Bone Bone) {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
GTA.Vector3 vec= default;
Nat.GET_PED_BONE_POSITION(pHandle, (uint)Bone, 0.0f, 0.0f, 0.0f, ref vec);
return vec;
}
public GTA.Vector3 GetOffsetPosition(GTA.Vector3 Offset) {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
float x= 0.0f;
float y= 0.0f;
float z= 0.0f;
Nat.GET_OFFSET_FROM_CHAR_IN_WORLD_COORDS(pHandle, Offset.X, Offset.Y, Offset.Z, ref x, ref y, ref z);
return new GTA.Vector3(x, y, z);
}
public void SetPathfinding(bool AllowClimbovers, bool AllowLadders, bool AllowDropFromHeight) {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
Nat.SET_PED_PATH_MAY_USE_CLIMBOVERS(pHandle, AllowClimbovers);
Nat.SET_PED_PATH_MAY_USE_LADDERS(pHandle, AllowLadders);
Nat.SET_PED_PATH_MAY_DROP_FROM_HEIGHT(pHandle, AllowDropFromHeight);
}
public void SetDefaultVoice() {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
Nat.SET_VOICE_ID_FROM_HEAD_COMPONENT(pHandle, false, Nat.IS_CHAR_MALE(pHandle));
}
public void GiveFakeNetworkName(System.String Name, System.Drawing.Color Color) {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
Nat.GIVE_PED_FAKE_NETWORK_NAME(pHandle, Name, (int)Color.R, (int)Color.G, (int)Color.B, (int)Color.A);
}
public void RemoveFakeNetworkName() {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
Nat.REMOVE_FAKE_NETWORK_NAME_FROM_PED(pHandle);
}
public void FleeByVehicle(GTA.Vehicle Vehicle) {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
if(!Vehicle.Exists()){
Manager.ThrowNonExisting(Vehicle);
}
Nat.FORCE_PED_TO_FLEE_WHILST_DRIVING_VEHICLE(pHandle, Vehicle.Handle);
}
public void ForceHelmet(bool enable) {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
if(enable)Nat.GIVE_PED_HELMET(pHandle);
else Nat.REMOVE_PED_HELMET(pHandle, true);
}
public void ForceRagdoll(int duration, bool TryToStayUpright) {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
PreventRagdoll= false;
Nat.SWITCH_PED_TO_RAGDOLL(pHandle, 10000, duration, (TryToStayUpright? 2: 0), 1, 1, 0);
}
public void SetDefensiveArea(Vector3 Position, float Radius) {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
Nat.SET_CHAR_SPHERE_DEFENSIVE_AREA(pHandle, Position.X, Position.Y, Position.Z, Radius);
}
public void MakeProofTo(bool Bullets, bool Fire, bool Explosions, bool FallingDamage, bool MeleeAttacks) {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
Nat.SET_CHAR_PROOFS(pHandle, Bullets, Fire, Explosions, FallingDamage, MeleeAttacks);
}
public void ShootAt(Vector3 Position) {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
Nat.FIRE_PED_WEAPON(pHandle, Position.X, Position.Y, Position.Z);
}
public void WarpIntoVehicle(GTA.Vehicle Vehicle, VehicleSeat Seat) {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
if(!Vehicle.Exists()){
Manager.ThrowNonExisting(Vehicle);
}
if(Seat<=VehicleSeat.None)return ;
if(Seat== VehicleSeat.Driver){
Nat.WARP_CHAR_INTO_CAR(pHandle, Vehicle.Handle);
}
else {
if(isInVehicle(Vehicle))Nat.WARP_CHAR_FROM_CAR_TO_CAR(pHandle, Vehicle.Handle, (uint)Seat);
else Nat.WARP_CHAR_INTO_CAR_AS_PASSENGER(pHandle, Vehicle.Handle, (uint)Seat);
}
}
public void DropCurrentWeapon() {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
Nat.FORCE_CHAR_TO_DROP_WEAPON(pHandle);
}
public void LeaveGroup() {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
Nat.REMOVE_CHAR_FROM_GROUP(pHandle);
}
public void LeaveVehicle() {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
Nat._TASK_LEAVE_ANY_CAR(pHandle);
}
public void RandomizeOutfit() {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
Nat.SET_CHAR_RANDOM_COMPONENT_VARIATION(pHandle);
}
public void BecomeMissionCharacter() {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
Nat.SET_CHAR_AS_MISSION_CHAR(pHandle);
}
public void CancelAmbientSpeech() {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
Nat.CANCEL_CURRENTLY_PLAYING_AMBIENT_SPEECH(pHandle);
}
public void SayAmbientSpeech(String PhraseID) {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
CancelAmbientSpeech();
Nat.SAY_AMBIENT_SPEECH(pHandle, PhraseID, true, true, 0);
}
public void StartKillingSpree(bool alsoAttackPlayer) {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
int i= 1;
if(alsoAttackPlayer)i= 0;
for(; i<=22; i++)ChangeRelationship((GTA.RelationshipGroup)i, GTA.Relationship.Hate);
AlwaysDiesOnLowHealth= true;
if(isInVehicle()){
WillUseCarsInCombat= true;
WillDoDrivebys= true;
}
Task.ClearAll();
Task.AlwaysKeepTask= true;
Task.FightAgainstHatedTargets(20.0F);
}
public void NoLongerNeeded() {
if(!this.Exists())return ;
Nat.MARK_CHAR_AS_NO_LONGER_NEEDED(ref pHandle);
}
public void Die() {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
Health= -100;
}
public void Delete() {
if(!this.Exists())return ;
SetExistsFalse();
if(pHandle== 0)return ;
int ped= pHandle;
Nat.DELETE_CHAR(ref ped);
}
public Player GetControllingPlayer() {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
Player[] players= Game.PlayerList;
for(int i= 0; i<players.Length; i++){
Player player= players[i];
if(this== player.Character)return player;
}
return null;
}
public static implicit operator Ped(Player source) {
return source.Character;
}
}
}
