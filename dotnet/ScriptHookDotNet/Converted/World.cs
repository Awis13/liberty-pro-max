using System;
using System.IO;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.ComponentModel;
namespace GTA {
public sealed partial class World {
private World() {
}
private static int pBaseYear= 2003;
private static int GetDayDiff(TimeSpan time) {
if(time.Ticks>=0)return time.Days;
int d= time.Days;
time+=new TimeSpan(-d, 0, 0, 0);
if(time.Ticks<0)return (d-1);
return d;
}
private static TimeSpan GetTimeOfDay(TimeSpan time) {
if(time.Ticks>=0)return new TimeSpan(time.Hours, time.Minutes, time.Seconds);
TimeSpan tod= new TimeSpan(-time.Days+1, 0, 0, 0);
tod+=time;
return tod;
}
internal static float GetGroundZBelow(float x, float y, float z) {
float resZ= z;
Nat.GET_GROUND_Z_FOR_3D_COORD(x, y, z, ref resZ);
return resZ;
}
internal static float GetGroundZAbove(float x, float y, float z) {
if(z<0.0f)z= 0.0f;
float lastZ= default, resZ= default;
for(int i= 0; i<=10; i++){
lastZ= z+(float)System.Math.Pow(2.0, (double)i);
resZ= GetGroundZBelow(x, y, lastZ);
if((resZ<lastZ)&& (resZ> z))return resZ;
}
return z;
}
internal static float GetGroundZNext(float x, float y, float z) {
if(z<0.0f)z= 0.0f;
float lastZ= default, resZ= default;
for(int i= 0; i<=10; i++){
lastZ= z+(float)System.Math.Pow(2.0, (double)i);
resZ= GetGroundZBelow(x, y, lastZ);
if((resZ<lastZ)&& (resZ> 0.0f))return resZ;
}
return z;
}
internal static void DrawCheckpoint(Vector3 Position, float Diameter, System.Drawing.Color Color) {
Nat.DRAW_CHECKPOINT_WITH_ALPHA(Position.X, Position.Y, Position.Z, Diameter, Color.R, Color.G, Color.B, Color.A);
}
internal static void DrawLight(Vector3 Position, System.Drawing.Color Color, float Range, float Intensity) {
Nat.DRAW_LIGHT_WITH_RANGE(Position.X, Position.Y, Position.Z, Color.R, Color.G, Color.B, Range, Intensity);
}
internal static int[] GetValidPedHandles(GTA.Model Model) {
List<int> list= new List<int>();
uint model= 0;
int findmodel= Model.Hash;
foreach(int handle in Bridge.List(0)){
Nat.GET_CHAR_MODEL(handle, ref model);
if((model!= 0)&& ((findmodel== 0)|| (findmodel== model)))list.Add(handle);
}
return list.ToArray();
}
internal static int[] GetValidVehicleHandles(GTA.Model Model) {
List<int> list= new List<int>();
uint model= 0;
int findmodel= Model.Hash;
foreach(int handle in Bridge.List(1)){
Nat.GET_CAR_MODEL(handle, ref model);
if((model!= 0)&& ((findmodel== 0)|| (findmodel== model)))list.Add(handle);
}
return list.ToArray();
}
internal static int[] GetValidObjectHandles(GTA.Model Model) {
List<int> list= new List<int>();
foreach(int handle in Bridge.List(2)){
uint model= default;
Nat.GET_OBJECT_MODEL(handle, ref model);
if(model== 0)continue;
if(Model.Hash== 0|| Model.Hash== model)list.Add(handle);
}
return list.ToArray();
}
public static GTA.Weather Weather {
get {
int w= default;
Nat.GET_CURRENT_WEATHER(ref w);
return (GTA.Weather)w;
}
set {
Nat.FORCE_WEATHER((uint)value);
}
}
public static TimeSpan CurrentDayTime {
get {
int h= default, m= default;
Nat.GET_TIME_OF_DAY(ref h, ref m);
return new TimeSpan(h, m, 0);
}
set {
int d= GetDayDiff(value);
if(d> 0){
for(int i= 0; i<d; i++){
Nat.SET_TIME_ONE_DAY_FORWARD();
}
}
else if(d<0){
for(int i= 0; i> d; i--){
Nat.SET_TIME_ONE_DAY_BACK();
}
}
value= GetTimeOfDay(value);
Nat.SET_TIME_OF_DAY(value.Hours, value.Minutes);
}
}
public static DateTime CurrentDate {
get {
uint month= default, day= default;
int hour= default, minute= default;
Nat.GET_TIME_OF_DAY(ref hour, ref minute);
Nat.GET_CURRENT_DATE(ref day, ref month);
return new DateTime(pBaseYear, (int)month, (int)day, hour, minute, 0);
}
}
public static float CarDensity {
set {
Nat.SET_CAR_DENSITY_MULTIPLIER(value);
}
}
public static float PedDensity {
set {
Nat.SET_PED_DENSITY_MULTIPLIER(value);
}
}
public static bool GravityEnabled {
set {
Nat.SET_GRAVITY_OFF(!value);
}
}
public static void OneDayForward() {
Nat.SET_TIME_ONE_DAY_FORWARD();
}
public static void LockDayTime(TimeSpan LockedTime) {
if(LockedTime.Ticks<0)return ;
Nat.FORCE_TIME_OF_DAY(LockedTime.Hours, LockedTime.Minutes);
}
public static void LockDayTime(int Hour, int Minute) {
if((Hour<0)|| (Hour> 23))return ;
if((Minute<0)|| (Minute> 59))return ;
Nat.FORCE_TIME_OF_DAY(Hour, Minute);
}
public static void LockDayTime() {
int w= default;
Nat.GET_CURRENT_WEATHER(ref w);
LockDayTime(CurrentDayTime);
Nat.FORCE_WEATHER_NOW((uint)w);
}
public static void UnlockDayTime() {
Nat.RELEASE_TIME_OF_DAY();
}
public static void LoadEnvironmentNow(GTA.Vector3 Position) {
Nat.REQUEST_COLLISION_AT_POSN(Position.X, Position.Y, Position.Z);
Nat.LOAD_ALL_OBJECTS_NOW();
Nat.LOAD_SCENE(Position.X, Position.Y, Position.Z);
Nat.POPULATE_NOW();
}
public static void AddExplosion(Vector3 Position) {
AddExplosion(Position, ExplosionType.Default, 1.0f, true, false, 1.0f);
}
public static void AddExplosion(Vector3 Position, ExplosionType Type, float Power, bool PlaySound, bool NoVisuals, float CameraShake) {
Nat.ADD_EXPLOSION(Position.X, Position.Y, Position.Z, (uint)Type, Power, PlaySound, NoVisuals, CameraShake);
}
public static void AddExplosion(Vector3 Position, ExplosionType Type, float Power) {
AddExplosion(Position, Type, Power, true, false, 1.0f);
}
public static Ped GetClosestPed(Vector3 Position, float Radius) {
int ped= default;
Nat.BEGIN_CHAR_SEARCH_CRITERIA();
Nat.END_CHAR_SEARCH_CRITERIA();
Nat.GET_CLOSEST_CHAR(Position.X, Position.Y, Position.Z, Radius, true, true, ref ped);
if(ped== 0)return null;
return ContentCache.GetPed(ped, false);
}
public static Ped GetRandomPed(Vector3 Position, float Radius) {
int ped= default;
Nat.BEGIN_CHAR_SEARCH_CRITERIA();
Nat.END_CHAR_SEARCH_CRITERIA();
Nat.GET_RANDOM_CHAR_IN_AREA_OFFSET_NO_SAVE(Position.X-Radius, Position.Y-Radius, Position.Z-Radius, Radius*2.0f, Radius*2.0f, Radius*2.0f, ref ped);
if(ped== 0)return null;
return ContentCache.GetPed(ped, false);
}
public static Ped[] GetPeds(Vector3 Position, float Radius, int MaxAmount) {
List<Ped> list= new List<Ped>();
Ped p= default;
int[] handles= GetValidPedHandles(Model.Null);
for(int i= 0; i<handles.Length; i++){
p= ContentCache.GetPed(handles[i], false);
if(p.Position.DistanceTo(Position)<=Radius){
list.Add(p);
if(list.Count>=MaxAmount)return list.ToArray();
}
}
return list.ToArray();
}
public static Ped[] GetPeds(Vector3 Position, float Radius) {
return GetPeds(Position, Radius, int.MaxValue);
}
public static Ped[] GetAllPeds(GTA.Model Model) {
int[] handles= GetValidPedHandles(Model);
Ped[] list= new Ped[handles.Length];
for(int i= 0; i<handles.Length; i++){
list[i]= ContentCache.GetPed(handles[i], false);
}
return list;
}
public static Ped[] GetAllPeds() {
return GetAllPeds(Model.Null);
}
public static Vehicle GetClosestVehicle(Vector3 Position, float Radius, GTA.Model Model) {
Vehicle cv= null;
Vehicle v= default;
float cd= float.MaxValue;
float dist= default;
int[] handles= GetValidVehicleHandles(Model);
for(int i= 0; i<handles.Length; i++){
v= ContentCache.GetVehicle(handles[i], false);
dist= v.Position.DistanceTo(Position);
if((dist<=Radius)&& (dist<cd)){
cv= v;
cd= dist;
}
}
return cv;
}
public static Vehicle GetClosestVehicle(Vector3 Position, float Radius) {
return GetClosestVehicle(Position, Radius, Model.Null);
}
public static Vehicle[] GetVehicles(Vector3 Position, float Radius, GTA.Model Model) {
List<Vehicle> list= new List<Vehicle>();
Vehicle v= default;
int[] handles= GetValidVehicleHandles(Model);
for(int i= 0; i<handles.Length; i++){
v= ContentCache.GetVehicle(handles[i], false);
if(v.Position.DistanceTo(Position)<=Radius)list.Add(v);
}
return list.ToArray();
}
public static Vehicle[] GetVehicles(Vector3 Position, float Radius) {
return GetVehicles(Position, Radius, Model.Null);
}
public static Vehicle[] GetAllVehicles(GTA.Model Model) {
int[] handles= GetValidVehicleHandles(Model);
Vehicle[] list= new Vehicle[handles.Length];
for(int i= 0; i<handles.Length; i++){
list[i]= ContentCache.GetVehicle(handles[i], false);
}
return list;
}
public static Vehicle[] GetAllVehicles() {
return GetAllVehicles(Model.Null);
}
public static GTA.Object[] GetAllObjects(GTA.Model Model) {
int[] handles= GetValidObjectHandles(Model);
List<GTA.Object> arr= new List<GTA.Object>();
for(int i= 0; i<handles.Length; i++){
GTA.Object obj= ContentCache.GetObject(handles[i], false);
if(obj is null)continue;
arr.Add(obj);
}
return arr.ToArray();
}
public static GTA.Object[] GetAllObjects() {
return GetAllObjects(Model.Null);
}
public static float GetGroundZ(Vector3 Position, GroundType Type) {
switch(Type){
case GroundType.Highest: return GetGroundZBelow(Position.X, Position.Y, 1024.0f);
case GroundType.Lowest: return GetGroundZAbove(Position.X, Position.Y, 0.0f);
case GroundType.NextBelowCurrent: return GetGroundZBelow(Position.X, Position.Y, Position.Z);
case GroundType.NextAboveCurrent: return GetGroundZAbove(Position.X, Position.Y, Position.Z);
default: return GetGroundZNext(Position.X, Position.Y, Position.Z);
}
}
public static float GetGroundZ(Vector3 Position) {
return GetGroundZ(Position, GroundType.Closest);
}
public static Vector3 GetGroundPosition(Vector3 Position, GroundType Type) {
float z= GetGroundZ(Position, Type);
return new GTA.Vector3(Position.X, Position.Y, z);
}
public static Vector3 GetGroundPosition(Vector3 Position) {
return GetGroundPosition(Position, GroundType.Closest);
}
public static Vector3 GetNextPositionOnPavement(Vector3 Position) {
float x= default, y= default, z= default;
Nat.GET_SAFE_POSITION_FOR_CHAR(Position.X, Position.Y, Position.Z, true, ref x, ref y, ref z);
return new Vector3(x, y, z);
}
public static Vector3 GetNextPositionOnStreet(Vector3 Position) {
float x= default, y= default, z= default, h= default;
uint inarea= default, outarea= default;
Vector3 p= Position;
inarea= Nat.GET_MAP_AREA_FROM_COORDS(p.X, p.Y, p.Z);
Nat.GET_NTH_CLOSEST_CAR_NODE_WITH_HEADING_ON_ISLAND(p.X, p.Y, p.Z, 1, inarea, ref x, ref y, ref z, ref h, ref outarea);
return new Vector3(x, y, z);
}
public static Vector3 GetPositionAround(Vector3 Position, float Distance) {
return Position+Vector3.RandomXY()*Distance;
}
public static String GetStreetName(Vector3 Position) {
uint strHash0= default, strHash1= default;
Nat.FIND_STREET_NAME_AT_POSITION(Position.X, Position.Y, Position.Z, ref strHash0, ref strHash1);
String str1= Nat.GET_STRING_FROM_HASH_KEY(strHash0).Trim();
String str2= Nat.GET_STRING_FROM_HASH_KEY(strHash1).Trim();
if(str1.Length== 0)return str2;
if(str2.Length== 0)return str1;
return String.Concat(str1, ", ", str2);
}
public static String GetZoneName(Vector3 Position) {
return Nat.GET_NAME_OF_INFO_ZONE(Position.X, Position.Y, Position.Z);
}
public static bool isPositionBlockedByMissionEntity(Vector3 Position, float Radius) {
float diam= Radius*2.0f;
return Nat.IS_POINT_OBSCURED_BY_A_MISSION_ENTITY(Position.X, Position.Y, Position.Z, diam, diam, diam);
}
public static void SetGroupRelationship(GTA.RelationshipGroup group, Relationship level, GTA.RelationshipGroup targetgroup) {
Nat.ALLOW_GANG_RELATIONSHIPS_TO_BE_CHANGED_BY_NEXT_COMMAND(true);
Nat.SET_RELATIONSHIP((int)level, (int)group, (int)targetgroup);
}
public static ScriptedFire StartFire(Vector3 Position, int Unknown1, int Unknown2) {
int fire= Nat.START_SCRIPT_FIRE(Position.X, Position.Y, Position.Z, Unknown1, Unknown2);
if(fire== 0)return null;
return ContentCache.GetFire(fire, true);
}
public static ScriptedFire StartFire(Vector3 Position) {
return StartFire(Position, 1, 1);
}
public static void ExtinguishFire(Vector3 Position, float Radius) {
Nat.EXTINGUISH_FIRE_AT_POINT(Position.X, Position.Y, Position.Z, Radius);
}
public static void ExtinguishAllScriptFires() {
throw new System.NotImplementedException("World::ExtinguishAllScriptFires");
}
public static void UnlockAllIslands() {
Nat.SET_INT_STAT(363, 3);
}
public static void TriggerCollisionsAt(Vector3 Position) {
Nat.REQUEST_COLLISION_AT_POSN(Position.X, Position.Y, Position.Z);
}
public static void SetDoorState(Model model, Vector3 pos, bool locked, float angle) {
Nat.SET_STATE_OF_CLOSEST_DOOR_OF_TYPE(model.Hash, pos.X, pos.Y, pos.Z, locked, angle);
}
public static Ped CreatePed(Vector3 Position, GTA.Gender Gender) {
int ped= default;
if(Gender== GTA.Gender.Male)Nat.CREATE_RANDOM_MALE_CHAR(Position.X, Position.Y, Position.Z, ref ped);
else Nat.CREATE_RANDOM_FEMALE_CHAR(Position.X, Position.Y, Position.Z, ref ped);
if(ped== 0)return null;
return ContentCache.GetPed(ped, true);
}
public static Ped CreatePed(Vector3 Position) {
int ped= default;
Nat.CREATE_RANDOM_CHAR(Position.X, Position.Y, Position.Z, ref ped);
if(ped== 0)return null;
return ContentCache.GetPed(ped, true);
}
public static Ped CreatePed(GTA.Model Model, Vector3 Position, RelationshipGroup Type) {
if(!Model.isPed)return null;
if(!Model.LoadToMemoryNow())return null;
int ped= 0;
Nat.CREATE_CHAR((int)Type, Model.Hash, Position.X, Position.Y, Position.Z, ref ped, true);
Model.AllowDisposeFromMemory();
if(ped== 0)return null;
return ContentCache.GetPed(ped, true);
}
public static Ped CreatePed(GTA.Model Model, Vector3 Position) {
Ped res= CreatePed(Model, Position, RelationshipGroup.Civillian_Male);
if(((object)(res)== null))return null;
if(res.Gender== Gender.Female)res.RelationshipGroup= RelationshipGroup.Civillian_Female;
return res;
}
public static Vehicle CreateVehicle(Vector3 Position) {
int car= default;
uint model= default;
int unknown= default;
Nat.GET_RANDOM_CAR_MODEL_IN_MEMORY(true, ref model, ref unknown);
Nat.CREATE_CAR(model, Position.X, Position.Y, Position.Z, ref car, true);
if(car== 0)return null;
return ContentCache.GetVehicle(car, true);
}
public static Vehicle CreateVehicle(GTA.Model Model, Vector3 Position) {
if(!Model.isVehicle)return null;
if(!Model.LoadToMemoryNow())return null;
int car= default;
Nat.CREATE_CAR(Model.Handle, Position.X, Position.Y, Position.Z, ref car, true);
Model.AllowDisposeFromMemory();
if(car== 0)return null;
return ContentCache.GetVehicle(car, true);
}
public static Vehicle CreateMissionTrain(Vector3 Position) {
GTA.Model Model= new GTA.Model(0x2FBC4D30);
if(!Model.LoadToMemoryNow())return null;
int car= default;
Nat.CREATE_MISSION_TRAIN(0, Position.X, Position.Y, Position.Z, true, ref car);
Model.AllowDisposeFromMemory();
if(car== 0)return null;
return ContentCache.GetVehicle(car, true);
}
public static GTA.Object CreateObject(GTA.Model Model, Vector3 Position) {
if(!Model.LoadToMemoryNow())return null;
int obj= default;
Nat.CREATE_OBJECT(Model.Hash, Position.X, Position.Y, Position.Z, ref obj, true);
Model.AllowDisposeFromMemory();
if(obj== 0)return null;
return ContentCache.GetObject(obj, true);
}
}
}
