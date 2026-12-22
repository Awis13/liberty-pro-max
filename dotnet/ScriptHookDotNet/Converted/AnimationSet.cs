using System;
using System.IO;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.ComponentModel;
namespace GTA {
public sealed partial class AnimationSet {
private String pName;
internal void LoadToMemory() {
Nat.REQUEST_ANIMS(pName);
}
internal bool LoadToMemoryNow() {
int tries= 0;
try{
Nat.REQUEST_ANIMS(pName);
while(!Nat.HAVE_ANIMS_LOADED(pName)){
Game.WaitInCurrentScript(0);
Nat.REQUEST_ANIMS(pName);
tries++;
if(tries> 100)return false;
}
}
catch{
return false;
}
return true;
}
public AnimationSet(String ModelName) {
pName= ModelName;
}
public String Name {
get {
return pName;
}
}
public bool isInMemory {
get {
return Nat.HAVE_ANIMS_LOADED(pName);
}
}
public void DisposeFromMemoryNow() {
Nat.REMOVE_ANIMS(pName);
}
public bool isPedPlayingAnimation(Ped ped, String AnimationName) {
if(!ped.Exists()){
Manager.ThrowNonExisting(ped);
}
return Nat.IS_CHAR_PLAYING_ANIM(ped.Handle, pName, AnimationName);
}
public float GetPedsCurrentAnimationTime(Ped ped, String AnimationName) {
if(!ped.Exists()){
Manager.ThrowNonExisting(ped);
}
float res= 0.0f;
Nat.GET_CHAR_ANIM_CURRENT_TIME(ped.Handle, pName, AnimationName, ref res);
return res;
}
public static bool operator ==(AnimationSet left, AnimationSet right) {
if(((object)(left)== null))return ((object)(right)== null);
if(((object)(right)== null))return false;
return (left.Name.Equals(right.Name));
}
public static bool operator !=(AnimationSet left, AnimationSet right) {
return !(left== right);
}
public override System.String ToString() {
return Name;
}
}
}
