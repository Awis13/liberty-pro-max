using System;
using System.IO;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.ComponentModel;
namespace GTA {
namespace Euphoria {
public partial class CustomMessage : BaseMessage {
public CustomMessage(nmMessageID MessageID) : base(MessageID) {
}
public nmMessageID MessageID {
get {
return pMessageID;
}
}
public void SendTo(GTA.Ped TargetPed, int Duration) {
pApplyTo(TargetPed, Duration);
}
public void SendTo(GTA.Ped TargetPed) {
pApplyTo(TargetPed);
}
public void Abort(GTA.Ped TargetPed) {
General.Abort(TargetPed, pMessageID);
}
}
public partial class CustomHelper : BaseHelper {
public CustomHelper(GTA.Ped Ped, nmMessageID MessageID) : base(Ped, MessageID) {
}
public void Start(int Duration) {
pStart(Duration);
}
public void Start() {
pStart();
}
}
}
}
