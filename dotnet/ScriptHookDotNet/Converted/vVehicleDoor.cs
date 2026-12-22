using System;
using System.IO;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.ComponentModel;
namespace GTA {
namespace value {
public sealed partial class VehicleDoor {
private Vehicle vehicle;
private GTA.VehicleDoor door;
internal VehicleDoor(Vehicle vehicle, GTA.VehicleDoor door) {
this.vehicle= vehicle;
this.door= door;
}
public GTA.VehicleDoor Index {
get {
return door;
}
}
public float Angle {
get {
if(!vehicle.Exists()){
Manager.ThrowNonExisting(vehicle);
}
float a= default;
Nat.GET_DOOR_ANGLE_RATIO(vehicle.Handle, (uint)door, ref a);
return a;
}
set {
if(!vehicle.Exists()){
Manager.ThrowNonExisting(vehicle);
}
if(value> 1.0f)value= 1.0f;
if(value> 0.001f)Nat.CONTROL_CAR_DOOR(vehicle.Handle, (uint)door, 1, value);
else Close();
}
}
public bool isFullyOpen {
get {
if(!vehicle.Exists()){
Manager.ThrowNonExisting(vehicle);
}
return Nat.IS_CAR_DOOR_FULLY_OPEN(vehicle.Handle, (uint)door);
}
}
public bool isOpen {
get {
return (Angle> 0.001f);
}
set {
if(value)Open();
else Close();
}
}
public bool isDamaged {
get {
if(!vehicle.Exists()){
Manager.ThrowNonExisting(vehicle);
}
return Nat.IS_CAR_DOOR_DAMAGED(vehicle.Handle, (uint)door);
}
}
public void Open() {
if(!vehicle.Exists()){
Manager.ThrowNonExisting(vehicle);
}
Nat.OPEN_CAR_DOOR(vehicle.Handle, (uint)door);
}
public void Close() {
if(!vehicle.Exists()){
Manager.ThrowNonExisting(vehicle);
}
Nat.SHUT_CAR_DOOR(vehicle.Handle, (uint)door);
}
public void Break() {
if(!vehicle.Exists()){
Manager.ThrowNonExisting(vehicle);
}
Nat.BREAK_CAR_DOOR(vehicle.Handle, (uint)door, false);
}
public static implicit operator GTA.VehicleDoor(GTA.value.VehicleDoor source) {
return source.door;
}
}
}
}
