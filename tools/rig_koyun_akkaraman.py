# Akkaraman koyun parça sayfası için kukla tanımı.
import sys
from make_rig import build
SPEC = {
    'center_x': 620, 'ground_y': 1057, 'ppu': 894, 'canvas': (1260, 1260),
    'parts': [
        {'name': 'leg_bf', 'parent': 'body', 'role': 'leg_bf', 'order': 0, 'box': (400, 824, 207, 403), 'pivot': (130, 30), 'target': (246, 684)},
        {'name': 'leg_ff', 'parent': 'body', 'role': 'leg_ff', 'order': 0, 'box': (1000, 829, 134, 400), 'pivot': (83, 30), 'target': (840, 687)},
        {'name': 'ear_f', 'parent': 'head', 'role': 'ear', 'order': 1, 'box': (948, 537, 110, 202), 'pivot': (45, 15), 'target': (1030, 298)},
        {'name': 'tail', 'parent': 'body', 'role': 'tail', 'order': 2, 'box': (99, 508, 376, 289), 'pivot': (300, 40), 'target': (392, 545)},
        {'name': 'body', 'role': 'body', 'order': 3, 'box': (33, 50, 788, 411), 'pivot': (394, 205), 'target': (556, 610)},
        {'name': 'leg_bn', 'parent': 'body', 'role': 'leg_bn', 'order': 4, 'box': (77, 829, 235, 403), 'pivot': (164, 30), 'target': (437, 684)},
        {'name': 'leg_fn', 'parent': 'body', 'role': 'leg_fn', 'order': 4, 'box': (716, 822, 141, 410), 'pivot': (89, 30), 'target': (775, 677)},
        {'name': 'head', 'parent': 'body', 'role': 'head', 'order': 5, 'box': (846, 46, 387, 416), 'pivot': (130, 400), 'target': (944, 640)},
        {'name': 'ear_n', 'parent': 'head', 'role': 'ear', 'order': 6, 'box': (677, 538, 108, 201), 'pivot': (45, 15), 'target': (995, 305)},
    ],
}
if __name__ == '__main__':
    build(SPEC, sys.argv[1], sys.argv[2], 'Art/Animals/koyun_akkaraman_parca', sys.argv[3], sys.argv[4])
