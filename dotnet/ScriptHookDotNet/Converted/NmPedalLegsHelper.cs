using System;
using System.IO;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.ComponentModel;
namespace GTA {
namespace Euphoria {
public partial class PedalLegsHelper : CustomHelper {
public PedalLegsHelper(GTA.Ped Ped) : base(Ped, nmMessageID.nm067_pedalLegs) {
}
public bool UseLeftLeg {
set {
SetValue(nmString.nm071_pedalLeftLeg, value);
}
}
public bool UseRightLeg {
set {
SetValue(nmString.nm072_pedalRightLeg, value);
}
}
}
}
}
