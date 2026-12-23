"""Contact sheet of exported original game icons.

    python _tools/orig_sheet.py wand 0 40
"""
import io
import os
import sys

from PIL import Image

sys.stdout = io.TextIOWrapper(sys.stdout.buffer, encoding="utf-8")

SRC = r"D:\minecraft-magicraft-1.21.2\_origicon"
Z = 3
COLS = 10
CELL = 128 * Z
PAD = 6


def main():
    kind = sys.argv[1] if len(sys.argv) > 1 else "wand"
    start = int(sys.argv[2]) if len(sys.argv) > 2 else 0
    count = int(sys.argv[3]) if len(sys.argv) > 3 else 40

    files = sorted((f for f in os.listdir(SRC) if f.startswith(kind + "_")),
                   key=lambda f: int(f.split("_")[1].split(".")[0]))[start:start + count]
    rows = (len(files) + COLS - 1) // COLS
    sheet = Image.new("RGBA", (COLS * (CELL + PAD), rows * (CELL + PAD)), (40, 44, 52, 255))
    for k, f in enumerate(files):
        img = Image.open(os.path.join(SRC, f)).convert("RGBA")
        img.thumbnail((CELL, CELL), Image.NEAREST)
        x = (k % COLS) * (CELL + PAD)
        y = (k // COLS) * (CELL + PAD)
        sheet.alpha_composite(img, (x, y))
    out = os.path.join(r"D:\minecraft-magicraft-1.21.2\_tools", "orig_%s_%d.png" % (kind, start))
    sheet.save(out)
    print("wrote", out, sheet.size, len(files), "items")


if __name__ == "__main__":
    main()
