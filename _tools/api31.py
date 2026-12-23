import zipfile, sys, io
sys.stdout=io.TextIOWrapper(sys.stdout.buffer,encoding="utf-8",errors="replace")
z=zipfile.ZipFile(r"D:\minecraft-magicraft-1.21.2\build\moddev\artifacts\neoforge-21.2.1-beta-sources.jar")
def grep(p,keys,n=8):
    try: s=z.read(p).decode("utf-8","replace").splitlines()
    except KeyError: print("MISSING",p); return
    print("##",p.split("/")[-1]); c=0
    for i,l in enumerate(s):
        if any(k in l for k in keys):
            print("  ",i+1,l.strip()[:150]); c+=1
            if c>=n: break
grep("net/minecraft/client/gui/GuiGraphics.java",["public void renderItem(","public void blit(ResourceLocation"],6)
grep("net/minecraft/client/gui/screens/Screen.java",["public boolean mouseClicked(","protected void init()","public void render(GuiGraphics","public void renderBackground(GuiGraphics"],6)
grep("net/minecraft/client/renderer/RenderType.java",["public static RenderType entityTranslucentEmissive","public static RenderType lightning","public static RenderType entityTranslucent("],4)
