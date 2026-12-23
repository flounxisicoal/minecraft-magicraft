import zipfile,sys,io,re
sys.stdout=io.TextIOWrapper(sys.stdout.buffer,encoding="utf-8",errors="replace")
z=zipfile.ZipFile(r"D:\minecraft-magicraft-1.21.2\build\moddev\artifacts\neoforge-21.2.1-beta-sources.jar")
def head(p,n=1500):
    print("==="+p); print(z.read(p).decode()[:n])
# Item.use signature
t=z.read("net/minecraft/world/item/Item.java").decode()
for m in re.finditer(r"public (?:net\.minecraft\.world\.)?ItemInteractionResult use\([^\n{]*|public [A-Za-z.]+ use\([^\n{]*",t):
    print("ITEM.USE:",m.group(0).strip())
# MobEffects fields
m2=z.read("net/minecraft/world/effect/MobEffects.java").decode()
print("== MOB EFFECTS sample")
print("\n".join(l for l in m2.split("\n") if "Holder" in l and "public static" in l)[:1200])
