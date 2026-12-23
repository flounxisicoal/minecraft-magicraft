import zipfile,sys,io,re
sys.stdout=io.TextIOWrapper(sys.stdout.buffer,encoding="utf-8",errors="replace")
z=zipfile.ZipFile(r"D:\minecraft-magicraft-1.21.2\build\moddev\artifacts\neoforge-21.2.1-beta-sources.jar")
t=z.read("net/minecraft/world/entity/Entity.java").decode()
for m in re.finditer(r'.*(getPersistentData|persistentData).*',t):
    print(m.group(0).strip())
print("=== AttachmentType ===")
a=z.read("net/neoforged/neoforge/attachment/AttachmentType.java").decode()
for m in re.finditer(r'\n\s*public .*',a):
    print(m.group(0).strip())
print("=== IAttachmentHolder ===")
h=z.read("net/neoforged/neoforge/attachment/IAttachmentHolder.java").decode()
for m in re.finditer(r'\n\s*(public|default|@).*',h):
    print(m.group(0).strip())
