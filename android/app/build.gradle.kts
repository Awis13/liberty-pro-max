// The APK: SDL's Java side (from the SDL source android/deps.sh fetched) plus
// GtaivActivity, and the native libraries android/build.sh copied into
// out/android/jniLibs (the game as libmain.so, the runtime, SDL3, FFmpeg is
// static, libc++_shared). Nothing here builds C++.
plugins {
    id("com.android.application")
}

val repo = rootDir.parentFile
val sdlVersion = "3.4.18"

android {
    namespace = "io.github.bmg09.libertypromax"
    compileSdk = 36
    // The installed ones (sdkmanager "build-tools;37.0.0"), not AGP's default.
    buildToolsVersion = "37.0.0"

    defaultConfig {
        applicationId = "io.github.bmg09.libertypromax"
        // 33: backtrace() in bionic (the runtime's crash reports).
        minSdk = 33
        targetSdk = 36
        versionCode = 1
        versionName = "0.1"
        ndk {
            abiFilters += "arm64-v8a"
        }
    }

    sourceSets.getByName("main") {
        // SDL's Java side as build.sh copies it (SDLThread gets a 256 MB stack).
        java.srcDir("$repo/out/android/sdl-java")
        jniLibs.setSrcDirs(listOf("$repo/out/android/jniLibs"))
    }

    packaging {
        jniLibs {
            // build.sh already strips debug info (keeping symbols for crash
            // stacks); AGP's own strip would need an SDK-managed NDK.
            keepDebugSymbols += "**/*.so"
        }
    }

    compileOptions {
        sourceCompatibility = JavaVersion.VERSION_17
        targetCompatibility = JavaVersion.VERSION_17
    }

    lint {
        abortOnError = false
    }
}
