package io.github.bmg09.libertypromax;

import android.os.Bundle;
import android.system.ErrnoException;
import android.system.Os;
import android.util.Log;

import java.io.File;

import org.libsdl.app.SDLActivity;

/**
 * SDL's activity, starting the game in libmain.so (src/main.cpp, Android block).
 *
 * <p>GTAIV_DATA_DIR is the app's external files folder,
 * /sdcard/Android/data/io.github.bmg09.libertypromax/files, which adb can write:
 * the game's files go in its game/ folder, the game's own writes and the log
 * (log.txt) next to it. Set before SDL loads the native libraries.
 */
public class GtaivActivity extends SDLActivity {
    private static final String TAG = "LibertyProMax";

    @Override
    protected void onCreate(Bundle savedInstanceState) {
        File data = getExternalFilesDir(null);
        if (data != null) {
            new File(data, "game").mkdirs();
            try {
                Os.setenv("GTAIV_DATA_DIR", data.getAbsolutePath(), true);
            } catch (ErrnoException e) {
                Log.e(TAG, "setenv GTAIV_DATA_DIR", e);
            }
            Log.i(TAG, "game folder: " + new File(data, "game").getAbsolutePath()
                    + ", log: " + new File(data, "log.txt").getAbsolutePath());
        } else {
            Log.e(TAG, "no external files folder");
        }
        super.onCreate(savedInstanceState);
    }

    @Override
    protected String[] getLibraries() {
        // libmain.so pulls in the runtime's libraries and libc++_shared itself.
        return new String[] {"SDL3", "main"};
    }
}
