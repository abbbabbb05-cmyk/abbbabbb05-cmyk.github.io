package kisisel.sohbetarsivi;

import android.app.Notification;
import android.app.Person;
import android.os.Build;
import android.os.Bundle;
import android.os.Parcelable;

import java.util.ArrayList;
import java.util.List;
import java.util.regex.Pattern;

/** WhatsApp bildirimini mesajlara ya da bir arama durumuna çevirir. Veritabanına dokunmaz. */
final class NotificationParser {
    static final class Msg {
        String sender; String body; long time; boolean outgoing;
    }
    enum CallState { INCOMING, OUTGOING, ONGOING, MISSED }

    static final class Result {
        String chat; boolean group;
        final List<Msg> messages = new ArrayList<>();
        CallState call; boolean video;
    }

    private static final int F = Pattern.CASE_INSENSITIVE | Pattern.UNICODE_CASE;
    private static final Pattern DELETED = Pattern.compile(
            "^\\W*(bu mesaj silindi|bu mesajı sildiniz|this message was deleted|you deleted this message)\\W*$", F);
    private static final Pattern COUNT_SUFFIX = Pattern.compile(
            "\\s*\\(\\d+\\s+(yeni\\s+)?(mesaj|new messages?|messages?)\\)\\s*$", F);
    private static final Pattern MISSED = Pattern.compile("cevapsız.*(arama|çağrı)|missed.*call", F);
    private static final Pattern INCOMING = Pattern.compile("gelen.*(arama|çağrı)|incoming.*call", F);
    private static final Pattern OUTGOING = Pattern.compile("aranıyor|çalıyor|giden.*arama|calling|ringing|outgoing.*call", F);
    private static final Pattern ONGOING = Pattern.compile("devam eden.*(arama|çağrı)|(sesli|görüntülü) arama|ongoing.*call|(voice|video) call", F);
    private static final Pattern VIDEO = Pattern.compile("görüntülü|video", F);

    private NotificationParser() {}

    static boolean isDeletedText(String s) { return s != null && DELETED.matcher(s).matches(); }

    /** Görünmez yön işaretlerini temizler; aynı kişi iki ayrı sohbet gibi görünmesin. */
    static String clean(CharSequence s) {
        return s == null ? "" : s.toString().replaceAll("[\\u200e\\u200f\\u202a-\\u202e\\u2066-\\u2069\\ufeff]", "").trim();
    }

    /** Kaydedilecek bir şey yoksa null döner. */
    static Result parse(Notification n, long postTime) {
        Bundle x = n.extras;
        if (x == null || (n.flags & Notification.FLAG_GROUP_SUMMARY) != 0) return null;

        String title = clean(x.getCharSequence(Notification.EXTRA_TITLE));
        String text = clean(x.getCharSequence(Notification.EXTRA_TEXT));
        Parcelable[] raw = x.getParcelableArray(Notification.EXTRA_MESSAGES);
        Result r = new Result();

        if (raw != null && raw.length > 0) {
            String conv = clean(x.getCharSequence(Notification.EXTRA_CONVERSATION_TITLE));
            r.group = x.getBoolean(Notification.EXTRA_IS_GROUP_CONVERSATION, !conv.isEmpty());
            r.chat = chatName(conv.isEmpty() ? title : conv);
            if (r.chat.isEmpty() || isAppName(r.chat)) return null;
            String me = ownName(x);
            for (Parcelable p : raw) {
                if (!(p instanceof Bundle)) continue;
                Msg m = message((Bundle) p, me, r, postTime);
                if (m != null) r.messages.add(m);
            }
            return r.messages.isEmpty() ? null : r;
        }

        CallState byText = callState(text), byTitle = callState(title);
        boolean callCategory = Notification.CATEGORY_CALL.equals(n.category)
                || "missed_call".equals(n.category);
        // "Cevapsız arama" bildiriminde kategori olmayabiliyor; diğer durumlarda kategori şart.
        CallState state = byText != null ? byText : byTitle;
        if (state != null && (callCategory || state == CallState.MISSED)) {
            r.chat = chatName(byText != null ? title : text);
            if (r.chat.isEmpty() || isAppName(r.chat)) return null;
            r.call = state;
            r.video = VIDEO.matcher(byText != null ? text : title).find();
            return r;
        }

        boolean plainMessage = (n.flags & Notification.FLAG_ONGOING_EVENT) == 0
                && (n.category == null || Notification.CATEGORY_MESSAGE.equals(n.category));
        if (!plainMessage || title.isEmpty() || text.isEmpty() || isAppName(title)) return null;
        r.chat = chatName(title);
        Msg m = new Msg();
        m.sender = r.chat;
        m.body = text;
        m.time = n.when > 0 ? n.when : postTime;
        r.messages.add(m);
        return r;
    }

    private static Msg message(Bundle b, String me, Result r, long postTime) {
        String body = clean(b.getCharSequence("text"));
        if (body.isEmpty()) return null;
        Msg m = new Msg();
        m.body = body;
        m.time = b.getLong("time", 0);
        if (m.time <= 0) m.time = postTime;
        String sender = clean(b.getCharSequence("sender"));
        if (sender.isEmpty() && Build.VERSION.SDK_INT >= 28) {
            Person p = b.getParcelable("sender_person");
            if (p != null) sender = clean(p.getName());
        }
        // Bildirimden yanıt yazıldığında gönderen boş ya da kullanıcının kendi adıdır.
        m.outgoing = sender.isEmpty() || (!me.isEmpty() && sender.equals(me) && !sender.equals(r.chat));
        m.sender = m.outgoing ? "" : sender;
        return m;
    }

    private static String ownName(Bundle x) {
        if (Build.VERSION.SDK_INT >= 28) {
            Person p = x.getParcelable(Notification.EXTRA_MESSAGING_PERSON);
            if (p != null) return clean(p.getName());
        }
        return clean(x.getCharSequence(Notification.EXTRA_SELF_DISPLAY_NAME));
    }

    private static CallState callState(String s) {
        if (MISSED.matcher(s).find()) return CallState.MISSED;
        if (INCOMING.matcher(s).find()) return CallState.INCOMING;
        if (OUTGOING.matcher(s).find()) return CallState.OUTGOING;
        if (ONGOING.matcher(s).find()) return CallState.ONGOING;
        return null;
    }

    static String chatName(String s) { return COUNT_SUFFIX.matcher(clean(s)).replaceFirst("").trim(); }

    private static boolean isAppName(String s) {
        return s.equalsIgnoreCase("WhatsApp") || s.equalsIgnoreCase("WhatsApp Business") || s.equalsIgnoreCase("WA Business");
    }
}
