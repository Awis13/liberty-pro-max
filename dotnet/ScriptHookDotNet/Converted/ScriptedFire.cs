using System;
using System.IO;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.ComponentModel;
namespace GTA {
public sealed partial class ScriptedFire : @base.HandleObject, @base.iDeletable {
public ScriptedFire(int Handle) : base(Handle, HandleType.ScriptedFire) {
}
internal override bool InternalCheckExists() {
if(pHandle== 0)return false;
return Nat.DOES_SCRIPT_FIRE_EXIST(pHandle);
}
public Vector3 Position {
get {
if(!this.Exists()){
Manager.ThrowNonExisting(this);
}
float x= default, y= default, z= default;
Nat.GET_SCRIPT_FIRE_COORDS(pHandle, ref x, ref y, ref z);
return new Vector3(x, y, z);
}
}
public void Delete() {
if(!this.Exists())return ;
SetExistsFalse();
if(pHandle== 0)return ;
Nat.REMOVE_SCRIPT_FIRE(pHandle);
}
}
}
