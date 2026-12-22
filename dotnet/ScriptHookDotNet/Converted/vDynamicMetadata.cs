using System;
using System.IO;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.ComponentModel;
namespace GTA {
namespace value {
public sealed partial class DynamicMetadata : System.Dynamic.DynamicObject {
internal DynamicMetadata(GTA.@base.HandleObject @object, bool global) {
pObject= @object;
bGlobal= global;
}
private GTA.@base.HandleObject pObject;
private bool bGlobal;
private DynamicMetadata pGlobalMetadata;
public System.Object Global {
get {
if(bGlobal)return this;
if(((object)(pGlobalMetadata)== null))pGlobalMetadata= new DynamicMetadata(pObject, true);
return pGlobalMetadata;
}
}
public bool Contains(System.String MetadataName) {
if(bGlobal){
return ContentCache.HasMetaData(pObject.Handle, MetadataName.ToLower());
}
else {
Script scr= null;
scr= Manager.CurrentScript;
if(System.Object.ReferenceEquals(scr, null))return false;
return scr.HasMetaData(pObject.Handle, MetadataName.ToLower());
}
}
public override bool TrySetMember(System.Dynamic.SetMemberBinder binder, System.Object value) {
if(bGlobal){
ContentCache.SetMetaData(pObject.Handle, binder.Name.ToLower(), value);
}
else {
Script scr= null;
scr= Manager.CurrentScript;
if(System.Object.ReferenceEquals(scr, null))return true;
scr.SetMetaData(pObject.Handle, binder.Name.ToLower(), value);
}
return true;
}
public override bool TryGetMember(System.Dynamic.GetMemberBinder binder, out System.Object result) {
if(bGlobal){
result= ContentCache.GetMetaData(pObject.Handle, binder.Name.ToLower());
}
else {
Script scr= null;
scr= Manager.CurrentScript;
if(System.Object.ReferenceEquals(scr, null)){
result= null;
return true;
}
result= scr.GetMetaData(pObject.Handle, binder.Name.ToLower());
}
return true;
}
}
}
}
