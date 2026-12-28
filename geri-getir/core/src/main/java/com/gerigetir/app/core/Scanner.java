package com.gerigetir.app.core;

import java.io.File;
import java.io.FileInputStream;
import java.io.IOException;
import java.io.RandomAccessFile;
import java.util.ArrayDeque;
import java.util.Arrays;
import java.util.HashSet;
import java.util.List;
import java.util.Locale;
import java.util.Set;
import java.util.zip.CRC32;

/** Depolamayı gezer; galeride görünmeyen fotoğraf ve videoları bulur. Hiçbir dosyayı değiştirmez. */
public final class Scanner {
    public static final String OUT_DIR = "Kurtarılanlar";

    public interface Listener {
        void onItem(Item item);
        void onProgress(int files, String folder);
    }

    private static final long MIN_SIZE = 3 * 1024;
    private static final long MIN_CONTAINER = 16 * 1024;
    private static final Set<String> MEDIA_EXT = new HashSet<>(Arrays.asList(
            "jpg", "jpeg", "png", "gif", "webp", "heic", "heif", "avif", "bmp", "dng",
            "mp4", "mov", "3gp", "3gpp", "3g2", "mkv", "webm", "avi", "m4v"));

    private Set<Long> liveIds;
    private final Listener listener;
    private final Set<String> seen = new HashSet<>();
    private volatile boolean cancelled;
    private int files;

    public Scanner(Listener listener) { this.listener = listener; }

    public void cancel() { cancelled = true; }

    public boolean isCancelled() { return cancelled; }

    public int fileCount() { return files; }

    private static final class Dir {
        final File file;
        final Item.Kind kind;
        Dir(File file, Item.Kind kind) { this.file = file; this.kind = kind; }
    }

    /** @param liveIds galeride hâlâ duran kayıtların numaraları; bilinmiyorsa null */
    public void scan(List<File> roots, Set<Long> liveIds) {
        this.liveIds = liveIds;
        ArrayDeque<Dir> stack = new ArrayDeque<>();
        for (File r : roots) stack.push(new Dir(r, null));
        while (!stack.isEmpty() && !cancelled) {
            Dir d = stack.pop();
            File[] list = d.file.listFiles();
            if (list == null) continue;
            Item.Kind kind = d.kind;
            if (kind == null) {
                for (File f : list) if (f.getName().equals(".nomedia")) { kind = Item.Kind.HIDDEN; break; }
            }
            listener.onProgress(files, d.file.getName());
            for (File f : list) {
                if (cancelled) return;
                if (f.isDirectory()) {
                    if (f.getName().equals(OUT_DIR)) continue;
                    stack.push(new Dir(f, stronger(kind, dirKind(f.getName()))));
                } else {
                    files++;
                    try {
                        check(f, kind);
                    } catch (IOException | RuntimeException e) {
                        // Okunamayan tek bir dosya taramayı durdurmasın
                    }
                }
            }
        }
    }

    static Item.Kind dirKind(String name) {
        String n = name.toLowerCase(Locale.ROOT);
        if (n.contains("trash") || n.contains("recycle") || n.contains("deleted") || n.equals("lost.dir"))
            return Item.Kind.TRASH;
        if (n.contains("thumb") || n.contains("cache")) return Item.Kind.CACHE;
        return n.startsWith(".") ? Item.Kind.HIDDEN : null;
    }

    /** Çöp kutusu > önbellek > gizli. */
    private static Item.Kind stronger(Item.Kind a, Item.Kind b) {
        if (a == null) return b;
        if (b == null) return a;
        if (a == Item.Kind.TRASH || b == Item.Kind.TRASH) return Item.Kind.TRASH;
        return a == Item.Kind.CACHE || b == Item.Kind.CACHE ? Item.Kind.CACHE : Item.Kind.HIDDEN;
    }

    private void check(File f, Item.Kind dirKind) throws IOException {
        String name = f.getName();
        String lower = name.toLowerCase(Locale.ROOT);
        long size = f.length();
        if (size < MIN_SIZE) return;

        Item.Kind kind = dirKind;
        if (lower.startsWith(".trashed-")) kind = Item.Kind.TRASH;
        else if (name.startsWith(".")) kind = stronger(kind, Item.Kind.HIDDEN);
        int dot = lower.lastIndexOf('.');
        String ext = dot >= 0 ? lower.substring(dot + 1) : "";
        // Görünür klasörde, normal uzantılı dosya: zaten galeride
        if (kind == null && MEDIA_EXT.contains(ext)) return;

        byte[] head = new byte[Sniffer.HEAD];
        int n = 0;
        try (FileInputStream in = new FileInputStream(f)) {
            int r;
            while (n < head.length && (r = in.read(head, n, head.length - n)) > 0) n += r;
        }
        boolean container = lower.contains("thumbdata") || lower.contains("imgcache");
        String type = Sniffer.sniff(head, n);
        if ("mkv".equals(type) && ext.equals("webm")) type = ext;
        // Çöp kutusundaki BMP, DNG gibi türler ilk baytlardan tanınmasa da kaçmasın
        if (type == null && kind == Item.Kind.TRASH && MEDIA_EXT.contains(ext)) type = ext;
        if (type != null && !container) {
            if (kind == null) kind = Item.Kind.HIDDEN; // uzantısı değişmiş/silinmiş resim
            emit(new Item(f, 0, size, type, kind, f.lastModified(), isLiveThumb(f, name)));
            return;
        }
        if (container || (kind == Item.Kind.CACHE && size >= MIN_CONTAINER && !MEDIA_EXT.contains(ext))) {
            final long mod = f.lastModified();
            Carver.carve(f, () -> cancelled, (off, len, e) -> {
                if (len >= MIN_SIZE) emit(new Item(f, off, len, e, Item.Kind.CACHE, mod, false));
            });
        }
    }

    /** ".thumbnails/1234.jpg" adındaki sayı, galerideki asıl kaydın numarasıdır. */
    private boolean isLiveThumb(File f, String name) {
        File p = f.getParentFile();
        if (liveIds == null || p == null || !p.getName().equals(".thumbnails")) return false;
        int dot = name.indexOf('.');
        try {
            return liveIds.contains(Long.parseLong(dot < 0 ? name : name.substring(0, dot)));
        } catch (NumberFormatException e) {
            return false;
        }
    }

    private void emit(Item it) {
        String fp = fingerprint(it);
        if (fp == null || seen.add(fp)) listener.onItem(it);
    }

    /** Aynı resmin kopyalarını elemek için: boyut + baştan, ortadan ve sondan örnek. */
    private static String fingerprint(Item it) {
        try (RandomAccessFile r = new RandomAccessFile(it.file, "r")) {
            CRC32 a = new CRC32();
            java.util.zip.Adler32 b = new java.util.zip.Adler32();
            byte[] buf = new byte[4096];
            long last = Math.max(0, it.length - buf.length);
            for (long at : new long[]{0, last / 2, last}) {
                r.seek(it.offset + at);
                int n = r.read(buf, 0, (int) Math.min(buf.length, it.length - at));
                if (n > 0) { a.update(buf, 0, n); b.update(buf, 0, n); }
            }
            return it.length + ":" + a.getValue() + ":" + b.getValue();
        } catch (IOException e) {
            return null;
        }
    }
}
