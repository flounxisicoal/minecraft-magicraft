import zipfile,sys,io,re
sys.stdout=io.TextIOWrapper(sys.stdout.buffer,encoding="utf-8",errors="replace")
z=zipfile.ZipFile(r"D:\minecraft-magicraft-1.21.2\build\moddev\artifacts\neoforge-21.2.1-beta-sources.jar")
def show(p,pat,n=6,ctx=0):
    try: t=z.read(p).decode()
    except KeyError: print("MISSING",p); return
    print("###",p)
    for m in list(re.finditer(pat,t))[:n]:
        print("   ",t[max(0,m.start()-ctx):m.end()].replace("\n","\n    ").strip()[-300:])
show("net/minecraft/world/entity/ai/attributes/AttributeModifier.java",r"public AttributeModifier\(",4)
show("net/minecraft/world/entity/ai/attributes/AttributeInstance.java",r"public (?:void|boolean|double) (?:addOrUpdateTransientModifier|addTransientModifier|removeModifier|getModifier|getValue|hasModifier)\(",10)
show("net/neoforged/neoforge/event/tick/PlayerTickEvent.java",r"public class PlayerTickEvent[^\n{]*|class PlayerTickEvent",2)
