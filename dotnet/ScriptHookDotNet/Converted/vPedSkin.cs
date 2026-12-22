using System;
using System.IO;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.ComponentModel;
namespace GTA {
namespace value {
public partial class PedSkin {
private PedComponentCollection pComponent;
internal Ped ped;
internal PedSkin(Ped ped) {
this.ped= ped;
}
public value.PedComponentCollection Component {
get {
if(((object)(pComponent)== null))pComponent= new PedComponentCollection(ped);
return pComponent;
}
}
public virtual GTA.Model Model {
get {
return ped.Model;
}
set {
throw new NotSupportedException("The model of a Ped cannot be changed!");
}
}
public virtual SkinTemplate Template {
get {
return new SkinTemplate(this);
}
set {
if(Model.Hash!= value.Model.Hash)throw new Exception("The model of a Ped cannot be changed!");
value.ApplyToPed(ped);
}
}
public int GetPropIndex(PedProp proptype) {
if(!ped.Exists()){
Manager.ThrowNonExisting(ped);
}
int value= 0;
Nat.GET_CHAR_PROP_INDEX(ped.Handle, (int)proptype, ref value);
return value;
}
public void SetPropIndex(PedProp proptype, int index) {
if(!ped.Exists()){
Manager.ThrowNonExisting(ped);
}
Nat.SET_CHAR_PROP_INDEX(ped.Handle, (uint)proptype, (uint)index);
}
public static implicit operator SkinTemplate(PedSkin source) {
return source.Template;
}
}
public sealed partial class PlayerSkin : PedSkin {
private Player player;
internal PlayerSkin(Player player) : base(player.Character) {
this.player= player;
}
public override GTA.Model Model {
get {
return base.Model;
}
set {
player.Model= value;
}
}
public override SkinTemplate Template {
get {
return base.Template;
}
set {
if(((object)(value)== null))player.Model= new GTA.Model("PLAYER");
else value.ApplyToPlayer(player);
}
}
}
}
}
