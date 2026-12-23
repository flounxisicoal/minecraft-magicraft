import zipfile, sys, io
sys.stdout=io.TextIOWrapper(sys.stdout.buffer,encoding="utf-8",errors="replace")
z=zipfile.ZipFile(r"D:\minecraft-magicraft-1.21.2\build\moddev\artifacts\neoforge-21.2.1-beta-sources.jar")
def grep(p,keys,n=10):
    try: s=z.read(p).decode("utf-8","replace").splitlines()
    except KeyError: print("MISSING",p); return
    print("##",p.split("/")[-1]); c=0
    for i,l in enumerate(s):
        if any(k in l for k in keys):
            print("  ",i+1,l.strip()[:160]); c+=1
            if c>=n: break
grep("net/minecraft/world/entity/projectile/Projectile.java",["public void shoot(","protected abstract void defineSynchedData","public void onHitEntity","public void onHitBlock","protected void onHit(","public void setOwner"],8)
grep("net/minecraft/client/renderer/entity/EntityRenderer.java",["public void render(","public EntityRenderer(","public abstract ResourceLocation getTextureLocation","protected EntityRenderer("],8)
