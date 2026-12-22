using System;
using System.IO;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.ComponentModel;
namespace GTA {
namespace @base {
public abstract partial class Object : iBaseObject {
public event EventHandler CeasedToExist;
private bool bExists;
private int pUID;
private HandleType eType;
protected virtual void OnCeasedToExist(EventArgs e) {
CeasedToExist?.Invoke(this, e);
}
internal virtual bool InternalCheckExists() {
return true;
}
internal void SetExistsFalse() {
bExists= false;
}
internal void ResetExists() {
bExists= true;
}
public Object() {
bExists= true;
pUID= 0;
}
public int UID {
get {
return pUID;
}
internal set {
pUID= value;
}
}
public HandleType Type {
get {
return eType;
}
internal set {
eType= value;
}
}
public bool Exists() {
if(!bExists)return false;
bExists= InternalCheckExists();
if(!bExists){
int playerPedHandle= default;
int playerVehicleHandle= default;
Manager.GetPlayerAndCurrentVehicleHandle(out playerPedHandle, out playerVehicleHandle);
if(UID== playerPedHandle)bExists= true;
}
if(bExists)return true;
OnCeasedToExist(EventArgs.Empty);
return false;
}
}
}
}
