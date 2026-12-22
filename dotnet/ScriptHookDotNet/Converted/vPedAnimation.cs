using System;
using System.IO;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.ComponentModel;
namespace GTA {
namespace value {
public sealed partial class PedAnimation {
private Ped ped;
internal PedAnimation(Ped ped) {
this.ped= ped;
}
public bool isPlaying(GTA.AnimationSet AnimationSet, String AnimationName) {
if(((object)(AnimationSet)== null))return false;
return AnimationSet.isPedPlayingAnimation(ped, AnimationName);
}
public float GetCurrentAnimationTime(GTA.AnimationSet AnimationSet, String AnimationName) {
if(((object)(AnimationSet)== null))return 0.0f;
return AnimationSet.GetPedsCurrentAnimationTime(ped, AnimationName);
}
public void WaitUntilFinished(GTA.AnimationSet AnimationSet, String AnimationName) {
if(((object)(AnimationSet)== null))return ;
while(AnimationSet.isPedPlayingAnimation(ped, AnimationName)){
GTA.Game.WaitInCurrentScript(0);
}
}
public void Play(GTA.AnimationSet AnimationSet, String AnimationName, float Speed, AnimationFlags Flags) {
ped.Task.PlayAnimation(AnimationSet, AnimationName, Speed, Flags);
}
public void Play(GTA.AnimationSet AnimationSet, String AnimationName, float Speed) {
ped.Task.PlayAnimation(AnimationSet, AnimationName, Speed);
}
}
}
}
