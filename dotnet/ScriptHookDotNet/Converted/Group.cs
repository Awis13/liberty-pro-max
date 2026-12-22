using System;
using System.IO;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.ComponentModel;
namespace GTA {
public sealed partial class Group : @base.HandleObject, @base.iGroup, @base.iDeletable, System.Collections.Generic.IEnumerable<Ped> {
private const int MAX_GROUP_SIZE= 7;
public Group(int Handle) : base(Handle, HandleType.Group) {
}
internal void SetHandle(int Handle, bool CreatedByMe) {
ContentCache.RemoveGroup(this);
SetInternalHandle(Handle);
ResetExists();
ContentCache.AddGroup(this, CreatedByMe);
}
internal override bool InternalCheckExists() {
return Nat.DOES_GROUP_EXIST(pHandle);
}
public Group(Ped Leader) : base(0, HandleType.Group) {
int g= default;
Nat.CREATE_GROUP(false, ref g, true);
pHandle= g;
this.Leader= Leader;
ContentCache.AddGroup(this, true);
}
public Ped Leader {
get {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
int p= default;
Nat.GET_GROUP_LEADER(pHandle, ref p);
if(p== 0)return null;
return ContentCache.GetPed(p, false);
}
set {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
if(!value.Exists()){
Manager.ThrowNonExisting(value);
}
Nat.SET_GROUP_LEADER(pHandle, value.Handle);
}
}
public int MemberCount {
get {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
int s= default, c= default;
Nat.GET_GROUP_SIZE(pHandle, ref s, ref c);
return c;
}
}
public int MaxMemberCount {
get {
return MAX_GROUP_SIZE;
}
}
public int FollowStatus {
set {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
Nat.SET_GROUP_FOLLOW_STATUS(pHandle, value);
}
}
public int Formation {
set {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
Nat.SET_GROUP_FORMATION(pHandle, value);
}
}
public float FormationSpacing {
set {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
Nat.SET_GROUP_FORMATION_SPACING(pHandle, value);
}
}
public float SeparationRange {
set {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
Nat.SET_GROUP_SEPARATION_RANGE(pHandle, value);
}
}
public bool isLeader(Ped ped) {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
if(!ped.Exists()){
Manager.ThrowNonExisting(ped);
}
return Nat.IS_GROUP_LEADER(ped.Handle, pHandle);
}
public bool isMember(Ped ped) {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
if(!ped.Exists()){
Manager.ThrowNonExisting(ped);
}
return Nat.IS_GROUP_MEMBER(ped.Handle, pHandle);
}
public bool AddMember(Ped ped, bool NeverLeave) {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
if(!ped.Exists()){
Manager.ThrowNonExisting(ped);
}
if(MemberCount>=MaxMemberCount)return false;
Nat.SET_GROUP_MEMBER(pHandle, ped.Handle);
if(NeverLeave)Nat.SET_CHAR_NEVER_LEAVES_GROUP(ped.Handle, true);
return true;
}
public bool AddMember(Ped ped) {
return AddMember(ped, false);
}
public Ped GetMember(int Index) {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
int p= default;
Nat.GET_GROUP_MEMBER(pHandle, Index, ref p);
if(p== 0)return null;
return ContentCache.GetPed(p, false);
}
public void RemoveMember(Ped ped) {
if(!isMember(ped))return ;
ped.LeaveGroup();
}
public void RemoveMember(int Index) {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
int p= default;
Nat.GET_GROUP_MEMBER(pHandle, Index, ref p);
if(p!= 0)Nat.REMOVE_CHAR_FROM_GROUP(p);
}
public void RemoveAllMembers() {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
for(int i= MemberCount-1; i>=0; i--){
RemoveMember(i);
}
}
public Ped[] ToArray(bool IncludingLeader) {
return ToList(IncludingLeader).ToArray();
}
public PedCollection ToList(bool IncludingLeader) {
Ped p= default;
PedCollection list= new PedCollection();
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
if(IncludingLeader){
p= Leader;
if(!Object.ReferenceEquals(p, null))list.Add(p);
}
for(int i= 0; i<MemberCount; i++){
p= GetMember(i);
if(!Object.ReferenceEquals(p, null))list.Add(p);
}
return list;
}
public void EnterVehicle(Vehicle vehicle, bool WithLeader, bool KeepCurrentDriver) {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
if(!vehicle.Exists()){
Manager.ThrowNonExisting(vehicle);
}
PedCollection m= ToList(false);
m.OrderByDistanceTo(vehicle.Position);
if(WithLeader){
Ped l= Leader;
if(!Object.ReferenceEquals(l, null))m.Insert(0, l);
}
if(m.Count== 0)return ;
if((KeepCurrentDriver)&& (vehicle.isSeatFree(VehicleSeat.Driver)))KeepCurrentDriver= false;
int mid= 0;
if(!KeepCurrentDriver){
m[mid].Task.EnterVehicle(vehicle, VehicleSeat.Driver);
mid++;
}
int seats= vehicle.PassengerSeats;
for(int seat= 0; seat<seats; seat++){
if(mid>=m.Count)return ;
m[mid].Task.EnterVehicle(vehicle, (VehicleSeat)seat);
mid++;
}
}
public void Delete() {
if(!Exists())return ;
SetExistsFalse();
if(pHandle== 0)return ;
Nat.REMOVE_GROUP(pHandle);
}
public static bool operator ==(Group left, Group right) {
return (left.Handle== right.Handle);
}
public static bool operator !=(Group left, Group right) {
return !(left== right);
}
System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator() {
return GetEnumerator();
}
public System.Collections.Generic.IEnumerator<Ped> GetEnumerator() {
for(int i= MemberCount-1; i>=0; i--){
Ped p= GetMember(i);
if(!Object.ReferenceEquals(p, null))yield return p;
}
}
}
}
