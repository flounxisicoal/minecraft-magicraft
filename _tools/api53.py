import zipfile,sys,io,re
sys.stdout=io.TextIOWrapper(sys.stdout.buffer,encoding="utf-8",errors="replace")
z=zipfile.ZipFile(r"D:\minecraft-magicraft-1.21.2\build\moddev\artifacts\neoforge-21.2.1-beta-sources.jar")
hits=[]
for n in z.namelist():
    if not n.endswith(".java"): continue
    if n.startswith("net/minecraft/client/renderer/"):
        t=z.read(n).decode()
        if "getTextureLocation" in t:
            hits.append(n)
print(hits[:6])
t=z.read(hits[0]).decode()
for m in re.finditer(r"[^\n]*getTextureLocation[^\n{]*",t): print("  ",m.group(0).strip())
t2=z.read("net/minecraft/client/renderer/entity/state/EntityRenderState.java").decode()
print("texture in render state:", "texture" in t2)
