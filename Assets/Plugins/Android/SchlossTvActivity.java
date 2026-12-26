package com.unity3d.player;

import android.view.KeyEvent;

/**
 * Custom UnityPlayerGameActivity subclass for NVIDIA Shield TV / Android TV remotes.
 * Forwards DPAD_CENTER, MENU, MEDIA_PLAY_PAUSE, and BACK reliably to GameRoot.OnAndroidTvKey
 * without allowing Android OS to hijack media keys or trigger unwanted back exits.
 */
public class SchlossTvActivity extends UnityPlayerGameActivity {
    @Override
    public boolean dispatchKeyEvent(KeyEvent event) {
        if (event != null) {
            int code = event.getKeyCode();
            String msg = null;
            if (code == KeyEvent.KEYCODE_DPAD_CENTER) {
                msg = "DPAD_CENTER";
            } else if (code == KeyEvent.KEYCODE_MENU) {
                msg = "MENU";
            } else if (code == KeyEvent.KEYCODE_MEDIA_PLAY_PAUSE) {
                msg = "MEDIA_PLAY_PAUSE";
            } else if (code == KeyEvent.KEYCODE_BACK) {
                msg = "BACK";
            }

            if (msg != null) {
                if (event.getAction() == KeyEvent.ACTION_DOWN && event.getRepeatCount() == 0 && mUnityPlayer != null) {
                    try {
                        UnityPlayer.UnitySendMessage("GameRoot", "OnAndroidTvKey", msg);
                    } catch (Throwable ignored) {
                    }
                }
                return true;
            }
        }
        return super.dispatchKeyEvent(event);
    }

    /**
     * Minimizes the app cleanly when pressing Back on the top-level Splash screen.
     */
    public void moveAppToBackground() {
        runOnUiThread(() -> moveTaskToBack(true));
    }
}
