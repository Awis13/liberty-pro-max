// The code mods built into this executable (code_mods.h).
// cmake/code_mods.cmake defines GTAIV_CODE_MODS when tools/lift.sh has
// prepared some (generated/mods); without it the list is empty.
#include "code_mods.h"

#include <climits>
#include <cstdint>
#include <filesystem>
#include <system_error>

#if defined(__APPLE__)
#include <mach-o/dyld.h>
#endif

namespace code_mods {

#if defined(GTAIV_CODE_MODS)
namespace {
constexpr Mod kList[] = {
#include "mods/lifted_dlls.inc"
};
}  // namespace

std::span<const Mod> BuiltIn() { return kList; }
#else
std::span<const Mod> BuiltIn() { return {}; }
#endif

std::string ExecutableDir() {
  std::error_code ec;
#if defined(__APPLE__)
  char buf[PATH_MAX];
  uint32_t size = sizeof buf;
  if (_NSGetExecutablePath(buf, &size) != 0) return {};
  const std::filesystem::path exe = std::filesystem::canonical(buf, ec);
#else
  const std::filesystem::path exe = std::filesystem::read_symlink("/proc/self/exe", ec);
#endif
  return ec ? std::string() : exe.parent_path().string();
}

}  // namespace code_mods
