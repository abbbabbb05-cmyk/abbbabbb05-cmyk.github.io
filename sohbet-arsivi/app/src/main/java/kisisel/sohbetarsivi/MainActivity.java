package kisisel.sohbetarsivi;

import android.app.AlertDialog;
import android.content.ComponentName;
import android.content.Intent;
import android.net.Uri;
import android.os.Bundle;
import android.provider.Settings;
import android.text.Editable;
import android.text.TextWatcher;
import android.view.Gravity;
import android.view.View;
import android.view.ViewGroup;
import android.widget.BaseAdapter;
import android.widget.EditText;
import android.widget.LinearLayout;
import android.widget.ListView;
import android.widget.PopupMenu;
import android.widget.TextView;

import java.util.ArrayList;
import java.util.List;

public class MainActivity extends BaseActivity {
    private static final int PICK = 5;
    private final String[] TABS = BuildConfig.OTOMATIK
            ? new String[]{"Sohbetler", "Aramalar", "Silinenler"}
            : new String[]{"Sohbetler", "Silinenler"};

    private final Rows rows = new Rows();
    private final TextView[] tabs = new TextView[TABS.length];
    private boolean onDeletedTab;
    private final Runnable refresh = () -> runOnUiThread(this::load);
    private LinearLayout setup;
    private TextView empty;
    private EditText search;
    private int tab;

    @Override protected void onCreate(Bundle b) {
        super.onCreate(b);
        if (b != null) tab = b.getInt("tab");
        LinearLayout root = Ui.box(this, LinearLayout.VERTICAL);
        int side = Ui.dp(this, 20);

        LinearLayout head = Ui.box(this, LinearLayout.HORIZONTAL);
        head.setGravity(Gravity.CENTER_VERTICAL);
        head.setPadding(side, Ui.dp(this, 12), Ui.dp(this, 8), Ui.dp(this, 4));
        head.addView(Ui.text(this, getString(R.string.app_name), 24, R.color.ink, true), Ui.lp(0, Ui.WRAP, 1));
        TextView menu = Ui.button(this, "⋮", R.color.bg, R.color.ink, this::menu);
        menu.setTextSize(22);
        menu.setContentDescription("Menü");
        head.addView(menu, Ui.lp(Ui.dp(this, 48), Ui.dp(this, 48), 0));
        root.addView(head);

        setup = Ui.box(this, LinearLayout.VERTICAL);
        setup.setBackground(Ui.shape(this, R.color.surface, 16));
        setup.setPadding(side, Ui.dp(this, 16), side, Ui.dp(this, 16));
        setup.addView(Ui.text(this, "Kayıt henüz başlamadı", 17, R.color.ink, true));
        TextView why = Ui.text(this, "Mesajları kaydedebilmem için bildirim erişimi gerekiyor. Listeden Sohbet Arşivi'ni aç.\n\n"
                + "\"Kısıtlanmış ayar\" uyarısı çıkarsa: uygulama bilgisine gir, sağ üstteki ⋮ menüsünden "
                + "\"Kısıtlanmış ayarlara izin ver\"i seç, sonra tekrar dene.", 14, R.color.muted, false);
        why.setPadding(0, Ui.dp(this, 6), 0, Ui.dp(this, 14));
        setup.addView(why);
        setup.addView(Ui.button(this, "Bildirim erişimini aç", R.color.accent, R.color.on_accent,
                v -> startActivity(new Intent(Settings.ACTION_NOTIFICATION_LISTENER_SETTINGS))));
        setup.addView(Ui.button(this, "Uygulama bilgisi", R.color.surface, R.color.accent,
                v -> startActivity(new Intent(Settings.ACTION_APPLICATION_DETAILS_SETTINGS, Uri.fromParts("package", getPackageName(), null)))));
        LinearLayout.LayoutParams sp = Ui.lp(Ui.MATCH, Ui.WRAP, 0);
        sp.setMargins(Ui.dp(this, 16), Ui.dp(this, 8), Ui.dp(this, 16), Ui.dp(this, 8));
        root.addView(setup, sp);

        search = new EditText(this);
        search.setHint("Kişi veya mesaj ara");
        search.setSingleLine(true);
        search.setTextSize(16);
        search.setTextColor(getColor(R.color.ink));
        search.setHintTextColor(getColor(R.color.muted));
        search.setBackground(Ui.shape(this, R.color.surface, 12));
        search.setPadding(Ui.dp(this, 16), 0, Ui.dp(this, 16), 0);
        search.addTextChangedListener(new TextWatcher() {
            @Override public void beforeTextChanged(CharSequence s, int a, int c, int d) {}
            @Override public void onTextChanged(CharSequence s, int a, int c, int d) {}
            @Override public void afterTextChanged(Editable s) { load(); }
        });
        LinearLayout.LayoutParams fp = Ui.lp(Ui.MATCH, Ui.dp(this, 48), 0);
        fp.setMargins(Ui.dp(this, 16), Ui.dp(this, 8), Ui.dp(this, 16), Ui.dp(this, 8));
        root.addView(search, fp);

        LinearLayout bar = Ui.box(this, LinearLayout.HORIZONTAL);
        bar.setPadding(Ui.dp(this, 12), 0, Ui.dp(this, 12), Ui.dp(this, 4));
        for (int i = 0; i < TABS.length; i++) {
            int n = i;
            tabs[i] = Ui.button(this, TABS[i], R.color.bg, R.color.muted, v -> { tab = n; load(); });
            bar.addView(tabs[i], Ui.lp(0, Ui.dp(this, 48), 1));
        }
        root.addView(bar);

        empty = Ui.text(this, "", 15, R.color.muted, false);
        empty.setGravity(Gravity.CENTER_HORIZONTAL);
        empty.setPadding(Ui.dp(this, 32), Ui.dp(this, 40), Ui.dp(this, 32), 0);
        root.addView(empty, Ui.lp(Ui.MATCH, Ui.WRAP, 0));

        ListView list = new ListView(this);
        list.setDivider(null);
        list.setAdapter(rows);
        list.setOnItemClickListener((p, v, i, id) -> open(rows.items.get(i)));
        root.addView(list, Ui.lp(Ui.MATCH, 0, 1));
        root.setFocusableInTouchMode(true);
        setContentView(root);
        Db.listen(refresh);
    }

    @Override protected void onSaveInstanceState(Bundle b) { super.onSaveInstanceState(b); b.putInt("tab", tab); }
    @Override protected void onDestroy() { Db.unlisten(refresh); super.onDestroy(); }

    @Override void onUnlocked() {
        setup.setVisibility(BuildConfig.OTOMATIK && !hasAccess() ? View.VISIBLE : View.GONE);
        load();
    }

    private boolean hasAccess() {
        String on = Settings.Secure.getString(getContentResolver(), "enabled_notification_listeners");
        if (on != null) for (String s : on.split(":")) {
            ComponentName c = ComponentName.unflattenFromString(s);
            if (c != null && c.getPackageName().equals(getPackageName())) return true;
        }
        return false;
    }

    private void load() {
        for (int i = 0; i < tabs.length; i++) {
            tabs[i].setTextColor(getColor(i == tab ? R.color.accent : R.color.muted));
            tabs[i].setSelected(i == tab);
        }
        Db db = Db.get(this);
        String q = search.getText().toString().trim();
        String name = TABS[tab];
        boolean callsTab = name.equals("Aramalar"), deletedTab = name.equals("Silinenler");
        onDeletedTab = deletedTab;
        List<Db.Item> base = deletedTab ? db.deleted() : callsTab ? db.calls() : db.chats();
        List<Db.Item> out = base;
        if (!q.isEmpty()) {
            String low = q.toLowerCase(Ui.TR);
            out = new ArrayList<>();
            for (Db.Item i : base)
                if (i.chat.toLowerCase(Ui.TR).contains(low) || (!name.equals("Sohbetler") && i.body.toLowerCase(Ui.TR).contains(low))) out.add(i);
            if (name.equals("Sohbetler")) out.addAll(db.search(q));
        }
        rows.items = out;
        rows.notifyDataSetChanged();
        empty.setVisibility(out.isEmpty() ? View.VISIBLE : View.GONE);
        empty.setText(!q.isEmpty() ? "\"" + q + "\" için kayıt yok."
                : callsTab ? "Kayıtlı arama yok. WhatsApp aramaların burada kişi ve süreyle listelenir."
                : deletedTab ? "Karşı tarafın sildiği mesajlar burada toplanır."
                : BuildConfig.OTOMATIK ? "Henüz kayıtlı sohbet yok. Yeni mesaj geldikçe dolar; eski bir sohbeti eklemek için WhatsApp'ta sohbeti dışa aktarıp bu uygulamayı seç."
                : "Henüz sohbet eklenmedi. WhatsApp'ta sohbeti aç, ⋮ › Diğer › Sohbeti dışa aktar de ve " + getString(R.string.app_name) + "'ı seç.");
    }

    private void open(Db.Item i) {
        startActivity(new Intent(this, ChatActivity.class).putExtra("chat", i.chatId).putExtra("name", i.chat).putExtra("at", i.id));
    }

    private void menu(View v) {
        PopupMenu m = new PopupMenu(this, v);
        m.getMenu().add(0, 1, 0, "Dışa aktarılan sohbeti ekle");
        m.getMenu().add(0, 2, 1, "Uygulama kilidi").setCheckable(true).setChecked(lockOn());
        m.getMenu().add(0, 3, 2, "Nasıl çalışır?");
        m.setOnMenuItemClickListener(i -> {
            if (i.getItemId() == 1) {
                App.keepUnlockedOnce = true;
                startActivityForResult(new Intent(Intent.ACTION_OPEN_DOCUMENT).addCategory(Intent.CATEGORY_OPENABLE).setType("*/*")
                        .putExtra(Intent.EXTRA_MIME_TYPES, new String[]{"text/plain", "application/zip"}), PICK);
            } else if (i.getItemId() == 2) {
                prefs().edit().putBoolean("kilit", !lockOn()).apply();
            } else help();
            return true;
        });
        m.show();
    }

    private void help() {
        String tam = "• Sana gelen mesajlar bildirim düştüğü anda kaydedilir. WhatsApp'tan silinse de burada kalır.\n\n"
                + "• Aramalar kişi, saat ve süreyle kaydedilir. Ses kaydı yapılmaz.\n\n"
                + "• Senin yazdıkların bildirim oluşturmaz. Sohbeti silmeden önce WhatsApp'ta ⋮ › Diğer › Sohbeti dışa aktar deyip "
                + getString(R.string.app_name) + "'ı seçersen iki tarafın mesajları da eklenir.\n\n"
                + "• Sessize alınmış ya da o an ekranda açık olan sohbetin bildirimi gelmeyebilir; bunlar da dışa aktarımla eklenir.\n\n"
                + "• Uygulamanın internet izni yoktur; kayıtlar telefondan çıkmaz. Uygulamayı silersen arşiv de silinir.";
        String gizli = "• Bir yazışmayı eklemek için WhatsApp'ta sohbeti aç, ⋮ › Diğer › Sohbeti dışa aktar de, \"Medyasız\"ı seç ve listeden "
                + getString(R.string.app_name) + "'ı seç.\n\n"
                + "• Aynı sohbeti sonra tekrar aktarırsan yalnızca yeni mesajlar eklenir, çift kayıt olmaz.\n\n"
                + "• Karşı tarafın sildiği mesajlar dışa aktarımda \"silindi\" diye görünür ve Silinenler sekmesinde toplanır.\n\n"
                + "• Uygulamanın internet izni yoktur; kayıtlar telefondan çıkmaz. Uygulamayı silersen kayıtlar da silinir.";
        new AlertDialog.Builder(this).setTitle("Nasıl çalışır?").setMessage(BuildConfig.OTOMATIK ? tam : gizli)
                .setPositiveButton("Tamam", null).show();
    }

    @Override protected void onActivityResult(int request, int result, Intent data) {
        super.onActivityResult(request, result, data);
        if (request == PICK) {
            App.keepUnlockedOnce = false;
            if (result == RESULT_OK && data != null && data.getData() != null)
                startActivity(new Intent(this, ImportActivity.class).setAction(Intent.ACTION_SEND)
                        .putExtra(Intent.EXTRA_STREAM, data.getData()).addFlags(Intent.FLAG_GRANT_READ_URI_PERMISSION));
        }
    }

    static String preview(Db.Item i) {
        String who = i.kind == Db.CALL ? "" : i.outgoing ? "Sen: " : i.group && !i.sender.isEmpty() ? i.sender + ": " : "";
        return who + i.body.replace('\n', ' ');
    }

    private final class Rows extends BaseAdapter {
        List<Db.Item> items = new ArrayList<>();

        @Override public int getCount() { return items.size(); }
        @Override public Object getItem(int i) { return items.get(i); }
        @Override public long getItemId(int i) { return items.get(i).id; }

        @Override public View getView(int pos, View v, ViewGroup parent) {
            MainActivity c = MainActivity.this;
            if (v == null) {
                LinearLayout row = Ui.box(c, LinearLayout.HORIZONTAL);
                row.setGravity(Gravity.CENTER_VERTICAL);
                row.setPadding(Ui.dp(c, 20), Ui.dp(c, 10), Ui.dp(c, 20), Ui.dp(c, 10));
                TextView face = Ui.text(c, "", 18, R.color.accent, true);
                face.setGravity(Gravity.CENTER);
                face.setBackground(Ui.shape(c, R.color.mine, 14));
                face.setImportantForAccessibility(View.IMPORTANT_FOR_ACCESSIBILITY_NO);
                row.addView(face, Ui.lp(Ui.dp(c, 46), Ui.dp(c, 46), 0));
                LinearLayout col = Ui.box(c, LinearLayout.VERTICAL);
                col.setPadding(Ui.dp(c, 14), 0, 0, 0);
                LinearLayout top = Ui.box(c, LinearLayout.HORIZONTAL);
                TextView name = Ui.text(c, "", 16, R.color.ink, true);
                Ui.oneLine(name);
                top.addView(name, Ui.lp(0, Ui.WRAP, 1));
                TextView time = Ui.text(c, "", 13, R.color.muted, false);
                time.setPadding(Ui.dp(c, 8), 0, 0, 0);
                top.addView(time);
                TextView line = Ui.text(c, "", 14, R.color.muted, false);
                Ui.oneLine(line);
                line.setPadding(0, Ui.dp(c, 2), 0, 0);
                col.addView(top);
                col.addView(line);
                row.addView(col, Ui.lp(0, Ui.WRAP, 1));
                row.setTag(new TextView[]{face, name, time, line});
                v = row;
            }
            TextView[] t = (TextView[]) v.getTag();
            Db.Item i = items.get(pos);
            t[0].setText(Ui.initial(i.chat));
            t[1].setText(i.chat);
            t[2].setText(Ui.shortTime(i.time));
            boolean red = i.deleted || i.body.startsWith("Cevapsız") && i.kind == Db.CALL;
            t[3].setText(i.deleted && !onDeletedTab ? "Silindi · " + preview(i) : preview(i));
            t[3].setTextColor(getColor(red ? R.color.danger : R.color.muted));
            return v;
        }
    }
}
