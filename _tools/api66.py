import zipfile,sys,io,re
sys.stdout=io.TextIOWrapper(sys.stdout.buffer,encoding="utf-8",errors="replace")
z=zipfile.ZipFile(r"D:\minecraft-magicraft-1.21.2\build\moddev\artifacts\neoforge-21.2.1-beta-sources.jar")
t=z.read("net/minecraft/world/entity/Entity.java").decode()
for m in re.finditer(r"(?:public|protected|final) [^\n{;]*\([^\n{;]*DamageSource[^\n{;]*",t): print("E:",m.group(0).strip()[:170])
