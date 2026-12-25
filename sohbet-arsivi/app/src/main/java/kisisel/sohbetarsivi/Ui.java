package kisisel.sohbetarsivi;

import android.content.Context;
import android.graphics.Typeface;
import android.graphics.drawable.GradientDrawable;
import android.graphics.drawable.RippleDrawable;
import android.content.res.ColorStateList;
import android.text.TextUtils;
import android.util.TypedValue;
import android.view.Gravity;
import android.view.View;
import android.view.ViewGroup;
import android.widget.LinearLayout;
import android.widget.TextView;

import java.text.SimpleDateFormat;
import java.util.Calendar;
import java.util.Date;
import java.util.Locale;

/** Ekranların ortak küçük parçaları. */
final class Ui {
    static final Locale TR = new Locale("tr", "TR");
    static final int MATCH = ViewGroup.LayoutParams.MATCH_PARENT, WRAP = ViewGroup.LayoutParams.WRAP_CONTENT;

    private Ui() {}

    static int dp(Context c, float v) { return Math.round(v * c.getResources().getDisplayMetrics().density); }

    static TextView text(Context c, CharSequence s, float sp, int color, boolean bold) {
        TextView t = new TextView(c);
        t.setText(s);
        t.setTextSize(TypedValue.COMPLEX_UNIT_SP, sp);
        t.setTextColor(c.getColor(color));
        if (bold) t.setTypeface(Typeface.create("sans-serif-medium", Typeface.NORMAL));
        return t;
    }

    static GradientDrawable shape(Context c, int color, float radius) {
        GradientDrawable g = new GradientDrawable();
        g.setColor(c.getColor(color));
        g.setCornerRadius(dp(c, radius));
        return g;
    }

    static TextView button(Context c, String s, int bg, int fg, View.OnClickListener l) {
        TextView t = text(c, s, 15, fg, true);
        t.setGravity(Gravity.CENTER);
        t.setMinHeight(dp(c, 48));
        t.setPadding(dp(c, 16), 0, dp(c, 16), 0);
        t.setBackground(new RippleDrawable(ColorStateList.valueOf(0x22888888), shape(c, bg, 12), null));
        t.setOnClickListener(l);
        t.setAccessibilityDelegate(new View.AccessibilityDelegate() {
            @Override public void onInitializeAccessibilityNodeInfo(View v, android.view.accessibility.AccessibilityNodeInfo i) {
                super.onInitializeAccessibilityNodeInfo(v, i);
                i.setClassName("android.widget.Button");
            }
        });
        return t;
    }

    static LinearLayout box(Context c, int orientation) {
        LinearLayout l = new LinearLayout(c);
        l.setOrientation(orientation);
        return l;
    }

    static LinearLayout.LayoutParams lp(int w, int h, float weight) { return new LinearLayout.LayoutParams(w, h, weight); }

    static void oneLine(TextView t) { t.setSingleLine(true); t.setEllipsize(TextUtils.TruncateAt.END); }

    static String clock(long t) { return new SimpleDateFormat("HH:mm", TR).format(new Date(t)); }

    static String day(long t) {
        Calendar a = Calendar.getInstance(), b = Calendar.getInstance();
        b.setTimeInMillis(t);
        if (sameDay(a, b)) return "Bugün";
        int year = a.get(Calendar.YEAR);
        a.add(Calendar.DAY_OF_YEAR, -1);
        if (sameDay(a, b)) return "Dün";
        return new SimpleDateFormat(b.get(Calendar.YEAR) == year ? "d MMMM" : "d MMMM yyyy", TR).format(new Date(t));
    }

    /** Liste satırı için: bugünse saat, değilse gün. */
    static String shortTime(long t) { String d = day(t); return d.equals("Bugün") ? clock(t) : d; }

    static boolean sameDay(long x, long y) {
        Calendar a = Calendar.getInstance(), b = Calendar.getInstance();
        a.setTimeInMillis(x); b.setTimeInMillis(y);
        return sameDay(a, b);
    }

    private static boolean sameDay(Calendar a, Calendar b) {
        return a.get(Calendar.YEAR) == b.get(Calendar.YEAR) && a.get(Calendar.DAY_OF_YEAR) == b.get(Calendar.DAY_OF_YEAR);
    }

    static String initial(String name) {
        int cp = name.codePoints().filter(Character::isLetterOrDigit).findFirst().orElse('#');
        return new String(Character.toChars(cp)).toUpperCase(TR);
    }
}
