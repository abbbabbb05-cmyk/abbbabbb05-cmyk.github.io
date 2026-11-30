"""ChatGPT görsellerini oyuna hazırlar.

- Yarı saydam kenar halesini ve küçük leke/kırıntıları temizler
- Kenar piksellerinin rengini iç renkten doldurur (koyu/kırmızı hale kalmasın)
- Şeffaf boşlukları kırpar, en büyük kenarı sınırlar
- Sayfaları (ikon seti, karakter görünüşleri, parça sayfası) parçalara ayırır

Kullanım örnekleri:
  python3 tools/art_prep.py single  girdi.png çıktı.png [--max 1024]
  python3 tools/art_prep.py grid    girdi.png 3 3 klasör ad1 ad2 ... ad9
  python3 tools/art_prep.py columns girdi.png 3 klasör ad1 ad2 ad3
  python3 tools/art_prep.py parts   girdi.png  (parçaları ve kutularını yazar)
Gerekli: pip install pillow numpy scipy
"""
import sys
import numpy as np
from PIL import Image
from scipy import ndimage


def clean(rgba, min_alpha=48, min_blob=0.0015):
    a = rgba[..., 3].astype(np.float32)
    a[a < min_alpha] = 0
    solid = a > 0
    lab, n = ndimage.label(solid)
    if n > 1:
        sizes = ndimage.sum(solid, lab, range(1, n + 1))
        keep = np.zeros(n + 1, bool)
        keep[1:] = sizes >= max(60, min_blob * solid.sum())
        a[~keep[lab]] = 0
    # Kenar renk düzeltme: yarı saydam pikselleri en yakın tam opak pikselin rengiyle değiştir
    opaque = a >= 230
    if opaque.any():
        idx = ndimage.distance_transform_edt(~opaque, return_distances=False, return_indices=True)
        rgb = rgba[..., :3]
        near = rgb[idx[0], idx[1]]
        soft = (a > 0) & (a < 230)
        t = (a / 230.0)[..., None]
        rgb = np.where(soft[..., None], (rgb * t + near * (1 - t)).astype(np.uint8), rgb)
        # Tamamen şeffaf piksellere de komşu rengini ver (mipmap'te kenar kararmasın)
        rgb = np.where((a == 0)[..., None], near, rgb)
        rgba = np.dstack([rgb, a.astype(np.uint8)])
    else:
        rgba = rgba.copy(); rgba[..., 3] = a.astype(np.uint8)
    return rgba


def keep_main(rgba, ratio=0.15):
    """Yalnızca en büyük parçayı ve ona göre büyük sayılan parçaları bırakır (komşu hücre kırıntılarını atar)."""
    a = rgba[..., 3] > 0
    lab, n = ndimage.label(a)
    if n <= 1:
        return rgba
    sizes = ndimage.sum(a, lab, range(1, n + 1))
    keep = np.zeros(n + 1, bool)
    keep[1:] = sizes >= sizes.max() * ratio
    out = rgba.copy()
    out[..., 3] = np.where(keep[lab], out[..., 3], 0)
    return out


def crop(rgba, pad=6):
    ys, xs = np.nonzero(rgba[..., 3] > 0)
    if len(xs) == 0:
        return rgba
    y0, y1 = max(0, ys.min() - pad), min(rgba.shape[0], ys.max() + 1 + pad)
    x0, x1 = max(0, xs.min() - pad), min(rgba.shape[1], xs.max() + 1 + pad)
    return rgba[y0:y1, x0:x1]


def fit(img, max_side):
    w, h = img.size
    s = min(1.0, max_side / max(w, h))
    return img if s >= 1 else img.resize((round(w * s), round(h * s)), Image.LANCZOS)


def load(path):
    return np.array(Image.open(path).convert('RGBA'))


def save(rgba, path, max_side=1024):
    fit(Image.fromarray(rgba, 'RGBA'), max_side).save(path, optimize=True)


def cmd_single(src, dst, max_side=1024):
    save(crop(clean(load(src))), dst, max_side)


def cmd_grid(src, cols, rows, outdir, names, max_side=512):
    rgba = clean(load(src))
    h, w = rgba.shape[:2]
    k = 0
    for r in range(rows):
        for c in range(cols):
            cell = rgba[r * h // rows:(r + 1) * h // rows, c * w // cols:(c + 1) * w // cols]
            save(crop(keep_main(clean(cell))), f'{outdir}/{names[k]}.png', max_side)
            k += 1


def cmd_columns(src, n, outdir, names, max_side=1024):
    rgba = clean(load(src))
    w = rgba.shape[1]
    for i in range(n):
        save(crop(keep_main(rgba[:, i * w // n:(i + 1) * w // n])), f'{outdir}/{names[i]}.png', max_side)


def parts(src):
    rgba = clean(load(src))
    lab, n = ndimage.label(rgba[..., 3] > 0)
    out = []
    for i, sl in enumerate(ndimage.find_objects(lab)):
        ys, xs = sl
        out.append((xs.start, ys.start, xs.stop - xs.start, ys.stop - ys.start))
    return rgba, sorted(out, key=lambda b: (b[1] // 200, b[0]))


if __name__ == '__main__':
    a = sys.argv[1:]
    mx = int(a[a.index('--max') + 1]) if '--max' in a else None
    if '--max' in a:
        i = a.index('--max'); a = a[:i] + a[i + 2:]
    if a[0] == 'single':
        cmd_single(a[1], a[2], mx or 1024)
    elif a[0] == 'grid':
        cmd_grid(a[1], int(a[2]), int(a[3]), a[4], a[5:], mx or 512)
    elif a[0] == 'columns':
        cmd_columns(a[1], int(a[2]), a[3], a[4:], mx or 1024)
    elif a[0] == 'parts':
        _, boxes = parts(a[1])
        for b in boxes:
            print(b)
