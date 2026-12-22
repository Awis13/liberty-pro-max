using System;
using System.IO;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.ComponentModel;
namespace GTA {
public enum DecisionCategory {
Behavior, Combat, GroupBehavior, GroupCombat}
public sealed partial class DecisionMaker : @base.HandleObject {
private const int COPY_OFFSET= 0xFFFF+1;
public enum BehaviorTemplate {
None= 0, Normal= 1, Tough= 2, Weak= 3}
public enum CombatTemplate {
GP_CR= 0, GP_NO= 1, GP_PR= 2, GP_Hide= 3, M_NO_NO= 4, M_Coward= 5, CopNormal= 8, CopWantedLevel1= 9, CopWantedLevel2= 10, CopWantedLevel3= 11}
public enum CopyTemplate {
Behavior_CR_Norm= COPY_OFFSET+0, Behavior_m_norm= COPY_OFFSET+1, Behavior_m_plyr= COPY_OFFSET+2, Behavior_GP_Norm= COPY_OFFSET+3, Behavior_GP_JustFollow= COPY_OFFSET+4, Behavior_Cop= COPY_OFFSET+5, Behavior_R_Norm= COPY_OFFSET+6, Behavior_Fireman= COPY_OFFSET+7, Behavior_m_empty= COPY_OFFSET+8, Combat_gp_cr= COPY_OFFSET+9, Combat_gp_no= COPY_OFFSET+10, Combat_gp_pr= COPY_OFFSET+11, Combat_gp_hide= COPY_OFFSET+12, Combat_m_no_no= COPY_OFFSET+13, Combat_m_Coward= COPY_OFFSET+14, Combat_cop_nrm= COPY_OFFSET+17, Combat_cop_wl1= COPY_OFFSET+18, Combat_cop_wl2= COPY_OFFSET+19, Combat_cop_wl3= COPY_OFFSET+20, Behavior_m_tough= COPY_OFFSET+23, Behavior_m_weak= COPY_OFFSET+24, Combat_m_Empty= COPY_OFFSET+25, Combat_m_no_de= COPY_OFFSET+27, Combat_m_no_fi= COPY_OFFSET+28, Combat_m_hide= COPY_OFFSET+29, Combat_m_cr_de= COPY_OFFSET+30, Combat_m_cr_no= COPY_OFFSET+31, Combat_m_cr_fi= COPY_OFFSET+32, Combat_m_pr_de= COPY_OFFSET+33, Combat_m_pr_no= COPY_OFFSET+34, Combat_m_pr_fi= COPY_OFFSET+35, Combat_m_boss= COPY_OFFSET+36}
private DecisionCategory pCategory;
public DecisionMaker(int Handle) : base(Handle, HandleType.DecisionMaker) {
}
internal override bool InternalCheckExists() {
return Nat.DOES_DECISION_MAKER_EXIST(pHandle);
}
public static DecisionMaker LoadBehavior(BehaviorTemplate Template) {
int dm= default;
Nat.LOAD_CHAR_DECISION_MAKER((uint)Template, ref dm);
if(dm== 0)return null;
DecisionMaker instance= new DecisionMaker(dm);
instance.Category= DecisionCategory.Behavior;
return instance;
}
public static DecisionMaker LoadCombat(CombatTemplate Template) {
int dm= default;
Nat.LOAD_COMBAT_DECISION_MAKER((uint)Template, ref dm);
if(dm== 0)return null;
DecisionMaker instance= new DecisionMaker(dm);
instance.Category= DecisionCategory.Combat;
return instance;
}
public static DecisionMaker CopyBehavior(CopyTemplate Template) {
int dm= default;
Nat.COPY_CHAR_DECISION_MAKER((uint)Template, ref dm);
if(dm== 0)return null;
DecisionMaker instance= new DecisionMaker(dm);
instance.Category= DecisionCategory.Behavior;
return instance;
}
public static DecisionMaker CopyCombat(CopyTemplate Template) {
int dm= default;
Nat.COPY_COMBAT_DECISION_MAKER((uint)Template, ref dm);
if(dm== 0)return null;
DecisionMaker instance= new DecisionMaker(dm);
instance.Category= DecisionCategory.Combat;
return instance;
}
public static DecisionMaker CopyBehaviorForGroupMembers(CopyTemplate Template) {
int dm= default;
Nat.COPY_GROUP_CHAR_DECISION_MAKER((uint)Template, ref dm);
if(dm== 0)return null;
DecisionMaker instance= new DecisionMaker(dm);
instance.Category= DecisionCategory.GroupBehavior;
return instance;
}
public static DecisionMaker CopyCombatForGroupMembers(CopyTemplate Template) {
int dm= default;
Nat.COPY_GROUP_COMBAT_DECISION_MAKER((uint)Template, ref dm);
if(dm== 0)return null;
DecisionMaker instance= new DecisionMaker(dm);
instance.Category= DecisionCategory.GroupCombat;
return instance;
}
public DecisionCategory Category {
get {
return pCategory;
}
private set {
pCategory= value;
}
}
public void ApplyTo(GTA.Ped ped) {
if(((object)(ped)== null))return ;
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
if(!ped.Exists()){
Manager.ThrowNonExisting(ped);
}
switch(pCategory){
case DecisionCategory.Behavior: Nat.SET_CHAR_DECISION_MAKER(ped.Handle, pHandle);
return ;
case DecisionCategory.Combat: Nat.SET_COMBAT_DECISION_MAKER(ped.Handle, pHandle);
return ;
case DecisionCategory.GroupBehavior: Nat.SET_GROUP_CHAR_DECISION_MAKER(ped.Handle, pHandle);
return ;
case DecisionCategory.GroupCombat: Nat.SET_GROUP_COMBAT_DECISION_MAKER(ped.Handle, pHandle);
return ;
}
}
public void RemoveEventResponse(int EventID) {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
switch(pCategory){
case DecisionCategory.Behavior: case DecisionCategory.GroupBehavior: throw new System.NotImplementedException("Scripting::ClearCharDecisionMakerEventResponse");
return ;
case DecisionCategory.Combat: case DecisionCategory.GroupCombat: throw new System.NotImplementedException("Scripting::ClearCombatDecisionMakerEventResponse");
return ;
}
}
public void AddEventResponse(int EventID, int ResponseID, float param1, float param2, float param3, float param4) {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
switch(pCategory){
case DecisionCategory.Behavior: case DecisionCategory.GroupBehavior: Nat.ADD_CHAR_DECISION_MAKER_EVENT_RESPONSE(pHandle, EventID, ResponseID, param1, param2, param3, param4, 1, 1);
return ;
case DecisionCategory.Combat: case DecisionCategory.GroupCombat: throw new System.NotImplementedException("Scripting::AddCombatDecisionMakerEventResponse");
return ;
}
}
public bool CanChangeTarget {
set {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
Nat.SET_DECISION_MAKER_ATTRIBUTE_CAN_CHANGE_TARGET(pHandle, value);
}
}
public int Caution {
set {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
Nat.SET_DECISION_MAKER_ATTRIBUTE_CAUTION(pHandle, value);
}
}
public int FireRate {
set {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
Nat.SET_DECISION_MAKER_ATTRIBUTE_FIRE_RATE(pHandle, value);
}
}
public int LowHealth {
set {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
Nat.SET_DECISION_MAKER_ATTRIBUTE_LOW_HEALTH(pHandle, value);
}
}
public int MovementStyle {
set {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
Nat.SET_DECISION_MAKER_ATTRIBUTE_MOVEMENT_STYLE(pHandle, value);
}
}
public int NavigationStyle {
set {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
Nat.SET_DECISION_MAKER_ATTRIBUTE_NAVIGATION_STYLE(pHandle, value);
}
}
public int RetreatingBehavior {
set {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
Nat.SET_DECISION_MAKER_ATTRIBUTE_RETREATING_BEHAVIOUR(pHandle, value);
}
}
public int SightRange {
set {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
Nat.SET_DECISION_MAKER_ATTRIBUTE_SIGHT_RANGE(pHandle, value);
}
}
public int StandingStyle {
set {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
Nat.SET_DECISION_MAKER_ATTRIBUTE_STANDING_STYLE(pHandle, value);
}
}
public int TargetInjuredReaction {
set {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
Nat.SET_DECISION_MAKER_ATTRIBUTE_TARGET_INJURED_REACTION(pHandle, value);
}
}
public int TargetLossResponse {
set {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
Nat.SET_DECISION_MAKER_ATTRIBUTE_TARGET_LOSS_RESPONSE(pHandle, value);
}
}
public int Teamwork {
set {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
Nat.SET_DECISION_MAKER_ATTRIBUTE_TEAMWORK(pHandle, value);
}
}
public int WeaponAccuracy {
set {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
Nat.SET_DECISION_MAKER_ATTRIBUTE_WEAPON_ACCURACY(pHandle, value);
}
}
}
}
