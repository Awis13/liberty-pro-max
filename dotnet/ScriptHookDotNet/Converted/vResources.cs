using System;
using System.IO;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.ComponentModel;
namespace GTA {
namespace value {
public sealed partial class Resources {
private Script script;
internal Resources(Script script) {
this.script= script;
}
public byte[] GetData(String ResourceName) {
return Helper.GetResourceData(ResourceName, script.GetType());
}
public String GetText(String ResourceName, System.Text.Encoding Encoding) {
return Helper.GetResourceString(ResourceName, script.GetType(), Encoding);
}
public String GetText(String ResourceName) {
return GetText(ResourceName, null);
}
public Texture GetTexture(String ResourceName) {
return new Texture(GetData(ResourceName));
}
}
}
}
