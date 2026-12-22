using System;
using System.IO;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.ComponentModel;
namespace GTA {
namespace value {
public abstract partial class Tasks {
protected const int MAX_DURATION= 3600000;
public Ped ped;
internal Tasks(Ped ped) {
this.ped= ped;
}
public void AimAt(Vector3 target, int duration) {
if((ped.Handle!= 0)&& !ped.Exists()){
Manager.ThrowNonExisting(ped);
}
Nat._TASK_AIM_GUN_AT_COORD(ped.Handle, target.X, target.Y, target.Z, duration);
}
public void AimAt(Ped target, int duration) {
if((ped.Handle!= 0)&& !ped.Exists()){
Manager.ThrowNonExisting(ped);
}
if(!target.Exists()){
Manager.ThrowNonExisting(target);
}
Nat._TASK_AIM_GUN_AT_CHAR(ped.Handle, target.Handle, duration);
}
public void CruiseWithVehicle(GTA.Vehicle Vehicle, float SpeedMph, bool ObeyTrafficLaws) {
if((ped.Handle!= 0)&& !ped.Exists()){
Manager.ThrowNonExisting(ped);
}
if((Vehicle.Handle!= 0)&& !Vehicle.Exists()){
Manager.ThrowNonExisting(Vehicle);
}
Nat._TASK_CAR_DRIVE_WANDER(ped.Handle, Vehicle.Handle, SpeedMph, (ObeyTrafficLaws? 1: 2));
}
public void Die() {
if((ped.Handle!= 0)&& !ped.Exists()){
Manager.ThrowNonExisting(ped);
}
Nat._TASK_DIE(ped.Handle);
}
public void DrivePointRoute(GTA.Vehicle Vehicle, float Speed, params Vector3[] RoutePoints) {
if((ped.Handle!= 0)&& !ped.Exists()){
Manager.ThrowNonExisting(ped);
}
if((Vehicle.Handle!= 0)&& !Vehicle.Exists()){
Manager.ThrowNonExisting(Vehicle);
}
if(((object)(RoutePoints)== null)|| (RoutePoints.Length== 0))return ;
Nat._TASK_FLUSH_ROUTE();
for(int i= 0; i<RoutePoints.Length; i++){
Nat._TASK_EXTEND_ROUTE(RoutePoints[i].X, RoutePoints[i].Y, RoutePoints[i].Z);
}
Nat._TASK_DRIVE_POINT_ROUTE(ped.Handle, Vehicle.Handle, Speed);
}
public void DriveTo(Ped TargetPed, float SpeedMph, bool ObeyTrafficLaws, bool AllowToDriveRoadsWrongWay) {
DriveTo(Vehicle.AnyVehicle, TargetPed, SpeedMph, ObeyTrafficLaws, AllowToDriveRoadsWrongWay);
}
public void DriveTo(Ped TargetPed, float SpeedMph, bool ObeyTrafficLaws) {
DriveTo(Vehicle.AnyVehicle, TargetPed, SpeedMph, ObeyTrafficLaws);
}
public void DriveTo(GTA.Vehicle TargetVehicle, float SpeedMph, bool ObeyTrafficLaws, bool AllowToDriveRoadsWrongWay) {
DriveTo(Vehicle.AnyVehicle, TargetVehicle, SpeedMph, ObeyTrafficLaws, AllowToDriveRoadsWrongWay);
}
public void DriveTo(GTA.Vehicle TargetVehicle, float SpeedMph, bool ObeyTrafficLaws) {
DriveTo(Vehicle.AnyVehicle, TargetVehicle, SpeedMph, ObeyTrafficLaws);
}
public void DriveTo(Vector3 Target, float SpeedMph, bool ObeyTrafficLaws, bool AllowToDriveRoadsWrongWay) {
DriveTo(Vehicle.AnyVehicle, Target, SpeedMph, ObeyTrafficLaws, AllowToDriveRoadsWrongWay);
}
public void DriveTo(Vector3 Target, float SpeedMph, bool ObeyTrafficLaws) {
DriveTo(Vehicle.AnyVehicle, Target, SpeedMph, ObeyTrafficLaws);
}
public void DriveTo(GTA.Vehicle Vehicle, Ped TargetPed, float SpeedMph, bool ObeyTrafficLaws, bool AllowToDriveRoadsWrongWay) {
if((ped.Handle!= 0)&& !ped.Exists()){
Manager.ThrowNonExisting(ped);
}
if((Vehicle.Handle!= 0)&& !Vehicle.Exists()){
Manager.ThrowNonExisting(Vehicle);
}
if(!TargetPed.Exists()){
Manager.ThrowNonExisting(TargetPed);
}
if(!AllowToDriveRoadsWrongWay)Nat._TASK_CAR_MISSION_PED_TARGET_NOT_AGAINST_TRAFFIC(ped.Handle, Vehicle.Handle, TargetPed.Handle, 4, SpeedMph, (ObeyTrafficLaws? 1: 2), 5, 10);
else Nat._TASK_CAR_MISSION_PED_TARGET(ped.Handle, Vehicle.Handle, TargetPed.Handle, 4, SpeedMph, (ObeyTrafficLaws? 1: 2), 5, 10);
}
public void DriveTo(GTA.Vehicle Vehicle, Ped TargetPed, float SpeedMph, bool ObeyTrafficLaws) {
DriveTo(Vehicle, TargetPed, SpeedMph, ObeyTrafficLaws, true);
}
public void DriveTo(GTA.Vehicle Vehicle, GTA.Vehicle TargetVehicle, float SpeedMph, bool ObeyTrafficLaws, bool AllowToDriveRoadsWrongWay) {
if((ped.Handle!= 0)&& !ped.Exists()){
Manager.ThrowNonExisting(ped);
}
if((Vehicle.Handle!= 0)&& !Vehicle.Exists()){
Manager.ThrowNonExisting(Vehicle);
}
if(!TargetVehicle.Exists()){
Manager.ThrowNonExisting(TargetVehicle);
}
if(!AllowToDriveRoadsWrongWay)Nat._TASK_CAR_MISSION_NOT_AGAINST_TRAFFIC(ped.Handle, Vehicle.Handle, TargetVehicle.Handle, 1, SpeedMph, (ObeyTrafficLaws? 1: 2), 10, 5);
else Nat._TASK_CAR_MISSION(ped.Handle, Vehicle.Handle, TargetVehicle.Handle, 1, SpeedMph, (ObeyTrafficLaws? 1: 2), 10, 5);
}
public void DriveTo(GTA.Vehicle Vehicle, GTA.Vehicle TargetVehicle, float SpeedMph, bool ObeyTrafficLaws) {
DriveTo(Vehicle, TargetVehicle, SpeedMph, ObeyTrafficLaws, true);
}
public void DriveTo(GTA.Vehicle Vehicle, Vector3 Target, float SpeedMph, bool ObeyTrafficLaws, bool AllowToDriveRoadsWrongWay) {
if((ped.Handle!= 0)&& !ped.Exists()){
Manager.ThrowNonExisting(ped);
}
if((Vehicle.Handle!= 0)&& !Vehicle.Exists()){
Manager.ThrowNonExisting(Vehicle);
}
if(!AllowToDriveRoadsWrongWay)Nat._TASK_CAR_MISSION_COORS_TARGET_NOT_AGAINST_TRAFFIC(ped.Handle, Vehicle.Handle, Target.X, Target.Y, Target.Z, 4, SpeedMph, (ObeyTrafficLaws? 1: 2), 5, 10);
else Nat._TASK_CAR_MISSION_COORS_TARGET(ped.Handle, Vehicle.Handle, Target.X, Target.Y, Target.Z, 4, SpeedMph, (ObeyTrafficLaws? 1: 2), 5, 10);
}
public void DriveTo(GTA.Vehicle Vehicle, Vector3 Target, float SpeedMph, bool ObeyTrafficLaws) {
DriveTo(Vehicle, Target, SpeedMph, ObeyTrafficLaws, false);
}
public void EnterVehicle() {
if((ped.Handle!= 0)&& !ped.Exists()){
Manager.ThrowNonExisting(ped);
}
Nat._TASK_ENTER_CAR_AS_PASSENGER(ped.Handle, 0, 0, -2);
}
public void EnterVehicle(GTA.Vehicle vehicle, GTA.VehicleSeat Seat) {
if((ped.Handle!= 0)&& !ped.Exists()){
Manager.ThrowNonExisting(ped);
}
if((vehicle.Handle!= 0)&& !vehicle.Exists()){
Manager.ThrowNonExisting(vehicle);
}
if(Seat<=VehicleSeat.None)return ;
if(Seat== VehicleSeat.Driver)Nat._TASK_ENTER_CAR_AS_DRIVER(ped.Handle, vehicle.Handle, 0);
else Nat._TASK_ENTER_CAR_AS_PASSENGER(ped.Handle, vehicle.Handle, 0, (uint)Seat);
}
public void FightAgainst(Ped target, int duration) {
if((ped.Handle!= 0)&& !ped.Exists()){
Manager.ThrowNonExisting(ped);
}
if(!target.Exists()){
Manager.ThrowNonExisting(target);
}
Nat._TASK_COMBAT_TIMED(ped.Handle, target.Handle, duration);
}
public void FightAgainst(Ped target) {
if((ped.Handle!= 0)&& !ped.Exists()){
Manager.ThrowNonExisting(ped);
}
if(!target.Exists()){
Manager.ThrowNonExisting(target);
}
Nat._TASK_COMBAT(ped.Handle, target.Handle);
}
public void FightAgainstHatedTargets(float radius, int duration) {
if((ped.Handle!= 0)&& !ped.Exists()){
Manager.ThrowNonExisting(ped);
}
Nat._TASK_COMBAT_HATED_TARGETS_AROUND_CHAR_TIMED(ped.Handle, radius, duration);
}
public void FightAgainstHatedTargets(float radius) {
if((ped.Handle!= 0)&& !ped.Exists()){
Manager.ThrowNonExisting(ped);
}
Nat._TASK_COMBAT_HATED_TARGETS_AROUND_CHAR(ped.Handle, radius);
}
public void FleeFromChar(Ped target, bool onPavements, int duration) {
if((ped.Handle!= 0)&& !ped.Exists()){
Manager.ThrowNonExisting(ped);
}
if(!target.Exists()){
Manager.ThrowNonExisting(target);
}
if(onPavements)Nat._TASK_SMART_FLEE_CHAR_PREFERRING_PAVEMENTS(ped.Handle, target.Handle, 100.0f, duration);
else Nat._TASK_SMART_FLEE_CHAR(ped.Handle, target.Handle, 100.0f, duration);
}
public void FleeFromChar(Ped target, bool onPavements) {
FleeFromChar(target, onPavements, -1);
}
public void FleeFromChar(Ped target) {
FleeFromChar(target, false, -1);
}
public void GoTo(Ped TargetPed, float OffsetRight, float OffsetFront, int duration) {
if((ped.Handle!= 0)&& !ped.Exists()){
Manager.ThrowNonExisting(ped);
}
if(!TargetPed.Exists()){
Manager.ThrowNonExisting(TargetPed);
}
Nat._TASK_GOTO_CHAR_OFFSET(ped.Handle, TargetPed.Handle, duration, OffsetRight, OffsetFront);
}
public void GoTo(Ped TargetPed, float OffsetRight, float OffsetFront) {
GoTo(TargetPed, OffsetRight, OffsetFront, -1);
}
public void GoTo(Ped TargetPed) {
if((ped.Handle!= 0)&& !ped.Exists()){
Manager.ThrowNonExisting(ped);
}
if(!TargetPed.Exists()){
Manager.ThrowNonExisting(TargetPed);
}
Nat._TASK_GOTO_CHAR_OFFSET(ped.Handle, TargetPed.Handle, -1, 0.0f, 0.0f);
}
public void GoTo(Vector3 Position, bool IgnorePaths) {
if((ped.Handle!= 0)&& !ped.Exists()){
Manager.ThrowNonExisting(ped);
}
if(IgnorePaths)Nat._TASK_GO_STRAIGHT_TO_COORD(ped.Handle, Position.X, Position.Y, Position.Z, 2, -1);
else Nat._TASK_FOLLOW_NAV_MESH_TO_COORD(ped.Handle, Position.X, Position.Y, Position.Z, 2, -1, 1.0f);
}
public void GoTo(Vector3 Position) {
GoTo(Position, false);
}
public void GuardCurrentPosition() {
if((ped.Handle!= 0)&& !ped.Exists()){
Manager.ThrowNonExisting(ped);
}
Nat._TASK_GUARD_CURRENT_POSITION(ped.Handle, 15.0f, 10.0f, 1);
}
public void HandsUp(int duration) {
if((ped.Handle!= 0)&& !ped.Exists()){
Manager.ThrowNonExisting(ped);
}
if(duration<0)duration= MAX_DURATION;
Nat._TASK_HANDS_UP(ped.Handle, duration);
}
public void LandHelicopter(Vehicle heli, Vector3 Position) {
if((ped.Handle!= 0)&& !ped.Exists()){
Manager.ThrowNonExisting(ped);
}
if((heli.Handle!= 0)&& !heli.Exists()){
Manager.ThrowNonExisting(heli);
}
Nat._TASK_HELI_MISSION(ped.Handle, heli.Handle, 0, 0, Position.X, Position.Y, Position.Z, 5, 0.0f, 0, -1.0f, -1, -1);
}
public void LeaveVehicle(Vehicle vehicle, bool CloseDoor) {
if((ped.Handle!= 0)&& !ped.Exists()){
Manager.ThrowNonExisting(ped);
}
if((vehicle.Handle!= 0)&& !vehicle.Exists()){
Manager.ThrowNonExisting(vehicle);
}
if(CloseDoor)Nat._TASK_LEAVE_CAR(ped.Handle, vehicle.Handle);
else Nat._TASK_LEAVE_CAR_DONT_CLOSE_DOOR(ped.Handle, vehicle.Handle);
}
public void LeaveVehicle() {
if((ped.Handle!= 0)&& !ped.Exists()){
Manager.ThrowNonExisting(ped);
}
Nat._TASK_LEAVE_ANY_CAR(ped.Handle);
}
public void LeaveVehicleImmediately(Vehicle vehicle) {
if((ped.Handle!= 0)&& !ped.Exists()){
Manager.ThrowNonExisting(ped);
}
if((vehicle.Handle!= 0)&& !vehicle.Exists()){
Manager.ThrowNonExisting(vehicle);
}
Nat._TASK_LEAVE_CAR_IMMEDIATELY(ped.Handle, vehicle.Handle);
}
public void LookAt(GTA.Vector3 target, int duration) {
if((ped.Handle!= 0)&& !ped.Exists()){
Manager.ThrowNonExisting(ped);
}
Nat._TASK_LOOK_AT_COORD(ped.Handle, target.X, target.Y, target.Z, duration, 0);
}
public void LookAt(GTA.Object target, int duration) {
if((ped.Handle!= 0)&& !ped.Exists()){
Manager.ThrowNonExisting(ped);
}
if(!target.Exists()){
Manager.ThrowNonExisting(target);
}
Nat._TASK_LOOK_AT_OBJECT(ped.Handle, target.Handle, duration, 0);
}
public void LookAt(GTA.Vehicle target, int duration) {
if((ped.Handle!= 0)&& !ped.Exists()){
Manager.ThrowNonExisting(ped);
}
if(!target.Exists()){
Manager.ThrowNonExisting(target);
}
Nat._TASK_LOOK_AT_VEHICLE(ped.Handle, target.Handle, duration, 0);
}
public void LookAt(GTA.Ped target, int duration) {
if((ped.Handle!= 0)&& !ped.Exists()){
Manager.ThrowNonExisting(ped);
}
if(!target.Exists()){
Manager.ThrowNonExisting(target);
}
Nat._TASK_LOOK_AT_CHAR(ped.Handle, target.Handle, duration, 0);
}
public void PlayAnimation(GTA.AnimationSet AnimationSet, String AnimationName, float Speed, AnimationFlags Flags) {
if((ped.Handle!= 0)&& !ped.Exists()){
Manager.ThrowNonExisting(ped);
}
if(System.Object.ReferenceEquals(AnimationSet, null))return ;
if(!AnimationSet.LoadToMemoryNow())return ;
Nat._TASK_PLAY_ANIM_WITH_FLAGS(ped.Handle, AnimationName, AnimationSet.Name, Speed, -1, (uint)Flags);
}
public void PlayAnimation(GTA.AnimationSet AnimationSet, String AnimationName, float Speed) {
PlayAnimation(AnimationSet, AnimationName, Speed, AnimationFlags.None);
}
public void PutAwayMobilePhone() {
if((ped.Handle!= 0)&& !ped.Exists()){
Manager.ThrowNonExisting(ped);
}
Nat._TASK_USE_MOBILE_PHONE(ped.Handle, false);
}
public void RunTo(Vector3 Position, bool IgnorePaths) {
if((ped.Handle!= 0)&& !ped.Exists()){
Manager.ThrowNonExisting(ped);
}
if(IgnorePaths)Nat._TASK_GO_STRAIGHT_TO_COORD(ped.Handle, Position.X, Position.Y, Position.Z, 4, -1);
else Nat._TASK_FOLLOW_NAV_MESH_TO_COORD(ped.Handle, Position.X, Position.Y, Position.Z, 4, -1, 1.0f);
}
public void RunTo(Vector3 Position) {
RunTo(Position, false);
}
public void ShootAt(Ped target, ShootMode mode, int duration) {
if((ped.Handle!= 0)&& !ped.Exists()){
Manager.ThrowNonExisting(ped);
}
if(!target.Exists()){
Manager.ThrowNonExisting(target);
}
Nat._TASK_SHOOT_AT_CHAR(ped.Handle, target.Handle, duration, (int)mode);
}
public void ShootAt(Ped target, ShootMode mode) {
ShootAt(target, mode, -1);
}
public void StandStill(int duration) {
if((ped.Handle!= 0)&& !ped.Exists()){
Manager.ThrowNonExisting(ped);
}
if(duration<0)duration= MAX_DURATION;
Nat._TASK_STAND_STILL(ped.Handle, duration);
}
public void SwapWeapon(GTA.Weapon Weapon) {
if((ped.Handle!= 0)&& !ped.Exists()){
Manager.ThrowNonExisting(ped);
}
Nat._TASK_SWAP_WEAPON(ped.Handle, (uint)Weapon);
}
public void StartScenario(String ScenarioName, Vector3 Position) {
if((ped.Handle!= 0)&& !ped.Exists()){
Manager.ThrowNonExisting(ped);
}
Nat._TASK_START_SCENARIO_AT_POSITION(ped.Handle, ScenarioName, Position.X, Position.Y, Position.Z, 0);
}
public void TurnTo(Vector3 Position) {
if((ped.Handle!= 0)&& !ped.Exists()){
Manager.ThrowNonExisting(ped);
}
Nat._TASK_TURN_CHAR_TO_FACE_COORD(ped.Handle, Position.X, Position.Y, Position.Z);
}
public void TurnTo(Ped target) {
if((ped.Handle!= 0)&& !ped.Exists()){
Manager.ThrowNonExisting(ped);
}
if(!target.Exists()){
Manager.ThrowNonExisting(target);
}
Nat._TASK_TURN_CHAR_TO_FACE_CHAR(ped.Handle, target.Handle);
}
public void UseMobilePhone() {
if((ped.Handle!= 0)&& !ped.Exists()){
Manager.ThrowNonExisting(ped);
}
Nat._TASK_USE_MOBILE_PHONE(ped.Handle, true);
}
public void UseMobilePhone(int duration) {
if((ped.Handle!= 0)&& !ped.Exists()){
Manager.ThrowNonExisting(ped);
}
Nat._TASK_USE_MOBILE_PHONE_TIMED(ped.Handle, duration);
}
public void Wait(int duration) {
if((ped.Handle!= 0)&& !ped.Exists()){
Manager.ThrowNonExisting(ped);
}
if(duration<0)duration= MAX_DURATION;
Nat._TASK_PAUSE(ped.Handle, duration);
}
public void WanderAround() {
if((ped.Handle!= 0)&& !ped.Exists()){
Manager.ThrowNonExisting(ped);
}
Nat._TASK_WANDER_STANDARD(ped.Handle);
}
public void WarpIntoVehicle(GTA.Vehicle vehicle, GTA.VehicleSeat Seat) {
if(Seat<=VehicleSeat.None)return ;
if((ped.Handle!= 0)&& !ped.Exists()){
Manager.ThrowNonExisting(ped);
}
if(!vehicle.Exists()){
Manager.ThrowNonExisting(vehicle);
}
if(Seat== VehicleSeat.Driver)Nat._TASK_WARP_CHAR_INTO_CAR_AS_DRIVER(ped.Handle, vehicle.Handle);
else Nat._TASK_WARP_CHAR_INTO_CAR_AS_PASSENGER(ped.Handle, vehicle.Handle, (uint)Seat);
}
internal void WalkRelativeToPed(Ped target, float OffsetToRight, float OffsetToFront, int duration) {
if((ped.Handle!= 0)&& !ped.Exists()){
Manager.ThrowNonExisting(ped);
}
if(!target.Exists()){
Manager.ThrowNonExisting(target);
}
if(duration<0)duration= -1;
Nat._TASK_GOTO_CHAR_OFFSET(ped.Handle, target.Handle, duration, OffsetToRight, OffsetToFront);
}
}
public sealed partial class PedTasks : Tasks {
internal PedTasks(Ped ped) : base(ped) {
}
public bool AlwaysKeepTask {
set {
if((ped.Handle!= 0)&& !ped.Exists()){
Manager.ThrowNonExisting(ped);
}
Nat.SET_CHAR_KEEP_TASK(ped.Handle, value);
}
}
public void ClearAll() {
if((ped.Handle!= 0)&& !ped.Exists()){
Manager.ThrowNonExisting(ped);
}
Nat.CLEAR_CHAR_TASKS(ped.Handle);
}
public void ClearAllImmediately() {
if((ped.Handle!= 0)&& !ped.Exists()){
Manager.ThrowNonExisting(ped);
}
Nat.CLEAR_CHAR_TASKS_IMMEDIATELY(ped.Handle);
}
public void ClearSecondary() {
if((ped.Handle!= 0)&& !ped.Exists()){
Manager.ThrowNonExisting(ped);
}
Nat.CLEAR_CHAR_SECONDARY_TASK(ped.Handle);
}
public void PerformSequence(TaskSequence sequence) {
if(sequence== null)return ;
sequence.Perform(ped);
}
}
}
}
