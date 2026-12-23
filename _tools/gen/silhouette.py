"""ASCII silhouette of every summon rig, straight from the SummonParts rows.

The rigs are described as boxes in model space (16 units = one block, Y pointing down). This reads
the same rows the geometry builder reads and projects them, so what it prints is what the game
draws - no separate art pass to drift out of sync.
"""
import math
import re
import sys

SRC = "src/main/java/com/magicraft/model/SummonParts.java"
ICONS = {"pop": 1.10, "skull": 1.01, "hand": 0.95, "light": 0.51,
         "grimoire": 1.16, "genie": 0.96, "hive": 1.18}

RIGS = ["POP", "SKULL", "HAND", "LIGHT", "GRIMOIRE", "GENIE", "HIVE"]


def parse():
    text = open(SRC, encoding="utf-8").read()
    out = {}
    for rig in RIGS:
        body = re.search(r"List<PartSpec> %s = new Builder\(\)(.*?)\.build\(\);" % rig, text, re.S)
        if not body:
            sys.exit("cannot find rig " + rig)
        parts = []
        for m in re.finditer(r"\.(box|hinge)\(\"(\w+)\",\s*([-\d.]+)f?,\s*([-\d.]+)f?,\s*([-\d.]+)f?,"
                             r"\s*([-\d.]+)f?,\s*([-\d.]+)f?,\s*([-\d.]+)f?([^)]*)\)", body.group(1)):
            kind, name = m.group(1), m.group(2)
            w, h, d = (float(m.group(i)) for i in (3, 4, 5))
            ox, oy, oz = (float(m.group(i)) for i in (6, 7, 8))
            rest = [float(v) for v in re.findall(r"-?\d+\.?\d*", m.group(9))]
            px, py, pz, rx, ry, rz = (rest + [0.0] * 6)[:6] if kind == "hinge" else \
                (ox + w / 2, oy + h / 2, oz + d / 2, 0.0, 0.0, 0.0)
            if kind == "hinge":
                px, py, pz, rx, ry, rz = rest[0], rest[1], rest[2], rest[3], rest[4], rest[5]
            parts.append((name, w, h, d, ox, oy, oz, px, py, pz, rx, ry, rz))
        out[rig.lower()] = parts
    return out


def rot(p, pivot, rx, ry, rz):
    x, y, z = p[0] - pivot[0], p[1] - pivot[1], p[2] - pivot[2]
    cy, sy = math.cos(ry), math.sin(ry)
    x, z = x * cy + z * sy, -x * sy + z * cy
    cx, sx = math.cos(rx), math.sin(rx)
    y, z = y * cx - z * sx, y * sx + z * cx
    cz, sz = math.cos(rz), math.sin(rz)
    x, y = x * cz - y * sz, x * sz + y * cz
    return (x + pivot[0], y + pivot[1], z + pivot[2])


def corners(part):
    name, w, h, d, ox, oy, oz, px, py, pz, rx, ry, rz = part
    pivot = (px, py, pz)
    pts = []
    for dx in (0, w):
        for dy in (0, h):
            for dz in (0, d):
                pts.append(rot((ox + dx, oy + dy, oz + dz), pivot, rx, ry, rz))
    return pts


def report(name, parts):
    pts = [p for part in parts for p in corners(part)]
    xs = [p[0] for p in pts]
    ys = [p[1] for p in pts]
    zs = [p[2] for p in pts]
    w, h, dep = max(xs) - min(xs), max(ys) - min(ys), max(zs) - min(zs)
    print("%-9s front %.0fx%.0f aspect %.2f (icon %.2f)   depth %.0f   y %.0f..%.0f"
          % (name, w, h, w / h, ICONS[name], dep, min(ys), max(ys)))
    # Occupancy grid, front view. Boxes are filled rectangles, not corner dots, so the picture is
    # the silhouette the player sees rather than a scatter of vertices.
    cols, rows = 34, 20
    grid = [[" "] * cols for _ in range(rows)]
    for part in parts:
        ps = corners(part)
        bx = [min(p[0] for p in ps), max(p[0] for p in ps)]
        by = [min(p[1] for p in ps), max(p[1] for p in ps)]
        c0 = int((bx[0] - min(xs)) / max(1e-6, w) * (cols - 1))
        c1 = int((bx[1] - min(xs)) / max(1e-6, w) * (cols - 1))
        r0 = int((by[0] - min(ys)) / max(1e-6, h) * (rows - 1))
        r1 = int((by[1] - min(ys)) / max(1e-6, h) * (rows - 1))
        ch = "o" if part[0].startswith("glow") else "#"
        for row in range(min(r0, r1), max(r0, r1) + 1):
            for col in range(min(c0, c1), max(c0, c1) + 1):
                if grid[row][col] == " " or ch == "o":
                    grid[row][col] = ch
    for row in grid:
        print("          |" + "".join(row))


if __name__ == "__main__":
    for rig, parts in parse().items():
        report(rig, parts)
