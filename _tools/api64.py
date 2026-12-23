import zipfile,sys,io,re
sys.stdout=io.TextIOWrapper(sys.stdout.buffer,encoding="utf-8",errors="replace")
z=zipfile.ZipFile(r"D:\minecraft-magicraft-1.21.2\build\moddev\artifacts\neoforge-21.2.1-beta-sources.jar")
g=lambda p,pat,n=4: [print("   ",m.group(0).strip()[:190]) for m in list(re.finditer(pat,z.read(p).decode()))[:n]]
print("### travel"); g("net/minecraft/world/entity/LivingEntity.java",r"public void travel\([^\n{]*")
print("### hurtServer"); g("net/minecraft/world/entity/Entity.java",r"public boolean hurtServer\([^\n{]*")
print("### LivingDeathEvent"); g("net/neoforged/neoforge/event/entity/living/LivingDeathEvent.java",r"public [^\n{]*Event\([^\n{]*|getEntity\([^\n{]*")
print("### ICancellableEvent.setCanceled"); g("net/neoforged/neoforge/event/ICancellableEvent.java",r"void setCanceled\([^\n{]*")
print("### LivingIncomingDamageEvent fields"); g("net/neoforged/neoforge/event/entity/living/LivingIncomingDamageEvent.java",r"public [^\n{]*")
