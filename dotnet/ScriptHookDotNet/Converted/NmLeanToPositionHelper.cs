using System;
using System.IO;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.ComponentModel;
namespace GTA {
namespace Euphoria {
public partial class LeanToPositionHelper : CustomHelper {
public LeanToPositionHelper(GTA.Ped Ped) : base(Ped, nmMessageID.nm119_leanToPosition) {
}
public Vector3 Position {
set {
SetValue(nmString.nm121_pos, value);
}
}
public float Amount {
set {
SetValue(nmString.nm122_leanAmount, value);
}
}
public bool ApplyAsForce {
set {
SetValue(nmString.nm123_applyAsForce, value);
}
}
}
}
}
