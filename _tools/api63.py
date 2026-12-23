import zipfile,sys,io,re
sys.stdout=io.TextIOWrapper(sys.stdout.buffer,encoding="utf-8",errors="replace")
z=zipfile.ZipFile(r"D:\minecraft-magicraft-1.21.2\build\moddev\artifacts\neoforge-21.2.1-beta-sources.jar")
print(z.read("net/minecraft/world/entity/player/Abilities.java").decode()[:900])
t=z.read("net/minecraft/world/entity/player/Player.java").decode()
for m in re.finditer(r"public Abilities getAbilities\([^\n]*",t): print("GETTER:",m.group(0).strip())
