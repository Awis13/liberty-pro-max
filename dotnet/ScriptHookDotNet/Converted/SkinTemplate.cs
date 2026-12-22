using System;
using System.IO;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.ComponentModel;
namespace GTA {
public sealed partial class SkinTemplate {
private GTA.Model pModel;
private int[] PropIndices;
private int[] ComponentModel;
private int[] ComponentTexture;
private void Initialize() {
pModel= GTA.Model.Null;
PropIndices= new int[PROP_COUNT];
ComponentModel= new int[COMPONENT_COUNT];
ComponentTexture= new int[COMPONENT_COUNT];
}
internal static int PROP_COUNT= 20;
internal static int COMPONENT_COUNT= 20;
internal SkinTemplate(value.PedSkin skin) {
Initialize();
FromPedSkin(skin);
}
internal void FromPedSkin(value.PedSkin sk) {
if(((object)(sk)== null))return ;
if(!sk.ped.Exists()){
Manager.ThrowNonExisting(sk.ped);
}
int i= default;
pModel= sk.Model;
for(i= 0; i<PROP_COUNT; i++){
PropIndices[i]= sk.GetPropIndex((PedProp)i);
}
for(i= 0; i<COMPONENT_COUNT; i++){
ComponentModel[i]= (int)Nat.GET_CHAR_DRAWABLE_VARIATION(sk.ped.Handle, i);
ComponentTexture[i]= (int)Nat.GET_CHAR_TEXTURE_VARIATION(sk.ped.Handle, (uint)i);
}
}
internal void ApplyToPed(Ped ped) {
if(((object)(ped)== null))return ;
if(!ped.Exists()){
Manager.ThrowNonExisting(ped);
}
value.PedSkin sk= ped.Skin;
int i= default;
for(i= 0; i<PROP_COUNT; i++){
sk.SetPropIndex((PedProp)i, PropIndices[i]);
}
for(i= 0; i<COMPONENT_COUNT; i++){
Nat.SET_CHAR_COMPONENT_VARIATION(ped.Handle, (uint)i, (uint)ComponentModel[i], (uint)ComponentTexture[i]);
}
}
internal void ApplyToPlayer(Player player) {
player.Model= pModel;
ApplyToPed(player.Character);
}
public SkinTemplate() {
Initialize();
}
public GTA.Model Model {
get {
return pModel;
}
set {
pModel= value;
}
}
public int GetPropIndex(PedProp proptype) {
return PropIndices[(int)proptype];
}
public void SetPropIndex(PedProp proptype, int index) {
PropIndices[(int)proptype]= index;
}
public int GetComponentModel(PedComponent component) {
return ComponentModel[(int)component];
}
public void SetComponentModel(PedComponent component, int model) {
ComponentModel[(int)component]= model;
}
public int GetComponentTexture(PedComponent component) {
return ComponentTexture[(int)component];
}
public void SetComponentTexture(PedComponent component, int texture) {
ComponentTexture[(int)component]= texture;
}
public void SetComponent(PedComponent component, int model, int texture) {
SetComponentModel(component, model);
SetComponentTexture(component, texture);
}
public override String ToString() {
System.Text.StringBuilder sb= new System.Text.StringBuilder();
sb.Append(pModel.ToString());
sb.Append(";");
for(int i= 0; i<PROP_COUNT; i++){
if(i> 0)sb.Append("_");
sb.Append(Helper.ToShortestHex(PropIndices[i]));
}
sb.Append(";");
for(int i= 0; i<COMPONENT_COUNT; i++){
if(i> 0)sb.Append("_");
sb.Append(Helper.ToShortestHex(ComponentModel[i]));
}
sb.Append(";");
for(int i= 0; i<COMPONENT_COUNT; i++){
if(i> 0)sb.Append("_");
sb.Append(Helper.ToShortestHex(ComponentTexture[i]));
}
return sb.ToString();
}
public static SkinTemplate FromString(String input) {
String[] segs= input.Split(';');
if(segs.Length<4)return null;
SkinTemplate res= new SkinTemplate();
res.Model= GTA.Model.FromString(segs[0]);
String[] vals= segs[1].Split('_');
for(int i= 0; i<System.Math.Min(vals.Length, PROP_COUNT); i++){
res.PropIndices[i]= Helper.HexToInteger(vals[i]);
}
vals= segs[2].Split('_');
for(int i= 0; i<System.Math.Min(vals.Length, COMPONENT_COUNT); i++){
res.ComponentModel[i]= Helper.HexToInteger(vals[i]);
}
vals= segs[3].Split('_');
for(int i= 0; i<System.Math.Min(vals.Length, COMPONENT_COUNT); i++){
res.ComponentTexture[i]= Helper.HexToInteger(vals[i]);
}
return res;
}
}
}
