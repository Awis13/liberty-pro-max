using System;
using System.IO;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.ComponentModel;
namespace GTA {
public partial struct Room {
private int pRoomKey;
private int pInteriorID;
internal Room(int RoomKey, int InteriorID) {
pRoomKey= RoomKey;
pInteriorID= InteriorID;
}
internal int RoomKey {
get {
return pRoomKey;
}
}
internal int InteriorID {
get {
return pInteriorID;
}
}
public static bool operator ==(Room left, Room right) {
return ((left.RoomKey== right.RoomKey)&& (left.InteriorID== right.InteriorID));
}
public static bool operator !=(Room left, Room right) {
return !(left== right);
}
public static Room FromString(String StringID) {
if(((object)(StringID)== null))return new Room(0, 0);
String[] vals= StringID.Trim().Split('_');
if((vals.Length!= 3)|| (vals[0]!= "R"))return new Room(0, 0);
return new Room(Helper.HexToInteger(vals[1]), Helper.HexToInteger(vals[2]));
}
public override String ToString() {
return ("R_"+Helper.ToHex(pRoomKey)+"_"+Helper.ToHex(pInteriorID));
}
}
}
