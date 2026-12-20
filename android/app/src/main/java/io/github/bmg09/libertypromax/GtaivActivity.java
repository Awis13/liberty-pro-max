package io.github.bmg09.libertypromax;

import android.content.Context;
import android.graphics.Rect;
import android.os.Bundle;
import android.system.ErrnoException;
import android.system.Os;
import android.util.Log;

import java.io.File;
import java.nio.charset.StandardCharsets;
import java.nio.file.Files;
import java.util.regex.Matcher;
import java.util.regex.Pattern;

import org.libsdl.app.SDLActivity;
import org.libsdl.app.SDLSurface;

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

    /**
     * A surface of the game's resolution, with the display's shape, which the
     * display hardware scales to the screen: without it every frame was drawn
     * at the panel's full resolution by the GPU first. The game's size comes
     * from game/commandline.txt (-width, -height). Only with GTAIV_SURFACE=fixed
     * in env.txt.
     */
    @Override
    protected SDLSurface createSDLSurface(Context context) {
        SDLSurface surface = super.createSDLSurface(context);
        File data = getExternalFilesDir(null);
        // Opt-in: on the OnePlus Pad 2 (Adreno, Android 17) the Vulkan swapchain's
        // buffer was shown unscaled in the top-left corner, not stretched.
        if (data == null || !read(new File(data, "env.txt")).contains("GTAIV_SURFACE=fixed")) return surface;
        String args = read(new File(data, "game/commandline.txt"));
        int w = option(args, "width"), h = option(args, "height");
        if (w <= 0 || h <= 0) return surface;
        Rect b = getWindowManager().getCurrentWindowMetrics().getBounds();
        int dw = Math.max(b.width(), b.height()), dh = Math.min(b.width(), b.height());
        // The smallest surface of the display's shape that holds the game's frame.
        double scale = Math.max((double) w / dw, (double) h / dh);
        int sw = (int) Math.round(dw * scale), sh = (int) Math.round(dh * scale);
        surface.getHolder().setFixedSize(sw, sh);
        Log.i(TAG, "surface " + sw + "x" + sh + " for a " + w + "x" + h + " frame on " + dw + "x" + dh);
        return surface;
    }

    private static String read(File f) {
        try {
            return new String(Files.readAllBytes(f.toPath()), StandardCharsets.UTF_8);
        } catch (Exception e) {
            return "";
        }
    }

    private static int option(String args, String name) {
        Matcher m = Pattern.compile("-" + name + "\\s+(\\d+)").matcher(args);
        return m.find() ? Integer.parseInt(m.group(1)) : 0;
    }

    @Override
    protected String[] getLibraries() {
        // libmain.so pulls in the runtime's libraries and libc++_shared itself.
        return new String[] {"SDL3", "main"};
    }
}
