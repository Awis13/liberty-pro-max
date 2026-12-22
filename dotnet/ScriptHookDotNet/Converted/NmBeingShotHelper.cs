using System;
using System.IO;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.ComponentModel;
namespace GTA {
namespace Euphoria {
public partial class BeingShotHelper : CustomHelper {
public BeingShotHelper(GTA.Ped Ped) : base(Ped, nmMessageID.nm198_shot) {
}
public bool ReachForWound {
set {
SetValue(nmString.nm203_reachForWound, value);
}
}
public float TimeBeforeReachForWound {
set {
SetValue(nmString.nm215_timeBeforeReachForWound, value);
}
}
public float TimeBeforeCollapse {
set {
SetValue(nmString.nm216_timeBeforeCollapseWoundLeg, value);
}
}
}
}
}
