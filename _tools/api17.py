import zipfile, sys, io
sys.stdout=io.TextIOWrapper(sys.stdout.buffer,encoding="utf-8",errors="replace")
for j in ("neoforge-21.2.1-beta-client-extra-aka-minecraft-resources.jar","neoforge-21.2.1-beta-merged.jar","neoforge-21.2.1-beta.jar"):
    p=r"D:\minecraft-magicraft-1.21.2\build\moddev\artifacts\\"+j
    try: z=zipfile.ZipFile(p)
    except Exception as e: print(j,"ERR",e); continue
    its=[n for n in z.namelist() if "/items/" in n][:3]
    mods=[n for n in z.namelist() if n.startswith("assets/minecraft/models/item/")][:2]
    print(j, "| items:", len([n for n in z.namelist() if "/items/" in n]), its, "| models:", mods)
