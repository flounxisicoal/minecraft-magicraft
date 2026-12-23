import zipfile,sys,io,re
sys.stdout=io.TextIOWrapper(sys.stdout.buffer,encoding="utf-8",errors="replace")
z=zipfile.ZipFile(r"D:\minecraft-magicraft-1.21.2\build\moddev\artifacts\neoforge-21.2.1-beta-sources.jar")
names=[n for n in z.namelist() if n.startswith("net/neoforged/neoforge/event/") and n.endswith(".java")]
want=["PlayerTickEvent","LivingIncomingDamageEvent","LivingDamageEvent","LivingDeathEvent","LivingHealEvent","EntityAttributeModificationEvent","PlayerEvent","LevelTickEvent","EntityJoinLevelEvent","ItemAttributeModifierEvent","RegisterCommandsEvent","ClientTickEvent"]
for w in want:
    hits=[n.split("/")[-1] for n in names if w in n]
    print(w,"->",hits[:4])
