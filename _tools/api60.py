import zipfile,sys,io,re
sys.stdout=io.TextIOWrapper(sys.stdout.buffer,encoding="utf-8",errors="replace")
z=zipfile.ZipFile(r"D:\minecraft-magicraft-1.21.2\build\moddev\artifacts\neoforge-21.2.1-beta-sources.jar")
def g(p,pat,n=6):
    try: t=z.read(p).decode()
    except KeyError: print("MISSING",p); return
    print("###",p)
    for m in list(re.finditer(pat,t))[:n]: print("   ",m.group(0).strip()[:200])
g("net/minecraft/server/level/ServerPlayer.java",r"public void onUpdateAbilities\([^\n]*|public PlayerAbilities getAbilities\([^\n]*")
g("net/minecraft/world/entity/player/Player.java",r"public PlayerAbilities getAbilities\([^\n]*|public int hurtTime")
g("net/minecraft/world/entity/player/PlayerAbilities.java",r"public boolean mayfly[^\n]*|public float flyingSpeed[^\n]*")
g("net/minecraft/world/entity/ai/attributes/Attributes.java",r"public static final Holder<Attribute> (MAX_HEALTH|MOVEMENT_SPEED)[^\n]*")
g("net/neoforged/neoforge/event/entity/living/LivingIncomingDamageEvent.java",r"public class LivingIncomingDamageEvent[^\n{]*|public LivingEntity getSource\([^\n]*|getEntity\([^\n]*")
