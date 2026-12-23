import zipfile,sys,io,re
sys.stdout=io.TextIOWrapper(sys.stdout.buffer,encoding="utf-8",errors="replace")
z=zipfile.ZipFile(r"D:\minecraft-magicraft-1.21.2\build\moddev\artifacts\neoforge-21.2.1-beta-sources.jar")
names=[n for n in z.namelist() if "InteractionResult" in n]
print(names)
for n in names[:3]:
    print("===",n); print(z.read(n).decode()[:1500])
# where is getNearestEntity
hits=[n for n in z.namelist() if n.endswith(".java") and "getNearestEntity" in z.read(n).decode()]
print("getNearestEntity in:",hits[:5])
if hits:
    t=z.read(hits[0]).decode()
    for m in re.finditer(r"[^\n]*getNearestEntity[^\n{]*",t)[:0] if False else re.finditer(r"[^\n]*getNearestEntity[^\n{]*",t):
        print("  ",m.group(0).strip())
