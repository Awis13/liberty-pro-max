using System;
using System.IO;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.ComponentModel;
namespace GTA {
namespace Euphoria {
public partial class ArmsWindmillHelper : CustomHelper {
public ArmsWindmillHelper(GTA.Ped Ped) : base(Ped, nmMessageID.nm059_armsWindmillAdaptive) {
}
public bool DisableOnImpact {
set {
SetValue(nmString.nm066_disableOnImpact, value);
}
}
}
}
}
