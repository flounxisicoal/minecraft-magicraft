import zipfile,sys,io,re
sys.stdout=io.TextIOWrapper(sys.stdout.buffer,encoding="utf-8",errors="replace")
z=zipfile.ZipFile(r"D:\minecraft-magicraft-1.21.2\build\moddev\artifacts\neoforge-21.2.1-beta-sources.jar")
for n in z.namelist():
    if n.endswith(".java") and "Abilit" in n: print(n)
t=z.read("net/minecraft/world/entity/player/Player.java").decode()
for m in list(re.finditer(r"abilities",t))[:3]:
    pass
i=t.find("PlayerAbilities"); print(t[max(0,i-300):i+300])
