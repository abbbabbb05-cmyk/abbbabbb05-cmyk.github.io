package kisisel.sohbetarsivi;

import android.content.ComponentName;
import android.os.Handler;
import android.os.HandlerThread;
import android.service.notification.NotificationListenerService;
import android.service.notification.StatusBarNotification;

import java.util.HashMap;
import java.util.Map;

/** WhatsApp bildirimleri geldiği anda arşive yazar. */
public class ArchiveService extends NotificationListenerService {
    private static final class Call { long id, answeredAt; boolean video; String label; }

    private final Map<String, Call> calls = new HashMap<>();
    private HandlerThread thread;
    private Handler worker;

    static boolean isWhatsApp(String pkg) { return "com.whatsapp".equals(pkg) || "com.whatsapp.w4b".equals(pkg); }

    @Override public void onCreate() {
        super.onCreate();
        thread = new HandlerThread("arsiv");
        thread.start();
        worker = new Handler(thread.getLooper());
    }

    @Override public void onDestroy() {
        thread.quitSafely();
        super.onDestroy();
    }

    @Override public void onListenerConnected() {
        StatusBarNotification[] all = getActiveNotifications();
        if (all != null) for (StatusBarNotification s : all) onNotificationPosted(s);
    }

    @Override public void onListenerDisconnected() {
        requestRebind(new ComponentName(this, ArchiveService.class));
    }

    @Override public void onNotificationPosted(StatusBarNotification s) {
        if (s != null && isWhatsApp(s.getPackageName())) worker.post(() -> posted(s));
    }

    @Override public void onNotificationRemoved(StatusBarNotification s) {
        if (s == null || !isWhatsApp(s.getPackageName())) return;
        long now = System.currentTimeMillis();
        worker.post(() -> ended(s.getKey(), now));
    }

    void posted(StatusBarNotification s) {
        NotificationParser.Result r = NotificationParser.parse(s.getNotification(), s.getPostTime());
        if (r == null) return;
        Db db = Db.get(this);
        if (r.call == null) { db.saveMessages(r); return; }
        if (r.call == NotificationParser.CallState.MISSED) {
            long when = s.getNotification().when;
            db.missedCall(r.chat, r.video, when > 0 ? when : s.getPostTime());
            return;
        }
        Call c = calls.get(s.getKey());
        if (c == null) {
            c = new Call();
            c.video = r.video;
            c.label = Db.callLabel(r.call == NotificationParser.CallState.INCOMING ? "Gelen"
                    : r.call == NotificationParser.CallState.OUTGOING ? "Giden" : "", r.video);
            c.id = db.startCall(r.chat, c.label, s.getPostTime(), r.call == NotificationParser.CallState.OUTGOING);
            calls.put(s.getKey(), c);
        }
        if (r.call == NotificationParser.CallState.ONGOING && c.answeredAt == 0) {
            c.answeredAt = s.getPostTime();
            db.updateCall(c.id, c.label + " · görüşüldü");
        }
    }

    void ended(String key, long now) {
        Call c = calls.remove(key);
        if (c != null && c.answeredAt > 0)
            Db.get(this).updateCall(c.id, c.label + " · " + duration(now - c.answeredAt));
    }

    static String duration(long ms) {
        long s = Math.max(0, ms / 1000);
        if (s >= 3600) return s / 3600 + " sa " + s % 3600 / 60 + " dk";
        return s >= 60 ? s / 60 + " dk " + s % 60 + " sn" : s + " sn";
    }
}
