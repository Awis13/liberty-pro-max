// lpm-mods <mods folder>: started by the game (src/dotnet_mods.cpp) with the
// memory they share on descriptor 3 and a socket on 4. Shuts itself off from
// what mods have no business with, then runs Loader.dll on the .NET beside it.
#include <dlfcn.h>
#include <glob.h>
#include <limits.h>
#include <mach-o/dyld.h>
#include <sandbox.h>
#include <stdio.h>
#include <stdlib.h>
#include <string.h>
#include <unistd.h>

#include "../../src/dotnet_mods_shm.h"

LpmShared* lpm_open(int shm, int sock, const char* root);

int sandbox_init_with_parameters(const char* profile, uint64_t flags, const char* const parameters[], char** error);

// Mods are strangers' programs: no network, no other programs, writing only
// to the mods' folder and the temporary one, and nothing of the player's
// home or other disks to read but that folder and this app.
static const char kProfile[] =
    "(version 1)(allow default)"
    "(deny network*)(deny process-exec*)(deny process-fork)"
    "(deny lsopen)(deny job-creation)"  // nor by having macOS start one
    "(deny appleevent-send)(deny mach-lookup (global-name \"com.apple.pasteboard.1\"))"
    "(deny file-write*)"
    "(allow file-write* (subpath (param \"MODS\")) (subpath (param \"TMP\")) (subpath \"/dev\"))"
    "(deny file-read-data (subpath \"/Users\") (subpath \"/Volumes\"))"
    "(allow file-read-data (subpath (param \"MODS\")) (subpath (param \"APP\")) (subpath (param \"TMP\")))";

int main(int argc, char** argv) {
  if (argc < 2) return 2;
  const int unpack = argc > 2 && !strcmp(argv[2], "--unpack");
  char exe[PATH_MAX], self[PATH_MAX], mods[PATH_MAX], tmp[PATH_MAX], tmp_real[PATH_MAX];
  uint32_t size = sizeof exe;
  if (_NSGetExecutablePath(exe, &size) || !realpath(exe, self) || !realpath(argv[1], mods)) return 2;
  *strrchr(self, '/') = 0;
  if (!confstr(_CS_DARWIN_USER_TEMP_DIR, tmp, sizeof tmp) || !realpath(tmp, tmp_real)) return 2;
  setenv("TMPDIR", tmp_real, 1);
  setenv("DOTNET_EnableDiagnostics", "0", 1);
  setenv("DOTNET_TieredPGO", "0", 1);
  setenv("DOTNET_gcConcurrent", "0", 1);
  setenv("DOTNET_SYSTEM_GLOBALIZATION_INVARIANT", "0", 1);
  if (chdir(mods)) return 2;
  if (!unpack && !lpm_open(3, 4, mods)) {
    fprintf(stderr, "lpm-mods: not started by the game\n");
    return 2;
  }
  char fxr[PATH_MAX], root[PATH_MAX], app[PATH_MAX];
  snprintf(root, sizeof root, "%s/dotnet", self);
  // .../fxr/<version>/
  snprintf(fxr, sizeof fxr, "%s/dotnet/host/fxr/*/libhostfxr.dylib", self);
  glob_t found;
  if (glob(fxr, 0, NULL, &found) == 0 && found.gl_pathc) strlcpy(fxr, found.gl_pathv[0], sizeof fxr);
  snprintf(app, sizeof app, "%s/Loader.dll", self);
  const char* params[] = {"MODS", mods, "APP", self, "TMP", tmp_real, NULL};
  char* err = NULL;
  if (sandbox_init_with_parameters(kProfile, 0, params, &err)) {
    fprintf(stderr, "lpm-mods: no sandbox (%s); not running mods without it\n", err ? err : "?");
    return 3;
  }
  void* h = dlopen(fxr, RTLD_NOW);
  int (*run)(int, const char**, const char*, const char*, const char*) =
      h ? (int (*)(int, const char**, const char*, const char*, const char*))dlsym(h, "hostfxr_main_startupinfo") : NULL;
  if (!run) {
    fprintf(stderr, "lpm-mods: %s\n", dlerror());
    return 3;
  }
  const char* args[] = {self, mods, "--unpack"};
  char muxer[PATH_MAX];
  snprintf(muxer, sizeof muxer, "%s/dotnet", root);
  return run(unpack ? 3 : 2, args, muxer, root, app);
}
