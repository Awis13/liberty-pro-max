using System;
using System.IO;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.ComponentModel;
namespace GTA {
public partial class PedCollection : List<Ped> {
public PedCollection() {
}
public void OrderByDistanceTo(Vector3 Position) {
PedDistanceComparer compare= new PedDistanceComparer(Position);
Sort(compare);
}
public void RemoveDead() {
for(int i= Count-1; i>=0; i--){
if(!this[i].isAliveAndWell){
RemoveAt(i);
}
}
}
}
internal partial class PedDistanceComparer : IComparer<Ped> {
private Vector3 pos;
public PedDistanceComparer(Vector3 Position) {
this.pos= Position;
}
public virtual int Compare(Ped x, Ped y) {
float dx= (pos-x.Position).Length();
float dy= (pos-y.Position).Length();
if(dx> dy)return 1;
if(dx<dy)return -1;
return 0;
}
}
}
