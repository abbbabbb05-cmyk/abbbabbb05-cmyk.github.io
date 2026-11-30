# Yerli Kara inek parça sayfası için kukla tanımı. Koordinatlar: parça sayfası ve tam görsel (sol-üst orijin, piksel).
import sys
from make_rig import build
SPEC = {
    'center_x': 630, 'ground_y': 1061, 'ppu': 605, 'canvas': (1260, 1260),
    'parts': [
        {'name': 'leg_bf', 'parent': 'body', 'role': 'leg_bf', 'order': 0, 'box': (500, 629, 200, 560), 'pivot': (82, 40), 'target': (150, 541)},
        {'name': 'leg_ff', 'parent': 'body', 'role': 'leg_ff', 'order': 0, 'box': (1017, 635, 164, 552), 'pivot': (89, 40), 'target': (802, 549)},
        {'name': 'ear_f', 'parent': 'head', 'role': 'ear', 'order': 1, 'box': (1064, 450, 131, 112), 'pivot': (15, 56), 'target': (1082, 332)},
        {'name': 'tail', 'parent': 'body', 'role': 'tail', 'order': 2, 'box': (44, 590, 147, 620), 'pivot': (115, 20), 'target': (128, 405)},
        {'name': 'body', 'role': 'body', 'order': 3, 'box': (51, 94, 804, 457), 'pivot': (402, 228), 'target': (492, 546)},
        {'name': 'leg_bn', 'parent': 'body', 'role': 'leg_bn', 'order': 4, 'box': (235, 621, 219, 573), 'pivot': (111, 40), 'target': (360, 528)},
        {'name': 'leg_fn', 'parent': 'body', 'role': 'leg_fn', 'order': 4, 'box': (783, 634, 170, 559), 'pivot': (90, 40), 'target': (718, 542)},
        {'name': 'head', 'parent': 'body', 'role': 'head', 'order': 5, 'box': (899, 47, 325, 360), 'pivot': (60, 230), 'target': (900, 445)},
        {'name': 'ear_n', 'parent': 'head', 'role': 'ear', 'order': 6, 'box': (865, 444, 140, 116), 'pivot': (120, 58), 'target': (932, 342)},
    ],
}
if __name__ == '__main__':
    sheet, out_json, preview, ref = sys.argv[1:5]
    build(SPEC, sheet, out_json, 'Animals/inek_yerlikara_parca', preview, ref)
