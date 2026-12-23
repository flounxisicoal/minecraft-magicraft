import zipfile, sys, io
sys.stdout=io.TextIOWrapper(sys.stdout.buffer,encoding="utf-8",errors="replace")
z=zipfile.ZipFile(r"D:\minecraft-magicraft-1.21.2\build\moddev\artifacts\neoforge-21.2.1-beta-sources.jar")
def grep(p, keys, n=10):
    try: s=z.read(p).decode("utf-8","replace").splitlines()
    except KeyError: print("MISSING", p); return
    print("##", p.split("/")[-1]); c=0
    for i,l in enumerate(s):
        if any(k in l for k in keys):
            print("  ", i+1, l.strip()[:150]); c+=1
            if c>=n: break
grep("net/minecraft/world/entity/Entity.java", ["readAdditionalSaveData(", "addAdditionalSaveData(", "defineSynchedData(", "public void tick()"], 8)
grep("net/minecraft/world/entity/projectile/AbstractHurtingProjectile.java", ["public AbstractHurtingProjectile", "protected void defineSynchedData", "readAdditionalSaveData", "addAdditionalSaveData", "boolean hurt"], 8)
grep("net/neoforged/neoforge/registries/DeferredRegister.java", ["public DeferredItem<I> registerItem", "public <I extends Item> DeferredItem<I> register(", "class Items"], 6)
