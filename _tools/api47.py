import zipfile,sys,io,re
sys.stdout=io.TextIOWrapper(sys.stdout.buffer,encoding="utf-8",errors="replace")
z=zipfile.ZipFile(r"D:\minecraft-magicraft-1.21.2\build\moddev\artifacts\neoforge-21.2.1-beta.sources.jar" if False else r"D:\minecraft-magicraft-1.21.2\build\moddev\artifacts\neoforge-21.2.1-beta-sources.jar")
t=z.read("net/minecraft/world/effect/MobEffectInstance.java").decode()
for m in re.finditer(r"public MobEffectInstance\(([^)]*)\)",t):
    print("CTOR:"," ".join(m.group(1).split()))
print("=== addEffect")
u=z.read("net/minecraft/world/entity/LivingEntity.java").decode()
for m in re.finditer(r"public boolean addEffect\([^\n{]*",u): print(m.group(0).strip())
print("=== registerEntityRenderer generic")
v=z.read("net/neoforged/neoforge/client/event/EntityRenderersEvent.java").decode()
i=v.find("registerEntityRenderer"); print(v[i-300:i+260])
