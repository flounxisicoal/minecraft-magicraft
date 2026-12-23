import zipfile,sys,io,re
sys.stdout=io.TextIOWrapper(sys.stdout.buffer,encoding="utf-8",errors="replace")
z=zipfile.ZipFile(r"D:\minecraft-magicraft-1.21.2\build\moddev\artifacts\neoforge-21.2.1-beta-sources.jar")
s=z.read("net/minecraft/client/renderer/entity/EntityRenderer.java").decode()
for m in re.finditer(r"\n    public [^\n{]*\(|\n    protected [^\n{]*\(|\n    public abstract[^\n{]*\(",s):
    print(m.group(0).strip())
print("=== EntityRenderState")
s2=z.read("net/minecraft/client/renderer/entity/state/EntityRenderState.java").decode()
print(s2[:1200])
