#!/bin/zsh
# android/build.sh
# Builds the Android APK on a Mac, from a tree where tools/lift.sh has run
# (generated/ exists; the Mac build provides the lifter):
#   1. android/deps.sh, unless out/android/prefix-android exists (DEPS=1 forces it)
#   2. the game and runtime for arm64-v8a with the NDK (out/android/build):
#      the game is libmain.so, which SDLActivity loads
#   3. the native libraries into out/android/jniLibs/arm64-v8a, debug info
#      stripped (symbols kept)
#   4. gradle assembleDebug -> android/app/build/outputs/apk/debug/
# The APK holds code derived from the player's GTAIV.exe: never share it.
# CPU_CEILING=1 enables the timed benchmark in android/cpu_ceiling.py.
# ANDROID_NDK (default Homebrew's android-ndk), ANDROID_HOME (the SDK, for
# Gradle), GRADLE (default: gradle on PATH, 9.8.2 or newer).
set -euo pipefail
here=${0:A:h:h}
ndk=${ANDROID_NDK:-/opt/homebrew/share/android-ndk}
tc=$ndk/toolchains/llvm/prebuilt/darwin-x86_64
out=$here/out/android
prefix=$out/prefix-android
build=$out/build
libs=$out/jniLibs/arm64-v8a

[[ -d $here/generated ]] || { echo "no generated/: run tools/lift.sh first (see README)"; exit 1; }
if [[ ${DEPS:-0} == 1 || ! -f $prefix/lib/libSDL3.so ]]; then
  ANDROID_NDK=$ndk $here/android/deps.sh
fi

echo "== game and runtime (NDK)"
# c++_shared: the runtime is many shared libraries that throw C++ exceptions
# to each other, so they must share one C++ runtime.
cmake -S $here -B $build -G Ninja \
  -DCMAKE_TOOLCHAIN_FILE=$here/android/toolchain.cmake \
  -DANDROID_ABI=arm64-v8a -DANDROID_PLATFORM=android-33 -DANDROID_STL=c++_shared \
  -DCMAKE_BUILD_TYPE=RelWithDebInfo \
  -DGTAIV_CPU_CEILING=${CPU_CEILING:-OFF} \
  -DCMAKE_FIND_ROOT_PATH=$prefix -DCMAKE_PREFIX_PATH=$prefix \
  -DRECOMP_LLVM_ROOT=/opt/homebrew/opt/llvm@22 -DRECOMP_LLVM_DEMANGLE_SRC=$out/src/llvm-demangle \
  -DRECOMP_LTO=ON -DRECOMP_SSE_HOST=ON > $out/configure.log
cmake --build $build

echo "== native libraries -> $libs"
rm -rf $libs && mkdir -p $libs
cp $build/libmain.so $build/x86recomp/*.so $prefix/lib/libSDL3.so \
   $tc/sysroot/usr/lib/aarch64-linux-android/libc++_shared.so $libs/
for f in $libs/*.so; do $tc/bin/llvm-strip --strip-debug $f; done
du -sh $libs
[[ ${SKIP_APK:-0} == 1 ]] && exit 0

echo "== SDL's Java side -> $out/sdl-java"
# SDLThread runs the game's main thread, which needs the runtime's big host
# stack (x86recomp process.cpp: kHostStack, 256 MB; on Android the main
# guest thread stays on the thread that calls main). SDL makes it with the
# default size, so its line is patched; stop if SDL ever changes it.
sdljava=$out/src/SDL3-3.4.18/android-project/app/src/main/java
rm -rf $out/sdl-java && mkdir -p $out/sdl-java && cp -R $sdljava/ $out/sdl-java/
act=$out/sdl-java/org/libsdl/app/SDLActivity.java
grep -q 'new Thread(new SDLMain(), "SDLThread")' $act || { echo "SDLActivity.java changed: patch the SDLThread line by hand"; exit 1; }
sed -i '' 's/new Thread(new SDLMain(), "SDLThread")/new Thread(null, new SDLMain(), "SDLThread", 256L << 20)/' $act

echo "== APK"
${GRADLE:-gradle} -p $here/android assembleDebug
ls -la $here/android/app/build/outputs/apk/debug/*.apk
