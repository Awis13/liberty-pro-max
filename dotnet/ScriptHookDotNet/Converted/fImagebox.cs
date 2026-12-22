using System;
using System.IO;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.ComponentModel;
namespace GTA {
namespace Forms {
public partial class Imagebox : GTA.Forms.Control {
private BorderType pBorder;
private GTA.Texture pImage;
public Imagebox() {
pBorder= BorderType.None;
}
public BorderType Border {
get {
return pBorder;
}
set {
pBorder= value;
}
}
public GTA.Texture Image {
get {
return pImage;
}
set {
pImage= value;
}
}
}
}
}
