import zipfile,sys,io,re
sys.stdout=io.TextIOWrapper(sys.stdout.buffer,encoding="utf-8",errors="replace")
z=zipfile.ZipFile(r"D:\minecraft-magicraft-1.21.2\build\moddev\artifacts\neoforge-21.2.1-beta-sources.jar")
for n in ["net/neoforged/neoforge/event/entity/living/LivingFallEvent.java",
          "net/neoforged/neoforge/event/entity/living/LivingEntityUseItemEvent.java",
          "net/neoforged/neoforge/event/entity/player/PlayerEvent.java",
          "net/neoforged/neoforge/event/entity/living/LivingDamageEvent.java",
          "net/neoforged/neoforge/event/entity/living/LivingChangeTargetEvent.java",
          "net/neoforged/neoforge/event/entity/player/PlayerXpEvent.java"]:
    try:
        t=z.read(n).decode()
        print("###",n)
        for m in re.finditer(r'\n\s*(?:public|protected)\s+(?:static\s+)?(?:final\s+)?(?:abstract\s+)?(?:class|interface|record|[\w<>\[\],\. ]+\s+\w+\()',t):
            print("   ",m.group(0).strip())
    except KeyError:
        print("### MISSING",n)
