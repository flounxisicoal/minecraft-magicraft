import zipfile,sys,io,re
sys.stdout=io.TextIOWrapper(sys.stdout.buffer,encoding="utf-8",errors="replace")
z=zipfile.ZipFile(r"D:\minecraft-magicraft-1.21.2\build\moddev\artifacts\neoforge-21.2.1-beta-sources.jar")
t=z.read("net/minecraft/client/renderer/texture/TextureAtlasSprite.java").decode()
i=t.find("isAnimation")
print("isAnimation present:",i>=0)
u=z.read("net/minecraft/client/renderer/entity/state/ArrowRenderState.java").decode()
print(u)
