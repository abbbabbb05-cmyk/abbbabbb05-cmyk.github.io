package com.gerigetir.app;

import android.graphics.Bitmap;
import android.graphics.BitmapFactory;
import android.graphics.Matrix;
import android.media.ExifInterface;
import android.media.MediaMetadataRetriever;
import android.os.Handler;
import android.os.Looper;
import android.util.LruCache;
import android.widget.ImageView;

import com.gerigetir.app.core.Item;

import java.io.IOException;
import java.io.InputStream;
import java.util.Collections;
import java.util.HashSet;
import java.util.Set;
import java.util.concurrent.ExecutorService;
import java.util.concurrent.Executors;

/** Izgara için küçük resimleri arka planda hazırlar. */
final class Thumbs {
    private static final int SIZE = 320;
    private final ExecutorService pool = Executors.newFixedThreadPool(3);
    private final Handler ui = new Handler(Looper.getMainLooper());
    private final Set<String> broken = Collections.synchronizedSet(new HashSet<>());
    private final LruCache<String, Bitmap> cache =
            new LruCache<String, Bitmap>((int) (Runtime.getRuntime().maxMemory() / 6)) {
                @Override protected int sizeOf(String k, Bitmap b) { return b.getByteCount(); }
            };

    void into(ImageView v, Item it) {
        final String key = it.key();
        if (key.equals(v.getTag())) return; // zaten gösteriliyor ya da hazırlanıyor
        v.setTag(key);
        Bitmap hit = cache.get(key);
        v.setImageBitmap(hit);
        if (broken.contains(key)) markBroken(v);
        if (hit != null || broken.contains(key)) return;
        pool.execute(() -> {
            if (!key.equals(v.getTag())) return; // hızlı kaydırıldı, artık gerekmiyor
            Bitmap b = it.isVideo() ? videoFrame(it) : decode(it, SIZE);
            if (b == null) {
                broken.add(key);
                ui.post(() -> { if (key.equals(v.getTag())) markBroken(v); });
                return;
            }
            cache.put(key, b);
            ui.post(() -> { if (key.equals(v.getTag())) v.setImageBitmap(b); });
        });
    }

    private static void markBroken(ImageView v) {
        v.setImageResource(android.R.drawable.ic_menu_report_image);
    }

    void shutdown() { pool.shutdownNow(); }

    /** Genişlik ve yükseklik; okunamazsa null. */
    static int[] size(Item it) {
        BitmapFactory.Options o = new BitmapFactory.Options();
        o.inJustDecodeBounds = true;
        try (InputStream in = it.open()) {
            BitmapFactory.decodeStream(in, null, o);
        } catch (IOException e) {
            return null;
        }
        return o.outWidth > 0 ? new int[]{o.outWidth, o.outHeight} : null;
    }

    static Bitmap decode(Item it, int target) {
        int[] s = size(it);
        if (s == null) return null;
        BitmapFactory.Options o = new BitmapFactory.Options();
        o.inSampleSize = 1;
        while (Math.min(s[0], s[1]) / (o.inSampleSize * 2) >= target) o.inSampleSize *= 2;
        // Panorama gibi çok uzun resimler belleği ve ekran kartı sınırını aşmasın
        while (Math.max(s[0], s[1]) / o.inSampleSize > 4096) o.inSampleSize *= 2;
        try (InputStream in = it.open()) {
            Bitmap b = BitmapFactory.decodeStream(in, null, o);
            return b == null ? null : rotate(b, it);
        } catch (IOException | OutOfMemoryError e) {
            return null;
        }
    }

    private static Bitmap rotate(Bitmap b, Item it) {
        if (!it.ext.equals("jpg")) return b;
        int deg = 0;
        try (InputStream in = it.open()) {
            switch (new ExifInterface(in).getAttributeInt(ExifInterface.TAG_ORIENTATION, 1)) {
                case ExifInterface.ORIENTATION_ROTATE_90: deg = 90; break;
                case ExifInterface.ORIENTATION_ROTATE_180: deg = 180; break;
                case ExifInterface.ORIENTATION_ROTATE_270: deg = 270; break;
            }
        } catch (IOException | RuntimeException e) {
            return b;
        }
        if (deg == 0) return b;
        Matrix m = new Matrix();
        m.postRotate(deg);
        return Bitmap.createBitmap(b, 0, 0, b.getWidth(), b.getHeight(), m, true);
    }

    private static Bitmap videoFrame(Item it) {
        MediaMetadataRetriever r = new MediaMetadataRetriever();
        try {
            r.setDataSource(it.file.getPath());
            Bitmap b = r.getFrameAtTime(-1);
            if (b == null) return null;
            float k = SIZE / (float) Math.min(b.getWidth(), b.getHeight());
            return k >= 1 ? b : Bitmap.createScaledBitmap(b,
                    Math.round(b.getWidth() * k), Math.round(b.getHeight() * k), true);
        } catch (RuntimeException e) {
            return null;
        } finally {
            try { r.release(); } catch (IOException | RuntimeException ignored) { }
        }
    }
}
