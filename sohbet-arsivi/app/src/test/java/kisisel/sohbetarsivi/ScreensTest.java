package kisisel.sohbetarsivi;

import static org.junit.Assert.*;

import android.app.Activity;
import android.app.KeyguardManager;
import android.content.Context;
import android.content.Intent;
import android.graphics.Bitmap;
import android.graphics.Canvas;
import android.net.Uri;
import android.os.Looper;
import android.provider.Settings;
import android.view.View;

import org.junit.Before;
import org.junit.Test;
import org.junit.runner.RunWith;
import org.robolectric.Robolectric;
import org.robolectric.RobolectricTestRunner;
import org.robolectric.RuntimeEnvironment;
import org.robolectric.Shadows;
import org.robolectric.android.controller.ActivityController;
import org.robolectric.annotation.Config;
import org.robolectric.annotation.GraphicsMode;

import java.io.ByteArrayInputStream;
import java.io.File;
import java.io.FileOutputStream;
import java.nio.charset.StandardCharsets;

@RunWith(RobolectricTestRunner.class)
@GraphicsMode(GraphicsMode.Mode.NATIVE)
@Config(sdk = 34, qualifiers = "tr-w400dp-h800dp-xhdpi")
public class ScreensTest {
    private Context c;

    @Before public void fill() {
        c = RuntimeEnvironment.getApplication();
        App.unlocked = false;
        App.keepUnlockedOnce = false;
        Db db = Db.get(c);
        db.getWritableDatabase().execSQL("DELETE FROM chats");
        long now = System.currentTimeMillis(), h = 3_600_000;
        say("Ayşe Yılmaz", false, "Ayşe Yılmaz", "Akşam geliyor musun?", now - 26 * h);
        say("Ayşe Yılmaz", false, "", "Evet, sekiz gibi oradayım", now - 26 * h + 60_000);
        say("Ayşe Yılmaz", false, "Ayşe Yılmaz", "Anahtarı komşuya bıraktım, haberin olsun. Zili çalarsan açar.", now - 120_000);
        say("Ayşe Yılmaz", false, "Ayşe Yılmaz", "Bu mesaj silindi", now - 120_000);
        long id = db.startCall("Ayşe Yılmaz", "Gelen sesli arama", now - 25 * h, false);
        db.updateCall(id, "Gelen sesli arama · 3 dk 12 sn");
        db.missedCall("Mehmet Usta", false, now - 3 * h);
        say("Aile", true, "Dayım", "Pazar günü bizde toplanıyoruz", now - 5 * h);
        say("Aile", true, "Teyzem", "Börek benden", now - 4 * h);
        say("Kargo", false, "Kargo", "Paketiniz dağıtıma çıktı", now - 24 * 40 * h);
    }

    private void say(String chat, boolean group, String who, String text, long at) {
        NotificationParser.Result r = new NotificationParser.Result();
        r.chat = chat; r.group = group;
        NotificationParser.Msg m = new NotificationParser.Msg();
        m.sender = who; m.outgoing = who.isEmpty(); m.body = text; m.time = at;
        r.messages.add(m);
        Db.get(c).saveMessages(r);
    }

    private void grant() {
        Settings.Secure.putString(c.getContentResolver(), "enabled_notification_listeners",
                "kisisel.sohbetarsivi/kisisel.sohbetarsivi.ArchiveService");
    }

    private static void shot(Activity a, String name) throws Exception {
        Shadows.shadowOf(Looper.getMainLooper()).idle();
        View v = a.getWindow().getDecorView();
        Bitmap b = Bitmap.createBitmap(v.getWidth(), v.getHeight(), Bitmap.Config.ARGB_8888);
        v.draw(new Canvas(b));
        File f = new File("build/ekran/" + (BuildConfig.OTOMATIK ? "tam-" : "notlar-") + name + ".png");
        f.getParentFile().mkdirs();
        try (FileOutputStream o = new FileOutputStream(f)) { b.compress(Bitmap.CompressFormat.PNG, 100, o); }
    }

    private Activity main() { return Robolectric.buildActivity(MainActivity.class).setup().visible().get(); }

    @Test public void firstRun() throws Exception {
        Db.get(c).getWritableDatabase().execSQL("DELETE FROM chats");
        shot(main(), "1-ilk-acilis");
    }

    @Test public void chatList() throws Exception { grant(); shot(main(), "2-sohbetler"); }

    @Test @Config(qualifiers = "+night") public void chatListDark() throws Exception { grant(); shot(main(), "3-koyu"); }

    @Test public void chat() throws Exception {
        long id = -1;
        for (Db.Item i : Db.get(c).chats()) if (i.chat.startsWith("Ayşe")) id = i.chatId;
        Intent i = new Intent(c, ChatActivity.class).putExtra("chat", id).putExtra("name", "Ayşe Yılmaz");
        shot(Robolectric.buildActivity(ChatActivity.class, i).setup().visible().get(), "4-sohbet");
    }

    @Test public void lockedPhoneHidesArchiveUntilUnlocked() {
        Shadows.shadowOf((KeyguardManager) c.getSystemService(Context.KEYGUARD_SERVICE)).setIsDeviceSecure(true);
        ActivityController<MainActivity> k = Robolectric.buildActivity(MainActivity.class).setup();
        View content = k.get().findViewById(android.R.id.content);
        assertEquals(View.INVISIBLE, content.getVisibility());
        Intent asked = Shadows.shadowOf(k.get()).getNextStartedActivityForResult().intent;
        k.pause().stop().restart(); // restart, start adımını da içerir
        Shadows.shadowOf(k.get()).receiveResult(asked, Activity.RESULT_OK, null);
        k.resume();
        assertEquals(View.VISIBLE, content.getVisibility());
        k.pause().stop();
        assertFalse(App.unlocked);
    }

    @Test public void cancellingTheLockClosesTheApp() {
        Shadows.shadowOf((KeyguardManager) c.getSystemService(Context.KEYGUARD_SERVICE)).setIsDeviceSecure(true);
        ActivityController<MainActivity> k = Robolectric.buildActivity(MainActivity.class).setup();
        Intent asked = Shadows.shadowOf(k.get()).getNextStartedActivityForResult().intent;
        k.pause().stop().restart();
        Shadows.shadowOf(k.get()).receiveResult(asked, Activity.RESULT_CANCELED, null);
        k.resume();
        assertTrue(k.get().isFinishing());
        assertNull(Shadows.shadowOf(k.get()).getNextStartedActivityForResult());
        assertEquals(View.INVISIBLE, k.get().findViewById(android.R.id.content).getVisibility());
    }

    @Test public void sharedExportIsImported() throws Exception {
        Uri u = Uri.parse("content://wa/Zeynep%20ile%20WhatsApp%20Sohbeti.txt");
        Shadows.shadowOf(c.getContentResolver()).registerInputStream(u, new ByteArrayInputStream(
                "12.10.2025 14:05 - Zeynep: Selam\n12.10.2025 14:06 - Ben: Hey\n".getBytes(StandardCharsets.UTF_8)));
        Intent i = new Intent(Intent.ACTION_SEND).putExtra(Intent.EXTRA_STREAM, u);
        Robolectric.buildActivity(ImportActivity.class, i).setup();
        Db.Item last = null;
        for (int n = 0; n < 100 && last == null; n++) {
            Thread.sleep(30);
            Shadows.shadowOf(Looper.getMainLooper()).idle();
            for (Db.Item x : Db.get(c).chats()) if (x.chat.equals("Zeynep")) last = x;
        }
        assertNotNull(last);
        assertEquals("Hey", last.body);
        assertTrue(last.outgoing);
    }
}
