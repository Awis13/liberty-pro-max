using System;
using System.IO;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.ComponentModel;
namespace GTA {
namespace Euphoria {
internal partial class LeanTowardsObjectHelper : CustomHelper {
public LeanTowardsObjectHelper(GTA.Ped Ped) : base(Ped, nmMessageID.nm124_leanTowardsObject) {
}
public Vector3 Offset {
set {
SetValue(nmString.nm126_offset, value);
}
}
public float Amount {
set {
SetValue(nmString.nm127_leanAmount, value);
}
}
public bool ApplyAsForce {
set {
SetValue(nmString.nm129_applyAsForce, value);
}
}
public @base.HandleObject ObjectToLeanTo {
set {
SetValue(nmString.nm128_instanceIndex, value);
}
}
}
}
}
