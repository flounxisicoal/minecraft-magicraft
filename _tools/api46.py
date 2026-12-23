import zipfile,sys,io,re
sys.stdout=io.TextIOWrapper(sys.stdout.buffer,encoding="utf-8",errors="replace")
z=zipfile.ZipFile(r"D:\minecraft-magicraft-1.21.2\build\moddev\artifacts\neoforge-21.2.1-beta-sources.jar")
m2=z.read("net/minecraft/world/effect/MobEffects.java").decode()
names=re.findall(r"public static final Holder<MobEffect> ([A-Z_0-9]+)",m2)
print(len(names)); print([n for n in names if "SLOW" in n or "POISON" in n or "FIRE" in n or "WEAK" in n])
