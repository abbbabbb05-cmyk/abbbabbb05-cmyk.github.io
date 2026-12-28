package com.gerigetir.app.core;

import java.io.File;
import java.io.FileOutputStream;
import java.io.IOException;
import java.io.InputStream;

/** Bulunan dosyayı yeni bir yere kopyalar. Kaynağa dokunmaz. */
public final class Restorer {
    private Restorer() {}

    public static File restore(Item it, File dir) throws IOException {
        if (!dir.isDirectory() && !dir.mkdirs() && !dir.isDirectory())
            throw new IOException("Klasör açılamadı: " + dir);
        if (dir.getUsableSpace() < it.length + (5 << 20)) throw new IOException("Telefonda yeterli yer yok");
        File out = free(dir, cleanName(it), it.ext);
        long n = 0;
        boolean ok = false;
        try {
            try (InputStream in = it.open(); FileOutputStream os = new FileOutputStream(out)) {
                byte[] buf = new byte[1 << 16];
                int r;
                while ((r = in.read(buf)) > 0) { os.write(buf, 0, r); n += r; }
                os.getFD().sync();
            }
            if (n != it.length) throw new IOException("Dosya eksik okundu");
            ok = true;
        } finally {
            if (!ok) out.delete();
        }
        if (it.modified > 0) out.setLastModified(it.modified);
        return out;
    }

    /** ".trashed-1700000000-IMG_1.jpg" → "IMG_1" */
    static String cleanName(Item it) {
        if (!it.isWholeFile()) return "kurtarilan_" + it.offset;
        String s = it.file.getName().replaceFirst("^\\.(trashed|pending)-\\d+-", "").replaceFirst("^\\.+", "");
        int dot = s.lastIndexOf('.');
        if (dot > 0) s = s.substring(0, dot);
        s = s.replaceAll("[\\\\/:*?\"<>|\\p{Cntrl}]", "_");
        if (s.length() > 80) s = s.substring(0, 80);
        return s.isEmpty() ? "kurtarilan" : s;
    }

    private static File free(File dir, String base, String ext) {
        File f = new File(dir, base + "." + ext);
        for (int i = 2; f.exists(); i++) f = new File(dir, base + " (" + i + ")." + ext);
        return f;
    }
}
