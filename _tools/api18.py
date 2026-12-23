import zipfile, sys, io
sys.stdout=io.TextIOWrapper(sys.stdout.buffer,encoding="utf-8",errors="replace")
z=zipfile.ZipFile(r"D:\minecraft-magicraft-1.21.2\build\moddev\artifacts\neoforge-21.2.1-beta-sources.jar")
s=z.read("net/minecraft/core/registries/Registries.java").decode()
for k in ("DATA_COMPONENT_TYPE","MENU","CREATIVE_MODE_TAB","ENTITY_TYPE","DATA_ATTACHMENT_TYPE"):
    for line in s.splitlines():
        if k in line: print(line.strip()[:120])
print("=== MenuType ===")
s2=z.read("net/minecraft/world/inventory/MenuType.java").decode()
print([l.strip()[:110] for l in s2.splitlines() if "public static <T extends AbstractContainerMenu> MenuType<T> create(" in l])
print("=== NetworkContext / IPayloadContext ===")
s3=z.read("net/neoforged/neoforge/network/handling/IPayloadContext.java").decode()
print([l.strip()[:110] for l in s3.splitlines() if "void enqueueWork" in l or "Player player(" in l])
