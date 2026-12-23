import zipfile, sys, io
sys.stdout=io.TextIOWrapper(sys.stdout.buffer,encoding="utf-8",errors="replace")
z=zipfile.ZipFile(r"D:\minecraft-magicraft-1.21.2\build\moddev\artifacts\neoforge-21.2.1-beta-sources.jar")
s=z.read("net/neoforged/neoforge/client/event/EntityRenderersEvent.java").decode().splitlines()
for i,l in enumerate(s[85:125]): print(i+86, l[:140])
