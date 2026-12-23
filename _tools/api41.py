import zipfile,sys,io,re
sys.stdout=io.TextIOWrapper(sys.stdout.buffer,encoding="utf-8",errors="replace")
z=zipfile.ZipFile(r"D:\minecraft-magicraft-1.21.2\build\moddev\artifacts\neoforge-21.2.1-beta-sources.jar")
s=z.read("net/minecraft/client/gui/GuiGraphics.java").decode()
for m in re.finditer(r"public void blit\(",s):
    print(s[m.start():m.start()+320].split("\n\n")[0].replace("\n"," "))
    print("...")
print("=== getNearestEntity in EntityGetter?")
for p in ["net/minecraft/world/level/EntityGetter.java","net/minecraft/world/level/Level.java","net/minecraft/world/level/entity/EntityLookup.java"]:
    try: t=z.read(p).decode()
    except KeyError: continue
    if "getNearestEntity" in t:
        print("IN",p)
        for m in re.finditer(r"getNearestEntity[^\n{]*",t): print("  ",m.group(0))
print("=== InteractionResultHolder")
try:
    t=z.read("net/minecraft/world/InteractionResultHolder.java").decode(); print(t[:900])
except KeyError: print("file missing; searching")
for n in z.namelist():
    if "InteractionResultHolder" in n: print(n)
