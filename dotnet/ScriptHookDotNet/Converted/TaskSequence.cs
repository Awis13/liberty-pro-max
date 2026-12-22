using System;
using System.IO;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.ComponentModel;
namespace GTA {
public sealed partial class TaskSequence {
private int pHandle;
private bool bClosed;
private void CreatePedNull() {
if(hasPedNull)return ;
hasPedNull= true;
pednull= new GTA.Ped(0);
}
private static bool hasPedNull;
private static GTA.Ped pednull;
internal TaskSequence(int Handle) {
this.pHandle= Handle;
CreatePedNull();
}
public TaskSequence() {
int task= 0;
Nat.OPEN_SEQUENCE_TASK(ref task);
this.pHandle= task;
CreatePedNull();
}
public int Handle {
get {
return pHandle;
}
}
public value.Tasks AddTask {
get {
if(bClosed){
throw new Exception("You can't add Tasks to a closed TaskSequence!");
return null;
}
return pednull.Task;
}
}
public void Perform(GTA.Ped TargetPed) {
if(!TargetPed.Exists()){
Manager.ThrowNonExisting(TargetPed);
}
if(!bClosed){
bClosed= true;
Nat.CLOSE_SEQUENCE_TASK(pHandle);
}
Nat.CLEAR_CHAR_TASKS(TargetPed.Handle);
TargetPed.BlockPermanentEvents= true;
Nat._TASK_PERFORM_SEQUENCE(TargetPed.Handle, pHandle);
}
}
}
