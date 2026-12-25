package kisisel.sohbetarsivi;

import android.app.AlertDialog;
import android.content.ClipData;
import android.content.ClipboardManager;
import android.os.Bundle;
import android.view.Gravity;
import android.view.View;
import android.view.ViewGroup;
import android.widget.BaseAdapter;
import android.widget.LinearLayout;
import android.widget.ListView;
import android.widget.TextView;
import android.widget.Toast;

import java.util.ArrayList;
import java.util.List;

public class ChatActivity extends BaseActivity {
    private final Bubbles bubbles = new Bubbles();
    private final Runnable refresh = () -> runOnUiThread(this::load);
    private ListView list;
    private long chat, target;

    @Override protected void onCreate(Bundle b) {
        super.onCreate(b);
        chat = getIntent().getLongExtra("chat", -1);
        target = b == null ? getIntent().getLongExtra("at", -1) : -1;
        String name = getIntent().getStringExtra("name");

        LinearLayout root = Ui.box(this, LinearLayout.VERTICAL);
        LinearLayout head = Ui.box(this, LinearLayout.HORIZONTAL);
        head.setGravity(Gravity.CENTER_VERTICAL);
        head.setPadding(Ui.dp(this, 4), Ui.dp(this, 8), Ui.dp(this, 8), Ui.dp(this, 8));
        TextView back = Ui.button(this, "‹", R.color.bg, R.color.ink, v -> finish());
        back.setTextSize(28);
        back.setContentDescription("Geri");
        head.addView(back, Ui.lp(Ui.dp(this, 48), Ui.dp(this, 48), 0));
        TextView title = Ui.text(this, name, 19, R.color.ink, true);
        Ui.oneLine(title);
        head.addView(title, Ui.lp(0, Ui.WRAP, 1));
        head.addView(Ui.button(this, "Sil", R.color.bg, R.color.danger, v -> new AlertDialog.Builder(this)
                .setTitle("Arşivden silinsin mi?")
                .setMessage(name + " ile olan bütün kayıtlar bu uygulamadan kalıcı olarak silinir. WhatsApp etkilenmez.")
                .setNegativeButton("Vazgeç", null)
                .setPositiveButton("Sil", (d, w) -> { Db.get(this).deleteChat(chat); finish(); }).show()));
        root.addView(head);

        list = new ListView(this);
        list.setDivider(null);
        list.setSelector(android.R.color.transparent);
        list.setPadding(0, Ui.dp(this, 4), 0, Ui.dp(this, 16));
        list.setClipToPadding(false);
        list.setAdapter(bubbles);
        list.setOnItemLongClickListener((p, v, i, id) -> {
            getSystemService(ClipboardManager.class).setPrimaryClip(ClipData.newPlainText("mesaj", bubbles.items.get(i).body));
            Toast.makeText(this, "Kopyalandı", Toast.LENGTH_SHORT).show();
            return true;
        });
        root.addView(list, Ui.lp(Ui.MATCH, 0, 1));
        setContentView(root);
        Db.listen(refresh);
    }

    @Override protected void onDestroy() { Db.unlisten(refresh); super.onDestroy(); }
    @Override void onUnlocked() { load(); }

    private void load() {
        boolean atEnd = bubbles.items.isEmpty() || list.getLastVisiblePosition() >= bubbles.items.size() - 1;
        bubbles.items = Db.get(this).messages(chat);
        bubbles.notifyDataSetChanged();
        int go = atEnd ? bubbles.items.size() - 1 : -1;
        if (target >= 0) {
            for (int i = 0; i < bubbles.items.size(); i++) if (bubbles.items.get(i).id == target) go = i;
            target = -1;
        }
        if (go >= 0) list.setSelection(go);
    }

    private final class Bubbles extends BaseAdapter {
        List<Db.Item> items = new ArrayList<>();

        @Override public int getCount() { return items.size(); }
        @Override public Object getItem(int i) { return items.get(i); }
        @Override public long getItemId(int i) { return items.get(i).id; }

        @Override public View getView(int pos, View v, ViewGroup parent) {
            ChatActivity c = ChatActivity.this;
            if (v == null) {
                LinearLayout row = Ui.box(c, LinearLayout.VERTICAL);
                row.setPadding(Ui.dp(c, 12), Ui.dp(c, 3), Ui.dp(c, 12), Ui.dp(c, 3));
                TextView day = Ui.text(c, "", 13, R.color.muted, true);
                day.setPadding(0, Ui.dp(c, 14), 0, Ui.dp(c, 8));
                LinearLayout.LayoutParams dp = Ui.lp(Ui.WRAP, Ui.WRAP, 0);
                dp.gravity = Gravity.CENTER_HORIZONTAL;
                row.addView(day, dp);
                LinearLayout box = Ui.box(c, LinearLayout.VERTICAL);
                box.setPadding(Ui.dp(c, 14), Ui.dp(c, 8), Ui.dp(c, 14), Ui.dp(c, 8));
                TextView who = Ui.text(c, "", 13, R.color.accent, true);
                TextView body = Ui.text(c, "", 16, R.color.ink, false);
                body.setMaxWidth(getResources().getDisplayMetrics().widthPixels * 3 / 4);
                TextView foot = Ui.text(c, "", 12, R.color.muted, false);
                foot.setPadding(0, Ui.dp(c, 2), 0, 0);
                box.addView(who); box.addView(body); box.addView(foot);
                row.addView(box, Ui.lp(Ui.WRAP, Ui.WRAP, 0));
                row.setTag(new View[]{day, box, who, body, foot});
                v = row;
            }
            View[] t = (View[]) v.getTag();
            Db.Item i = items.get(pos);
            boolean newDay = pos == 0 || !Ui.sameDay(items.get(pos - 1).time, i.time);
            t[0].setVisibility(newDay ? View.VISIBLE : View.GONE);
            ((TextView) t[0]).setText(Ui.day(i.time));
            boolean call = i.kind == Db.CALL;
            LinearLayout.LayoutParams lp = (LinearLayout.LayoutParams) t[1].getLayoutParams();
            lp.gravity = call ? Gravity.CENTER_HORIZONTAL : i.outgoing ? Gravity.END : Gravity.START;
            t[1].setLayoutParams(lp);
            t[1].setBackground(Ui.shape(c, i.deleted ? R.color.danger_bg : i.outgoing && !call ? R.color.mine : R.color.surface, 16));
            t[2].setVisibility(i.group && !i.outgoing && !i.sender.isEmpty() ? View.VISIBLE : View.GONE);
            ((TextView) t[2]).setText(i.sender);
            ((TextView) t[3]).setText(i.body);
            ((TextView) t[3]).setTextColor(getColor(call && i.body.startsWith("Cevapsız") ? R.color.danger : R.color.ink));
            ((TextView) t[4]).setText(Ui.clock(i.time) + (i.deleted ? " · WhatsApp'ta silindi" : ""));
            ((TextView) t[4]).setTextColor(getColor(i.deleted ? R.color.danger : R.color.muted));
            return v;
        }
    }
}
