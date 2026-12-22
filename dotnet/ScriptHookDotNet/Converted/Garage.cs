using System;
using System.IO;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.ComponentModel;
namespace GTA {
public sealed partial class Garage {
private String pName;
internal Garage(String Name) {
this.pName= Name;
}
public String Name {
get {
return pName;
}
}
public bool DontAffectCamera {
set {
Nat.SET_GARAGE_LEAVE_CAMERA_ALONE(pName, value);
}
}
public GarageType Type {
set {
Nat.CHANGE_GARAGE_TYPE(pName, (int)value);
}
}
public bool isClosed {
get {
return Nat.IS_GARAGE_CLOSED(pName);
}
}
public bool isOpen {
get {
return Nat.IS_GARAGE_OPEN(pName);
}
}
public void Open() {
Nat.OPEN_GARAGE(pName);
}
public void Close() {
Nat.CLOSE_GARAGE(pName);
}
public bool isVehicleInside(Vehicle vehicle) {
if(!vehicle.Exists()){
Manager.ThrowNonExisting(vehicle);
}
return Nat.IS_CAR_IN_GARAGE_AREA(pName, vehicle.Handle);
}
public Vehicle[] GetVehiclesInside() {
List<Vehicle> list= new List<Vehicle>();
foreach(Vehicle v in World.GetAllVehicles()){
if(isVehicleInside(v))list.Add(v);
}
return list.ToArray();
}
public static void AbortAllGarageActivity() {
Nat.ABORT_ALL_GARAGE_ACTIVITY();
}
public static bool operator ==(Garage left, Garage right) {
if(Object.ReferenceEquals(left, null))return Object.ReferenceEquals(right, null);
if(Object.ReferenceEquals(right, null))return false;
return (left.Name== right.Name);
}
public static bool operator !=(Garage left, Garage right) {
return !(left== right);
}
}
}
