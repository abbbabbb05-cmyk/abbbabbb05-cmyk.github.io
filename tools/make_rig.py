"""Parça sayfasından kukla tanımı (rigdef.json) üretir ve önizleme resmi çizer.

Her parça için: parça sayfasındaki kutusu (sol-üst x, y, genişlik, yükseklik; resim koordinatı),
parça içindeki pivotu (sol-üst köşeye göre) ve pivotun tam görseldeki hedef konumu verilir.
Hedefler tam (tek parça) görselle aynı koordinat sisteminde olduğu için birleşmiş kukla onunla
üst üste konarak kontrol edilir.
"""
import json
from PIL import Image, ImageDraw


def build(spec, sheet_path, out_json, texture_path, preview=None, reference=None):
    sheet = Image.open(sheet_path).convert('RGBA')
    H = sheet.height
    gx, gy = spec['center_x'], spec['ground_y']
    parts = spec['parts']
    by = {p['name']: p for p in parts}

    def rig(pt):  # tam görsel koordinatı → rig koordinatı (y yukarı, zemin 0)
        return pt[0] - gx, gy - pt[1]

    out = []
    for p in parts:
        x, y, w, h = p['box']
        px, py = p['pivot']
        tx, ty = rig(p['target'])
        if p.get('parent'):
            ptx, pty = rig(by[p['parent']]['target'])
            ox, oy = tx - ptx, ty - pty
        else:
            ox, oy = tx, ty
        out.append({
            'name': p['name'], 'parent': p.get('parent', ''), 'role': p['role'],
            'x': x, 'y': H - (y + h), 'w': w, 'h': h,
            'px': px, 'py': h - py,
            'ox': round(ox, 1), 'oy': round(oy, 1), 'order': p['order'],
        })
    rig_def = {'texture': texture_path, 'ppu': spec['ppu'], 'parts': out}
    with open(out_json, 'w') as f:
        json.dump(rig_def, f, indent=1)

    if preview:
        W, Hh = spec.get('canvas', (1300, 1150))
        img = Image.new('RGBA', (W * 2, Hh), (236, 232, 220, 255))
        for p in sorted(parts, key=lambda q: q['order']):
            x, y, w, h = p['box']
            crop = sheet.crop((x, y, x + w, y + h))
            if p.get('tint'):
                crop = Image.blend(crop, Image.new('RGBA', crop.size, (0, 0, 0, 0)), 0)  # yer tutucu
            tx, ty = p['target']
            img.alpha_composite(crop, (int(tx - p['pivot'][0]), int(ty - p['pivot'][1])))
        if reference:
            ref = Image.open(reference).convert('RGBA')
            img.alpha_composite(ref, (W, 0))
        d = ImageDraw.Draw(img)
        d.line([(0, gy), (W * 2, gy)], fill=(200, 0, 0), width=2)
        img.convert('RGB').save(preview)
    return rig_def
