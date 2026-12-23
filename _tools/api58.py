import zipfile,sys,io,re
sys.stdout=io.TextIOWrapper(sys.stdout.buffer,encoding="utf-8",errors="replace")
z=zipfile.ZipFile(r"D:\minecraft-magicraft-1.21.2\build\moddev\artifacts\neoforge-21.2.1-beta-sources.jar")
t=z.read("net/minecraft/world/entity/ai/attributes/AttributeModifier.java").decode()
for m in re.finditer(r"public AttributeModifier\((.{0,300}?)\) \{|public record AttributeModifier",t,re.S):
    print("CTOR:"," ".join(m.group(0).split())[:300]); print()
print(t[:700])
u=z.read("net/neoforged/neoforge/event/tick/PlayerTickEvent.java").decode()
i=u.find("class PlayerTickEvent"); print("=== PlayerTickEvent\n",u[max(0,i-400):i+300])
