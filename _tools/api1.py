import zipfile, re
z=zipfile.ZipFile(r"D:\minecraft-magicraft-1.21.2\build\moddev\artifacts\neoforge-21.2.1-beta-sources.jar")
names=[n for n in z.namelist() if n.endswith(".java")]
print("total java:", len(names))
for pat in ("RegisterGuiLayersEvent","RegisterMenuScreensEvent","PlayerTickEvent","DeferredRegister","IItemExtension","RegisterClientTooltipComponent"):
    hit=[n for n in names if pat in n]
    print(pat, "->", hit[:4])
