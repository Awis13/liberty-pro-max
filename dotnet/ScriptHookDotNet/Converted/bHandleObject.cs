using System;
using System.IO;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.ComponentModel;
namespace GTA {
namespace @base {
public abstract partial class HandleObject : @base.Object, @base.iHandleObject, System.IEquatable<HandleObject> {
internal HandleObject(int handle, HandleType type) {
SetInternalHandle(handle);
Type= type;
}
public int pHandle;
public virtual int Handle {
get {
return pHandle;
}
}
public virtual System.Object Metadata {
get {
if(((object)(pMetadata)== null))pMetadata= new GTA.value.DynamicMetadata(this, false);
return pMetadata;
}
}
public void SetInternalHandle(int handle) {
pHandle= handle;
UID= handle;
}
[System.Obsolete("Use this instead: result = object.Metadata.Global.MyValueName")]
public T GetMetadata<T>(System.String ValueName, bool Global) {
if(Global){
return ((T)(object)(ContentCache.GetMetaData(pHandle, ValueName)));
}
else {
Script scr= null;
scr= Manager.CurrentScript;
if(System.Object.ReferenceEquals(scr, null))return default(T);
return ((T)(object)(scr.GetMetaData(pHandle, ValueName)));
}
}
[System.Obsolete("Use this instead: result = object.Metadata.MyValueName")]
public T GetMetadata<T>(System.String ValueName) {
Script scr= null;
scr= Manager.CurrentScript;
if(!System.Object.ReferenceEquals(scr, null)){
if(scr.HasMetaData(pHandle, ValueName))return ((T)(object)(scr.GetMetaData(pHandle, ValueName)));
}
return ((T)(object)(ContentCache.GetMetaData(pHandle, ValueName)));
}
[System.Obsolete("Use this instead: result = object.Metadata.Global.Contains(\"MyValueName\")")]
public bool HasMetadata(System.String ValueName, bool Global) {
if(Global){
return ContentCache.HasMetaData(pHandle, ValueName);
}
else {
Script scr= null;
scr= Manager.CurrentScript;
if(System.Object.ReferenceEquals(scr, null))return false;
return scr.HasMetaData(pHandle, ValueName);
}
}
[System.Obsolete("Use this instead: result = object.Metadata.Contains(\"MyValueName\")")]
public bool HasMetadata(System.String ValueName) {
Script scr= null;
scr= Manager.CurrentScript;
if(!System.Object.ReferenceEquals(scr, null)){
if(scr.HasMetaData(pHandle, ValueName))return true;
}
return ContentCache.HasMetaData(pHandle, ValueName);
}
[System.Obsolete("Use this instead: object.Metadata.MyValueName = MyData")]
public void SetMetadata<T>(System.String ValueName, bool Global, T Value) {
if(Global){
ContentCache.SetMetaData(pHandle, ValueName, (System.Object)Value);
}
else {
Script scr= null;
scr= Manager.CurrentScript;
if(System.Object.ReferenceEquals(scr, null))return ;
scr.SetMetaData(pHandle, ValueName, (System.Object)Value);
}
}
public virtual bool Equals(@base.HandleObject obj) {
if(Object.ReferenceEquals(obj, null))return false;
return (pHandle== obj.Handle);
}
public virtual bool Equals(@base.iHandleObject obj) {
if(Object.ReferenceEquals(obj, null))return false;
return (pHandle== obj.Handle);
}
public static bool operator ==(HandleObject left, HandleObject right) {
if(Object.ReferenceEquals(left, null))return Object.ReferenceEquals(right, null);
return left.Equals(right);
}
public static bool operator !=(HandleObject left, HandleObject right) {
return !(left== right);
}
public override int GetHashCode() {
return pHandle;
}
private System.Object pMetadata;
}
}
}
