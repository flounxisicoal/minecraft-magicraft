"""Prints a rendered rig preview as ASCII, so a text-only reader can judge its silhouette.

The preview PNGs have a flat dark background and solid part colours, so a pixel is "in the rig"
when it differs from that background. Each filled pixel becomes a letter for its colour family,
which shows both shape and which part is which.
"""

import sys

from PIL import Image

BG = (0x1B, 0x1E, 0x24)
FAMILIES = [
    ('#', (200, 210, 222)),  # bone / pale shell
    ('+', (142, 156, 174)),  # mid metal
    ('-', (108, 122, 140)),  # dark metal
    ('B', (156, 196, 244)),  # crystal blue
    ('b', (58, 90, 128)),    # deep blue
    ('y', (255, 216, 106)),  # glow
    ('W', (244, 240, 220)),  # page white
    ('s', (122, 98, 76)),    # wood
    ('o', (208, 122, 90)),   # accent
]


def classify(rgb):
    r, g, b = rgb
    best, bestd = '-', 1e9
    for letter, (cr, cg, cb) in FAMILIES:
        d = (r - cr) ** 2 + (g - cg) ** 2 + (b - cb) ** 2
        if d < bestd:
            best, bestd = letter, d
    return best


def main(path, width=44):
    im = Image.open(path).convert('RGB')
    w, h = im.size
    step = max(1, round(w / width))
    rows = []
    for y in range(0, h, step * 2):
        line = ''
        for x in range(0, w, step):
            px = im.getpixel((x, y))
            if sum((px[i] - BG[i]) ** 2 for i in range(3)) < 400:
                line += '.'
            else:
                line += classify(px)
        rows.append(line)
    print(f'{path}  {w}x{h}')
    for row in rows:
        print(row)


if __name__ == '__main__':
    args = sys.argv[1:]
    main(args[0], int(args[1]) if len(args) > 1 else 44)
