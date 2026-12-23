import zipfile,sys,io,re
sys.stdout=io.TextIOWrapper(sys.stdout.buffer,encoding="utf-8",errors="replace")
z=zipfile.ZipFile(r"D:\minecraft-magicraft-1.21.2\build\moddev\artifacts\neoforge-21.2.1-beta-sources.jar")
t=z.read("net/minecraft/world/entity/Entity.java").decode()
for m in re.finditer(r"(?:public|protected) (?:final )?boolean hurt[A-Za-z]*\([^\n{]*",t): print("HURT:",m.group(0).strip())
print("ICancellable:", [n for n in z.namelist() if "ICancellable" in n][:3])
u=z.read("net/neoforged/neoforge/event/entity/living/LivingIncomingDamageEvent.java").decode()
print("\n".join(l for l in u.split("\n") if l.strip().startswith("public") or "extends" in l)[:900])
