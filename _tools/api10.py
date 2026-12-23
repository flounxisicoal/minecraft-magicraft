import zipfile, re, sys, io
sys.stdout=io.TextIOWrapper(sys.stdout.buffer,encoding="utf-8",errors="replace")
z=zipfile.ZipFile(r"D:\minecraft-magicraft-1.21.2\build\moddev\artifacts\neoforge-21.2.1-beta-sources.jar")
names=z.namelist()
for n in names:
    if "EntityRenderersEvent" in n or n.endswith("world/entity/EntityType.java"): print(n)
