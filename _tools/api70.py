import zipfile,sys,io,re
sys.stdout=io.TextIOWrapper(sys.stdout.buffer,encoding="utf-8",errors="replace")
z=zipfile.ZipFile(r"D:\minecraft-magicraft-1.21.2\build\moddev\artifacts\neoforge-21.2.1-beta-sources.jar")
t=z.read("net/minecraft/world/entity/player/Player.java").decode()
i=t.find("public void travel(")
seg=t[i:i+2600]
print("\n".join(l for l in seg.split("\n") if "flying" in l or "getAbilities" in l or "mayFly" in l or "travel(" in l or "super" in l))
