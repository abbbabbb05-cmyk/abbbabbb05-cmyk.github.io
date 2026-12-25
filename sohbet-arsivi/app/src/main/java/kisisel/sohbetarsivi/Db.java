package kisisel.sohbetarsivi;

import android.content.ContentValues;
import android.content.Context;
import android.database.Cursor;
import android.database.sqlite.SQLiteDatabase;
import android.database.sqlite.SQLiteOpenHelper;

import java.util.ArrayList;
import java.util.HashMap;
import java.util.HashSet;
import java.util.List;
import java.util.Map;
import java.util.Set;

/** Telefondaki tek kayıt yeri. */
final class Db extends SQLiteOpenHelper {
    static final int MESSAGE = 0, CALL = 1;
    static final String UNKNOWN_DELETED = "İçeriği yakalanamadan silinmiş bir mesaj";
    private static final long MISSED_WINDOW = 90_000;

    static final class Item {
        long id, chatId, time; int kind;
        String chat, sender, body; boolean outgoing, deleted, group;
    }

    private static Db instance;
    private static final List<Runnable> listeners = new ArrayList<>();

    static synchronized Db get(Context c) {
        if (instance == null) instance = new Db(c.getApplicationContext(), "arsiv.db");
        return instance;
    }

    Db(Context c, String name) { super(c, name, null, 1); }

    static synchronized void listen(Runnable r) { listeners.add(r); }
    static synchronized void unlisten(Runnable r) { listeners.remove(r); }
    private static synchronized void changed() { for (Runnable r : new ArrayList<>(listeners)) r.run(); }

    @Override public void onConfigure(SQLiteDatabase d) { d.setForeignKeyConstraintsEnabled(true); }

    @Override public void onCreate(SQLiteDatabase d) {
        d.execSQL("CREATE TABLE chats(id INTEGER PRIMARY KEY, name TEXT NOT NULL UNIQUE, is_group INTEGER NOT NULL DEFAULT 0)");
        d.execSQL("CREATE TABLE messages(id INTEGER PRIMARY KEY, chat_id INTEGER NOT NULL REFERENCES chats(id) ON DELETE CASCADE,"
                + " kind INTEGER NOT NULL, sender TEXT NOT NULL, body TEXT NOT NULL, time INTEGER NOT NULL,"
                + " outgoing INTEGER NOT NULL DEFAULT 0, deleted INTEGER NOT NULL DEFAULT 0,"
                + " UNIQUE(chat_id, time, kind, sender, body))");
        d.execSQL("CREATE INDEX messages_time ON messages(time)");
    }

    @Override public void onUpgrade(SQLiteDatabase d, int from, int to) {}

    // ---- yazma ----

    private long chatId(SQLiteDatabase d, String name, boolean group) {
        ContentValues v = new ContentValues();
        v.put("name", name);
        d.insertWithOnConflict("chats", null, v, SQLiteDatabase.CONFLICT_IGNORE);
        if (group) d.execSQL("UPDATE chats SET is_group=1 WHERE name=? AND is_group=0", new Object[]{name});
        return number(d, "SELECT id FROM chats WHERE name=?", name);
    }

    private static long number(SQLiteDatabase d, String sql, Object... args) {
        try (Cursor c = d.rawQuery(sql, strings(args))) { return c.moveToFirst() ? c.getLong(0) : -1; }
    }

    private static String[] strings(Object... a) {
        String[] s = new String[a.length];
        for (int i = 0; i < a.length; i++) s[i] = String.valueOf(a[i]);
        return s;
    }

    private static long insert(SQLiteDatabase d, long chat, int kind, String sender, String body, long time, boolean out, boolean deleted) {
        ContentValues v = new ContentValues();
        v.put("chat_id", chat); v.put("kind", kind); v.put("sender", sender); v.put("body", body);
        v.put("time", time); v.put("outgoing", out ? 1 : 0); v.put("deleted", deleted ? 1 : 0);
        return d.insertWithOnConflict("messages", null, v, SQLiteDatabase.CONFLICT_IGNORE);
    }

    void saveMessages(NotificationParser.Result r) {
        SQLiteDatabase d = getWritableDatabase();
        d.beginTransaction();
        try {
            long chat = chatId(d, r.chat, r.group);
            for (NotificationParser.Msg m : r.messages) {
                if (NotificationParser.isDeletedText(m.body)) markDeleted(d, chat, m, r.messages);
                else insert(d, chat, MESSAGE, m.sender, m.body, m.time, m.outgoing, false);
            }
            d.setTransactionSuccessful();
        } finally { d.endTransaction(); }
        changed();
    }

    /**
     * Silinen mesaj bildirimde aynı saatle "Bu mesaj silindi" olarak kalır. O saatteki kayıttan,
     * bildirimde hâlâ duranlar dışındakini silinmiş işaretler; metnine dokunmaz.
     */
    private void markDeleted(SQLiteDatabase d, long chat, NotificationParser.Msg gone, List<NotificationParser.Msg> visible) {
        Set<String> still = new HashSet<>();
        for (NotificationParser.Msg m : visible)
            if (m.time == gone.time && m.sender.equals(gone.sender)) still.add(m.body);
        boolean known = false;
        try (Cursor c = d.rawQuery("SELECT id, body FROM messages WHERE chat_id=? AND kind=0 AND time=? AND sender=?",
                strings(chat, gone.time, gone.sender))) {
            while (c.moveToNext()) {
                if (still.contains(c.getString(1))) continue;
                known = true;
                d.execSQL("UPDATE messages SET deleted=1 WHERE id=?", new Object[]{c.getLong(0)});
            }
        }
        if (!known) insert(d, chat, MESSAGE, gone.sender, UNKNOWN_DELETED, gone.time, gone.outgoing, true);
    }

    long startCall(String name, String body, long time, boolean outgoing) {
        SQLiteDatabase d = getWritableDatabase();
        long chat = chatId(d, name, false);
        long id = insert(d, chat, CALL, "", body, time, outgoing, false);
        // Servis arama sürerken yeniden başladıysa aynı kayıtla devam eder.
        if (id < 0) id = number(d, "SELECT id FROM messages WHERE chat_id=? AND kind=1 AND time=?", chat, time);
        changed();
        return id;
    }

    void updateCall(long id, String body) {
        ContentValues v = new ContentValues();
        v.put("body", body);
        getWritableDatabase().update("messages", v, "id=?", strings(id));
        changed();
    }

    /** Az önce çalan aramanın kaydını cevapsıza çevirir; yoksa yeni kayıt açar. */
    void missedCall(String name, boolean video, long time) {
        SQLiteDatabase d = getWritableDatabase();
        long chat = chatId(d, name, false);
        String missed = callLabel("Cevapsız", video);
        long ringing = number(d, "SELECT id FROM messages WHERE chat_id=? AND kind=1 AND body IN (?,?) AND time BETWEEN ? AND ? ORDER BY time DESC",
                chat, callLabel("Gelen", false), callLabel("Gelen", true), time - MISSED_WINDOW, time + MISSED_WINDOW);
        if (ringing >= 0 && number(d, "SELECT id FROM messages WHERE chat_id=? AND kind=1 AND time=? AND body=?", chat, time, missed) < 0) {
            ContentValues v = new ContentValues();
            v.put("body", missed); v.put("time", time);
            d.update("messages", v, "id=?", strings(ringing));
        } else insert(d, chat, CALL, "", missed, time, false, false);
        changed();
    }

    static String callLabel(String kind, boolean video) {
        String s = (kind + (video ? " görüntülü arama" : " sesli arama")).trim();
        return Character.toUpperCase(s.charAt(0)) + s.substring(1);
    }

    /** Aynı dosya tekrar aktarılırsa ya da mesaj bildirimden zaten kayıtlıysa ikinci kez eklemez. */
    int importChat(String name, boolean group, String me, List<ExportParser.Line> lines) {
        SQLiteDatabase d = getWritableDatabase();
        int added = 0;
        d.beginTransaction();
        try {
            long chat = chatId(d, name, group);
            Map<String, Integer> already = new HashMap<>();
            Map<Long, Integer> order = new HashMap<>();
            for (ExportParser.Line l : lines) {
                boolean out = l.sender.equals(me);
                boolean deleted = NotificationParser.isDeletedText(l.body);
                String sender = out ? "" : l.sender;
                String key = l.minute + "\u0000" + sender + "\u0000" + (deleted ? "\u0001" : l.body);
                Integer left = already.get(key);
                if (left == null) left = (int) number(d, "SELECT count(*) FROM messages WHERE chat_id=? AND kind=0 AND time>=? AND time<?"
                                + " AND sender=? AND " + (deleted ? "deleted=1 AND ?=?" : "body=? AND ''=?"),
                        chat, l.minute, l.minute + 60_000, sender, deleted ? "" : l.body, "");
                int n = order.merge(l.minute, 1, Integer::sum);
                if (left > 0) { already.put(key, left - 1); continue; }
                already.put(key, 0);
                // Dışa aktarım yalnızca dakikayı verir; sırayı korumak için milisaniye eklenir.
                if (insert(d, chat, MESSAGE, sender, deleted ? UNKNOWN_DELETED : l.body, l.minute + n, out, deleted) >= 0) added++;
            }
            d.setTransactionSuccessful();
        } finally { d.endTransaction(); }
        changed();
        return added;
    }

    void deleteChat(long id) {
        getWritableDatabase().delete("chats", "id=?", strings(id));
        changed();
    }

    // ---- okuma ----

    private static final String COLS = "SELECT m.id, m.chat_id, c.name, c.is_group, m.kind, m.sender, m.body, m.time, m.outgoing, m.deleted"
            + " FROM messages m JOIN chats c ON c.id=m.chat_id ";

    private List<Item> query(String tail, Object... args) {
        List<Item> out = new ArrayList<>();
        try (Cursor c = getReadableDatabase().rawQuery(COLS + tail, strings(args))) {
            while (c.moveToNext()) {
                Item i = new Item();
                i.id = c.getLong(0); i.chatId = c.getLong(1); i.chat = c.getString(2); i.group = c.getInt(3) == 1;
                i.kind = c.getInt(4); i.sender = c.getString(5); i.body = c.getString(6); i.time = c.getLong(7);
                i.outgoing = c.getInt(8) == 1; i.deleted = c.getInt(9) == 1;
                out.add(i);
            }
        }
        return out;
    }

    /** Her sohbetin son kaydı; en son yazışılan en üstte. */
    List<Item> chats() {
        return query("WHERE m.id=(SELECT id FROM messages WHERE chat_id=c.id ORDER BY time DESC, id DESC LIMIT 1) ORDER BY m.time DESC");
    }
    List<Item> calls() { return query("WHERE m.kind=1 ORDER BY m.time DESC LIMIT 1000"); }
    List<Item> deleted() { return query("WHERE m.deleted=1 ORDER BY m.time DESC LIMIT 1000"); }
    List<Item> messages(long chat) { return query("WHERE m.chat_id=? ORDER BY m.time, m.id", chat); }
    List<Item> search(String q) {
        String like = "%" + q.replace("\\", "\\\\").replace("%", "\\%").replace("_", "\\_") + "%";
        return query("WHERE m.body LIKE ? ESCAPE '\\' ORDER BY m.time DESC LIMIT 300", like);
    }
}
