import os, random
from PIL import Image
root = r"D:\minecraft-magicraft-1.21.2\src\main\resources\assets\magicraft"
os.makedirs(os.path.join(root, "textures", "block"), exist_ok=True)
random.seed(7)

def noise(base, jitter=10, alpha=255):
    img = Image.new("RGBA", (16, 16))
    px = img.load()
    for y in range(16):
        for x in range(16):
            j = random.randint(-jitter, jitter)
            px[x, y] = (max(0, min(255, base[0] + j)),
                        max(0, min(255, base[1] + j)),
                        max(0, min(255, base[2] + j)), alpha)
    return img

def ore(base):
    img = noise(base)
    px = img.load()
    clusters = [(2, 3), (9, 2), (5, 10), (11, 11), (3, 13)]
    for (cx, cy) in clusters:
        for dx, dy in ((0, 0), (1, 0), (0, 1), (1, 1)):
            x, y = cx + dx, cy + dy
            if 0 <= x < 16 and 0 <= y < 16:
                px[x, y] = (86, 219, 230, 255)
        px[cx, cy] = (198, 255, 255, 255)
    return img

def crystal_block():
    img = Image.new("RGBA", (16, 16))
    px = img.load()
    for y in range(16):
        for x in range(16):
            d = abs((x % 8) - 3.5) + abs((y % 8) - 3.5)
            c = (215, 255, 255) if d < 2.0 else ((120, 235, 240) if d < 3.2 else (40, 150, 165))
            j = random.randint(-8, 8)
            px[x, y] = (max(0, c[0] + j), max(0, c[1] + j), max(0, c[2] + j), 255)
    return img

def essence():
    img = Image.new("RGBA", (16, 16), (0, 0, 0, 0))
    px = img.load()
    for y in range(16):
        for x in range(16):
            dx, dy = x - 7.5, y - 7.5
            d = (dx * dx + dy * dy) ** 0.5
            if d < 2.2:
                px[x, y] = (235, 255, 255, 255)
            elif d < 3.4:
                px[x, y] = (120, 220, 235, 220)
            elif d < 5.0 and (x + y) % 2 == 0:
                px[x, y] = (70, 160, 200, 150)
    return img

ore((122, 122, 122)).save(os.path.join(root, "textures", "block", "spell_crystal_ore.png"))
ore((78, 78, 84)).save(os.path.join(root, "textures", "block", "deepslate_spell_crystal_ore.png"))
crystal_block().save(os.path.join(root, "textures", "block", "spell_crystal_block.png"))
essence().save(os.path.join(root, "textures", "item", "spell_essence.png"))
print("ok")
