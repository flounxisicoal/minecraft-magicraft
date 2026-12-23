import zipfile, sys, io
sys.stdout=io.TextIOWrapper(sys.stdout.buffer,encoding="utf-8",errors="replace")
z=zipfile.ZipFile(r"D:\minecraft-magicraft-1.21.2\build\moddev\artifacts\neoforge-21.2.1-beta-sources.jar")
def grep(p, keys):
    s=z.read(p).decode("utf-8","replace").splitlines()
    print("##", p.split("/")[-1])
    for i,l in enumerate(s):
        if any(k in l for k in keys): print("  ", i+1, l.strip()[:170])
grep("net/minecraft/world/entity/EntityType.java", ["Builder<T> of", "Builder<T> sized", "Builder<T> eyeHeight", "clientTrackingRange", "updateInterval", "build("])
grep("net/neoforged/neoforge/client/event/EntityRenderersEvent.java", ["registerRenderers", "RegisterRenderers", "class"])
