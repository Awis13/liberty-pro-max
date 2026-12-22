using System;
using System.IO;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.ComponentModel;
namespace GTA {
namespace value {
public sealed partial class PedComponent {
private Ped ped;
private GTA.PedComponent pID;
private int GetAvailableTextures(int model) {
if(!ped.Exists()){
Manager.ThrowNonExisting(ped);
}
return (int)Nat.GET_NUMBER_OF_CHAR_TEXTURE_VARIATIONS(ped.Handle, (uint)pID, (uint)model);
}
internal PedComponent(Ped ped, GTA.PedComponent ID) {
this.ped= ped;
this.pID= ID;
}
public int AvailableModels {
get {
if(!ped.Exists()){
Manager.ThrowNonExisting(ped);
}
return (int)Nat.GET_NUMBER_OF_CHAR_DRAWABLE_VARIATIONS(ped.Handle, (uint)pID);
}
}
public int AvailableTextures {
get {
return GetAvailableTextures(ModelIndex);
}
}
public int ModelIndex {
get {
if(!ped.Exists()){
Manager.ThrowNonExisting(ped);
}
return (int)Nat.GET_CHAR_DRAWABLE_VARIATION(ped.Handle, (int)pID);
}
set {
Change(value, 0);
}
}
public int TextureIndex {
get {
if(!ped.Exists()){
Manager.ThrowNonExisting(ped);
}
return (int)Nat.GET_CHAR_TEXTURE_VARIATION(ped.Handle, (uint)pID);
}
set {
Change(ModelIndex, value);
}
}
public bool isValid(int model, int texture) {
if((model<0)|| (model>=AvailableModels))return false;
if((texture<0)|| (texture>=GetAvailableTextures(model)))return false;
return true;
}
public void Change(int model, int texture) {
if(!ped.Exists()){
Manager.ThrowNonExisting(ped);
}
if((model<0)|| (model>=AvailableModels))throw new ArgumentOutOfRangeException("ModelIndex");
if((texture<0)|| (texture>=GetAvailableTextures(model)))throw new ArgumentOutOfRangeException("TextureIndex");
Nat.SET_CHAR_COMPONENT_VARIATION(ped.Handle, (uint)pID, (uint)model, (uint)texture);
}
public void ChangeIfValid(int ModelIndex, int TextureIndex) {
if(!isValid(ModelIndex, TextureIndex))return ;
Change(ModelIndex, TextureIndex);
}
public void SetToDefault() {
ChangeIfValid(0, 0);
}
public static implicit operator GTA.PedComponent(PedComponent source) {
return source.pID;
}
public static bool operator ==(PedComponent left, PedComponent right) {
if(((object)(left)== null))return ((object)(right)== null);
if(((object)(right)== null))return false;
return (left.pID== right.pID);
}
public static bool operator !=(PedComponent left, PedComponent right) {
return !(left== right);
}
public static bool operator ==(GTA.PedComponent left, PedComponent right) {
if(((object)(right)== null))return false;
return (left== right.pID);
}
public static bool operator !=(GTA.PedComponent left, PedComponent right) {
return !(left== right);
}
public static bool operator ==(PedComponent left, GTA.PedComponent right) {
if(((object)(left)== null))return false;
return (right== left.pID);
}
public static bool operator !=(PedComponent left, GTA.PedComponent right) {
return !(left== right);
}
}
public sealed partial class PedComponentCollection {
private Ped ped;
private Dictionary<GTA.PedComponent, GTA.value.PedComponent> pComponentCache;
private value.PedComponent Component(GTA.PedComponent component) {
GTA.value.PedComponent comp= default;
if(((object)(pComponentCache)== null))pComponentCache= new Dictionary<GTA.PedComponent, GTA.value.PedComponent>();
else {
if(pComponentCache.TryGetValue(component, out comp))return comp;
}
comp= new GTA.value.PedComponent(ped, component);
pComponentCache.Add(component, comp);
return comp;
}
internal PedComponentCollection(Ped ped) {
this.ped= ped;
}
public value.PedComponent this[GTA.PedComponent component] {
get {
return Component(component);
}
}
public value.PedComponent Head {
get {
return Component(GTA.PedComponent.Head);
}
}
public value.PedComponent UpperBody {
get {
return Component(GTA.PedComponent.UpperBody);
}
}
public value.PedComponent LowerBody {
get {
return Component(GTA.PedComponent.LowerBody);
}
}
public value.PedComponent Bags {
get {
return Component(GTA.PedComponent.Bags);
}
}
public value.PedComponent Hand {
get {
return Component(GTA.PedComponent.Hand);
}
}
public value.PedComponent Feet {
get {
return Component(GTA.PedComponent.Feet);
}
}
public value.PedComponent Jacket {
get {
return Component(GTA.PedComponent.Jacket);
}
}
public value.PedComponent Hair {
get {
return Component(GTA.PedComponent.Hair);
}
}
public value.PedComponent Teeth {
get {
return Component(GTA.PedComponent.Teeth);
}
}
public value.PedComponent Face {
get {
return Component(GTA.PedComponent.Face);
}
}
}
}
}
