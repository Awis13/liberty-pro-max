#!/bin/zsh
# android/deps.sh
# Builds what the Android build links against into out/android/prefix-android,
# mirroring tools/apple_deps.sh (same versions and options):
#   SDL3 3.4.18      shared (it goes into the APK; its Java side too)
#   glslang 16.6.0   static (HLSL to SPIR-V for the shaders)
#   FFmpeg 9.0.2     static, PIC, only what the game uses: the Bink and MP3
#                    decoders and demuxers, swscale
# and fetches LLVM's Demangle sources (llvmorg-22.1.8) into
# out/android/src/llvm-demangle, which the build compiles itself.
# ANDROID_NDK: the NDK (default: Homebrew's android-ndk cask).
# ANDROID_API: the minimum API level (default 33, the APK's minSdk).
# Needs CMake, Ninja, git, curl, make.
set -euo pipefail
here=${0:A:h:h}
ndk=${ANDROID_NDK:-/opt/homebrew/share/android-ndk}
api=${ANDROID_API:-33}
w=$here/out/android
src=$w/src
prefix=$w/prefix-android
tc=$ndk/toolchains/llvm/prebuilt/darwin-x86_64
mkdir -p $src
cd $src

if [[ ! -d SDL3-3.4.18 ]]; then
  curl -fsSL https://github.com/libsdl-org/SDL/releases/download/release-3.4.18/SDL3-3.4.18.tar.gz | tar xz
  # Persistent Vulkan pipeline cache (SDL_GPU has none): android/sdl-pipeline-cache.patch.
  patch -d SDL3-3.4.18 -p1 < $here/android/sdl-pipeline-cache.patch
fi
[[ -d glslang ]] || git clone -q --depth 1 --branch 16.6.0 https://github.com/KhronosGroup/glslang
[[ -d ffmpeg-9.0.2 ]] || curl -fsSL https://ffmpeg.org/releases/ffmpeg-9.0.2.tar.xz | tar xJ
if [[ ! -d llvm-demangle ]]; then
  mkdir llvm-demangle
  for f in Demangle.cpp DLangDemangle.cpp ItaniumDemangle.cpp MicrosoftDemangle.cpp \
           MicrosoftDemangleNodes.cpp RustDemangle.cpp; do
    curl -fsSL -o llvm-demangle/$f \
      https://raw.githubusercontent.com/llvm/llvm-project/llvmorg-22.1.8/llvm/lib/Demangle/$f
  done
fi

common=(-G Ninja -DCMAKE_TOOLCHAIN_FILE=$ndk/build/cmake/android.toolchain.cmake
        -DANDROID_ABI=arm64-v8a -DANDROID_PLATFORM=android-$api -DCMAKE_BUILD_TYPE=Release
        -DCMAKE_INSTALL_PREFIX=$prefix)

echo "== SDL3"
cmake -S SDL3-3.4.18 -B $w/deps/sdl3 $common -DSDL_SHARED=ON -DSDL_STATIC=OFF \
      -DSDL_TEST_LIBRARY=OFF -DSDL_EXAMPLES=OFF > $w/deps-sdl3.log 2>&1
cmake --build $w/deps/sdl3 >> $w/deps-sdl3.log 2>&1 && cmake --install $w/deps/sdl3 > /dev/null

echo "== glslang"
cmake -S glslang -B $w/deps/glslang $common -DBUILD_SHARED_LIBS=OFF \
      -DENABLE_GLSLANG_BINARIES=OFF -DENABLE_OPT=OFF -DGLSLANG_TESTS=OFF -DBUILD_EXTERNAL=OFF \
      -DENABLE_HLSL=ON > $w/deps-glslang.log 2>&1
cmake --build $w/deps/glslang >> $w/deps-glslang.log 2>&1 && cmake --install $w/deps/glslang > /dev/null

echo "== FFmpeg"
mkdir -p $w/deps/ffmpeg
(cd $w/deps/ffmpeg &&
 $src/ffmpeg-9.0.2/configure --prefix=$prefix --enable-cross-compile --target-os=android \
   --arch=aarch64 --cc=$tc/bin/aarch64-linux-android$api-clang --cxx=$tc/bin/aarch64-linux-android$api-clang++ \
   --ar=$tc/bin/llvm-ar --nm=$tc/bin/llvm-nm --ranlib=$tc/bin/llvm-ranlib --strip=$tc/bin/llvm-strip \
   --sysroot=$tc/sysroot --enable-pic \
   --enable-static --disable-shared --disable-programs --disable-doc --disable-everything \
   --disable-network --disable-autodetect --enable-avcodec --enable-avformat --enable-avutil \
   --enable-swscale --enable-decoder=mp3,mp3float,bink,binkaudio_rdft,binkaudio_dct \
   --enable-parser=mpegaudio --enable-demuxer=bink,mp3 --enable-protocol=file --disable-asm \
   > $w/deps-ffmpeg.log 2>&1 &&
 make -j"$(sysctl -n hw.ncpu)" >> $w/deps-ffmpeg.log 2>&1 && make install > /dev/null)
echo "== done -> $prefix"
