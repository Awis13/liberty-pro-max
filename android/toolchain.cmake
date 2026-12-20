# The NDK's toolchain, plus pkg-config pointed at the Android prefix only
# (android/deps.sh builds it), so every configure, including ninja's automatic
# re-runs, finds the Android FFmpeg and never the host's.
#   cmake -DCMAKE_TOOLCHAIN_FILE=android/toolchain.cmake ...  (android/build.sh)
# ANDROID_NDK: the NDK (default: Homebrew's android-ndk cask).
if(DEFINED ENV{ANDROID_NDK} AND NOT "$ENV{ANDROID_NDK}" STREQUAL "")
  set(_ndk "$ENV{ANDROID_NDK}")
else()
  set(_ndk "/opt/homebrew/share/android-ndk")
endif()
include("${_ndk}/build/cmake/android.toolchain.cmake")
get_filename_component(_prefix "${CMAKE_CURRENT_LIST_DIR}/../out/android/prefix-android" ABSOLUTE)
set(ENV{PKG_CONFIG_LIBDIR} "${_prefix}/lib/pkgconfig")
set(ENV{PKG_CONFIG_SYSROOT_DIR} "")
