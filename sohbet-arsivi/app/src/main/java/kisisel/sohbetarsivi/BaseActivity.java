package kisisel.sohbetarsivi;

import android.app.Activity;
import android.app.KeyguardManager;
import android.content.Context;
import android.content.Intent;
import android.content.SharedPreferences;
import android.os.Build;
import android.os.Bundle;
import android.view.View;

/** Arşivi göstermeden önce telefonun kendi ekran kilidini sorar. */
abstract class BaseActivity extends Activity {
    private static final int UNLOCK = 77;
    private boolean asking;

    @Override protected void onCreate(Bundle b) {
        super.onCreate(b);
        // Son uygulamalar ekranında mesajlar görünmesin.
        if (Build.VERSION.SDK_INT >= 33) setRecentsScreenshotEnabled(false);
    }

    SharedPreferences prefs() { return getSharedPreferences("ayar", MODE_PRIVATE); }
    boolean lockOn() { return prefs().getBoolean("kilit", true); }

    @Override protected void onResume() {
        super.onResume();
        if (isFinishing()) return; // kilit iptal edildi, uygulama kapanıyor
        KeyguardManager k = (KeyguardManager) getSystemService(Context.KEYGUARD_SERVICE);
        if (!App.unlocked && lockOn() && k.isDeviceSecure()) {
            content().setVisibility(View.INVISIBLE);
            if (asking) return;
            asking = true;
            Intent i = k.createConfirmDeviceCredentialIntent(getString(R.string.app_name), "Arşivi açmak için ekran kilidini gir");
            startActivityForResult(i, UNLOCK);
            return;
        }
        App.unlocked = true;
        content().setVisibility(View.VISIBLE);
        onUnlocked();
    }

    private View content() { return findViewById(android.R.id.content); }

    @Override protected void onActivityResult(int request, int result, Intent data) {
        super.onActivityResult(request, result, data);
        if (request != UNLOCK) return;
        asking = false;
        if (result == RESULT_OK) App.unlocked = true;
        else finishAffinity();
    }

    abstract void onUnlocked();
}
