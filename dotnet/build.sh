#!/bin/sh
# Builds the .NET part of the script mods (cmake runs it):
#   build.sh <.NET SDK folder> <output folder>
# No project files or packages: the C# compiler of the SDK, called directly.
set -e
cd "$(dirname "$0")"
sdk=$1 out=$2
ver=$(ls "$sdk/sdk" | sort -V | tail -1)
rt=$(ls "$sdk/shared/Microsoft.NETCore.App" | sort -V | tail -1)
ref=$(ls -d "$sdk"/packs/Microsoft.NETCore.App.Ref/*/ref/net* | sort -V | tail -1)
ros="$sdk/sdk/$ver/Roslyn/bincore"
mkdir -p "$out/lib/roslyn"
refs="$out/.refs"
: > "$refs"
for f in "$ref"/*.dll; do
  case "$f" in */System.Drawing.dll) ;; *) echo "-r:\"$f\"" >> "$refs" ;; esac
done
csc() {
  "$sdk/dotnet" exec "$ros/csc.dll" -nologo -preferreduilang:en -noconfig -nostdlib -langversion:latest -optimize+ -debug- \
    -deterministic -unsafe -nowarn:CS0618,CS0612,CS0672,CS1701,CS1702,CS0108,CS0162,CS0219,CS0628,CS0660,CS0661 -t:library "@$refs" "$@"
}
csc -out:"$out/lib/System.Drawing.dll" Drawing/*.cs
csc -out:"$out/lib/System.Windows.Forms.dll" WindowsForms/*.cs
csc -r:"$out/lib/System.Drawing.dll" -r:"$out/lib/System.Windows.Forms.dll" -res:ScriptHookDotNet/natives.txt,natives.txt \
  -out:"$out/lib/ScriptHookDotNet.dll" ScriptHookDotNet/*.cs ScriptHookDotNet/Converted/*.cs
csc -r:"$out/lib/System.Drawing.dll" -r:"$out/lib/System.Windows.Forms.dll" -r:"$out/lib/ScriptHookDotNet.dll" \
  -r:"$ros/Microsoft.CodeAnalysis.dll" -r:"$ros/Microsoft.CodeAnalysis.CSharp.dll" \
  -r:"$ros/Microsoft.CodeAnalysis.VisualBasic.dll" -out:"$out/lib/ScriptHost.dll" ScriptHost/*.cs
csc -t:exe -out:"$out/Loader.dll" Loader/*.cs
rm -f "$refs"
cp "$ros"/Microsoft.CodeAnalysis.dll "$ros"/Microsoft.CodeAnalysis.CSharp.dll "$ros"/Microsoft.CodeAnalysis.VisualBasic.dll \
  "$out/lib/roslyn/"
cat > "$out/Loader.runtimeconfig.json" <<END
{ "runtimeOptions": { "tfm": "net10.0", "framework": { "name": "Microsoft.NETCore.App", "version": "$rt" },
  "configProperties": { "System.Runtime.TieredPGO": false, "System.GC.Concurrent": false } } }
END
# .NET itself, without what only the SDK needs.
mkdir -p "$out/dotnet/host/fxr" "$out/dotnet/shared/Microsoft.NETCore.App"
rsync -a --delete "$sdk/host/fxr/$rt" "$out/dotnet/host/fxr/"
rsync -a --delete "$sdk/shared/Microsoft.NETCore.App/$rt" "$out/dotnet/shared/Microsoft.NETCore.App/"
cp "$sdk/LICENSE.txt" "$sdk/ThirdPartyNotices.txt" "$out/dotnet/"
# The starter and the native half.
flags="-O2 -Wall -Wno-deprecated-declarations -arch arm64 -mmacosx-version-min=14.0"
clang $flags -dynamiclib -fvisibility=hidden -install_name @executable_path/liblpm-bridge.dylib \
  -o "$out/liblpm-bridge.dylib" host/bridge.c host/gdi.c \
  -framework CoreFoundation -framework CoreGraphics -framework CoreText -framework ImageIO
clang $flags -o "$out/lpm-mods" host/lpm-mods.c "$out/liblpm-bridge.dylib"
