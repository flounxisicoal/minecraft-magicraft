import zipfile, re, sys, io
sys.stdout=io.TextIOWrapper(sys.stdout.buffer,encoding="utf-8",errors="replace")
z=zipfile.ZipFile(r"D:\minecraft-magicraft-1.21.2\build\moddev\artifacts\neoforge-21.2.1-beta-sources.jar")
def read(p): return z.read(p).decode("utf-8","replace")
def find(p, pat, n=5):
    try: s=read(p)
    except KeyError: print("MISSING", p); return
    print("##", p.split("/")[-1])
    c=0
    for m in re.finditer(pat, s, re.M):
        print("   ", m.group(0).replace("\n"," ").strip()[:190]); c+=1
        if c>=n: break
find("net/minecraft/world/entity/Entity.java", r"protected abstract void defineSynchedData|public void defineSynchedData|protected abstract void readAdditionalSaveData|protected abstract void addAdditionalSaveData", 6)
find("net/minecraft/world/entity/Entity.java", r"public void setPos\(double|public void shoot\(|public final void setDeltaMovement|public void setDeltaMovement", 4)
find("net/neoforged/neoforge/client/event/EntityRenderersEvent.java", r"public void registerRenderers\(", 3)
print("=== EntityType.Builder ===")
s=read("net/minecraft/world/entity/EntityType.java")
for m in re.finditer(r"public static <T extends Entity> Builder<T> of\(|public Builder<T> sized\(|public Builder<T> eyeHeight\(|public Builder<T> clientTrackingRange\(|public Builder<T> updateInterval\(", s):
    print("   ", m.group(0).replace("\n"," ")[:150])
