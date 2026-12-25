package kisisel.sohbetarsivi;

import static org.junit.Assert.*;

import android.app.Notification;
import android.app.Person;
import android.content.Context;
import android.os.Process;
import android.service.notification.StatusBarNotification;

import org.junit.After;
import org.junit.Before;
import org.junit.Test;
import org.junit.runner.RunWith;
import org.robolectric.Robolectric;
import org.robolectric.RobolectricTestRunner;
import org.robolectric.RuntimeEnvironment;
import org.robolectric.annotation.Config;

import java.io.BufferedReader;
import java.io.StringReader;
import java.util.List;

/** Gerçek Android bildirim nesneleriyle, WhatsApp'ın gönderdiği biçimde. */
@RunWith(RobolectricTestRunner.class)
@Config(sdk = {28, 34})
public class ArchiveTest {
    private Context c;
    private Db db;
    private ArchiveService service;
    private static final long T = 1_760_000_000_000L;

    @Before public void setUp() {
        c = RuntimeEnvironment.getApplication();
        db = Db.get(c);
        db.getWritableDatabase().execSQL("DELETE FROM chats");
        service = Robolectric.setupService(ArchiveService.class);
    }

    @After public void tearDown() { service.onDestroy(); }

    private static Person p(String n) { return new Person.Builder().setName(n).build(); }

    private Notification chat(String group, Object... timeSenderText) {
        Notification.MessagingStyle s = new Notification.MessagingStyle(p("Siz"));
        if (group != null) s.setConversationTitle(group).setGroupConversation(true);
        for (int i = 0; i < timeSenderText.length; i += 3) {
            String who = (String) timeSenderText[i + 1];
            s.addMessage((String) timeSenderText[i + 2], (Long) timeSenderText[i], who == null ? null : p(who));
        }
        return new Notification.Builder(c, "x").setSmallIcon(1).setStyle(s).setCategory(Notification.CATEGORY_MESSAGE).build();
    }

    private Notification simple(String title, String text, String category, long when) {
        return new Notification.Builder(c, "x").setSmallIcon(1).setContentTitle(title).setContentText(text)
                .setCategory(category).setWhen(when).build();
    }

    private StatusBarNotification sbn(Notification n, int id, long post) {
        return new StatusBarNotification("com.whatsapp", "com.whatsapp", id, null, 1, 1, 0, n, Process.myUserHandle(), post);
    }

    private void post(Notification n, int id, long at) { service.posted(sbn(n, id, at)); }

    private List<Db.Item> only() {
        List<Db.Item> l = db.chats();
        assertEquals(1, l.size());
        return db.messages(l.get(0).chatId);
    }

    @Test public void repeatedNotificationIsStoredOnce() {
        post(chat(null, T, "Ayşe", "Selam"), 1, T);
        post(chat(null, T, "Ayşe", "Selam", T + 5000, "Ayşe", "Neredesin?"), 1, T + 5000);
        List<Db.Item> m = only();
        assertEquals(2, m.size());
        assertEquals("Ayşe", m.get(0).chat);
        assertEquals("Neredesin?", m.get(1).body);
        assertFalse(m.get(1).outgoing);
    }

    @Test public void deletedMessageKeepsOriginalText() {
        post(chat(null, T, "Ayşe", "Gizli", T, "Ayşe", "Aynı saniyede"), 1, T);
        post(chat(null, T, "Ayşe", "🚫 Bu mesaj silindi", T, "Ayşe", "Aynı saniyede"), 1, T + 9000);
        List<Db.Item> m = only();
        assertEquals(2, m.size());
        for (Db.Item i : m) assertEquals(i.body, i.body.equals("Gizli"), i.deleted);
        assertEquals(1, db.deleted().size());
    }

    @Test public void deletedBeforeSeenIsNoted() {
        post(chat(null, T, "Ayşe", "This message was deleted"), 1, T);
        post(chat(null, T, "Ayşe", "This message was deleted"), 1, T);
        assertEquals(1, only().size());
        assertTrue(only().get(0).deleted);
    }

    @Test public void groupNameSuffixIsRemovedAndSendersKept() {
        post(chat("Aile", T, "Ali", "a"), 1, T);
        post(chat("Aile (2 mesaj)", T, "Ali", "a", T + 1000, "Veli", "b"), 1, T);
        List<Db.Item> m = only();
        assertEquals("Aile", m.get(0).chat);
        assertTrue(m.get(0).group);
        assertEquals("Veli", m.get(1).sender);
    }

    @Test public void ownInlineReplyIsOutgoing() {
        post(chat(null, T, "Ayşe", "Selam", T + 1000, null, "Selam sana da"), 1, T);
        assertTrue(only().get(1).outgoing);
    }

    @Test public void systemNoticesAndSummariesAreIgnored() {
        post(simple("WhatsApp", "3 sohbetten 7 mesaj", null, T), 1, T);
        post(simple("WhatsApp", "Yeni mesajlar kontrol ediliyor", null, T), 1, T);
        post(simple("Yedekleniyor", "%40", Notification.CATEGORY_PROGRESS, T), 1, T);
        Notification g = chat(null, T, "Ayşe", "özet");
        g.flags |= Notification.FLAG_GROUP_SUMMARY;
        post(g, 1, T);
        assertTrue(db.chats().isEmpty());
    }

    @Test public void otherAppsAreIgnored() {
        assertFalse(ArchiveService.isWhatsApp("com.instagram.android"));
        assertTrue(ArchiveService.isWhatsApp("com.whatsapp.w4b"));
    }

    @Test public void answeredCallGetsDuration() {
        post(simple("Mehmet", "Gelen görüntülü arama", Notification.CATEGORY_CALL, T), 9, T);
        post(simple("Mehmet", "Devam eden görüntülü arama", Notification.CATEGORY_CALL, T), 9, T + 10_000);
        service.ended(sbn(simple("Mehmet", "", null, T), 9, T).getKey(), T + 85_000);
        assertEquals("Gelen görüntülü arama · 1 dk 15 sn", only().get(0).body);
    }

    @Test public void outgoingCallIsStored() {
        post(simple("Mehmet", "Aranıyor…", Notification.CATEGORY_CALL, T), 9, T);
        assertEquals("Giden sesli arama", only().get(0).body);
        assertTrue(only().get(0).outgoing);
    }

    @Test public void missedCallReplacesRingingAndIsNotRepeated() {
        post(simple("Mehmet", "Gelen sesli arama", Notification.CATEGORY_CALL, T), 9, T);
        service.ended(sbn(simple("Mehmet", "", null, T), 9, T).getKey(), T + 40_000);
        Notification missed = simple("Mehmet", "Cevapsız sesli arama", null, T + 40_000);
        post(missed, 10, T + 40_000);
        post(missed, 10, T + 50_000);
        assertEquals(1, only().size());
        assertEquals("Cevapsız sesli arama", only().get(0).body);
        post(simple("Cevapsız sesli arama", "Mehmet", null, T + 900_000), 10, T + 900_000);
        assertEquals(2, only().size());
    }

    @Test public void oldIncomingCallIsNotTurnedIntoMissed() {
        post(simple("Mehmet", "Gelen sesli arama", Notification.CATEGORY_CALL, T), 9, T);
        post(simple("Mehmet", "Cevapsız sesli arama", null, T + 600_000), 10, T + 600_000);
        assertEquals(2, only().size());
        assertEquals("Gelen sesli arama", only().get(0).body);
    }

    @Test public void messageMentioningACallStaysAMessage() {
        post(chat(null, T, "Ayşe", "cevapsız arama bırakmışsın"), 1, T);
        assertEquals(Db.MESSAGE, only().get(0).kind);
    }

    private static List<ExportParser.Line> export(String s) throws Exception {
        return ExportParser.parse(new BufferedReader(new StringReader(s)));
    }

    @Test public void turkishExportHasBothSidesAndImportsOnce() throws Exception {
        String s = "12.10.2025 14:05 - Mesajlar uçtan uca şifrelidir.\n"
                + "12.10.2025 14:05 - Numan: Selam\nikinci satır: devam\n"
                + "12.10.2025 14:05 - Ayşe: ok\n12.10.2025 14:05 - Ayşe: ok\n";
        List<ExportParser.Line> l = export(s);
        assertEquals(3, l.size());
        assertEquals("Selam\nikinci satır: devam", l.get(0).body);
        assertEquals(3, db.importChat("Ayşe", false, "Numan", l));
        assertEquals(0, db.importChat("Ayşe", false, "Numan", l));
        List<Db.Item> m = only();
        assertEquals(3, m.size());
        assertTrue(m.get(0).outgoing);
        assertFalse(m.get(1).outgoing);
    }

    @Test public void newExportAfterDeletingTheChatKeepsTheOldMessages() throws Exception {
        db.importChat("Ali", false, "Ben", export("12.10.2025 14:05 - Ali: eski 1\n12.10.2025 14:06 - Ben: eski 2\n"));
        // Sohbet WhatsApp'tan silindi; yeni dosyada yalnızca yeni mesajlar var.
        String fresh = "20.10.2025 09:00 - Ben: yeni 1\n20.10.2025 09:01 - Ali: yeni 2\n";
        assertEquals(2, db.importChat("Ali", false, "Ben", export(fresh)));
        assertEquals(0, db.importChat("Ali", false, "Ben", export(fresh)));
        StringBuilder all = new StringBuilder();
        for (Db.Item i : only()) all.append(i.body).append('|');
        assertEquals("eski 1|eski 2|yeni 1|yeni 2|", all.toString());
    }

    @Test public void exportDoesNotDuplicateNotifications() throws Exception {
        List<ExportParser.Line> l = export("12.10.2025 14:05 - Ayşe: Selam\n12.10.2025 14:06 - Ben: Hey\n");
        post(chat(null, l.get(0).minute + 33_000, "Ayşe", "Selam"), 1, T);
        assertEquals(1, db.importChat("Ayşe", false, "Ben", l));
        assertEquals(2, only().size());
    }

    @Test public void otherDateFormats() throws Exception {
        long want = export("12.10.2025 14:05 - A: x").get(0).minute;
        assertEquals(want, export("[12.10.2025 14:05:33] A: x").get(0).minute);
        assertEquals(want, export("10/12/25, 2:05\u202fPM - A: x").get(0).minute);
        assertEquals(want, export("12/10/2025, 14:05 - A: x").get(0).minute);
        assertEquals("Ayşe K.", ExportParser.chatFromFileName("Ayşe K. ile WhatsApp Sohbeti.txt"));
        assertEquals("Ayşe", ExportParser.chatFromFileName("WhatsApp Chat with Ayşe.zip"));
        assertNull(ExportParser.chatFromFileName("_chat.txt"));
    }

    @Test public void searchTreatsWildcardsLiterally() {
        post(chat(null, T, "Ayşe", "yüzde 50% indirim", T + 1, "Ayşe", "başka"), 1, T);
        assertEquals(1, db.search("50%").size());
        assertEquals(0, db.search("_%_x").size());
    }
}
