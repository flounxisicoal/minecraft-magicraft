import zipfile,sys,io,re
sys.stdout=io.TextIOWrapper(sys.stdout.buffer,encoding="utf-8",errors="replace")
z=zipfile.ZipFile(r"D:\minecraft-magicraft-1.21.2\build\moddev\artifacts\neoforge-21.2.1-beta-sources.jar")
for n in ["net/neoforged/neoforge/event/entity/living/LivingIncomingDamageEvent.java",
          "net/neoforged/neoforge/event/entity/living/LivingShieldBlockEvent.java"]:
    try:
        t=z.read(n).decode()
        print("###",n)
        print(t[:2500])
    except KeyError:
        print("### MISSING",n)
