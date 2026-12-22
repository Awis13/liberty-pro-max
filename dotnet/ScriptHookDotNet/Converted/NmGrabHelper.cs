using System;
using System.IO;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.ComponentModel;
namespace GTA {
namespace Euphoria {
public partial class GrabHelper : CustomHelper {
public GrabHelper(GTA.Ped Ped) : base(Ped, nmMessageID.nm161_grab) {
}
public bool isLeftHandGrabbed {
get {
return GetFeedback(nmString.nm188_LeftArmGrab, 0);
}
}
public bool isRightHandGrabbed {
get {
return GetFeedback(nmString.nm162_RightArmGrab, 0);
}
}
public bool isGrabbed {
get {
return (isLeftHandGrabbed|| isRightHandGrabbed);
}
}
public float GrabStrength {
set {
SetValue(nmString.nm164_grabStrength, value);
}
}
public float GrabDistance {
set {
SetValue(nmString.nm179_grabDist, value);
}
}
public Euphoria.GrabMethod GrabMethod {
set {
switch(value){
case Euphoria.GrabMethod.Line: SetValue(nmString.nm172_surfaceGrab, false);
SetValue(nmString.nm171_linegrab, true);
break;
case Euphoria.GrabMethod.Surface: SetValue(nmString.nm171_linegrab, false);
SetValue(nmString.nm172_surfaceGrab, true);
break;
default: SetValue(nmString.nm171_linegrab, false);
SetValue(nmString.nm172_surfaceGrab, false);
break;
}
}
}
public bool UseLeftHand {
set {
SetValue(nmString.nm175_useLeft, value);
}
}
public bool UseRightHand {
set {
SetValue(nmString.nm176_useRight, value);
}
}
public bool DontLetGo {
set {
SetValue(nmString.nm178_dontLetGo, value);
}
}
public @base.HandleObject ItemToGrab {
set {
SetValue(nmString.nm177_instanceIndex, value);
}
}
public int MaxDuration {
set {
SetValue(nmString.nm185_grabHoldMaxTimer, value);
}
}
public Vector3 Offset1 {
set {
SetValue(nmString.nm165_pos1, value);
}
}
public Vector3 Offset2 {
set {
SetValue(nmString.nm166_pos2, value);
}
}
public Vector3 Offset3 {
set {
SetValue(nmString.nm167_pos3, value);
}
}
public Vector3 Offset4 {
set {
SetValue(nmString.nm168_pos4, value);
}
}
}
}
}
