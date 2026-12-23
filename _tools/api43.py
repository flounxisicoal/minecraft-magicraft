import zipfile,sys,io,re
sys.stdout=io.TextIOWrapper(sys.stdout.buffer,encoding="utf-8",errors="replace")
z=zipfile.ZipFile(r"D:\minecraft-magicraft-1.21.2\build\moddev\artifacts\neoforge-21.2.1-beta-sources.jar")
t=z.read("net/minecraft/server/level/ServerEntityGetter.java").decode()
i=t.find("default <T extends LivingEntity> T getNearestEntity")
print(t[i-200:i+500])
print("=== InteractionResult Success")
u=z.read("net/minecraft/world/InteractionResult.java").decode()
print(u[u.find("public static record Success"):u.find("public static record Success")+900])
