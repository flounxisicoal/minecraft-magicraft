import zipfile,sys,io,re
sys.stdout=io.TextIOWrapper(sys.stdout.buffer,encoding="utf-8",errors="replace")
z=zipfile.ZipFile(r"D:\minecraft-magicraft-1.21.2\build\moddev\artifacts\neoforge-21.2.1-beta-sources.jar")
s=z.read("net/minecraft/client/renderer/entity/EntityRenderer.java").decode()
for m in re.finditer(r"public abstract class EntityRenderer.*?\{|public void render\(|public EntityRenderState createRenderState|protected abstract void render\(|public boolean shouldRender",s):
    print(repr(s[m.start():m.end()+160]),"\n---")
