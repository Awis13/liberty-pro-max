using System;
using System.IO;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.ComponentModel;
namespace GTA {
namespace @base {
public partial interface iBaseObject {
bool Exists();
}
public partial interface iHandleObject : System.IEquatable<iHandleObject>, iBaseObject {
int Handle {
get;
}
System.Object Metadata {
get;
}
}
public partial interface iGroup : System.Collections.Generic.IEnumerable<Ped> {
int MemberCount {
get;
}
Ped Leader {
get;
}
bool AddMember(Ped ped);
}
public partial interface iPositioned {
Vector3 Position { get; set; }
}
public partial interface iRotatable {
float Heading { get; set; }
GTA.Vector3 Direction {
get;
}
}
public partial interface iInteriorObject {
GTA.Room CurrentRoom { get; set; }
}
public partial interface iModelObject {
GTA.Model Model {
get;
}
}
public partial interface iVisibleObject {
bool Visible {
set;
}
}
public partial interface iRequestable {
void NoLongerNeeded();
}
public partial interface iDeletable {
void Delete();
}
public partial interface iBurnable {
bool isOnFire {
get;
set;
}
}
public partial interface iFreezable {
bool FreezePosition {
set;
}
}
public partial interface iForce {
void ApplyForce(Vector3 Direction, Vector3 Rotation);
void ApplyForce(Vector3 Direction);
void ApplyForceRelative(Vector3 Direction, Vector3 Rotation);
void ApplyForceRelative(Vector3 Direction);
Vector3 Velocity {
get;
set;
}
}
public partial interface iAddressableObject {
int MemoryAddress {
get;
}
}
public partial interface iMissionObject {
bool isRequiredForMission {
get;
set;
}
}
public partial interface iD3DObject {
int GetD3DObjectID(bool retrieveNew);
void Unload(bool permanent);
void Reload();
}
public partial interface iComplexObject : iHandleObject, iPositioned, iRotatable, iInteriorObject, iModelObject, iRequestable, iVisibleObject, iBurnable, iFreezable, iForce, iDeletable, iAddressableObject {

}
}
}
