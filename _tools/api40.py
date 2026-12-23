import zipfile,sys,io,re
sys.stdout=io.TextIOWrapper(sys.stdout.buffer,encoding="utf-8",errors="replace")
z=zipfile.ZipFile(r"D:\minecraft-magicraft-1.21.2\build\moddev\artifacts\neoforge-21.2.1-beta-sources.jar")
s=z.read("net/minecraft/world/level/EntityGetter.java").decode()
for m in re.finditer(r"\n    (?:default |public )?<T extends Entity> [^\n{]*getNearestEntity[^\n{]*",s):
    print(m.group(0).strip())
print("--- InteractionResultHolder")
s2=z.read("net/minecraft/world/InteractionResult.java").decode()
for m in re.finditer(r"\n    public static <T> net.minecraft.world.ItemInteractionResult[^\n{]*|Static Holder|class Holder",s2):
    print(m.group(0).strip())
print("--- GuiGraphics.blit")
s3=z.read("net/minecraft/client/gui/GuiGraphics.java").decode()
for m in re.finditer(r"\n    public void blit\([^\n{]*",s3):
    print(m.group(0).strip())
