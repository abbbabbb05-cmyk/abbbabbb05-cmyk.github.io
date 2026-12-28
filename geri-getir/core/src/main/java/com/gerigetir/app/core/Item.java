package com.gerigetir.app.core;

import java.io.File;
import java.io.FileInputStream;
import java.io.FilterInputStream;
import java.io.IOException;
import java.io.InputStream;

/** Bulunan tek bir fotoğraf/video: tam bir dosya ya da bir önbellek dosyasının içindeki parça. */
public final class Item {
    public enum Kind { TRASH, HIDDEN, CACHE }

    public final File file;
    public final long offset;
    public final long length;
    public final String ext;
    public final Kind kind;
    public final long modified;
    /** Küçük resmin asıl fotoğrafı galeride hâlâ duruyor. */
    public final boolean originalExists;
    public boolean selected;
    public boolean restored;

    public Item(File file, long offset, long length, String ext, Kind kind, long modified, boolean originalExists) {
        this.file = file;
        this.offset = offset;
        this.length = length;
        this.ext = ext;
        this.kind = kind;
        this.modified = modified;
        this.originalExists = originalExists;
    }

    public boolean isVideo() { return Sniffer.isVideo(ext); }

    public boolean isWholeFile() { return offset == 0 && length == file.length(); }

    public String key() { return file.getPath() + "@" + offset; }

    public InputStream open() throws IOException {
        final FileInputStream in = new FileInputStream(file);
        try {
            in.getChannel().position(offset);
        } catch (IOException e) {
            in.close();
            throw e;
        }
        return new FilterInputStream(in) {
            private long left = length;

            @Override public int read() throws IOException {
                if (left <= 0) return -1;
                int b = in.read();
                if (b >= 0) left--;
                return b;
            }

            @Override public int read(byte[] b, int off, int len) throws IOException {
                if (len == 0) return 0;
                if (left <= 0) return -1;
                int n = in.read(b, off, (int) Math.min(len, left));
                if (n > 0) left -= n;
                return n;
            }

            @Override public long skip(long n) throws IOException {
                long s = in.skip(Math.max(0, Math.min(n, left)));
                left -= s;
                return s;
            }

            @Override public int available() throws IOException {
                return (int) Math.min(in.available(), left);
            }

            @Override public boolean markSupported() { return false; }
        };
    }
}
