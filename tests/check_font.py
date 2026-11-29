# Arayüzde görünebilecek her karakterin fontta olduğunu doğrular (Türkçe karakterler, ₺, ×, ✓...).
# Çalıştır: python3 tests/check_font.py   (gerekli: pip install fonttools)
import glob, re, sys
from fontTools.ttLib import TTFont
root = 'unity/DededenKalma'
chars = set()
for line in open(f'{root}/Resources/Lang/strings.tsv', encoding='utf-8'):
    if line.startswith('#') or '\t' not in line: continue
    for col in line.rstrip('\n').split('\t')[1:]: chars |= set(col)
for f in glob.glob(f'{root}/Runtime/**/*.cs', recursive=True) + glob.glob(f'{root}/Core/*.cs'):
    for m in re.finditer(r'"((?:[^"\\]|\\.)*)"', open(f, encoding='utf-8').read()):
        chars |= set(m.group(1))
chars -= set('\n\r\t')
bad = 0
for font in glob.glob(f'{root}/Resources/Fonts/*.ttf'):
    cmap = TTFont(font).getBestCmap()
    missing = sorted(c for c in chars if ord(c) > 31 and ord(c) not in cmap)
    print(font.split('/')[-1], 'eksik:', ''.join(missing) or 'yok')
    bad += len(missing)
sys.exit(1 if bad else 0)
