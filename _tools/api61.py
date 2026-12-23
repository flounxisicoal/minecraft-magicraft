import zipfile,sys,io,re
sys.stdout=io.TextIOWrapper(sys.stdout.buffer,encoding="utf-8",errors="replace")
z=zipfile.ZipFile(r"D:\minecraft-magicraft-1.21.2\build\moddev\artifacts\neoforge-21.2.1-beta-sources.jar")
t=z.read("net/minecraft/server/level/ServerPlayer.java").decode()
i=t.find("public void onUpdateAbilities"); print(t[i-60:i+700])
print("=== abilities class")
for n in z.namelist():
    if n.endswith("PlayerAbilities.java"): print(n); print(z.read(n).decode()[:1200])
