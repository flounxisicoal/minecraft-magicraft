import zipfile,sys,io,re
sys.stdout=io.TextIOWrapper(sys.stdout.buffer,encoding="utf-8",errors="replace")
z=zipfile.ZipFile(r"D:\minecraft-magicraft-1.21.2\build\moddev\artifacts\neoforge-21.2.1-beta-sources.jar")
for p in ["net/minecraft/client/gui/GuiGraphics.java"]:
    t=z.read(p).decode()
    for m in re.finditer(r"public void blit\((.{0,1200}?)\) \{",t,re.S):
        print("ARGS:", " ".join(m.group(1).split())[:400]); print("---")
