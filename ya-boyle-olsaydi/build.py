#!/usr/bin/env python3
"""'Herkes milyoner olsaydı?' videosunu derler: klipler + ElevenLabs sesi + grafikler + altyazı."""
import json, math, os, subprocess
from PIL import Image, ImageDraw, ImageFont, ImageFilter

ROOT = os.path.dirname(os.path.abspath(__file__))
os.chdir(ROOT)
W, H, FPS = 1920, 1080, 30
BUILD = "build"; os.makedirs(BUILD, exist_ok=True)
FB = "/usr/share/fonts/opentype/inter/InterDisplay-Black.otf"
FX = "/usr/share/fonts/opentype/inter/Inter-ExtraBold.otf"
FS = "/usr/share/fonts/opentype/inter/Inter-SemiBold.otf"
def font(p, s): return ImageFont.truetype(p, s)

def dur(f):
    return float(subprocess.check_output(["ffprobe", "-v", "error", "-show_entries", "format=duration", "-of", "csv=p=0", f]).decode())

def tr_upper(s):
    return s.replace("i", "İ").replace("ı", "I").upper()

# ---------------- audio timeline ----------------
ORDER = [("n1", 0.20), ("n2", 0.35), ("n3", 0.35), ("c1", 0.40), ("s1", 0.25), ("n5", 0.40), ("n6", 0.40), ("n7", 0.40)]
starts, t = {}, 0.0
for k, gap in ORDER:
    t += gap; starts[k] = t; t += dur(f"audio/{k}.mp3")
TOTAL = round(t + 1.6, 2)
def A(k, local=0.0): return starts[k] + local
print("audio starts", {k: round(v, 2) for k, v in starts.items()}, "total", TOTAL)

# ---------------- visual segments ----------------
FACE = ("[0:v]fps=30,split[a][b];[a]scale=1920:1080,boxblur=28:2,eq=brightness=-0.10:saturation=0.8[bg];"
        "[b]crop=560:720:360:0,scale=840:1080[fg];[bg][fg]overlay=(W-w)/2:0")
def bro(extra=""):  # b-roll 1280x720 -> 1920x1080
    return f"[0:v]fps=30,scale=1920:1080:flags=lanczos{extra}"
cuts = [  # (end_time, source, filter, source_offset, speed, reverse)
    (A("n1", 5.75), "clips/g1_kitchen.mp4", bro(), 0, 1.0, False),
    (A("n1", 8.45), "clips/w_smile.mp4", FACE, 1.6, 1.0, False),
    (A("n2", -0.05), "clips/w_shocked.mp4", FACE, 0.3, 1.0, False),
    (A("n2", 6.75), "clips/g3_showroom.mp4", bro(), 0, 1.0, False),
    (A("n3", -0.10), "clips/g2_office.mp4", bro(), 0.4, 1.0, False),
    (A("n3", 8.0), "clips/g4_market.mp4", bro(), 0, 1.0, False),
    (A("c1", -0.15), "clips/g4_market.mp4", bro(",boxblur=22:2,eq=brightness=-0.22"), 4.0, 0.9, False),  # MG talep/fiyat
    (A("n5", -0.15), "clips/g3_showroom.mp4", bro(",hflip,eq=brightness=-0.06"), 0, 0.75, False),  # dialogue
    (A("n5", 5.85), "clips/g2_office.mp4", bro(",boxblur=22:2,eq=brightness=-0.25:saturation=0.6"), 0, 1.0, False),  # personel
    (A("n5", 9.75), "clips/g4_market.mp4", bro(",boxblur=22:2,eq=brightness=-0.25:saturation=0.6"), 3.0, 1.0, False),  # fiyatlar
    (A("n6", -0.10), "clips/w_stressed.mp4", FACE, 0.0, 1.0, False),
    (A("n6", 5.30), "clips/w_thinking.mp4", FACE, 0.0, 1.0, False),
    (A("n6", 9.40), "clips/g1_kitchen.mp4", bro(",eq=saturation=0.55:brightness=-0.05"), 1.2, 0.85, False),
    (A("n7", -0.10), "clips/w_smile.mp4", FACE, 0.0, 1.0, True),
    (TOTAL, "clips/w_neutral.mp4", FACE, 0.0, 1.0, False),
]
segfiles, prev = [], 0.0
for i, (end, src, filt, off, speed, rev) in enumerate(cuts):
    d = round(end - prev, 3); prev = end
    need = d * speed
    avail = dur(src) - off
    pts = f"setpts={1/speed:.4f}*PTS"
    tail = f",{pts}"
    if need > avail:  # slow down to fill, then pad
        f = avail / need
        tail = f",setpts={1/(speed*f):.4f}*PTS"
    if rev: tail = ",reverse" + tail
    out = f"{BUILD}/seg{i:02d}.mp4"
    fc = filt + f"[v0];[v0]trim=start=0{tail},tpad=stop_mode=clone:stop_duration=3,trim=duration={d},setpts=PTS-STARTPTS,format=yuv420p[v]"
    subprocess.run(["ffmpeg", "-v", "error", "-y", "-ss", str(off), "-i", src, "-filter_complex", fc, "-map", "[v]",
                    "-r", "30", "-c:v", "libx264", "-preset", "veryfast", "-crf", "14", "-an", out], check=True)
    segfiles.append(out)
open(f"{BUILD}/list.txt", "w").write("".join(f"file '{os.path.basename(s)}'\n" for s in segfiles))
subprocess.run(["ffmpeg", "-v", "error", "-y", "-f", "concat", "-safe", "0", "-i", f"{BUILD}/list.txt", "-c", "copy", f"{BUILD}/base.mp4"], check=True)
SEGT = [0.0] + [c[0] for c in cuts]

# ---------------- captions (word-level) ----------------
words = []
for k, _ in ORDER:
    for w in json.load(open(f"audio/{k}.stt.json"))["words"]:
        if w["type"] == "word":
            words.append(dict(k=k, text=w["text"], s=A(k, w["start"]), e=A(k, w["end"])))
NUMFIX = {"10": "10", "2": "2", "50": "50"}
chunks, cur = [], []
for w in words:
    if w["k"] in ("c1", "s1"):  # dialogue -> bubbles
        continue
    if cur and (len(cur) >= 3 or w["k"] != cur[-1]["k"] or w["s"] - cur[-1]["e"] > 0.45 or cur[-1]["text"][-1] in ".,?!"):
        chunks.append(cur); cur = []
    cur.append(w)
if cur: chunks.append(cur)
for i, c in enumerate(chunks):
    c_end = c[-1]["e"] + 0.25
    if i + 1 < len(chunks): c_end = min(c_end, chunks[i + 1][0]["s"])
    for w in c: w["chunk_end"] = c_end
CAP_F = font(FB, 78)
def clean(t): return t.strip(".,!?")
def draw_caption(img, tt):
    for c in chunks:
        if c[0]["s"] <= tt < c[-1]["chunk_end"]:
            break
    else:
        return
    if starts["n7"] <= tt: return  # CTA has its own text
    d = ImageDraw.Draw(img)
    toks = [tr_upper(clean(w["text"])) for w in c]
    sp = 22
    widths = [d.textlength(x, font=CAP_F) for x in toks]
    total = sum(widths) + sp * (len(toks) - 1)
    x = (W - total) / 2; y = 880
    age = tt - c[0]["s"]
    pop = 1.0 if age > 0.12 else 0.0
    for w, tok, wd in zip(c, toks, widths):
        active = w["s"] <= tt < max(w["e"], w["s"] + 0.15)
        col = (255, 214, 0) if active else (255, 255, 255)
        dy = 0 if (active and pop) or not active else -6
        d.text((x, y + dy), tok, font=CAP_F, fill=col, stroke_width=9, stroke_fill=(0, 0, 0))
        x += wd + sp

# ---------------- graphics helpers ----------------
def ease(x): x = max(0.0, min(1.0, x)); return 1 - (1 - x) ** 3
def rounded(size, r, fill):
    im = Image.new("RGBA", size, (0, 0, 0, 0)); ImageDraw.Draw(im).rounded_rectangle([0, 0, size[0] - 1, size[1] - 1], r, fill=fill); return im
def shadowed(card, blur=18, off=10, alpha=120):
    sw, sh = card.size; pad = blur * 3
    out = Image.new("RGBA", (sw + pad * 2, sh + pad * 2), (0, 0, 0, 0))
    m = Image.new("RGBA", card.size, (0, 0, 0, alpha)); m.putalpha(card.getchannel("A").point(lambda v: alpha if v else 0))
    out.alpha_composite(m, (pad, pad + off)); out = out.filter(ImageFilter.GaussianBlur(blur))
    out.alpha_composite(card, (pad, pad)); return out, pad
def paste_alpha(img, card, xy, a):
    if a <= 0: return
    if a < 1:
        card = card.copy(); card.putalpha(card.getchannel("A").point(lambda v: int(v * a)))
    img.alpha_composite(card, (int(xy[0]), int(xy[1])))

# notification card
def make_notif():
    c = rounded((900, 170), 38, (245, 245, 247, 238)); d = ImageDraw.Draw(c)
    icon = rounded((96, 96), 24, (0, 150, 90, 255)); ImageDraw.Draw(icon).text((48, 48), "₺", font=font(FB, 64), fill="white", anchor="mm")
    c.alpha_composite(icon, (34, 37))
    d.text((152, 36), "BANKA", font=font(FX, 30), fill=(90, 90, 95))
    d.text((866, 36), "şimdi", font=font(FS, 28), fill=(140, 140, 145), anchor="ra")
    d.text((152, 80), "Hesabınıza +10.000.000 ₺ yatırıldı", font=font(FX, 40), fill=(20, 20, 22))
    return shadowed(c)
NOTIF, NOTIF_PAD = make_notif()

def make_bubble(who, text, color):
    f = font(FX, 50); fw = font(FB, 30)
    lines, line = [], ""
    for wd in text.split():
        test = (line + " " + wd).strip()
        if ImageDraw.Draw(Image.new("RGB", (1, 1))).textlength(test, font=f) > 860 and line: lines.append(line); line = wd
        else: line = test
    lines.append(line)
    h = 100 + 64 * len(lines)
    c = rounded((940, h), 40, (255, 255, 255, 245)); d = ImageDraw.Draw(c)
    tag = rounded((int(d.textlength(who, font=fw)) + 44, 50), 25, color); ImageDraw.Draw(tag).text((22, 25), who, font=fw, fill="white", anchor="lm")
    c.alpha_composite(tag, (36, 26))
    for i, ln in enumerate(lines): d.text((40, 92 + 64 * i), ln, font=f, fill=(15, 15, 18))
    return shadowed(c)
B1 = make_bubble("MÜŞTERİ", "Abi... dün bu araba 2 milyondu ya!", (220, 60, 50, 255))
B2 = make_bubble("SATICI", "Haklısın abi, ama şu an aynı arabayı isteyen 50 kişi var.", (40, 110, 220, 255))

def centered(d, xy, text, f, fill, stroke=0, sf=(0, 0, 0)):
    d.text(xy, text, font=f, fill=fill, anchor="mm", stroke_width=stroke, stroke_fill=sf)

def fmt_tl(v): return f"{int(v):,}".replace(",", ".") + " ₺"

# ---------------- per-frame overlays ----------------
def overlays(img, tt):
    d = ImageDraw.Draw(img)
    # hook title
    if tt < 2.6:
        a = ease(tt / 0.3) * (1 - ease((tt - 2.25) / 0.35))
        layer = Image.new("RGBA", (W, H), (0, 0, 0, 0)); ld = ImageDraw.Draw(layer)
        s = 1.0 + 0.04 * (1 - ease(tt / 0.4))
        centered(ld, (W / 2, 150), "HERKES MİLYONER OLSAYDI?", font(FB, int(104 * s)), (255, 214, 0), 12)
        paste_alpha(img, layer, (0, 0), a)
    # notification slide-in
    t0 = A("n1", 1.6)
    if t0 <= tt < SEGT[1]:
        p = ease((tt - t0) / 0.45); out = ease((tt - (SEGT[1] - 0.35)) / 0.35)
        y = -260 + 300 * p - 300 * out
        paste_alpha(img, NOTIF, ((W - NOTIF.width) / 2, y), 1)
    # "talep / fiyat" motion graphic
    s0, s1 = SEGT[6], SEGT[7]
    if s0 <= tt < s1:
        lt = tt - s0
        rows = [("PARA", "↑", (70, 220, 120), 0.0), ("ÜRÜN", "=", (240, 240, 240), 0.5), ("FİYAT", "↑↑", (255, 70, 60), 1.0)]
        for i, (lbl, sym, col, delay) in enumerate(rows):
            a = ease((lt - delay) / 0.35)
            if a <= 0: continue
            layer = Image.new("RGBA", (W, H), (0, 0, 0, 0)); ld = ImageDraw.Draw(layer)
            x = 380 + i * 580; y = 430 + 40 * (1 - a)
            centered(ld, (x, y), lbl, font(FB, 96), (255, 255, 255), 8)
            centered(ld, (x, y + 150), sym, font(FB, 150), col, 8)
            paste_alpha(img, layer, (0, 0), a)
    # dialogue bubbles
    if SEGT[7] <= tt < SEGT[8]:
        for (bub, pad), k, x, y in ((B1, "c1", 70, 90), (B2, "s1", W - 70 - 940, 470)):
            st = starts[k] - 0.1
            if tt >= st:
                p = ease((tt - st) / 0.3)
                paste_alpha(img, bub, (x - pad, y - pad + 40 * (1 - p)), p)
    # personel aranıyor
    if SEGT[8] <= tt < SEGT[9]:
        lt = tt - SEGT[8]
        a = ease(lt / 0.4)
        layer = Image.new("RGBA", (W, H), (0, 0, 0, 0)); ld = ImageDraw.Draw(layer)
        centered(ld, (W / 2, 200), "BİRKAÇ GÜN SONRA...", font(FB, 70), (255, 255, 255), 8)
        if lt > A("n5", 3.4) - SEGT[8]:
            b = ease((lt - (A("n5", 3.4) - SEGT[8])) / 0.3)
            sign = rounded((1100, 300), 30, (255, 214, 0, 255)); sd = ImageDraw.Draw(sign)
            sd.rounded_rectangle([14, 14, 1085, 285], 22, outline=(20, 20, 20), width=8)
            centered(sd, (550, 112), "PERSONEL", font(FB, 110), (20, 20, 20))
            centered(sd, (550, 218), "ARANIYOR", font(FB, 92), (200, 30, 30))
            sign = sign.rotate(-3 + 3 * (1 - b), expand=True, resample=Image.BICUBIC)
            layer.alpha_composite(sign, (int((W - sign.width) / 2), int(380 + 60 * (1 - b))))
        paste_alpha(img, layer, (0, 0), a)
    # price board
    if SEGT[9] <= tt < SEGT[10]:
        lt = tt - SEGT[9]
        items = [("EKMEK", 10, 45), ("SÜT", 35, 140), ("ARABA", 2_000_000, 6_500_000)]
        layer = Image.new("RGBA", (W, H), (0, 0, 0, 0)); ld = ImageDraw.Draw(layer)
        for i, (name, a0, a1) in enumerate(items):
            st = 0.15 + i * 0.45
            if lt < st: continue
            p = ease((lt - st) / 1.4)
            v = a0 + (a1 - a0) * p
            y = 260 + i * 200
            card = rounded((1300, 160), 30, (255, 255, 255, 240)); cd = ImageDraw.Draw(card)
            cd.text((50, 80), name, font=font(FB, 70), fill=(20, 20, 20), anchor="lm")
            cd.text((690, 80), fmt_tl(a0), font=font(FX, 50), fill=(140, 140, 140), anchor="rm")
            wline = cd.textlength(fmt_tl(a0), font=font(FX, 50))
            cd.line([(690 - wline, 82), (690, 82)], fill=(220, 40, 40), width=6)
            cd.text((1250, 80), fmt_tl(v), font=font(FB, 70), fill=(210, 30, 30), anchor="rm")
            ap = ease((lt - st) / 0.3)
            c2 = card.copy(); c2.putalpha(card.getchannel("A").point(lambda q: int(q * ap)))
            layer.alpha_composite(c2, (int((W - 1300) / 2 + 80 * (1 - ap)), y))
        img.alpha_composite(layer)
    # CTA
    if tt >= starts["n7"]:
        lt = tt - starts["n7"]
        a = ease(lt / 0.35)
        layer = Image.new("RGBA", (W, H), (0, 0, 0, 0)); ld = ImageDraw.Draw(layer)
        sc = 1 + 0.08 * (1 - ease(lt / 0.5))
        centered(ld, (W / 2, 150), "PEKİ SEN İLK GÜN", font(FB, int(100 * sc)), (255, 255, 255), 12)
        centered(ld, (W / 2, 270), "NE YAPARDIN?", font(FB, int(120 * sc)), (255, 214, 0), 12)
        if lt > 3.0:
            b = ease((lt - 3.0) / 0.3); bob = 10 * math.sin(lt * 6)
            pill = rounded((620, 120), 60, (230, 30, 30, 255)); pd = ImageDraw.Draw(pill)
            centered(pd, (310, 60), "YORUMLARA YAZ ↓", font(FB, 54), (255, 255, 255))
            layer.alpha_composite(pill, (int((W - 620) / 2), int(880 + bob + 40 * (1 - b))))
        paste_alpha(img, layer, (0, 0), a)

# ---------------- render ----------------
args = ["ffmpeg", "-v", "error", "-y", "-f", "rawvideo", "-pix_fmt", "rgb24", "-s", f"{W}x{H}", "-r", str(FPS), "-i", "-"]
voice = [k for k, _ in ORDER]
for k in voice: args += ["-i", f"audio/{k}.mp3"]
sfx = [("notif", A("n1", 1.6), 0.9), ("cash", A("n1", 6.9), 0.6), ("whoosh", SEGT[2] - 0.25, 0.7), ("whoosh", SEGT[3] - 0.25, 0.5),
       ("riser", SEGT[6] - 2.6, 0.45), ("whoosh", SEGT[7] - 0.25, 0.5), ("cash", SEGT[9] + 0.3, 0.5), ("whoosh", SEGT[10] - 0.25, 0.5),
       ("whoosh", starts["n7"] - 0.3, 0.6)]
for n, _, _ in sfx: args += ["-i", f"sfx/{n}.mp3"]
args += ["-i", "sfx/music.mp3"]
fc, labels, idx = [], [], 1
for k in voice:
    ms = int(starts[k] * 1000); fc.append(f"[{idx}:a]aresample=44100,adelay={ms}|{ms},volume=1.0[v{idx}]"); labels.append(f"[v{idx}]"); idx += 1
fc.append("".join(labels) + f"amix=inputs={len(labels)}:normalize=0,asplit=2[voice][sc]")
sl = []
for n, st, vol in sfx:
    ms = int(max(0, st) * 1000); fc.append(f"[{idx}:a]aresample=44100,adelay={ms}|{ms},volume={vol}[s{idx}]"); sl.append(f"[s{idx}]"); idx += 1
fc.append(f"[{idx}:a]aresample=44100,volume=0.30,afade=t=out:st={TOTAL-2.5}:d=2.5[mus]")
fc.append("[mus][sc]sidechaincompress=threshold=0.03:ratio=6:attack=20:release=400[duck]")
fc.append("[voice][duck]" + "".join(sl) + f"amix=inputs={2+len(sl)}:normalize=0,alimiter=limit=0.95,atrim=0:{TOTAL}[aout]")
args += ["-filter_complex", ";".join(fc), "-map", "0:v", "-map", "[aout]", "-c:v", "libx264", "-preset", "medium", "-crf", "17",
         "-pix_fmt", "yuv420p", "-c:a", "aac", "-b:a", "192k", "-movflags", "+faststart", "-t", str(TOTAL), "out/ya_boyle_olsaydi_herkes_milyoner.mp4"]
os.makedirs("out", exist_ok=True)
enc = subprocess.Popen(args, stdin=subprocess.PIPE)
dec = subprocess.Popen(["ffmpeg", "-v", "error", "-i", f"{BUILD}/base.mp4", "-f", "rawvideo", "-pix_fmt", "rgb24", "-"], stdout=subprocess.PIPE)
n = int(round(TOTAL * FPS))
for i in range(n):
    raw = dec.stdout.read(W * H * 3)
    if len(raw) < W * H * 3: raw = last
    last = raw
    tt = i / FPS
    img = Image.frombytes("RGB", (W, H), raw).convert("RGBA")
    overlays(img, tt)
    draw_caption(img, tt)
    enc.stdin.write(img.convert("RGB").tobytes())
enc.stdin.close(); enc.wait(); dec.kill()
print("done", TOTAL)
