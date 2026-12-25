package kisisel.sohbetarsivi;

import android.app.AlertDialog;
import android.content.Intent;
import android.database.Cursor;
import android.net.Uri;
import android.os.Bundle;
import android.provider.OpenableColumns;
import android.widget.FrameLayout;
import android.widget.TextView;
import android.widget.Toast;

import java.io.BufferedInputStream;
import java.io.BufferedReader;
import java.io.IOException;
import java.io.InputStream;
import java.io.InputStreamReader;
import java.nio.charset.StandardCharsets;
import java.util.ArrayList;
import java.util.List;
import java.util.Locale;
import java.util.Set;
import java.util.zip.ZipEntry;
import java.util.zip.ZipInputStream;

/** WhatsApp'ta "Sohbeti dışa aktar" ile gönderilen dosyayı arşive ekler. */
public class ImportActivity extends BaseActivity {
    private boolean begun;

    @Override protected void onCreate(Bundle b) {
        super.onCreate(b);
        FrameLayout f = new FrameLayout(this);
        TextView t = Ui.text(this, "Sohbet okunuyor…", 17, R.color.ink, false);
        t.setPadding(Ui.dp(this, 24), Ui.dp(this, 48), Ui.dp(this, 24), 0);
        f.addView(t);
        setContentView(f);
    }

    @Override void onUnlocked() {
        if (begun) return;
        begun = true;
        List<Uri> files = files();
        new Thread(() -> {
            try {
                for (Uri u : files) {
                    String name = displayName(u);
                    List<ExportParser.Line> lines = read(u, name);
                    if (lines.isEmpty()) continue;
                    String chat = ExportParser.chatFromFileName(name);
                    if (chat == null) chat = inZipName;
                    String found = chat;
                    runOnUiThread(() -> { if (!isDestroyed()) chooseMe(found, lines); });
                    return;
                }
                fail("Bu dosyada WhatsApp sohbeti bulamadım. WhatsApp'ta Sohbeti dışa aktar ile gelen .txt veya .zip dosyasını seç.");
            } catch (IOException | RuntimeException e) {
                fail("Dosya okunamadı: " + e.getMessage());
            }
        }).start();
    }

    @SuppressWarnings("deprecation")
    private List<Uri> files() {
        List<Uri> out = new ArrayList<>();
        Intent i = getIntent();
        if (Intent.ACTION_SEND_MULTIPLE.equals(i.getAction())) {
            ArrayList<Uri> many = i.getParcelableArrayListExtra(Intent.EXTRA_STREAM);
            if (many != null) out.addAll(many);
        } else {
            Uri one = i.getParcelableExtra(Intent.EXTRA_STREAM);
            if (one != null) out.add(one);
        }
        // Başka bir uygulama bu ekrana uygulamanın kendi iç dosyasını okutamasın.
        out.removeIf(u -> !"content".equals(u.getScheme()));
        return out;
    }

    private String displayName(Uri u) {
        try (Cursor c = getContentResolver().query(u, new String[]{OpenableColumns.DISPLAY_NAME}, null, null, null)) {
            if (c != null && c.moveToFirst() && c.getString(0) != null) return c.getString(0);
        } catch (RuntimeException ignored) { /* ad vermeyen sağlayıcı: adresin son parçası kullanılır */ }
        return u.getLastPathSegment() == null ? "" : u.getLastPathSegment();
    }

    private String inZipName;

    private List<ExportParser.Line> read(Uri u, String name) throws IOException {
        try (InputStream raw = getContentResolver().openInputStream(u)) {
            if (raw == null) return new ArrayList<>();
            BufferedInputStream in = new BufferedInputStream(raw);
            in.mark(4);
            boolean zip = in.read() == 'P' && in.read() == 'K';
            in.reset();
            if (zip) {
                ZipInputStream z = new ZipInputStream(in);
                for (ZipEntry e; (e = z.getNextEntry()) != null; ) {
                    if (!e.getName().toLowerCase(Locale.ROOT).endsWith(".txt")) continue;
                    List<ExportParser.Line> l = parse(z);
                    if (!l.isEmpty()) { inZipName = ExportParser.chatFromFileName(e.getName()); return l; }
                }
                return new ArrayList<>();
            }
            String type = getContentResolver().getType(u);
            boolean text = name.toLowerCase(Locale.ROOT).endsWith(".txt") || (type != null && type.startsWith("text/"));
            return text ? parse(in) : new ArrayList<>();
        }
    }

    private static List<ExportParser.Line> parse(InputStream in) throws IOException {
        return ExportParser.parse(new BufferedReader(new InputStreamReader(in, StandardCharsets.UTF_8)));
    }

    /** Dışa aktarımda hangi adın kullanıcı olduğu yazmaz; bilinmiyorsa sorulur. */
    private void chooseMe(String chat, List<ExportParser.Line> lines) {
        Set<String> senders = ExportParser.senders(lines);
        String saved = prefs().getString("benim_adim", "");
        if (senders.size() <= 2 && chat != null && senders.contains(chat)) {
            String me = "";
            for (String s : senders) if (!s.equals(chat)) me = s;
            save(chat, false, me, lines);
        } else if (senders.contains(saved)) {
            save(chat, senders.size() > 2, saved, lines);
        } else {
            String[] names = senders.toArray(new String[0]);
            new AlertDialog.Builder(this).setTitle("Bu sohbette sen hangisisin?")
                    .setItems(names, (d, w) -> save(chat, names.length > 2, names[w], lines))
                    .setOnCancelListener(d -> finish()).show();
        }
    }

    private void save(String chat, boolean group, String me, List<ExportParser.Line> lines) {
        if (!me.isEmpty()) prefs().edit().putString("benim_adim", me).apply();
        String name = chat;
        if (name == null) for (String s : ExportParser.senders(lines)) if (!s.equals(me)) { name = s; break; }
        String to = name == null ? "Adsız sohbet" : name;
        new Thread(() -> {
            int n = Db.get(this).importChat(to, group, me, lines);
            runOnUiThread(() -> {
                Toast.makeText(this, n == 0 ? to + ": yeni mesaj yok, hepsi zaten kayıtlı" : to + ": " + n + " mesaj eklendi", Toast.LENGTH_LONG).show();
                if (isDestroyed()) return;
                startActivity(new Intent(this, MainActivity.class).addFlags(Intent.FLAG_ACTIVITY_CLEAR_TOP | Intent.FLAG_ACTIVITY_NEW_TASK));
                finish();
            });
        }).start();
    }

    private void fail(String why) {
        runOnUiThread(() -> {
            if (!isDestroyed()) new AlertDialog.Builder(this).setTitle("Eklenemedi").setMessage(why)
                    .setPositiveButton("Tamam", null).setOnDismissListener(d -> finish()).show();
        });
    }
}
