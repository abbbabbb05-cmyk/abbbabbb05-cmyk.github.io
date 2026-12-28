package com.gerigetir.app.core;

import java.nio.charset.StandardCharsets;

/** Dosya türünü uzantıya değil, ilk baytlara bakarak bulur. */
public final class Sniffer {
    public static final int HEAD = 32;

    private Sniffer() {}

    /** Uzantıyı döndürür ("jpg", "mp4"...); fotoğraf/video değilse null. */
    public static String sniff(byte[] h, int n) {
        if (n < 12) return null;
        if (u(h, 0) == 0xFF && u(h, 1) == 0xD8 && u(h, 2) == 0xFF) return "jpg";
        if (u(h, 0) == 0x89 && ascii(h, 1, 3).equals("PNG")) return "png";
        if (ascii(h, 0, 4).equals("GIF8")) return "gif";
        if (ascii(h, 0, 4).equals("RIFF")) {
            String t = ascii(h, 8, 4);
            return t.equals("WEBP") ? "webp" : t.equals("AVI ") ? "avi" : null;
        }
        if (u(h, 0) == 0x1A && u(h, 1) == 0x45 && u(h, 2) == 0xDF && u(h, 3) == 0xA3) return "mkv";
        if (ascii(h, 4, 4).equals("ftyp")) {
            String b = ascii(h, 8, 4);
            switch (b) {
                case "heic": case "heix": case "heim": case "heis":
                case "mif1": case "msf1": case "hevc":
                    return "heic";
                case "avif": case "avis": return "avif";
                case "M4A ": case "M4B ": case "M4P ": case "crx ": return null;
                case "qt  ": return "mov";
                default: return b.startsWith("3g") ? "3gp" : "mp4";
            }
        }
        return null;
    }

    public static boolean isVideo(String ext) {
        switch (ext) {
            case "mp4": case "m4v": case "mov": case "3gp": case "3gpp": case "3g2":
            case "mkv": case "webm": case "avi": return true;
            default: return false;
        }
    }

    private static int u(byte[] b, int i) { return b[i] & 0xFF; }

    private static String ascii(byte[] b, int off, int len) {
        return new String(b, off, len, StandardCharsets.ISO_8859_1);
    }
}
