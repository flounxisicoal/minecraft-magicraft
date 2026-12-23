import zipfile, sys, io
sys.stdout=io.TextIOWrapper(sys.stdout.buffer,encoding="utf-8",errors="replace")
z=zipfile.ZipFile(r"D:\minecraft-magicraft-1.21.2\build\moddev\artifacts\neoforge-21.2.1-beta-sources.jar")
def grep(p,keys,n=6):
    try: s=z.read(p).decode("utf-8","replace").splitlines()
    except KeyError: print("MISSING",p); return
    print("##",p.split("/")[-1]); c=0
    for i,l in enumerate(s):
        if any(k in l for k in keys):
            print("  ",i+1,l.strip()[:150]); c+=1
            if c>=n: break
grep("net/minecraft/world/entity/LivingEntity.java",["public boolean hurtServer(","protected void actuallyHurt("],3)
grep("net/minecraft/network/syncher/SynchedEntityData.java",["public static <T> EntityDataAccessor<T> defineId("],3)
grep("net/minecraft/world/entity/projectile/ProjectileUtil.java",["public static HitResult getHitResultOnMoveVector("],3)
grep("net/minecraft/server/level/ServerLevel.java",["public <T extends ParticleOptions> int sendParticles("],4)
grep("net/minecraft/world/entity/Entity.java",["public void playSound(SoundEvent","protected void playSound(","public boolean isSpectator"],4)
