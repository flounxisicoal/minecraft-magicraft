"""Prints an image as ASCII art, so a text-only reader can judge a silhouette.

Each opaque pixel becomes a letter for its colour family (see FAMILIES); the mask is
downsampled to a requested width by nearest pixel, which is enough to read a shape.
"""

import sys
from PIL import Image

FAMILIES = [
    ('w', (250, 250, 250)),  # white / bone
    ('r', (220, 60, 60)),    # red
    ('o', (240, 140, 40)),   # orange
    ('y', (240, 220, 80)),   # yellow
    ('g', (90, 190, 90)),    # green
    ('c', (80, 200, 210)),   # cyan
    ('b', (70, 110, 220)),   # blue
    ('m', (170, 90, 210)),   # magenta / violet
    ('p', (230, 140, 180)),  # pink
    ('k', (40, 40, 46)),     # near-black outline
    ('s', (120, 110, 100)),  # stone / wood
    ('n', (170, 160, 150)),  # light neutral
]


def classify(rgb):
    r, g, b = rgb
    best, bestd = 'n', 1e9
    for letter, (cr, cg, cb) in FAMILIES:
        d = (r - cr) ** 2 + (g - cg) ** 2 + (b - cb) ** 2
        if d < bestd:
            best, bestd = letter, d
    return best


def main(path, width=56, threshold=110):
    im = Image.open(path).convert('RGBA')
    w, h = im.size
    # Trim fully transparent margins so the art fills the box.
    box = im.getbbox()
    if box:
        im = im.crop(box)
        w, h = im.size
    step = max(1, round(w / width))
    rows = []
    for y in range(0, h, step * 2):
        line = ''
        for x in range(0, w, step):
            px = im.getpixel((min(x, w - 1), min(y, h - 1)))
            if px[3] < threshold:
                line += '.'
            else:
                line += classify(px[:3])
        rows.append(line)
    print(f'{path}  {w}x{h}  step={step}')
    for row in rows:
        print(row)


if __name__ == '__main__':
    args = sys.argv[1:]
    path = args[0]
    width = int(args[1]) if len(args) > 1 else 56
    main(path, width)
