using System;
using System.IO;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.ComponentModel;
namespace GTA {
namespace value {
public sealed partial class VehicleExtra {
private Vehicle vehicle;
private int pID;
internal VehicleExtra(Vehicle vehicle, int ExtraID) {
this.vehicle= vehicle;
this.pID= ExtraID;
}
public int ID {
get {
return pID;
}
}
public bool Enabled {
get {
if(!vehicle.Exists()){
Manager.ThrowNonExisting(vehicle);
}
return Nat.IS_VEHICLE_EXTRA_TURNED_ON(vehicle.Handle, (uint)pID);
}
set {
if(!vehicle.Exists()){
Manager.ThrowNonExisting(vehicle);
}
Nat.TURN_OFF_VEHICLE_EXTRA(vehicle.Handle, pID, !value);
}
}
}
}
}
