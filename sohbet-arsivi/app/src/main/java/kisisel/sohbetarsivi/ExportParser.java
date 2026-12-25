package kisisel.sohbetarsivi;

import java.io.BufferedReader;
import java.io.IOException;
import java.util.ArrayList;
import java.util.Calendar;
import java.util.LinkedHashSet;
import java.util.List;
import java.util.Set;
import java.util.regex.Matcher;
import java.util.regex.Pattern;

/** WhatsApp'ın "Sohbeti dışa aktar" metnini okur (Android ve iPhone biçimleri). */
final class ExportParser {
    static final class Line { String sender; String body; long minute; }

    private static final Pattern HEAD = Pattern.compile(
            "^\\[?(\\d{1,2})([./-])(\\d{1,2})[./-](\\d{2,4}),?\\s+(\\d{1,2})[:.](\\d{2})(?:[:.](\\d{2}))?"
                    + "\\s*([AaPp]\\.?[Mm]\\.?|ÖÖ|ÖS|öö|ös)?\\]?(?:\\s+-)?\\s+(.*)$");
    private static final Pattern[] FILE_NAMES = {
            Pattern.compile("^(.*?) ile WhatsApp Sohbeti.*$", Pattern.CASE_INSENSITIVE | Pattern.UNICODE_CASE),
            Pattern.compile("^WhatsApp Sohbeti\\s*-\\s*(.*)$", Pattern.CASE_INSENSITIVE | Pattern.UNICODE_CASE),
            Pattern.compile("^WhatsApp Chat (?:with|-)\\s*(.*)$", Pattern.CASE_INSENSITIVE),
    };

    private ExportParser() {}

    /** Dosya adından kişi/grup adını çıkarır; tanımazsa null. */
    static String chatFromFileName(String file) {
        if (file == null) return null;
        String n = NotificationParser.clean(file).replaceFirst("(?i)\\.(txt|zip)$", "").replaceFirst("\\s*\\(\\d+\\)$", "");
        for (Pattern p : FILE_NAMES) {
            Matcher m = p.matcher(n);
            if (m.matches() && !m.group(1).trim().isEmpty()) return m.group(1).trim();
        }
        return null;
    }

    static List<Line> parse(BufferedReader in) throws IOException {
        List<String[]> heads = new ArrayList<>();
        List<StringBuilder> texts = new ArrayList<>();
        boolean firstOver12 = false, secondOver12 = false, twelveHourSlash = false;
        for (String s; (s = in.readLine()) != null; ) {
            String c = s.replaceAll("[\\u200e\\u200f\\u202a-\\u202e\\ufeff]", "").replaceAll("[\\u202f\\u00a0]", " ");
            Matcher m = HEAD.matcher(c);
            if (m.matches()) {
                heads.add(new String[]{m.group(1), m.group(3), m.group(4), m.group(5), m.group(6), m.group(8)});
                texts.add(new StringBuilder(m.group(9)));
                firstOver12 |= Integer.parseInt(m.group(1)) > 12;
                secondOver12 |= Integer.parseInt(m.group(3)) > 12;
                twelveHourSlash |= "/".equals(m.group(2)) && m.group(8) != null;
            } else if (!texts.isEmpty()) {
                texts.get(texts.size() - 1).append('\n').append(c);
            }
        }
        boolean monthFirst = secondOver12 || (!firstOver12 && twelveHourSlash);

        List<Line> out = new ArrayList<>();
        for (int i = 0; i < heads.size(); i++) {
            String t = texts.get(i).toString();
            int colon = t.indexOf(": ");
            int nl = t.indexOf('\n');
            // Göndereni olmayan satırlar WhatsApp'ın kendi bilgilendirmeleridir.
            if (colon <= 0 || (nl >= 0 && nl < colon)) continue;
            Line l = new Line();
            l.sender = t.substring(0, colon).trim();
            l.body = t.substring(colon + 2).trim();
            l.minute = minute(heads.get(i), monthFirst);
            if (!l.body.isEmpty()) out.add(l);
        }
        return out;
    }

    static Set<String> senders(List<Line> lines) {
        Set<String> s = new LinkedHashSet<>();
        for (Line l : lines) s.add(l.sender);
        return s;
    }

    private static long minute(String[] h, boolean monthFirst) {
        int a = Integer.parseInt(h[0]), b = Integer.parseInt(h[1]), y = Integer.parseInt(h[2]);
        int hour = Integer.parseInt(h[3]), min = Integer.parseInt(h[4]);
        if (y < 100) y += 2000;
        if (h[5] != null) {
            String ap = h[5].toLowerCase(java.util.Locale.ROOT);
            boolean pm = ap.startsWith("p") || ap.equals("ös");
            hour = hour % 12 + (pm ? 12 : 0);
        }
        Calendar c = Calendar.getInstance();
        c.clear();
        c.set(y, (monthFirst ? a : b) - 1, monthFirst ? b : a, hour, min, 0);
        return c.getTimeInMillis();
    }
}
