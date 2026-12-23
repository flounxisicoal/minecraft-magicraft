import zipfile,sys,io,re
sys.stdout=io.TextIOWrapper(sys.stdout.buffer,encoding="utf-8",errors="replace")
z=zipfile.ZipFile(r"D:\minecraft-magicraft-1.21.2\build\moddev\artifacts\neoforge-21.2.1-beta-sources.jar")
t=z.read("net/minecraft/world/level/Level.java").decode()
for m in re.finditer(r"public void playSound\((.{0,400}?)\) \{",t,re.S):
    print("LEVEL:"," ".join(m.group(1).split())[:220]); print()
u=z.read("net/minecraft/client/renderer/entity/EntityRenderer.java").decode()
for m in re.finditer(r"[^\n]*Texture[^\n]*",u): print("TEX:",m.group(0).strip())
