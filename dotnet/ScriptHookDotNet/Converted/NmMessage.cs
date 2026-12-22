using System;
using System.IO;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.ComponentModel;
namespace GTA {
namespace Euphoria {
public sealed partial class General {
private General() {
}
public static void Abort(GTA.Ped TargetPed, nmMessageID MessageID) {
if(!TargetPed.Exists()){
Manager.ThrowNonExisting(TargetPed);
}
Nat.CREATE_NM_MESSAGE(false, (uint)MessageID);
Nat.SEND_NM_MESSAGE(TargetPed.Handle);
}
public static bool GetFeedback(GTA.Ped TargetPed, nmString FeedbackID, int FeedbackNum) {
if(!TargetPed.Exists()){
Manager.ThrowNonExisting(TargetPed);
}
return Nat.CHECK_NM_FEEDBACK(TargetPed.Handle, (uint)FeedbackID, FeedbackNum);
}
internal static void EnforceRagdoll(GTA.Ped Ped, int duration) {
if(!Ped.Exists()){
Manager.ThrowNonExisting(Ped);
}
Nat.SWITCH_PED_TO_RAGDOLL(Ped.Handle, 10000, duration, 1, 1, 1, 0);
}
}
public abstract partial class BaseMessage {
private Dictionary<int, int> ListInteger;
private Dictionary<int, bool> ListBoolean;
private Dictionary<int, float> ListFloat;
private Dictionary<int, String> ListString;
private Dictionary<int, GTA.Vector3> ListVector3;
private Dictionary<int, uint> ListHandle;
internal nmMessageID pMessageID;
internal void pApplyTo(GTA.Ped TargetPed) {
if(!TargetPed.isRagdoll)General.EnforceRagdoll(TargetPed, -1);
Nat.CREATE_NM_MESSAGE(true, (uint)pMessageID);
if(((object)(ListInteger)!= null)&& (ListInteger.Count> 0)){
foreach(KeyValuePair<int, int> item in ListInteger){
Nat.SET_NM_MESSAGE_INT(item.Key, item.Value);
}
}
if(((object)(ListBoolean)!= null)&& (ListBoolean.Count> 0)){
foreach(KeyValuePair<int, bool> item in ListBoolean){
Nat.SET_NM_MESSAGE_BOOL(item.Key, item.Value);
}
}
if(((object)(ListFloat)!= null)&& (ListFloat.Count> 0)){
foreach(KeyValuePair<int, float> item in ListFloat){
Nat.SET_NM_MESSAGE_FLOAT(item.Key, item.Value);
}
}
if(((object)(ListString)!= null)&& (ListString.Count> 0)){
foreach(KeyValuePair<int, String> item in ListString){
Nat.SET_NM_MESSAGE_STRING(item.Key, item.Value);
}
}
if(((object)(ListVector3)!= null)&& (ListVector3.Count> 0)){
foreach(KeyValuePair<int, GTA.Vector3> item in ListVector3){
Nat.SET_NM_MESSAGE_VEC3(item.Key, item.Value.X, item.Value.Y, item.Value.Z);
}
}
if(((object)(ListHandle)!= null)&& (ListHandle.Count> 0)){
foreach(KeyValuePair<int, uint> item in ListHandle){
Nat.SET_NM_MESSAGE_INSTANCE_INDEX(item.Key, 0, item.Value, 0);
}
}
if(!TargetPed.Exists()){
Manager.ThrowNonExisting(TargetPed);
}
Nat.SEND_NM_MESSAGE(TargetPed.Handle);
}
internal void pApplyTo(GTA.Ped TargetPed, int EnforceRagdollDuration) {
if(EnforceRagdollDuration!= 0)General.EnforceRagdoll(TargetPed, EnforceRagdollDuration);
pApplyTo(TargetPed);
}
internal BaseMessage(nmMessageID MessageID) {
pMessageID= MessageID;
}
public void SetValue(nmString ValueID, double Value) {
if(((object)(ListFloat)== null))ListFloat= new Dictionary<int, float>();
ListFloat[(int)ValueID]= (float)Value;
}
public void SetValue(nmString ValueID, GTA.@base.HandleObject Value) {
if(!Value.Exists()){
Manager.ThrowNonExisting(Value);
}
if(((object)(ListHandle)== null))ListHandle= new Dictionary<int, uint>();
if(((object)(Value)!= null))ListHandle[(int)ValueID]= (uint)Value.Handle;
else ListHandle[(int)ValueID]= 0;
}
public void SetValue(nmString ValueID, GTA.Vector3 Value) {
if(((object)(ListVector3)== null))ListVector3= new Dictionary<int, GTA.Vector3>();
ListVector3[(int)ValueID]= Value;
}
public void SetValue(nmString ValueID, String Value) {
if(((object)(ListString)== null))ListString= new Dictionary<int, String>();
ListString[(int)ValueID]= Value;
}
public void SetValue(nmString ValueID, float Value) {
if(((object)(ListFloat)== null))ListFloat= new Dictionary<int, float>();
ListFloat[(int)ValueID]= Value;
}
public void SetValue(nmString ValueID, bool Value) {
if(((object)(ListBoolean)== null))ListBoolean= new Dictionary<int, bool>();
ListBoolean[(int)ValueID]= Value;
}
public void SetValue(nmString ValueID, int Value) {
if(((object)(ListInteger)== null))ListInteger= new Dictionary<int, int>();
ListInteger[(int)ValueID]= Value;
}
}
public abstract partial class BaseHelper : BaseMessage {
protected GTA.Ped pPed;
protected bool GetFeedback(nmString FeedbackID, int FeedbackNum) {
return General.GetFeedback(pPed, FeedbackID, FeedbackNum);
}
internal BaseHelper(GTA.Ped Ped, nmMessageID MessageID) : base(MessageID) {
pPed= Ped;
}
internal void pStart(int Duration) {
pApplyTo(pPed, Duration);
}
internal void pStart() {
pApplyTo(pPed);
}
public void Stop() {
General.Abort(pPed, pMessageID);
}
}
}
}
