import zipfile,sys,io,re
sys.stdout=io.TextIOWrapper(sys.stdout.buffer,encoding="utf-8",errors="replace")
z=zipfile.ZipFile(r"D:\minecraft-magicraft-1.21.2\build\moddev\artifacts\neoforge-21.2.1-beta-sources.jar")
t=z.read("net/minecraft/client/renderer/entity/EntityRenderer.java").decode()
print("\n".join(l for l in t.split("\n")[:60]))
i=t.find("public void extractRenderState"); print("=== extract\n",t[i:i+400])
i=t.find("public abstract S createRenderState"); print("=== create\n",t[i-80:i+260])
