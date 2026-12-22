using System;
using System.IO;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.ComponentModel;
namespace GTA {
namespace @base {
public abstract partial class ScriptChild {
private Script pParent;
protected Script Parent {
get {
return pParent;
}
}
internal ScriptChild(System.Object callingScript) {
pParent= callingScript as Script ?? Manager.CurrentScript;
if(pParent is null)throw new Exception("Unable to determine the owning Script for this ScriptChild object!");
}
}
}
}
