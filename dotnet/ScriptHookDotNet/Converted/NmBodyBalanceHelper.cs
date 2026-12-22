using System;
using System.IO;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.ComponentModel;
namespace GTA {
namespace Euphoria {
public partial class BodyBalanceHelper : CustomHelper {
public BodyBalanceHelper(GTA.Ped Ped) : base(Ped, nmMessageID.nm079_bodyBalance) {
}
public bool isBalanced {
get {
return !GetFeedback(nmString.nm080_balance, 1);
}
}
public float Stiffness {
set {
SetValue(nmString.nm081_bodyStiffness, value);
}
}
public float Damping {
set {
SetValue(nmString.nm082_damping, value);
}
}
public int MaxSteps {
set {
SetValue(nmString.nm085_maxSteps, value);
}
}
}
}
}
