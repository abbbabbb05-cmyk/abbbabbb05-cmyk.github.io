# Köy tavuğu parça sayfası için kukla tanımı (koordinatlar: parça sayfası ve tam görsel, sol-üst orijin).
import sys
from make_rig import build
SPEC = {
    'center_x': 620, 'ground_y': 1134, 'ppu': 2198, 'canvas': (1260, 1260),
    'parts': [
        {'name': 'leg_f', 'parent': 'body', 'role': 'leg_f', 'order': 0, 'box': (795, 723, 191, 368), 'pivot': (136, 30), 'target': (566, 796)},
        {'name': 'tail', 'parent': 'body', 'role': 'tail', 'order': 1, 'box': (23, 680, 328, 468), 'pivot': (260, 420), 'target': (351, 652)},
        {'name': 'body', 'role': 'body', 'order': 2, 'box': (48, 83, 739, 549), 'pivot': (370, 275), 'target': (670, 715)},
        {'name': 'leg_n', 'parent': 'body', 'role': 'leg_n', 'order': 3, 'box': (1044, 707, 182, 373), 'pivot': (110, 30), 'target': (749, 791)},
        {'name': 'wing', 'parent': 'body', 'role': 'wing', 'order': 4, 'box': (339, 672, 475, 275), 'pivot': (430, 60), 'target': (800, 510)},
        {'name': 'head', 'parent': 'body', 'role': 'neck', 'order': 5, 'box': (841, 61, 371, 526), 'pivot': (185, 500), 'target': (959, 645)},
    ],
}
if __name__ == '__main__':
    build(SPEC, sys.argv[1], sys.argv[2], 'Art/Animals/tavuk_koy_parca', sys.argv[3], sys.argv[4])
