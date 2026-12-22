using System;
using System.IO;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.ComponentModel;
namespace GTA {
public sealed partial class Checkpoint : @base.ScriptChild {
private System.Drawing.Color pColor;
private bool bVisible;
private float pDiameter;
private Vector3 pPosition;
private void EachTick(System.Object sender, EventArgs e) {
World.DrawCheckpoint(pPosition, pDiameter, pColor);
}
public Checkpoint(Vector3 Position, System.Drawing.Color Color, float Diameter) : base(Manager.CurrentScript) {
bVisible= false;
pColor= Color;
pDiameter= Diameter;
pPosition= Position;
Visible= true;
}
public Checkpoint() : base(Manager.CurrentScript) {
bVisible= false;
pColor= System.Drawing.Color.White;
pDiameter= 3.0F;
pPosition= new Vector3();
}
public void Disable() {
Visible= false;
}
public bool Visible {
get {
return bVisible;
}
set {
if(bVisible== value)return ;
if(value)Parent.EachTick+=new EventHandler(this.EachTick);
else Parent.EachTick-=new EventHandler(this.EachTick);
bVisible= value;
}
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
public float Diameter {
get {
return pDiameter;
}
set {
pDiameter= value;
}
}
}
}
