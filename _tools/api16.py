import zipfile, json, sys, io
sys.stdout=io.TextIOWrapper(sys.stdout.buffer,encoding="utf-8",errors="replace")
z=zipfile.ZipFile(r"D:\minecraft-magicraft-1.21.2\build\moddev\artifacts\neoforge-21.2.1-beta-client-extra-aka-minecraft-resources.jar")
its=[n for n in z.namelist() if n.startswith("assets/minecraft/items/")]
print("items count:", len(its)); print("sample:", its[:5])
for name in ("assets/minecraft/items/compass.json","assets/minecraft/items/bundle.json","assets/minecraft/items/clock.json"):
    if name in z.namelist():
        print("###", name); print(z.read(name).decode()[:700]); break
