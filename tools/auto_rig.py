"""Parça sayfasından otomatik kukla tanımı çıkarır.

Her parçayı tam (tek parça) görselde şablon eşleştirmeyle arar (ölçek + konum),
parçanın rolünü konumundan anlar (gövde, kafa, bacaklar, kuyruk, kulak, kanat),
pivotları ebeveyne en yakın noktadan seçer ve Unity'nin okuduğu rigdef.json'u yazar.

Kullanım: python3 tools/auto_rig.py <tür: cow|sheep|chicken|goose|dog> <tam.png> <parcalar.png> <çıkış_klasörü> <ad> [önizleme.png]
"""
import json
import sys
import numpy as np
from PIL import Image
from scipy import ndimage
from scipy.signal import fftconvolve

sys.path.insert(0, __file__.rsplit('/', 1)[0])
from art_prep import clean  # noqa: E402

HEIGHT = {'cow': 1.45, 'sheep': 0.95, 'chicken': 0.45, 'goose': 0.75, 'dog': 0.8}


def rgba(path):
    return clean(np.array(Image.open(path).convert('RGBA'))).astype(np.float32) / 255.0


def resize(a, s):
    h, w = a.shape[:2]
    im = Image.fromarray((np.clip(a, 0, 1) * 255).astype(np.uint8), 'RGBA')
    return np.array(im.resize((max(2, round(w * s)), max(2, round(h * s))), Image.BILINEAR)).astype(np.float32) / 255.0


def feat(a):
    """Premultiplied renk + alfa + parlaklık kenarları (koyu hayvanlarda bacak/toynak ayrımı için)."""
    al = a[..., 3:4]
    rgb = a[..., :3] * al
    lum = rgb.mean(axis=2)
    g = np.hypot(ndimage.sobel(lum, 0), ndimage.sobel(lum, 1))[..., None] * 1.5
    return np.concatenate([rgb, al, g], axis=2)


def score_map(full_f, part):
    """Maskeli kare fark haritası (her sol-üst konum için, düşük = iyi)."""
    tf = feat(part)
    m = part[..., 3] > 0.5
    H, W = full_f.shape[:2]
    h, w = m.shape
    if m.sum() < 20 or h >= H or w >= W:
        return None
    M = m.astype(np.float32)
    score = np.zeros((H - h + 1, W - w + 1), np.float32)
    for c in range(full_f.shape[2]):
        I = full_f[..., c]
        T = tf[..., c] * M
        a = fftconvolve(I * I, M[::-1, ::-1], mode='valid')
        b = fftconvolve(I, T[::-1, ::-1], mode='valid')
        score += (a - 2 * b + (T * T).sum()) * (2.0 if c == 3 else 1.5 if c == 4 else 1.0)
    return score / M.sum()


def iou(a, b):
    ax, ay, aw, ah = a; bx, by, bw, bh = b
    ix = max(0, min(ax + aw, bx + bw) - max(ax, bx)); iy = max(0, min(ay + ah, by + bh) - max(ay, by))
    inter = ix * iy
    return inter / max(1e-6, aw * ah + bw * bh - inter)


def locate(full, part, scales, taken=(), d=2, accept=None):
    """Verilen ölçeklerde en iyi konum; alınmış kutularla çok örtüşen ya da kurala uymayan konumlar atlanır."""
    full_d = feat(resize(full, 1 / d))
    best = None
    for s in scales:
        p = resize(part, s / d)
        sm = score_map(full_d, p)
        if sm is None:
            continue
        h, w = p.shape[:2]
        flat = np.argsort(sm, axis=None)[:20000]
        for idx in flat:
            y, x = np.unravel_index(idx, sm.shape)
            box = (x * d, y * d, w * d, h * d)
            if any(iou(box, tb) > 0.35 for tb in taken):
                continue
            if accept is not None and not accept(box):
                continue
            if best is None or sm[y, x] < best[3]:
                best = (s, x * d, y * d, float(sm[y, x]))
            break
    return best


def foot_ranges(fa, ground, n):
    """Zemine değen ayak gruplarının x aralıkları; birleşmiş olanlar bölünür."""
    band = fa[max(0, ground - 30):ground + 1].any(0)
    xs = np.nonzero(band)[0]
    groups = [(g[0], g[-1]) for g in np.split(xs, np.where(np.diff(xs) > 4)[0] + 1) if g[-1] - g[0] > 6]
    while len(groups) < n and groups:
        i = max(range(len(groups)), key=lambda k: groups[k][1] - groups[k][0])
        a, b = groups[i]
        m = (a + b) / 2
        groups[i:i + 1] = [(a, m), (m, b)]
    while len(groups) > n:
        i = min(range(len(groups) - 1), key=lambda k: groups[k + 1][0] - groups[k][1])
        groups[i:i + 2] = [(groups[i][0], groups[i + 1][1])]
    return sorted(groups)


# Türe göre bağlanma noktaları: (referans kutuya göre oran), parçanın kendi pivotu (parça boyutuna oran)
ANCHORS = {
    'cow':   {'tail': (0.05, 0.18), 'tail_pivot': (0.75, 0.04), 'ear_n': (0.28, 0.38), 'ear_f': (0.74, 0.35), 'ear_pivot': (0.85, 0.5)},
    'sheep': {'tail': (0.29, 0.34), 'tail_pivot': (0.8, 0.14), 'ear_n': (0.45, 0.22), 'ear_f': (0.55, 0.18), 'ear_pivot': (0.42, 0.08)},
    'dog':   {'tail': (0.06, 0.14), 'tail_pivot': (0.85, 0.85), 'ear_n': (0.45, 0.15), 'ear_f': (0.58, 0.1), 'ear_pivot': (0.5, 0.1)},
    'chicken': {'tail': (0.07, 0.39), 'tail_pivot': (0.79, 0.9), 'wing': (0.68, 0.13), 'wing_pivot': (0.9, 0.22)},
    'goose': {'tail': (0.06, 0.3), 'tail_pivot': (0.85, 0.6), 'wing': (0.7, 0.2), 'wing_pivot': (0.9, 0.25)},
}


def components(sheet):
    lab, n = ndimage.label(sheet[..., 3] > 0)
    out = []
    for i, sl in enumerate(ndimage.find_objects(lab)):
        ys, xs = sl
        mask = lab[sl] == i + 1
        if mask.sum() < 1500:
            continue
        crop = sheet[sl].copy()
        crop[..., 3] *= mask
        out.append({'box': (xs.start, ys.start, xs.stop - xs.start, ys.stop - ys.start), 'img': crop, 'mask': mask, 'area': int(mask.sum())})
    return out


def run(kind, full_path, parts_path, out_dir, name, preview=None):
    full = rgba(full_path)
    sheet_u8 = clean(np.array(Image.open(parts_path).convert('RGBA')))
    sheet = sheet_u8.astype(np.float32) / 255.0
    parts = components(sheet)
    fa = full[..., 3] > 0.5
    ys, xs = np.nonzero(fa)
    top, ground, cx = ys.min(), ys.max(), (xs.min() + xs.max()) / 2

    parts.sort(key=lambda p: -p['area'])
    bird = kind in ('chicken', 'goose')
    H = ground - top
    body = parts[0]
    body['role'] = 'body'
    rest = parts[1:]
    # Şekle göre ön sınıflandırma: bacaklar uzun-ince ve dolgun, kulaklar küçük
    for p in rest:
        w, h = p['box'][2], p['box'][3]
        p['aspect'] = h / w
        p['fill'] = p['area'] / (w * h)
    nlegs = 2 if bird else 4
    SH = sheet.shape[0]
    # bacaklar sayfanın alt sırasında, uzun ve dolgun parçalar
    cand = [p for p in rest if p['aspect'] >= 1.2 and p['area'] >= 0.05 * body['area'] and p['box'][1] + p['box'][3] / 2 > 0.55 * SH]
    legs = sorted(cand, key=lambda p: -p['area'] * p['fill'])[:nlegs]
    others = [p for p in rest if p not in legs]

    def place(p, scales, taken, accept=None):
        rr = locate(full, p['img'], scales, taken, accept=accept)
        p['s'], p['fx'], p['fy'], p['score'] = rr if rr else (scales[len(scales) // 2], 0, 0, 9.0)
        w, h = p['box'][2], p['box'][3]
        p['fbox'] = (p['fx'], p['fy'], w * p['s'], h * p['s'])
        p['fc'] = (p['fx'] + w * p['s'] / 2, p['fy'] + h * p['s'] / 2)

    # 1) Kafa: sayfada sağ üstteki büyük parça (ChatGPT sayfalarında hep böyle)
    bigs = [p for p in others if p['area'] >= 0.12 * body['area']]
    head = max(bigs, key=lambda p: (p['box'][0] + p['box'][2] / 2) - (p['box'][1] + p['box'][3] / 2)) if bigs else None
    # 2) Ortak ölçek: gövde ve kafanın serbest eşleşmelerinden daha iyi olanı
    # Beklenen ölçek: gövde genelde tam görselin genişliğinin ~%65'i kadardır; arama ±%22 ile sınırlanır
    s_est = 0.65 * (xs.max() - xs.min()) / body['box'][2]
    def free(p):
        r0 = locate(full, p['img'], np.arange(s_est * 0.78, s_est * 1.22 + 0.001, 0.03), d=4)
        return locate(full, p['img'], np.arange(r0[0] - 0.04, r0[0] + 0.041, 0.01)) if r0 else None
    fb = free(body)
    fh = free(head) if head else None
    sg = fb[0] if (fh is None or fb[3] <= fh[3]) else fh[0]
    sc = np.arange(sg - 0.03, sg + 0.031, 0.01)
    place(body, sc, [])
    bb = body['fbox']
    if head:
        head['role'] = 'neck' if bird else 'head'
        others.remove(head)
        hmin = bb[0] + (0.62 if bird else 0.95) * bb[2]
        place(head, sc, [], lambda b: b[0] + b[2] / 2 > hmin and b[1] < top + 0.45 * H)
        hx, hy, hw, hh = head['fbox']
        overlap = 0.10 if bird else 0.18
        if head['score'] >= 9:  # eşleşme yoksa: gövdenin ön-üstüne
            hx, hy = bb[0] + bb[2] - overlap * hw, bb[1] - 0.35 * hh
            head['fx'], head['fy'] = hx, hy
        dx = min(0.0, (bb[0] + bb[2] - overlap * hw) - hx)
        head['fx'] += dx
        head['fy'] += 0.03 * H
        head['fbox'] = (head['fx'], head['fy'], hw, hh)
        head['fc'] = (head['fx'] + hw / 2, head['fy'] + hh / 2)
        head['score'] = 0

    # 3) Bacaklar: tam görseldeki ayak izlerine (zemindeki gruplar) göre
    feet = foot_ranges(fa, ground, nlegs)
    s = sg
    if bird:
        order_legs = sorted(legs, key=lambda p: p['box'][0])
    else:  # en geniş iki bacak arka bacaktır (uyluk/diz)
        wide = sorted(legs, key=lambda p: -p['box'][2])
        hind, fore = wide[:2], wide[2:]
        order_legs = sorted(hind, key=lambda p: p['box'][0]) + sorted(fore, key=lambda p: p['box'][0])
    for p, (fx0, fx1) in zip(order_legs, feet):
        m = p['mask']
        h, w = m.shape
        cols = np.nonzero(m[int(h * 0.88):].any(0))[0]
        hoof_cx = (cols.min() + cols.max()) / 2 if len(cols) else w / 2
        p['s'] = s
        p['fx'] = (fx0 + fx1) / 2 - hoof_cx * s
        p['fy'] = ground - h * s
        p['fbox'] = (p['fx'], p['fy'], w * s, h * s)
        p['fc'] = (p['fx'] + w * s / 2, p['fy'] + h * s / 2)
        p['score'] = 0
    if bird:
        for i, p in enumerate(order_legs):
            p['role'] = 'leg_f' if i == 0 else 'leg_n'
    else:
        back, front = order_legs[:2], order_legs[2:]
        if len(back) == 2:
            back[0]['role'], back[1]['role'] = 'leg_bf', 'leg_bn'
        if len(front) == 2:
            front[0]['role'], front[1]['role'] = 'leg_fn', 'leg_ff'

    # 4) Kalanlar türe göre sabit bağlanma noktalarına
    A = ANCHORS[kind]
    def put(p, anchor_rel, ref_box, pivot_rel):
        m = p['mask']; h, w = m.shape
        p['s'] = s
        p['pivot_rel'] = pivot_rel
        tx = ref_box[0] + anchor_rel[0] * ref_box[2]
        ty = ref_box[1] + anchor_rel[1] * ref_box[3]
        p['fx'] = tx - pivot_rel[0] * w * s
        p['fy'] = ty - pivot_rel[1] * h * s
        p['fbox'] = (p['fx'], p['fy'], w * s, h * s)
        p['fc'] = (p['fx'] + w * s / 2, p['fy'] + h * s / 2)
        p['score'] = 0
    rem = sorted(others, key=lambda q: -q['area'])
    ears = []
    if not bird and head:
        small = [p for p in rem if p['area'] < 0.5 * head['area']]
        best = None
        for i in range(len(small)):
            for j in range(i + 1, len(small)):
                a, b = small[i], small[j]
                d = abs(np.log(a['area'] / b['area'])) + abs(np.log(a['aspect'] / b['aspect']))
                if best is None or d < best[0]:
                    best = (d, a, b)
        if best:
            ears = [best[1], best[2]]
        if '--debug' in sys.argv:
            print('  small', [(q['box'], q['area']) for q in small], 'head area', head['area'])
    nonear = [p for p in rem if p not in ears]
    if bird:
        # kanat: daha yatay olan; kuyruk: diğeri
        nonear.sort(key=lambda q: q['box'][3] / q['box'][2])
        if nonear:
            nonear[0]['role'] = 'wing'; put(nonear[0], A['wing'], bb, A['wing_pivot'])
        for q in nonear[1:]:
            q['role'] = 'tail'; put(q, A['tail'], bb, A['tail_pivot'])
    else:
        for q in nonear:
            q['role'] = 'tail'; put(q, A['tail'], bb, A['tail_pivot'])
        for i, q in enumerate(ears):
            q['role'] = 'ear'; q['near'] = i == 0
            if head:
                put(q, A['ear_n'] if i == 0 else A['ear_f'], head['fbox'], A['ear_pivot'])

    used = [body] + [p for p in rest if p.get('role')]
    s_med = float(np.median([p['s'] for p in used]))

    def parent_of(p):
        if p is body:
            return None
        if p.get('role') == 'ear' and head:
            return head
        return body

    def centroid(p):
        yy, xx = np.nonzero(p['mask'])
        return p['fx'] + xx.mean() * p['s'], p['fy'] + yy.mean() * p['s']

    def pivot(p):
        par = parent_of(p)
        yy, xx = np.nonzero(p['mask'])
        if 'pivot_rel' in p:
            h, w = p['mask'].shape
            return p['pivot_rel'][0] * w, p['pivot_rel'][1] * h
        if p['role'].startswith('leg'):
            h, w = p['mask'].shape
            top = np.nonzero(p['mask'][: max(2, int(h * 0.08))].any(0))[0]
            return ((top.min() + top.max()) / 2 if len(top) else w / 2), h * 0.07
        if par is None:
            return xx.mean(), yy.mean()
        px, py = centroid(par)
        wx, wy = p['fx'] + xx * p['s'], p['fy'] + yy * p['s']
        i = np.argmin((wx - px) ** 2 + (wy - py) ** 2)
        lx, ly = xx[i], yy[i]
        mx, my = xx.mean(), yy.mean()
        return lx + (mx - lx) * 0.12, ly + (my - ly) * 0.12

    order = {'leg_ff': 0, 'leg_bf': 0, 'leg_f': 0, 'tail': 2 if not bird else 1, 'body': 3 if not bird else 2,
             'leg_fn': 4, 'leg_bn': 4, 'leg_n': 3, 'wing': 4, 'head': 5, 'neck': 5}
    Hs = sheet.shape[0]
    by_id = {}
    out_parts = []
    for k, p in enumerate(used):
        p['name'] = p['role'] if p['role'] not in ('ear',) else ('ear_n' if p.get('near') else 'ear_f')
        if p['name'] in by_id:
            p['name'] += str(k)
        by_id[p['name']] = p
        pvx, pvy = pivot(p)
        p['pivot'] = (pvx, pvy)
        p['target'] = (p['fx'] + pvx * p['s'], p['fy'] + pvy * p['s'])
    for p in used:
        par = parent_of(p)
        tx, ty = (p['target'][0] - cx) / s_med, (ground - p['target'][1]) / s_med
        if par is not None:
            ptx, pty = (par['target'][0] - cx) / s_med, (ground - par['target'][1]) / s_med
            ox, oy = tx - ptx, ty - pty
        else:
            ox, oy = tx, ty
        x, y, w, h = p['box']
        o = 1 if p['role'] == 'ear' and not p.get('near') else 6 if p['role'] == 'ear' else order.get(p['role'], 3)
        out_parts.append({'name': p['name'], 'parent': par['name'] if par is not None else '', 'role': p['role'],
                          'x': x, 'y': Hs - (y + h), 'w': w, 'h': h, 'px': round(p['pivot'][0], 1), 'py': round(h - p['pivot'][1], 1),
                          'ox': round(ox, 1), 'oy': round(oy, 1), 'order': o})
    ppu = (ground - top) / s_med / HEIGHT[kind]
    rig = {'texture': f'Art/Animals/{name}_parca', 'ppu': round(ppu, 1), 'parts': out_parts}
    Image.fromarray(sheet_u8).save(f'{out_dir}/{name}_parca.png', optimize=True)
    with open(f'{out_dir}/{name}_rigdef.json', 'w') as f:
        json.dump(rig, f, indent=1)

    if preview:
        Wc, Hc = full.shape[1], full.shape[0]
        canvas = Image.new('RGBA', (Wc * 2, Hc), (236, 232, 220, 255))
        for p in sorted(used, key=lambda q: [op['order'] for op in out_parts if op['name'] == q['name']][0]):
            crop = Image.fromarray((p['img'] * 255).astype(np.uint8), 'RGBA')
            crop = crop.resize((max(1, round(crop.width * s_med)), max(1, round(crop.height * s_med))))
            # Unity'deki gibi: pivot hedefe oturur, ölçek tek (s_med)
            px, py = p['pivot']
            canvas.alpha_composite(crop, (int(round(p['target'][0] - px * s_med)), int(round(p['target'][1] - py * s_med))))
        canvas.alpha_composite(Image.fromarray((full * 255).astype(np.uint8), 'RGBA'), (Wc, 0))
        canvas.convert('RGB').resize((Wc, Hc // 2)).save(preview)
    if '--debug' in sys.argv:
        for p in parts: print('  ', p['box'], 'fbox', tuple(int(v) for v in p['fbox']), 'score %.3f' % p['score'], p.get('role'))
        print('   top', top, 'ground', ground)
    roles = ', '.join(f"{p['name']}({p['s']:.2f})" for p in used)
    print(f'{name}: s_med={s_med:.2f} ppu={ppu:.0f} parçalar: {roles}')


if __name__ == '__main__':
    a = sys.argv[1:]
    run(a[0], a[1], a[2], a[3], a[4], a[5] if len(a) > 5 else None)
