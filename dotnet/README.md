# .NET script mods

Mods for ScriptHookDotNet are .NET code that calls the game's script natives.
That code is not x86, so it can run here without a Windows game: in a process
of its own, which the game gives one turn a frame.

- `host/lpm-mods.c` starts the process and shuts it off (sandbox: no network,
  no other programs, writing only to the mods folder and the temporary one).
- `host/bridge.c` is its end of the shared memory (`src/dotnet_mods_shm.h`),
  the few Windows functions mods import, and paths as mods write them.
- `Loader/` loads the mods' assemblies, `ScriptHost/` finds the mods, compiles
  `.cs` and `.vb`, and unpacks archives.
- `ScriptHookDotNet/` is the library the mods were built for, in C#.
  `Drawing/` and `WindowsForms/` stand in for the parts of System.Drawing and
  System.Windows.Forms that mods use.
- `build.sh` builds it all with a .NET SDK's own compiler; no packages.

The game's end is `src/dotnet_mods.cpp`; what mods draw is painted in
`src/dotnet_mods_draw.mm`.

Not there: mods that need IV-SDK .NET, C++/CLI or the game's memory, Windows
Forms windows, the console, phone numbers.

## Where it comes from

`ScriptHookDotNet/Converted` and parts of the files beside it are
[ScriptHookDotNet](https://github.com/Tomasak/gta4_scripthookdotnet) (MIT,
HazardX and others: LICENSE-ScriptHookDotNet.txt), translated from C++/CLI;
the vector maths follow SlimDX (MIT, LICENSE-SlimDX.txt). `natives.txt`, the
natives' names, 1.0.8.0 hashes and kinds of arguments, was made from
natives32.h of SC-CL, where `src/trainer.cpp` has its hashes from.
