package com.numangames.oyunhizlandirici;

import android.annotation.SuppressLint;
import android.app.Activity;
import android.content.Intent;
import android.graphics.drawable.GradientDrawable;
import android.os.Bundle;
import android.view.Gravity;
import android.view.MotionEvent;
import android.view.View;
import android.view.ViewConfiguration;
import android.view.ViewGroup;
import android.view.WindowManager;
import android.webkit.CookieManager;
import android.webkit.RenderProcessGoneDetail;
import android.webkit.WebChromeClient;
import android.webkit.WebResourceRequest;
import android.webkit.WebResourceResponse;
import android.webkit.WebSettings;
import android.webkit.WebView;
import android.webkit.WebViewClient;
import android.widget.FrameLayout;
import android.widget.LinearLayout;
import android.widget.TextView;
import android.widget.Toast;

import androidx.core.view.ViewCompat;
import androidx.core.view.WindowCompat;
import androidx.core.view.WindowInsetsCompat;
import androidx.core.view.WindowInsetsControllerCompat;
import androidx.webkit.JavaScriptReplyProxy;
import androidx.webkit.WebViewAssetLoader;
import androidx.webkit.WebViewCompat;
import androidx.webkit.WebViewFeature;

import java.io.ByteArrayOutputStream;
import java.io.IOException;
import java.io.InputStream;
import java.util.ArrayList;
import java.util.List;
import java.util.Locale;
import java.util.Set;
import java.util.regex.Matcher;
import java.util.regex.Pattern;

/** Oyunu WebView içinde açar; üstte duran düğmeyle tüm çerçevelerdeki motor.js'e hız gönderir. */
public class AnaEkran extends Activity {
    private static final String ANA_SAYFA = "https://appassets.androidplatform.net/assets/ana.html";
    private static final double[] HIZLAR = {0.5, 1, 2, 3, 5, 10};
    private static final int SARI = 0xFFFFB300, KOYU = 0xFF17191F, GRI = 0xFF2A2D36, ACIK = 0xFFF3F1EA;

    private FrameLayout kok;
    private WebView web;
    private LinearLayout panel;
    private TextView dugme;
    private final List<TextView> hizDugmeleri = new ArrayList<>();

    private final List<JavaScriptReplyProxy> cerceveler = new ArrayList<>();
    private double hiz = 1;
    private boolean coktu;
    private String site = "";

    private View tamEkran;
    private WebChromeClient.CustomViewCallback tamEkranKapat;

    @Override
    protected void onCreate(Bundle durum) {
        super.onCreate(durum);
        getWindow().addFlags(WindowManager.LayoutParams.FLAG_KEEP_SCREEN_ON);
        WindowCompat.setDecorFitsSystemWindows(getWindow(), false);

        kok = new FrameLayout(this);
        kok.setBackgroundColor(KOYU);
        setContentView(kok);
        ViewCompat.setOnApplyWindowInsetsListener(kok, (v, ic) -> {
            // Çentik ve klavye oyunun ya da adres kutusunun üstüne binmesin.
            var b = ic.getInsets(WindowInsetsCompat.Type.systemBars()
                    | WindowInsetsCompat.Type.displayCutout() | WindowInsetsCompat.Type.ime());
            v.setPadding(b.left, b.top, b.right, b.bottom);
            return WindowInsetsCompat.CONSUMED;
        });

        webKur();
        panelKur();
        dugmeKur();
        hizGoster();

        if (!motorTak()) return;
        if (durum == null || web.restoreState(durum) == null) web.loadUrl(ANA_SAYFA);
        if (durum == null) paylasilaniAc(getIntent());
    }

    @SuppressLint("SetJavaScriptEnabled")
    private void webKur() {
        web = new WebView(this);
        web.setBackgroundColor(KOYU);
        WebSettings a = web.getSettings();
        a.setJavaScriptEnabled(true);
        a.setDomStorageEnabled(true);
        a.setMediaPlaybackRequiresUserGesture(false);
        a.setUseWideViewPort(true);
        a.setLoadWithOverviewMode(true);
        a.setAllowFileAccess(false);
        CookieManager.getInstance().setAcceptThirdPartyCookies(web, true);

        WebViewAssetLoader varliklar = new WebViewAssetLoader.Builder()
                .addPathHandler("/assets/", new WebViewAssetLoader.AssetsPathHandler(this)).build();

        web.setWebViewClient(new WebViewClient() {
            @Override
            public WebResourceResponse shouldInterceptRequest(WebView v, WebResourceRequest istek) {
                return varliklar.shouldInterceptRequest(istek.getUrl());
            }

            @Override
            public boolean shouldOverrideUrlLoading(WebView v, WebResourceRequest istek) {
                // Reklamların mağaza ve uygulama bağlantıları oyundan çıkarmasın.
                String sema = istek.getUrl().getScheme();
                return !"https".equals(sema) && !"http".equals(sema);
            }

            @Override
            public void doUpdateVisitedHistory(WebView v, String url, boolean yenile) {
                cubuklariGoster(ANA_SAYFA.equals(url));
            }

            @Override
            public boolean onRenderProcessGone(WebView v, RenderProcessGoneDetail ayrinti) {
                // Ağır oyun belleği doldurunca uygulama kapanmasın, ana sayfayla yeniden açılsın.
                Toast.makeText(AnaEkran.this, "Oyun çöktü. Daha düşük hızla tekrar dene.", Toast.LENGTH_LONG).show();
                setIntent(new Intent());
                coktu = true;
                recreate();
                return true;
            }
        });
        web.setWebChromeClient(new WebChromeClient() {
            @Override
            public void onShowCustomView(View v, CustomViewCallback kapat) {
                if (tamEkran != null) { kapat.onCustomViewHidden(); return; }
                tamEkran = v;
                tamEkranKapat = kapat;
                kok.addView(v, 1, tamBoy()); // düğme ve panel üstte kalsın
            }

            @Override
            public void onHideCustomView() {
                tamEkrandanCik();
            }
        });
        kok.addView(web, tamBoy());
    }

    /** motor.js'i her sayfanın ve her iç çerçevenin en başına ekler. */
    @SuppressLint("RequiresFeature")
    private boolean motorTak() {
        if (!WebViewFeature.isFeatureSupported(WebViewFeature.DOCUMENT_START_SCRIPT)
                || !WebViewFeature.isFeatureSupported(WebViewFeature.WEB_MESSAGE_LISTENER)) {
            TextView uyari = new TextView(this);
            uyari.setText("Play Store’dan “Android System WebView” uygulamasını güncelle, sonra burayı tekrar aç.");
            uyari.setTextColor(ACIK);
            uyari.setTextSize(18);
            uyari.setGravity(Gravity.CENTER);
            uyari.setPadding(dp(32), 0, dp(32), 0);
            kok.removeAllViews();
            kok.addView(uyari, tamBoy());
            return false;
        }
        WebViewCompat.addWebMessageListener(web, "hizKoprusu", Set.of("*"),
                (v, mesaj, kaynak, anaCerceve, cevap) -> {
                    if (anaCerceve) {
                        cerceveler.clear();
                        // Hız siteye özeldir: başka siteye geçilince 1x'e döner.
                        String yeni = String.valueOf(kaynak.getHost());
                        if (!yeni.equals(site)) {
                            site = yeni;
                            hiz = 1;
                            hizGoster();
                        }
                    }
                    cerceveler.add(cevap);
                    if (hiz != 1) cevap.postMessage(hizKomutu());
                });
        WebViewCompat.addDocumentStartJavaScript(web, varlikOku("motor.js"), Set.of("*"));
        return true;
    }

    @SuppressLint("RequiresFeature")
    private void gonder(String komut) {
        for (JavaScriptReplyProxy c : cerceveler) c.postMessage(komut);
    }

    private String hizKomutu() {
        return "{\"hiz\":" + hiz + "}";
    }

    private void hizSec(double yeni) {
        hiz = yeni;
        gonder(hizKomutu());
        hizGoster();
    }

    // ---- Üstte duran düğme ve panel ----

    @SuppressLint("ClickableViewAccessibility")
    private void dugmeKur() {
        dugme = yazi("1x", 17);
        dugme.setContentDescription("Hız panelini aç");
        dugme.setElevation(dp(6));
        FrameLayout.LayoutParams p = new FrameLayout.LayoutParams(dp(56), dp(56), Gravity.TOP | Gravity.END);
        p.topMargin = dp(12);
        p.rightMargin = dp(12);
        kok.addView(dugme, p);
        dugme.setOnClickListener(v -> panel.setVisibility(View.VISIBLE));

        int esik = ViewConfiguration.get(this).getScaledTouchSlop();
        dugme.setOnTouchListener(new View.OnTouchListener() {
            float x, y, kx, ky;
            boolean suruklendi;

            @Override
            public boolean onTouch(View v, MotionEvent o) {
                switch (o.getActionMasked()) {
                    case MotionEvent.ACTION_DOWN:
                        x = o.getRawX(); y = o.getRawY();
                        kx = v.getX(); ky = v.getY();
                        suruklendi = false;
                        return true;
                    case MotionEvent.ACTION_MOVE:
                        float dx = o.getRawX() - x, dy = o.getRawY() - y;
                        if (Math.hypot(dx, dy) > esik) suruklendi = true;
                        if (suruklendi) dugmeTasi(kx + dx, ky + dy);
                        return true;
                    case MotionEvent.ACTION_UP:
                        if (!suruklendi) v.performClick();
                        return true;
                    default:
                        return true;
                }
            }
        });
        // Ekran dönünce düğme dışarıda kalmasın.
        kok.addOnLayoutChangeListener((v, a, b, c, d, ea, eb, ec, ed) -> {
            if (c - a != ec - ea || d - b != ed - eb) dugme.post(() -> dugmeTasi(dugme.getX(), dugme.getY()));
        });
    }

    private void dugmeTasi(float x, float y) {
        int sag = kok.getWidth() - kok.getPaddingRight() - dugme.getWidth();
        int alt = kok.getHeight() - kok.getPaddingBottom() - dugme.getHeight();
        dugme.setX(Math.max(kok.getPaddingLeft(), Math.min(x, sag)));
        dugme.setY(Math.max(kok.getPaddingTop(), Math.min(y, alt)));
    }

    private void panelKur() {
        panel = new LinearLayout(this);
        panel.setOrientation(LinearLayout.VERTICAL);
        panel.setPadding(dp(16), dp(12), dp(16), dp(16));
        panel.setBackground(kutu(KOYU, 16));
        panel.setElevation(dp(8));
        panel.setClickable(true);
        panel.setVisibility(View.GONE);

        panel.addView(baslik("Oyun hızı"));
        LinearLayout satir = null;
        for (int i = 0; i < HIZLAR.length; i++) {
            if (i % 3 == 0) panel.addView(satir = satir());
            double h = HIZLAR[i];
            TextView b = yazi(hizYaz(h), 17);
            b.setOnClickListener(v -> hizSec(h));
            hizDugmeleri.add(b);
            satirEkle(satir, b);
        }

        panel.addView(baslik("Bekleme süresini ileri sar"));
        panel.addView(satir = satir());
        String[] ad = {"+1 dk", "+10 dk", "+1 saat"};
        int[] dakika = {1, 10, 60};
        for (int i = 0; i < ad.length; i++) {
            int dk = dakika[i];
            String metin = ad[i];
            TextView b = yazi(metin, 15);
            b.setBackground(kutu(GRI, 10));
            b.setOnClickListener(v -> {
                gonder("{\"ileri\":" + dk * 60000 + "}");
                Toast.makeText(this, metin + " ileri sarıldı", Toast.LENGTH_SHORT).show();
            });
            satirEkle(satir, b);
        }

        panel.addView(baslik("Sayfa"));
        panel.addView(satir = satir());
        TextView anaSayfa = yazi("Ana sayfa", 15), yenile = yazi("Yenile", 15), kapat = yazi("Kapat", 15);
        for (TextView b : new TextView[]{anaSayfa, yenile, kapat}) {
            b.setBackground(kutu(GRI, 10));
            satirEkle(satir, b);
        }
        anaSayfa.setOnClickListener(v -> { panelKapat(); tamEkrandanCik(); web.loadUrl(ANA_SAYFA); });
        yenile.setOnClickListener(v -> { panelKapat(); web.reload(); });
        kapat.setOnClickListener(v -> panelKapat());

        FrameLayout.LayoutParams p = new FrameLayout.LayoutParams(dp(300), ViewGroup.LayoutParams.WRAP_CONTENT, Gravity.CENTER);
        kok.addView(panel, p);
    }

    private void panelKapat() {
        panel.setVisibility(View.GONE);
    }

    private void hizGoster() {
        dugme.setText(hizYaz(hiz));
        dugme.setTextColor(hiz == 1 ? ACIK : KOYU);
        dugme.setBackground(kutu(hiz == 1 ? GRI : SARI, 28));
        for (int i = 0; i < HIZLAR.length; i++) {
            boolean secili = HIZLAR[i] == hiz;
            TextView b = hizDugmeleri.get(i);
            b.setBackground(kutu(secili ? SARI : GRI, 10));
            b.setTextColor(secili ? KOYU : ACIK);
            b.setSelected(secili);
        }
    }

    // ---- Gezinme ----

    @Override
    @SuppressWarnings("deprecation")
    public void onBackPressed() {
        if (panel.getVisibility() == View.VISIBLE) panelKapat();
        else if (tamEkran != null) tamEkrandanCik();
        else if (web.canGoBack()) web.goBack();
        else super.onBackPressed();
    }

    private void tamEkrandanCik() {
        if (tamEkran == null) return;
        kok.removeView(tamEkran);
        tamEkran = null;
        tamEkranKapat.onCustomViewHidden();
    }

    private void cubuklariGoster(boolean goster) {
        WindowInsetsControllerCompat k = WindowCompat.getInsetsController(getWindow(), kok);
        k.setSystemBarsBehavior(WindowInsetsControllerCompat.BEHAVIOR_SHOW_TRANSIENT_BARS_BY_SWIPE);
        if (goster) k.show(WindowInsetsCompat.Type.systemBars());
        else k.hide(WindowInsetsCompat.Type.systemBars());
    }

    /** Chrome'da "Paylaş" ile gönderilen oyun bağlantısını açar. */
    private void paylasilaniAc(Intent niyet) {
        if (!Intent.ACTION_SEND.equals(niyet.getAction())) return;
        String metin = niyet.getStringExtra(Intent.EXTRA_TEXT);
        Matcher m = Pattern.compile("https?://\\S+").matcher(metin == null ? "" : metin);
        if (m.find()) web.loadUrl(m.group());
    }

    @Override
    protected void onNewIntent(Intent niyet) {
        super.onNewIntent(niyet);
        setIntent(new Intent()); // ekran yeniden kurulursa bağlantı ikinci kez açılmasın
        paylasilaniAc(niyet);
    }

    @Override
    protected void onSaveInstanceState(Bundle durum) {
        super.onSaveInstanceState(durum);
        if (!coktu) web.saveState(durum);
    }

    @Override
    protected void onPause() {
        web.onPause();
        super.onPause();
    }

    @Override
    protected void onResume() {
        super.onResume();
        web.onResume();
    }

    @Override
    protected void onDestroy() {
        kok.removeAllViews();
        web.destroy();
        super.onDestroy();
    }

    // ---- Küçük yardımcılar ----

    private String varlikOku(String ad) {
        try (InputStream g = getAssets().open(ad)) {
            ByteArrayOutputStream c = new ByteArrayOutputStream();
            byte[] t = new byte[8192];
            for (int n; (n = g.read(t)) > 0; ) c.write(t, 0, n);
            return c.toString("UTF-8");
        } catch (IOException e) {
            throw new IllegalStateException(e);
        }
    }

    private static String hizYaz(double h) {
        return h < 1 ? String.format(Locale.ROOT, "%.1fx", h).replace('.', ',') : (int) h + "x";
    }

    private int dp(float d) {
        return Math.round(d * getResources().getDisplayMetrics().density);
    }

    private GradientDrawable kutu(int renk, int kose) {
        GradientDrawable k = new GradientDrawable();
        k.setColor(renk);
        k.setCornerRadius(dp(kose));
        if (renk == KOYU) k.setStroke(dp(1), 0xFF3A3E49);
        return k;
    }

    private TextView yazi(String metin, int boy) {
        TextView t = new TextView(this);
        t.setText(metin);
        t.setTextSize(boy);
        t.setTextColor(ACIK);
        t.setGravity(Gravity.CENTER);
        t.setTypeface(android.graphics.Typeface.DEFAULT_BOLD);
        return t;
    }

    private TextView baslik(String metin) {
        TextView t = yazi(metin, 13);
        t.setTextColor(0xFFB9B7B0);
        t.setGravity(Gravity.START);
        t.setPadding(0, dp(10), 0, dp(6));
        return t;
    }

    private LinearLayout satir() {
        return new LinearLayout(this);
    }

    private void satirEkle(LinearLayout satir, View v) {
        LinearLayout.LayoutParams p = new LinearLayout.LayoutParams(0, dp(48), 1);
        p.setMargins(dp(3), dp(3), dp(3), dp(3));
        satir.addView(v, p);
    }

    private static FrameLayout.LayoutParams tamBoy() {
        return new FrameLayout.LayoutParams(ViewGroup.LayoutParams.MATCH_PARENT, ViewGroup.LayoutParams.MATCH_PARENT);
    }
}
