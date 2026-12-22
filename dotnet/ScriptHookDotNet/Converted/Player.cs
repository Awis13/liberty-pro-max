using System;
using System.IO;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.ComponentModel;
namespace GTA {
public sealed partial class Player {
private int pID;
private Ped pPed;
private Group pGroup;
private value.PlayerSkin pSkin;
public Player(int id) {
this.pID= id;
}
public void EnsurePlayerPedHandleIsUpToDate() {
if(pPed is null)return ;
int handle= default;
Nat.GET_PLAYER_CHAR(Index, ref handle);
if(handle<=0)return ;
if(handle!= pPed.Handle)pPed.SetHandle(handle, "Player::EnsurePlayerPedHandleIsUpToDate");
}
public int ID {
get {
return pID;
}
}
public int Index {
get {
return Nat.CONVERT_INT_TO_PLAYERINDEX((uint)ID);
}
}
public int PedHandle {
get {
int handle= default;
Nat.GET_PLAYER_CHAR(Index, ref handle);
return handle;
}
}
public Ped Character {
get {
int handle= PedHandle;
if(handle<=0){
return pPed;
}
if(pPed is not null){
if(handle== pPed.Handle)return pPed;
else pPed.SetHandle(handle, "Player::Character::get");
}
else {
pPed= ContentCache.GetPed(handle, false);
}
return pPed;
}
}
public GTA.Group Group {
get {
int c= default;
Nat.GET_PLAYER_GROUP(Index, ref c);
if(c== 0)return null;
if(!Object.ReferenceEquals(pGroup, null)){
if(c== pGroup.Handle)return pGroup;
pGroup.SetHandle(c, false);
}
else {
pGroup= ContentCache.GetGroup(c, false);
}
return pGroup;
}
}
public String Name {
get {
return Nat.GET_PLAYER_NAME(Index);
}
}
public GTA.Model Model {
get {
int model= default;
Nat.GET_CHAR_MODEL(PedHandle, ref model);
return new GTA.Model(model);
}
set {
if(!Model.isPed)return ;
if(value== Model)return ;
Room r= Character.CurrentRoom;
float heading= Character.Heading;
int health= Character.Health;
int armor= Character.Armor;
int wanted= WantedLevel;
int[] ammo= Character.Weapons.GetAmmoArray();
GTA.Weapon weap= Character.Weapons.CurrentType;
if(!value.LoadToMemoryNow(10000))return ;
Nat.CHANGE_PLAYER_MODEL(Index, (uint)value.Hash);
value.AllowDisposeFromMemory();
Character.SetDefaultVoice();
Character.CurrentRoom= r;
Character.Heading= heading;
Character.Health= health;
Character.Armor= armor;
WantedLevel= wanted;
Character.Weapons.SetAmmoArray(ammo);
Character.Weapons.Select(weap);
}
}
public GTA.value.PlayerSkin Skin {
get {
if(((object)(pSkin)== null))pSkin= new value.PlayerSkin(this);
return pSkin;
}
}
public System.Drawing.Color Color {
get {
int R= 0;
int G= 0;
int B= 0;
Nat.GET_PLAYER_RGB_COLOUR(Index, ref R, ref G, ref B);
return System.Drawing.Color.FromArgb(R, G, B);
}
}
public GTA.Multiplayer.Team Team {
get {
int t= unchecked((int)(Nat.GET_PLAYER_TEAM(Index)));
if(t<0)return null;
return new GTA.Multiplayer.Team(t);
}
set {
if(((object)(value)== null)|| (value.ID<0)|| (value.ID> 16))Nat.SET_PLAYER_TEAM(Index, -1);
else Nat.SET_PLAYER_TEAM(Index, value.ID);
}
}
public bool isActive {
get {
if(isLocalPlayer)return ((object)(Character)!= null);
return Nat.IS_NETWORK_PLAYER_ACTIVE(ID);
}
}
public bool CanControlCharacter {
get {
return Nat.IS_PLAYER_CONTROL_ON(Index);
}
set {
Nat.SET_PLAYER_CONTROL(Index, value);
}
}
public int WantedLevel {
get {
uint wl= default;
Nat.STORE_WANTED_LEVEL(Index, ref wl);
return (int)wl;
}
set {
if(value> 0)Nat.ALTER_WANTED_LEVEL(Index, (uint)value);
else Nat.CLEAR_WANTED_LEVEL(Index);
Nat.APPLY_WANTED_LEVEL_CHANGE_NOW(Index);
}
}
public int Money {
get {
uint s= default;
Nat.STORE_SCORE(Index, ref s);
return (int)s;
}
set {
uint s= default;
Nat.STORE_SCORE(Index, ref s);
if(value<0)value= 0;
Nat.ADD_SCORE(Index, value-s);
}
}
public int MaxHealth {
set {
Nat.INCREASE_PLAYER_MAX_HEALTH(Index, value+100);
}
}
public int MaxArmor {
set {
Nat.INCREASE_PLAYER_MAX_ARMOUR(Index, value);
}
}
public bool isLocalPlayer {
get {
return pID== Nat.GET_PLAYER_ID();
}
}
public bool isOnMission {
get {
return !Nat.CAN_PLAYER_START_MISSION(Index);
}
}
public bool isPlaying {
get {
return Nat.IS_PLAYER_PLAYING(Index);
}
}
public bool isPressingHorn {
get {
return Nat.IS_PLAYER_PRESSING_HORN(Index);
}
}
public bool IgnoredByEveryone {
set {
Nat.SET_EVERYONE_IGNORE_PLAYER(Index, value);
}
}
public bool CanControlRagdoll {
set {
Nat.GIVE_PLAYER_RAGDOLL_CONTROL(Index, value);
}
}
public bool NeverGetsTired {
set {
Nat.SET_PLAYER_NEVER_GETS_TIRED(Index, value);
}
}
public bool isTargetting(GTA.Object @object) {
return Nat.IS_PLAYER_TARGETTING_OBJECT(Index, @object.Handle);
}
public bool isTargetting(Ped ped) {
return Nat.IS_PLAYER_FREE_AIMING_AT_CHAR(Index, ped.Handle);
}
public Ped GetTargetedPed() {
int[] list= World.GetValidPedHandles(GTA.Model.Null);
for(int i= 0; i<list.Length; i++){
if(Nat.IS_PLAYER_FREE_AIMING_AT_CHAR(Index, list[i]))return ContentCache.GetPed(list[i], false);
}
return null;
}
public GTA.Vehicle LastVehicle {
get {
if(!isLocalPlayer){
throw new InvalidOperationException("Player.LastVehicle can only be used on the local player!");
return null;
}
int car= default;
Nat.GET_PLAYERS_LAST_CAR_NO_SAVE(ref car);
if(car== 0)return null;
return ContentCache.GetVehicle(car, false);
}
}
public void ActivateMultiplayerSkin() {
if(!isLocalPlayer){
throw new InvalidOperationException("Player.ActivateMultiplayerSkin can only be used on the local player!");
return ;
}
Model= new GTA.Model(Nat.GET_PLAYERSETTINGS_MODEL_CHOICE());
Nat.SET_PLAYERSETTINGS_MODEL_VARIATIONS_CHOICE(Index);
Character.SetDefaultVoice();
}
public void TeleportTo(Vector3 Position) {
if(!isLocalPlayer){
throw new InvalidOperationException("Player.TeleportTo can only be used on the local player!");
return ;
}
GTA.Ped p= Character;
p.Position= Position;
GTA.World.LoadEnvironmentNow(Position);
if(Position.Z== 0.0f)p.Position= GTA.World.GetGroundPosition(Position, GroundType.Highest);
}
public void TeleportTo(float X, float Y) {
TeleportTo(new Vector3(X, Y, 0.0f));
}
public void SetComponentVisibility(PedComponent Component, bool Visible) {
if(!isLocalPlayer){
throw new InvalidOperationException("Player.SetComponentVisibility can only be used on the local player!");
return ;
}
Nat.SET_DRAW_PLAYER_COMPONENT((int)Component, Visible);
}
public static bool operator ==(Player left, Player right) {
if(Object.ReferenceEquals(left, null))return Object.ReferenceEquals(right, null);
if(Object.ReferenceEquals(right, null))return false;
return (left.ID== right.ID);
}
public static bool operator !=(Player left, Player right) {
return !(left== right);
}
public static bool operator ==(Player left, Ped right) {
if(Object.ReferenceEquals(left, null))return Object.ReferenceEquals(right, null);
if(Object.ReferenceEquals(right, null))return false;
return (left.PedHandle== right.Handle);
}
public static bool operator !=(Player left, Ped right) {
return !(left== right);
}
public static bool operator ==(Ped left, Player right) {
if(Object.ReferenceEquals(left, null))return Object.ReferenceEquals(right, null);
if(Object.ReferenceEquals(right, null))return false;
return (left.Handle== right.PedHandle);
}
public static bool operator !=(Ped left, Player right) {
return !(left== right);
}
}
}
