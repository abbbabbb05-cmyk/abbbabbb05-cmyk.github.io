package com.gerigetir.app;

import android.Manifest;
import android.app.Activity;
import android.app.AlertDialog;
import android.app.Dialog;
import android.content.ActivityNotFoundException;
import android.content.Intent;
import android.content.pm.PackageManager;
import android.content.res.Configuration;
import android.database.Cursor;
import android.graphics.Bitmap;
import android.graphics.Color;
import android.graphics.Typeface;
import android.graphics.drawable.GradientDrawable;
import android.graphics.drawable.RippleDrawable;
import android.content.res.ColorStateList;
import android.media.MediaScannerConnection;
import android.net.Uri;
import android.os.Build;
import android.os.Bundle;
import android.os.Environment;
import android.os.Handler;
import android.os.Looper;
import android.provider.MediaStore;
import android.provider.Settings;
import android.text.TextUtils;
import android.text.format.DateFormat;
import android.text.format.Formatter;
import android.view.Gravity;
import android.view.View;
import android.view.ViewGroup;
import android.view.WindowManager;
import android.widget.BaseAdapter;
import android.widget.FrameLayout;
import android.widget.GridView;
import android.widget.HorizontalScrollView;
import android.widget.ImageView;
import android.widget.LinearLayout;
import android.widget.MediaController;
import android.widget.ScrollView;
import android.widget.TextView;
import android.widget.Toast;
import android.widget.VideoView;

import com.gerigetir.app.core.Item;
import com.gerigetir.app.core.Restorer;
import com.gerigetir.app.core.Scanner;

import java.io.File;
import java.io.IOException;
import java.util.ArrayList;
import java.util.Collections;
import java.util.Date;
import java.util.HashSet;
import java.util.List;
import java.util.Set;

public class MainActivity extends Activity {
    private static final int BG = 0xFF0F1720, CARD = 0xFF1B2633, LINE = 0xFF2C3A4A;
    private static final int TEXT = 0xFFF3F6F9, DIM = 0xFFA5B4C3, ACCENT = 0xFFFFB53D, INK = 0xFF1A1204;

    private enum Filter {
        ALL("Hepsi"), TRASH("Çöp kutusu"), HIDDEN("Gizli klasör"), CACHE("Önizleme"),
        VIDEO("Videolar"), LIVE("Aslı duranlar");
        final String label;
        Filter(String l) { label = l; }

        boolean accepts(Item i) {
            if (this == LIVE) return i.originalExists;
            if (i.originalExists) return false;
            switch (this) {
                case TRASH: return i.kind == Item.Kind.TRASH;
                case HIDDEN: return i.kind == Item.Kind.HIDDEN;
                case CACHE: return i.kind == Item.Kind.CACHE;
                case VIDEO: return i.isVideo();
                default: return true;
            }
        }
    }

    private final Handler ui = new Handler(Looper.getMainLooper());
    private final Thumbs thumbs = new Thumbs();
    private final List<Item> all = new ArrayList<>();
    private final List<Item> shown = new ArrayList<>();
    private final GridAdapter adapter = new GridAdapter();
    private Filter filter = Filter.ALL;
    private Scanner scanner;
    private boolean waitingPermission, onResults, busy;

    private TextView status, empty, selectAll, restoreBtn, scanBtn;
    private LinearLayout chips;
    private GridView grid;

    // ---- Yaşam döngüsü ve izin ----

    @Override protected void onCreate(Bundle b) {
        super.onCreate(b);
        showHome();
    }

    @Override protected void onResume() {
        super.onResume();
        if (waitingPermission && Build.VERSION.SDK_INT >= 30) {
            waitingPermission = false;
            if (hasAccess()) startScan();
            else toast("İzin verilmeden silinen dosyalar aranamaz");
        }
    }

    @Override protected void onDestroy() {
        if (scanner != null) scanner.cancel();
        thumbs.shutdown();
        super.onDestroy();
    }

    @Override public void onBackPressed() {
        if (busy) return;
        if (!onResults) { super.onBackPressed(); return; }
        if (scanner != null) scanner.cancel();
        showHome();
    }

    @Override public void onConfigurationChanged(Configuration c) {
        super.onConfigurationChanged(c);
        if (grid != null) grid.setNumColumns(columns());
    }

    private boolean hasAccess() {
        if (Build.VERSION.SDK_INT >= 30) return Environment.isExternalStorageManager();
        return checkSelfPermission(Manifest.permission.WRITE_EXTERNAL_STORAGE) == PackageManager.PERMISSION_GRANTED;
    }

    private void begin() {
        if (hasAccess()) { startScan(); return; }
        if (Build.VERSION.SDK_INT < 30) {
            requestPermissions(new String[]{Manifest.permission.READ_EXTERNAL_STORAGE,
                    Manifest.permission.WRITE_EXTERNAL_STORAGE}, 1);
            return;
        }
        new AlertDialog.Builder(this)
                .setTitle("Bir izin gerekiyor")
                .setMessage("Açılacak ekranda “Tüm dosyaları yönetme erişimi”ni aç, sonra geri dön.\n\n"
                        + "Çöp kutusu ve gizli klasörler ancak bu izinle görülebiliyor. "
                        + "Uygulamanın internet izni yok, dosyaların telefonundan çıkamaz.")
                .setPositiveButton("İzin ekranını aç", (d, w) -> {
                    waitingPermission = true;
                    try {
                        startActivity(new Intent(Settings.ACTION_MANAGE_APP_ALL_FILES_ACCESS_PERMISSION,
                                Uri.parse("package:" + getPackageName())));
                    } catch (ActivityNotFoundException e) {
                        // Bazı telefonlarda uygulamaya özel ekran yok, genel listeyi dene
                        try {
                            startActivity(new Intent(Settings.ACTION_MANAGE_ALL_FILES_ACCESS_PERMISSION));
                        } catch (ActivityNotFoundException e2) {
                            waitingPermission = false;
                            toast("Ayarlar > Uygulamalar > Geri Getir > İzinler > Dosyalar bölümünden izin ver");
                        }
                    }
                })
                .setNegativeButton("Vazgeç", null)
                .show();
    }

    @Override public void onRequestPermissionsResult(int code, String[] p, int[] r) {
        if (hasAccess()) { startScan(); return; }
        if (shouldShowRequestPermissionRationale(Manifest.permission.WRITE_EXTERNAL_STORAGE)) {
            toast("İzin verilmeden silinen dosyalar aranamaz");
            return;
        }
        toast("Ayarlardan Depolama iznini aç");
        startActivity(new Intent(Settings.ACTION_APPLICATION_DETAILS_SETTINGS,
                Uri.parse("package:" + getPackageName())));
    }

    // ---- Ana ekran ----

    private void showHome() {
        onResults = false;
        getWindow().clearFlags(WindowManager.LayoutParams.FLAG_KEEP_SCREEN_ON);
        LinearLayout col = column();
        col.setPadding(dp(24), dp(40), dp(24), dp(32));

        col.addView(text("Geri Getir", 34, TEXT, true));
        col.addView(gap(text("Silinen fotoğraf ve videoları telefonunda arar, bulduklarını galerine geri koyar.",
                17, DIM, false), 8));

        TextView go = button("Taramayı başlat", true);
        go.setOnClickListener(v -> begin());
        col.addView(gap(go, 28));
        if (!all.isEmpty()) {
            TextView back = button("Son sonuçlara dön (" + all.size() + ")", false);
            back.setOnClickListener(v -> showResults());
            col.addView(gap(back, 12));
        }

        LinearLayout first = card();
        first.addView(text("Taramadan önce bunlara bak", 18, TEXT, true));
        first.addView(gap(text("Silinenler çoğu telefonda 30 gün kadar çöp kutusunda, tam kalitede bekler. "
                + "Galeri uygulamanı aç, menüden “Çöp Kutusu” ya da “Son silinenler”e gir.", 15, DIM, false), 6));
        TextView photos = button("Google Fotoğraflar çöp kutusu", false);
        photos.setOnClickListener(v -> {
            try {
                startActivity(new Intent(Intent.ACTION_VIEW, Uri.parse("https://photos.google.com/trash")));
            } catch (ActivityNotFoundException e) {
                toast("Bağlantıyı açacak uygulama bulunamadı");
            }
        });
        first.addView(gap(photos, 14));
        col.addView(gap(first, 32));

        LinearLayout honest = card();
        honest.addView(text("Neyi bulamaz?", 18, TEXT, true));
        honest.addView(gap(text("Çöp kutusundan da silinen dosyanın aslını Android genelde kalıcı olarak yok eder. "
                + "Böyle durumlarda geriye çoğu zaman yalnızca küçük önizlemesi kalır.\n\n"
                + "Yeni silindiyse telefonu az kullan, hemen tara.", 15, DIM, false), 6));
        col.addView(gap(honest, 12));

        ScrollView sv = new ScrollView(this);
        sv.setBackgroundColor(BG);
        sv.addView(col);
        setContentView(sv);
    }

    // ---- Tarama ----

    private void startScan() {
        if (scanner != null) scanner.cancel();
        all.clear();
        shown.clear();
        filter = Filter.ALL;
        showResults();
        getWindow().addFlags(WindowManager.LayoutParams.FLAG_KEEP_SCREEN_ON);

        final List<Item> pending = new ArrayList<>();
        final Scanner[] self = new Scanner[1];
        final Scanner s = new Scanner(new Scanner.Listener() {
            private long last;
            @Override public void onItem(Item i) { synchronized (pending) { pending.add(i); } }
            @Override public void onProgress(int n, String dir) {
                long now = System.currentTimeMillis();
                if (now - last < 300) return;
                last = now;
                ui.post(() -> { if (scanner == self[0]) { drain(pending); progress(n, dir); } });
            }
        });
        self[0] = s;
        scanner = s;
        new Thread(() -> {
            s.scan(roots(), liveIds());
            ui.post(() -> {
                if (scanner != s) return;
                scanner = null;
                drain(pending);
                finished(s.fileCount(), s.isCancelled());
            });
        }, "tarama").start();
        progress(0, "");
    }

    /** Dahili depolama ve varsa SD kart. */
    private List<File> roots() {
        List<File> out = new ArrayList<>();
        out.add(Environment.getExternalStorageDirectory());
        for (File f : getExternalFilesDirs(null)) {
            if (f == null) continue;
            int i = f.getPath().indexOf("/Android/");
            if (i <= 0) continue;
            File root = new File(f.getPath().substring(0, i));
            if (!out.contains(root)) out.add(root);
        }
        return out;
    }

    private Set<Long> liveIds() {
        Set<Long> ids = new HashSet<>();
        try (Cursor c = getContentResolver().query(MediaStore.Files.getContentUri("external"),
                new String[]{"_id"}, "media_type IN (1,3)", null, null)) {
            if (c == null) return null;
            while (c.moveToNext()) ids.add(c.getLong(0));
            return ids;
        } catch (RuntimeException e) {
            return null;
        }
    }

    private void drain(List<Item> pending) {
        synchronized (pending) {
            if (pending.isEmpty()) return;
            for (Item i : pending) {
                all.add(i);
                if (filter.accepts(i)) shown.add(i);
            }
            pending.clear();
        }
        refresh();
    }

    private void progress(int files, String dir) {
        if (!onResults) return;
        status.setText("Taranıyor… " + files + " dosyaya bakıldı" + (dir.isEmpty() ? "" : "\n" + dir));
        scanBtn.setText("Durdur");
    }

    private void finished(int files, boolean stopped) {
        getWindow().clearFlags(WindowManager.LayoutParams.FLAG_KEEP_SCREEN_ON);
        // Önce çöp kutusu (tam kalite), sonra gizli klasör, en sonda önizlemeler; her birinde yeniden eskiye
        Collections.sort(all, (a, b) -> a.kind != b.kind ? a.kind.compareTo(b.kind)
                : a.modified != b.modified ? Long.compare(b.modified, a.modified)
                : Long.compare(a.offset, b.offset));
        lastStatus = (stopped ? "Tarama durduruldu" : "Tarama bitti") + ", " + files + " dosyaya bakıldı";
        if (!onResults) return;
        applyFilter();
    }

    private String lastStatus = "";

    // ---- Sonuç ekranı ----

    private void showResults() {
        onResults = true;
        LinearLayout root = column();
        root.setBackgroundColor(BG);

        LinearLayout top = row();
        top.setPadding(dp(16), dp(12), dp(12), dp(8));
        status = text("", 14, DIM, false);
        status.setMaxLines(2);
        status.setMinLines(2);
        status.setGravity(Gravity.CENTER_VERTICAL);
        status.setEllipsize(TextUtils.TruncateAt.END);
        top.addView(status, new LinearLayout.LayoutParams(0, -2, 1));
        scanBtn = button("Yeniden tara", false);
        scanBtn.setOnClickListener(v -> {
            if (scanner != null) scanner.cancel(); else begin();
        });
        top.addView(scanBtn, new LinearLayout.LayoutParams(-2, dp(48)));
        root.addView(top);

        chips = row();
        chips.setPadding(dp(16), 0, dp(8), dp(8));
        for (Filter f : Filter.values()) {
            TextView c = text("", 14, TEXT, true);
            c.setGravity(Gravity.CENTER);
            c.setPadding(dp(16), 0, dp(16), 0);
            c.setOnClickListener(v -> { filter = f; applyFilter(); grid.setSelection(0); });
            LinearLayout.LayoutParams clp = new LinearLayout.LayoutParams(-2, dp(44));
            clp.rightMargin = dp(8);
            chips.addView(c, clp);
        }
        HorizontalScrollView hs = new HorizontalScrollView(this);
        hs.setHorizontalScrollBarEnabled(false);
        hs.addView(chips);
        root.addView(hs);

        FrameLayout mid = new FrameLayout(this);
        grid = new GridView(this);
        grid.setNumColumns(columns());
        grid.setHorizontalSpacing(dp(3));
        grid.setVerticalSpacing(dp(3));
        grid.setSelector(android.R.color.transparent);
        grid.setFastScrollEnabled(true);
        grid.setAdapter(adapter);
        mid.addView(grid);
        empty = text("", 16, DIM, false);
        empty.setGravity(Gravity.CENTER);
        empty.setPadding(dp(32), 0, dp(32), 0);
        mid.addView(empty, new FrameLayout.LayoutParams(-1, -1));
        root.addView(mid, new LinearLayout.LayoutParams(-1, 0, 1));

        LinearLayout bar = row();
        bar.setPadding(dp(12), dp(10), dp(12), dp(10));
        bar.setBackgroundColor(CARD);
        selectAll = button("Tümünü seç", false);
        selectAll.setOnClickListener(v -> {
            boolean on = !allSelected();
            for (Item i : shown) i.selected = on;
            refresh();
        });
        bar.addView(selectAll, new LinearLayout.LayoutParams(-2, dp(52)));
        restoreBtn = button("", true);
        restoreBtn.setOnClickListener(v -> {
            List<Item> sel = selected();
            if (sel.isEmpty()) toast("Önce kurtarmak istediklerini seç"); else restore(sel);
        });
        LinearLayout.LayoutParams lp = new LinearLayout.LayoutParams(0, dp(52), 1);
        lp.leftMargin = dp(10);
        bar.addView(restoreBtn, lp);
        root.addView(bar);

        setContentView(root);
        applyFilter();
    }

    private void applyFilter() {
        shown.clear();
        for (Item i : all) if (filter.accepts(i)) shown.add(i);
        refresh();
    }

    private void refresh() {
        if (!onResults) return;
        adapter.notifyDataSetChanged();
        boolean scanning = scanner != null;
        scanBtn.setText(scanning ? "Durdur" : "Yeniden tara");
        if (!scanning) status.setText(lastStatus);

        for (Filter f : Filter.values()) {
            int n = 0;
            for (Item i : all) if (f.accepts(i)) n++;
            TextView c = (TextView) chips.getChildAt(f.ordinal());
            c.setVisibility(n > 0 || f == Filter.ALL || f == filter ? View.VISIBLE : View.GONE);
            c.setText(f.label + "  " + n);
            c.setTextColor(f == filter ? INK : TEXT);
            c.setBackground(shape(f == filter ? ACCENT : CARD, 24, 0));
        }

        empty.setVisibility(shown.isEmpty() ? View.VISIBLE : View.GONE);
        empty.setText(scanning ? "Aranıyor, bulunanlar burada belirecek."
                : "Kurtarılabilecek bir şey bulunamadı.\n\n"
                + "Galerinin ve Google Fotoğraflar'ın çöp kutusuna, bir de WhatsApp sohbetlerine bak.");
        int n = selected().size();
        restoreBtn.setText(n == 0 ? "Kurtar" : "Kurtar (" + n + ")");
        restoreBtn.setAlpha(n == 0 ? .5f : 1);
        selectAll.setText(allSelected() ? "Seçimi kaldır" : "Tümünü seç");
    }

    private List<Item> selected() {
        List<Item> l = new ArrayList<>();
        for (Item i : all) if (i.selected) l.add(i);
        return l;
    }

    private boolean allSelected() {
        if (shown.isEmpty()) return false;
        for (Item i : shown) if (!i.selected) return false;
        return true;
    }

    private int columns() {
        return Math.max(3, getResources().getConfiguration().screenWidthDp / 125);
    }

    private final class GridAdapter extends BaseAdapter {
        @Override public int getCount() { return shown.size(); }
        @Override public Object getItem(int i) { return shown.get(i); }
        @Override public long getItemId(int i) { return i; }

        @Override public View getView(int pos, View v, ViewGroup parent) {
            Cell c = v == null ? new Cell() : (Cell) v;
            c.bind(shown.get(pos));
            return c;
        }
    }

    /** Kare hücre: resme dokununca açılır, köşedeki daireye dokununca seçilir. */
    private final class Cell extends FrameLayout {
        final ImageView img = new ImageView(MainActivity.this);
        final TextView info = text("", 11, Color.WHITE, true);
        final TextView check = text("", 15, INK, true);
        final FrameLayout hit = new FrameLayout(MainActivity.this);

        Cell() {
            super(MainActivity.this);
            setBackgroundColor(CARD);
            img.setScaleType(ImageView.ScaleType.CENTER_CROP);
            addView(img, new LayoutParams(-1, -1));
            info.setPadding(dp(6), dp(2), dp(6), dp(2));
            info.setBackground(shape(0xB3000000, 6, 0));
            LayoutParams lp = new LayoutParams(-2, -2, Gravity.BOTTOM | Gravity.START);
            lp.setMargins(dp(5), dp(5), dp(5), dp(5));
            addView(info, lp);
            check.setGravity(Gravity.CENTER);
            LayoutParams cp = new LayoutParams(dp(26), dp(26), Gravity.TOP | Gravity.END);
            cp.setMargins(0, dp(6), dp(6), 0);
            hit.addView(check, cp);
            addView(hit, new LayoutParams(dp(48), dp(48), Gravity.TOP | Gravity.END));
        }

        void bind(Item it) {
            thumbs.into(img, it);
            info.setText((it.isVideo() ? "▶ " : "") + Formatter.formatShortFileSize(getContext(), it.length)
                    + (it.restored ? " · kurtarıldı" : ""));
            check.setText(it.selected ? "✓" : "");
            check.setBackground(shape(it.selected ? ACCENT : 0x66000000, 13, it.selected ? 0 : Color.WHITE));
            img.setAlpha(it.selected ? .55f : 1);
            hit.setContentDescription(it.selected ? "Seçimi kaldır" : "Seç");
            setContentDescription((it.isVideo() ? "Video, " : "Fotoğraf, ") + info.getText());
            hit.setOnClickListener(v -> { it.selected = !it.selected; refresh(); });
            setOnClickListener(v -> preview(it));
            setOnLongClickListener(v -> { it.selected = !it.selected; refresh(); return true; });
        }

        @Override protected void onMeasure(int w, int h) { super.onMeasure(w, w); }
    }

    // ---- Önizleme ----

    private void preview(Item it) {
        final Dialog d = new Dialog(this, android.R.style.Theme_Black_NoTitleBar_Fullscreen);
        LinearLayout col = column();
        FrameLayout stage = new FrameLayout(this);
        TextView info = text("", 14, DIM, false);

        String where = it.file.getParent();
        String base = Environment.getExternalStorageDirectory().getPath();
        if (where != null && where.startsWith(base)) where = "Telefon" + where.substring(base.length());
        final String details = Formatter.formatShortFileSize(this, it.length)
                + " · " + DateFormat.getMediumDateFormat(this).format(new Date(it.modified))
                + "\n" + where
                + (it.kind == Item.Kind.CACHE ? "\nBu bir önizleme olabilir, kalitesi aslından düşük olabilir." : "");
        info.setText(details);

        if (it.isVideo()) {
            VideoView vv = new VideoView(this);
            MediaController mc = new MediaController(this);
            mc.setAnchorView(vv);
            vv.setMediaController(mc);
            vv.setOnErrorListener((mp, a, b) -> {
                info.setText("Bu video burada açılamadı, dosya eksik olabilir. Yine de kurtarmayı deneyebilirsin.\n" + details);
                return true;
            });
            vv.setOnPreparedListener(mp -> vv.start());
            vv.setVideoPath(it.file.getPath());
            stage.addView(vv, new FrameLayout.LayoutParams(-1, -1, Gravity.CENTER));
            d.setOnDismissListener(x -> vv.stopPlayback());
        } else {
            ImageView iv = new ImageView(this);
            stage.addView(iv, new FrameLayout.LayoutParams(-1, -1));
            new Thread(() -> {
                Bitmap b = Thumbs.decode(it, 1440);
                int[] s = Thumbs.size(it);
                ui.post(() -> {
                    if (b == null) {
                        info.setText("Bu fotoğraf burada açılamadı. Yine de kurtarmayı deneyebilirsin.\n" + details);
                        return;
                    }
                    iv.setImageBitmap(b);
                    info.setText(s[0] + "×" + s[1] + " · " + details);
                });
            }).start();
        }
        col.addView(stage, new LinearLayout.LayoutParams(-1, 0, 1));

        LinearLayout foot = column();
        foot.setBackgroundColor(CARD);
        foot.setPadding(dp(16), dp(12), dp(16), dp(16));
        foot.addView(info);
        LinearLayout r = row();
        TextView close = button("Kapat", false);
        close.setOnClickListener(v -> d.dismiss());
        r.addView(close, new LinearLayout.LayoutParams(-2, dp(52)));
        TextView save = button("Bunu kurtar", true);
        save.setOnClickListener(v -> { d.dismiss(); restore(Collections.singletonList(it)); });
        LinearLayout.LayoutParams lp = new LinearLayout.LayoutParams(0, dp(52), 1);
        lp.leftMargin = dp(10);
        r.addView(save, lp);
        foot.addView(gap(r, 12));
        col.addView(foot);
        d.setContentView(col);
        d.show();
    }

    // ---- Kurtarma ----

    private void restore(List<Item> items) {
        if (busy) return;
        busy = true;
        final File dir = new File(Environment.getExternalStoragePublicDirectory(Environment.DIRECTORY_DCIM), Scanner.OUT_DIR);
        final AlertDialog wait = new AlertDialog.Builder(this).setCancelable(false)
                .setTitle("Kurtarılıyor").setMessage("0 / " + items.size()).create();
        wait.show();
        new Thread(() -> {
            List<String> done = new ArrayList<>();
            List<Item> okItems = new ArrayList<>();
            String error = null;
            int failed = 0;
            for (int i = 0; i < items.size(); i++) {
                try {
                    done.add(Restorer.restore(items.get(i), dir).getPath());
                    okItems.add(items.get(i));
                } catch (IOException | RuntimeException e) {
                    failed++;
                    error = e.getMessage();
                }
                final int n = i + 1;
                ui.post(() -> wait.setMessage(n + " / " + items.size()));
            }
            final int bad = failed;
            final String why = error;
            ui.post(() -> {
                busy = false;
                if (isDestroyed()) return;
                for (Item i : okItems) { i.restored = true; i.selected = false; }
                wait.dismiss();
                refresh();
                report(done, bad, why);
            });
        }, "kurtarma").start();
    }

    private void report(List<String> done, int failed, String why) {
        final Uri[] last = new Uri[1];
        if (!done.isEmpty())
            MediaScannerConnection.scanFile(this, done.toArray(new String[0]), null, (p, u) -> { if (u != null) last[0] = u; });
        String msg = done.isEmpty() ? "" : done.size() + " dosya galerindeki “" + Scanner.OUT_DIR + "” albümünde.";
        if (failed > 0) msg += (msg.isEmpty() ? "" : "\n\n") + failed + " dosya kurtarılamadı: " + why;
        AlertDialog.Builder b = new AlertDialog.Builder(this)
                .setTitle(done.isEmpty() ? "Kurtarılamadı" : "Kurtarıldı")
                .setMessage(msg).setPositiveButton("Tamam", null);
        if (!done.isEmpty()) b.setNeutralButton("Galeride gör", (d, w) -> {
            if (last[0] == null) { toast("Galeri henüz güncellenmedi, birazdan görünür"); return; }
            try {
                startActivity(new Intent(Intent.ACTION_VIEW).setData(last[0])
                        .addFlags(Intent.FLAG_GRANT_READ_URI_PERMISSION));
            } catch (ActivityNotFoundException e) {
                toast("Galeri uygulaması bulunamadı");
            }
        });
        b.show();
    }

    // ---- Görünüm yardımcıları ----

    private int dp(float v) { return Math.round(v * getResources().getDisplayMetrics().density); }

    private void toast(String s) { Toast.makeText(this, s, Toast.LENGTH_LONG).show(); }

    private LinearLayout column() {
        LinearLayout l = new LinearLayout(this);
        l.setOrientation(LinearLayout.VERTICAL);
        return l;
    }

    private LinearLayout row() {
        LinearLayout l = new LinearLayout(this);
        l.setGravity(Gravity.CENTER_VERTICAL);
        return l;
    }

    private LinearLayout card() {
        LinearLayout l = column();
        l.setPadding(dp(18), dp(16), dp(18), dp(18));
        l.setBackground(shape(CARD, 16, 0));
        return l;
    }

    private TextView text(String s, int sp, int color, boolean bold) {
        TextView t = new TextView(this);
        t.setText(s);
        t.setTextSize(sp);
        t.setTextColor(color);
        t.setLineSpacing(0, 1.15f);
        if (bold) t.setTypeface(Typeface.create("sans-serif-medium", Typeface.NORMAL));
        return t;
    }

    private TextView button(String s, boolean primary) {
        TextView t = text(s, primary ? 17 : 15, primary ? INK : TEXT, true);
        t.setGravity(Gravity.CENTER);
        t.setSingleLine();
        t.setMinHeight(dp(primary ? 56 : 48));
        t.setPadding(dp(18), 0, dp(18), 0);
        t.setBackground(new RippleDrawable(ColorStateList.valueOf(0x33FFFFFF),
                shape(primary ? ACCENT : LINE, 14, 0), null));
        return t;
    }

    private <V extends View> V gap(V v, int top) {
        LinearLayout.LayoutParams lp = new LinearLayout.LayoutParams(-1, -2);
        lp.topMargin = dp(top);
        v.setLayoutParams(lp);
        return v;
    }

    private GradientDrawable shape(int color, int radius, int stroke) {
        GradientDrawable g = new GradientDrawable();
        g.setColor(color);
        g.setCornerRadius(dp(radius));
        if (stroke != 0) g.setStroke(dp(1.5f), stroke);
        return g;
    }
}
