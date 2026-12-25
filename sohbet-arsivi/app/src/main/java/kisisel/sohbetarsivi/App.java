package kisisel.sohbetarsivi;

import android.app.Activity;
import android.app.Application;
import android.os.Bundle;

/** Uygulama arka plana geçince kilidi yeniden kapatır. */
public class App extends Application implements Application.ActivityLifecycleCallbacks {
    static boolean unlocked;
    /** Dosya seçici gibi kendi açtığımız ekranlardan dönüşte tekrar kilit sormamak için. */
    static boolean keepUnlockedOnce;
    private int started;

    @Override public void onCreate() {
        super.onCreate();
        registerActivityLifecycleCallbacks(this);
    }

    @Override public void onActivityStarted(Activity a) { started++; }

    @Override public void onActivityStopped(Activity a) {
        started = Math.max(0, started - 1);
        if (started == 0 && !a.isChangingConfigurations()) {
            if (keepUnlockedOnce) keepUnlockedOnce = false;
            else unlocked = false;
        }
    }

    @Override public void onActivityCreated(Activity a, Bundle b) {}
    @Override public void onActivityResumed(Activity a) {}
    @Override public void onActivityPaused(Activity a) {}
    @Override public void onActivitySaveInstanceState(Activity a, Bundle b) {}
    @Override public void onActivityDestroyed(Activity a) {}
}
