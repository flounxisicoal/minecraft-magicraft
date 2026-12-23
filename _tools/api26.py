import zipfile, sys, io
sys.stdout=io.TextIOWrapper(sys.stdout.buffer,encoding="utf-8",errors="replace")
z=zipfile.ZipFile(r"D:\minecraft-magicraft-1.21.2\build\moddev\artifacts\neoforge-21.2.1-beta-sources.jar")
s=z.read("net/minecraft/client/renderer/item/ItemProperties.java").decode()
import re
for m in re.finditer(r'register\("([a-z_]+)"', s): print(m.group(1), end="  ")
print()
