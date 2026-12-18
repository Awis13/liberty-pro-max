// The player's code mods built into the game: the .asi files of the game
// folder and the DLLs they need, which tools/lift.sh prepares
// (tools/code_mods.py) and lifts with GTAIV.exe. Their list is generated at
// that time (generated/mods/lifted_dlls.inc, built into code_mods.cpp); the
// prepared files go into the app's resources folder's mods, or the mods
// folder next to a plain executable (cmake/code_mods.cmake). Plain C++
// over the runtime's GameConfig: tests/test_code_mods.py compiles it with a
// generated list.
#pragma once

#include <cstdint>
#include <span>
#include <string>

#include "runtime/runtime.h"

namespace code_mods {

// One row of generated/mods/lifted_dlls.inc: GameConfig::LiftedDll's fields.
struct Mod {
  const char* name;    // where the game sees it, below its folder
  uint32_t base;       // the base it was prepared and lifted at
  const char* file;    // the prepared file, below the mods folder
  const char* sha256;  // of the prepared file
  bool auto_load;      // an .asi (the DLLs they need are loaded by them)
};

// The mods built into this executable (code_mods.cpp); empty when the game
// folder had none the port can run when the game was lifted.
std::span<const Mod> BuiltIn();

// The folder of the running executable (empty if unknown).
std::string ExecutableDir();

// The folder the prepared files are in: Resources/mods in the app
// (`resources`, the app's resources folder: game_exe::Resources, the app's
// own folder on iPad, iPhone and Apple TV), else `mods` next to the
// executable (`exe_dir`, its folder).
inline std::string Folder(const std::string& resources, const std::string& exe_dir) {
  return (resources.empty() ? exe_dir : resources) + "/mods";
}

// Lists the mods for the runtime, which checks each file's SHA-256, maps
// them at startup and loads the .asi files (GTAIV_LOAD_MODS=0: none).
inline void Apply(std::span<const Mod> mods, const std::string& folder, recomp::GameConfig* game) {
  for (const Mod& m : mods) game->lifted_dlls.push_back({m.name, m.base, m.file, m.sha256, m.auto_load});
  if (!mods.empty()) game->lifted_dll_dir = folder;
}

// "N built in (A, B, ...)": the line the game's log gives at start.
inline std::string Summary(std::span<const Mod> mods) {
  std::string s = std::to_string(mods.size()) + " built in";
  for (size_t i = 0; i < mods.size(); i++) s += (i ? ", " : " (") + std::string(mods[i].name);
  return mods.empty() ? s : s + ")";
}

}  // namespace code_mods
