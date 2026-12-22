using System;
using System.IO;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.ComponentModel;
namespace GTA {
namespace @base {
public abstract partial class Console {
internal Console() {
}
public abstract bool isActive {
get;
}
public abstract void Open(String DefaultInput);
public abstract void Open();
public abstract void Close();
public abstract void SendCommand(String CommandLine);
public abstract void Print(String Text);
}
}
}
