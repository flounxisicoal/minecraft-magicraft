import zipfile, sys, io
sys.stdout=io.TextIOWrapper(sys.stdout.buffer,encoding="utf-8",errors="replace")
z=zipfile.ZipFile(r"D:\minecraft-magicraft-1.21.2\build\moddev\artifacts\neoforge-21.2.1-beta-sources.jar")
s=z.read("net/minecraft/world/inventory/MenuType.java").decode().splitlines()
for i,l in enumerate(s):
    if "MenuType(" in l or "interface MenuSupplier" in l or "IContainerFactory" in l:
        print(i+1, l.strip()[:150])
print("=== Slot ctor ===")
s2=z.read("net/minecraft/world/inventory/Slot.java").decode().splitlines()
for i,l in enumerate(s2):
    if "public Slot(" in l: print(i+1, l.strip()[:120])
