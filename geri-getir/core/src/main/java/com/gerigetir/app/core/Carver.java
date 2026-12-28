package com.gerigetir.app.core;

import java.io.Closeable;
import java.io.File;
import java.io.IOException;
import java.io.RandomAccessFile;
import java.util.function.BooleanSupplier;

/**
 * Büyük önbellek dosyalarının (.thumbdata, imgcache...) içine gömülü JPEG ve PNG'leri bulur.
 * Yalnızca yapısı baştan sona geçerli olan resimleri bildirir; yarım kalanları atlar.
 */
public final class Carver {
    public interface Sink { void found(long offset, long length, String ext); }

    private static final long MAX_IMAGE = 40L << 20;
    private static final byte[] PNG = {(byte) 0x89, 'P', 'N', 'G', 13, 10, 26, 10};

    private Carver() {}

    public static void carve(File f, BooleanSupplier cancelled, Sink sink) throws IOException {
        try (Bytes b = new Bytes(f)) {
            long p = 0;
            while (p + 4 < b.size) {
                if ((p & 0xFFFF) == 0 && cancelled.getAsBoolean()) return;
                int c = b.at(p);
                long end = -1;
                String ext = null;
                if (c == 0xFF && b.at(p + 1) == 0xD8 && b.at(p + 2) == 0xFF) {
                    end = jpegEnd(b, p);
                    ext = "jpg";
                } else if (c == 0x89 && isPng(b, p)) {
                    end = pngEnd(b, p);
                    ext = "png";
                }
                if (end > 0) {
                    sink.found(p, end - p, ext);
                    p = end;
                } else {
                    p++;
                }
            }
        }
    }

    /** JPEG'in bittiği konum; geçersizse -1. Segmentler atlandığı için EXIF içindeki küçük resim kafa karıştırmaz. */
    static long jpegEnd(Bytes b, long start) throws IOException {
        long limit = Math.min(b.size, start + MAX_IMAGE);
        long p = start + 2;
        boolean frame = false, scan = false;
        while (p + 1 < limit) {
            if (b.at(p) != 0xFF) return -1;
            int m = b.at(p + 1);
            if (m == 0xFF) { p++; continue; }
            if (m == 0xD9) return frame && scan ? p + 2 : -1;
            if (m == 0x01 || (m >= 0xD0 && m <= 0xD7)) { p += 2; continue; }
            if (m < 0xC0 || m == 0xD8) return -1;
            if (p + 3 >= limit) return -1;
            int len = b.at(p + 2) << 8 | b.at(p + 3);
            if (len < 2) return -1;
            if (m <= 0xCF && m != 0xC4 && m != 0xC8 && m != 0xCC) frame = true;
            p += 2 + len;
            if (m == 0xDA) {
                if (!frame) return -1;
                scan = true;
                // Sıkıştırılmış veri: gerçek bir işaretçiye kadar ilerle
                while (p + 1 < limit) {
                    if (b.at(p) == 0xFF) {
                        int n = b.at(p + 1);
                        if (n != 0 && !(n >= 0xD0 && n <= 0xD7)) break;
                    }
                    p++;
                }
            }
        }
        return -1;
    }

    private static boolean isPng(Bytes b, long p) throws IOException {
        for (int i = 0; i < PNG.length; i++) if (b.at(p + i) != (PNG[i] & 0xFF)) return false;
        return true;
    }

    static long pngEnd(Bytes b, long start) throws IOException {
        long limit = Math.min(b.size, start + MAX_IMAGE);
        long p = start + 8;
        while (p + 12 <= limit) {
            long len = (long) b.at(p) << 24 | b.at(p + 1) << 16 | b.at(p + 2) << 8 | b.at(p + 3);
            for (int i = 4; i < 8; i++) {
                int c = b.at(p + i) | 0x20;
                if (c < 'a' || c > 'z') return -1;
            }
            boolean end = b.at(p + 4) == 'I' && b.at(p + 5) == 'E' && b.at(p + 6) == 'N' && b.at(p + 7) == 'D';
            p += 12 + len;
            if (end) return p <= limit ? p : -1;
        }
        return -1;
    }

    /** Dosyayı 64 KB'lık pencerelerle okur; sınır dışı için -1 verir. */
    static final class Bytes implements Closeable {
        private static final int WIN = 1 << 16;
        final long size;
        private final RandomAccessFile raf;
        // İki pencere: ileri taramadan geri dönüşlerde tekrar tekrar okumayı önler
        private final byte[][] buf = {new byte[WIN], new byte[WIN]};
        private final long[] base = {-1, -1};
        private final int[] len = new int[2];
        private int cur;

        Bytes(File f) throws IOException {
            raf = new RandomAccessFile(f, "r");
            size = raf.length();
        }

        int at(long p) throws IOException {
            if (p < 0 || p >= size) return -1;
            long w = p & -WIN;
            if (base[cur] != w) {
                cur ^= 1;
                if (base[cur] != w) {
                    raf.seek(w);
                    int n = 0, r;
                    while (n < WIN && (r = raf.read(buf[cur], n, WIN - n)) > 0) n += r;
                    base[cur] = w;
                    len[cur] = n;
                }
            }
            int i = (int) (p - w);
            return i < len[cur] ? buf[cur][i] & 0xFF : -1;
        }

        @Override public void close() throws IOException { raf.close(); }
    }
}
