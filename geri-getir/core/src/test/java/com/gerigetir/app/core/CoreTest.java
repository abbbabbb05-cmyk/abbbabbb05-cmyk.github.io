package com.gerigetir.app.core;

import static org.junit.Assert.*;

import java.awt.image.BufferedImage;
import java.io.ByteArrayOutputStream;
import java.io.File;
import java.io.IOException;
import java.nio.file.Files;
import java.util.*;
import javax.imageio.*;
import javax.imageio.stream.ImageOutputStream;
import org.junit.Rule;
import org.junit.Test;
import org.junit.rules.TemporaryFolder;

public class CoreTest {
    @Rule public TemporaryFolder tmp = new TemporaryFolder();

    static byte[] image(String fmt, long seed, boolean progressive) throws IOException {
        BufferedImage im = new BufferedImage(120, 90, BufferedImage.TYPE_INT_RGB);
        Random r = new Random(seed);
        for (int y = 0; y < 90; y++) for (int x = 0; x < 120; x++) im.setRGB(x, y, r.nextInt(1 << 24));
        ByteArrayOutputStream o = new ByteArrayOutputStream();
        ImageWriter w = ImageIO.getImageWritersByFormatName(fmt).next();
        ImageWriteParam p = w.getDefaultWriteParam();
        if (progressive) p.setProgressiveMode(ImageWriteParam.MODE_DEFAULT);
        try (ImageOutputStream s = ImageIO.createImageOutputStream(o)) {
            w.setOutput(s);
            w.write(null, new IIOImage(im, null, null), p);
        }
        return o.toByteArray();
    }

    static byte[] mp4() {
        byte[] b = new byte[9000];
        System.arraycopy("\0\0\0\30ftypisom".getBytes(), 0, b, 0, 12);
        return b;
    }

    static byte[] join(byte[]... parts) {
        ByteArrayOutputStream o = new ByteArrayOutputStream();
        for (byte[] p : parts) o.write(p, 0, p.length);
        return o.toByteArray();
    }

    /** JPEG'in içine, EXIF'teki gibi başka bir JPEG gömer. */
    static byte[] withEmbeddedThumb(byte[] jpg, byte[] thumb) {
        int len = thumb.length + 2;
        return join(new byte[]{(byte) 0xFF, (byte) 0xD8, (byte) 0xFF, (byte) 0xE1, (byte) (len >> 8), (byte) len},
                thumb, Arrays.copyOfRange(jpg, 2, jpg.length));
    }

    File put(String path, byte[] data) throws IOException {
        File f = new File(tmp.getRoot(), path);
        f.getParentFile().mkdirs();
        Files.write(f.toPath(), data);
        return f;
    }

    Map<String, Item> scan(Set<Long> live) {
        Map<String, Item> m = new TreeMap<>();
        new Scanner(new Scanner.Listener() {
            public void onItem(Item i) {
                m.put(tmp.getRoot().toPath().relativize(i.file.toPath()) + (i.isWholeFile() ? "" : "@" + i.offset), i);
            }
            public void onProgress(int n, String d) {}
        }).scan(Collections.singletonList(tmp.getRoot()), live);
        return m;
    }

    @Test public void bulur_ve_siniflandirir() throws Exception {
        put("DCIM/Camera/normal.jpg", image("jpg", 1, false));
        put("DCIM/Camera/.trashed-1700000000-IMG_1.jpg", image("jpg", 2, false));
        put("DCIM/Camera/.trashed-1700000000-VID_1.mp4", mp4());
        put("MIUI/Gallery/cloud/.trashBin/a", image("jpg", 3, false));
        put("Android/media/com.whatsapp/Sent/.nomedia", new byte[0]);
        put("Android/media/com.whatsapp/Sent/w.jpg", image("jpg", 4, false));
        put("Download/uzantisiz", image("png", 5, false));
        put("Download/belge.pdf", new byte[9000]);
        put("Kurtarılanlar/eski", image("jpg", 6, false));
        put("DCIM/.thumbnails/10.jpg", image("jpg", 7, false));
        put("DCIM/.thumbnails/11.jpg", image("jpg", 8, false));
        put("DCIM/.trash/x.bmp", new byte[5000]);
        put("DCIM/.gizli/kopya.jpg", image("jpg", 4, false));

        Map<String, Item> m = scan(new HashSet<>(Collections.singletonList(10L)));
        assertEquals(Item.Kind.TRASH, m.get("DCIM/Camera/.trashed-1700000000-IMG_1.jpg").kind);
        assertTrue(m.get("DCIM/Camera/.trashed-1700000000-VID_1.mp4").isVideo());
        assertEquals(Item.Kind.TRASH, m.get("MIUI/Gallery/cloud/.trashBin/a").kind);
        assertEquals("png", m.get("Download/uzantisiz").ext);
        assertTrue(m.get("DCIM/.thumbnails/10.jpg").originalExists);
        assertFalse(m.get("DCIM/.thumbnails/11.jpg").originalExists);
        assertTrue(m.containsKey("DCIM/.trash/x.bmp"));
        // Aynı resmin iki kopyasından yalnızca biri
        assertTrue(m.containsKey("Android/media/com.whatsapp/Sent/w.jpg") ^ m.containsKey("DCIM/.gizli/kopya.jpg"));
        assertEquals(8, m.size());
    }

    @Test public void onbellekten_resimleri_ayiklar() throws Exception {
        byte[] a = image("jpg", 1, false), prog = image("jpg", 2, true), png = image("png", 3, false);
        byte[] nested = withEmbeddedThumb(image("jpg", 4, false), a);
        byte[] cut = Arrays.copyOf(image("jpg", 5, false), 2000);
        byte[] junk = new byte[70000];
        new Random(9).nextBytes(junk);
        put("DCIM/.thumbnails/.thumbdata4-123", join(junk, a, new byte[500], prog, cut, new byte[900], png, nested, junk));

        List<Item> found = new ArrayList<>(scan(null).values());
        List<byte[]> want = Arrays.asList(a, prog, png, nested);
        assertEquals(want.size(), found.size());
        found.sort(Comparator.comparingLong(i -> i.offset));
        for (int i = 0; i < want.size(); i++) {
            assertArrayEquals(want.get(i), found.get(i).open().readAllBytes());
            File out = Restorer.restore(found.get(i), new File(tmp.getRoot(), "out"));
            assertNotNull(ImageIO.read(out));
        }
    }

    @Test public void kurtarirken_ad_tarih_ve_icerik_korunur() throws Exception {
        byte[] d = image("jpg", 1, false);
        File src = put("DCIM/.trashed-1700000000-IMG_1.jpg", d);
        src.setLastModified(1600000000000L);
        Item it = scan(null).values().iterator().next();
        File dir = new File(tmp.getRoot(), "out");
        File one = Restorer.restore(it, dir), two = Restorer.restore(it, dir);
        assertEquals("IMG_1.jpg", one.getName());
        assertEquals("IMG_1 (2).jpg", two.getName());
        assertArrayEquals(d, Files.readAllBytes(one.toPath()));
        assertEquals(1600000000000L, one.lastModified());
        assertTrue(src.exists());
    }

    @Test public void kaynak_kaybolursa_yarim_dosya_birakmaz() throws Exception {
        File src = put(".x/a.jpg", image("jpg", 1, false));
        Item it = scan(null).values().iterator().next();
        assertTrue(src.delete());
        File dir = new File(tmp.getRoot(), "out");
        try { Restorer.restore(it, dir); fail(); } catch (IOException expected) { }
        assertEquals(0, dir.list().length);
    }
}
