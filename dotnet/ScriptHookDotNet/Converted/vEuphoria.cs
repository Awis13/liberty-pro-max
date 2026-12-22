using System;
using System.IO;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.ComponentModel;
namespace GTA {
namespace value {
public sealed partial class Euphoria {
private Ped ped;
private Dictionary<GTA.Euphoria.nmMessageID, GTA.Euphoria.BaseHelper> pHelperCache;
private HelperType GetHelper<HelperType>(GTA.Euphoria.nmMessageID MessageID) where HelperType : GTA.Euphoria.BaseHelper {
GTA.Euphoria.BaseHelper h= default;
if(((object)(pHelperCache)== null)){
pHelperCache= new Dictionary<GTA.Euphoria.nmMessageID, GTA.Euphoria.BaseHelper>();
}
else {
if(pHelperCache.TryGetValue(MessageID, out h))return (HelperType)h;
}
h= (GTA.Euphoria.BaseHelper)Activator.CreateInstance(typeof(HelperType), ped);
pHelperCache.Add(MessageID, h);
return (HelperType)h;
}
internal Euphoria(Ped ped) {
this.ped= ped;
}
public GTA.Euphoria.ArmsWindmillHelper ArmsWindmill {
get {
return GetHelper<GTA.Euphoria.ArmsWindmillHelper>(GTA.Euphoria.nmMessageID.nm059_armsWindmillAdaptive);
}
}
public GTA.Euphoria.BodyBalanceHelper BodyBalance {
get {
return GetHelper<GTA.Euphoria.BodyBalanceHelper>(GTA.Euphoria.nmMessageID.nm079_bodyBalance);
}
}
public GTA.Euphoria.BeingShotHelper BeingShot {
get {
return GetHelper<GTA.Euphoria.BeingShotHelper>(GTA.Euphoria.nmMessageID.nm198_shot);
}
}
public GTA.Euphoria.GrabHelper Grab {
get {
return GetHelper<GTA.Euphoria.GrabHelper>(GTA.Euphoria.nmMessageID.nm161_grab);
}
}
public GTA.Euphoria.LeanToPositionHelper LeanToPosition {
get {
return GetHelper<GTA.Euphoria.LeanToPositionHelper>(GTA.Euphoria.nmMessageID.nm119_leanToPosition);
}
}
public GTA.Euphoria.PedalLegsHelper PedalLegs {
get {
return GetHelper<GTA.Euphoria.PedalLegsHelper>(GTA.Euphoria.nmMessageID.nm067_pedalLegs);
}
}
}
}
}
