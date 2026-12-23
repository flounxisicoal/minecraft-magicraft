import zipfile, sys, io
sys.stdout=io.TextIOWrapper(sys.stdout.buffer,encoding="utf-8",errors="replace")
z=zipfile.ZipFile(r"D:\minecraft-magicraft-1.21.2\build\moddev\artifacts\neoforge-21.2.1-beta-sources.jar")
s=z.read("net/minecraft/world/entity/projectile/Projectile.java").decode().splitlines()
for i,l in enumerate(s):
    if any(k in l for k in ["defineSynchedData","abstract","public void onHit","protected void onHit","public void setOwner","canHitEntity","getOwner"]):
        print(i+1, l.strip()[:140])
