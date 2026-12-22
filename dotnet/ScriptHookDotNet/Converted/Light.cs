using System;
using System.IO;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.ComponentModel;
namespace GTA {
public sealed partial class Light : @base.ScriptChild {
private System.Drawing.Color pColor;
private bool bEnabled;
private float pRange;
private float pIntensity;
private Vector3 pPosition;
private void EachTick(System.Object sender, EventArgs e) {
World.DrawLight(pPosition, pColor, pRange, pIntensity);
}
public Light(System.Drawing.Color Color, float Range, float Intensity, Vector3 Position) : base(Manager.CurrentScript) {
bEnabled= false;
pColor= Color;
pRange= Range;
pIntensity= Intensity;
pPosition= Position;
}
public Light(System.Drawing.Color Color, float Range, float Intensity) : base(Manager.CurrentScript) {
bEnabled= false;
pColor= Color;
pRange= Range;
pIntensity= Intensity;
pPosition= new Vector3();
}
public Light() : base(Manager.CurrentScript) {
bEnabled= false;
pColor= System.Drawing.Color.White;
pRange= 3.0F;
pIntensity= 50.0F;
pPosition= new Vector3();
}
public bool Enabled {
get {
return bEnabled;
}
set {
if(bEnabled== value)return ;
if(value)Parent.EachTick+=new EventHandler(this.EachTick);
else Parent.EachTick-=new EventHandler(this.EachTick);
bEnabled= value;
}
}
public void Disable() {
Enabled= false;
}
public System.Drawing.Color Color {
get {
return pColor;
}
set {
pColor= value;
}
}
public Vector3 Position {
get {
return pPosition;
}
set {
pPosition= value;
}
}
public float Range {
get {
return pRange;
}
set {
pRange= value;
}
}
public float Intensity {
get {
return pIntensity;
}
set {
pIntensity= value;
}
}
}
}
