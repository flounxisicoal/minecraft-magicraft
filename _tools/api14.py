import zipfile, sys, io
sys.stdout=io.TextIOWrapper(sys.stdout.buffer,encoding="utf-8",errors="replace")
z=zipfile.ZipFile(r"D:\minecraft-magicraft-1.21.2\build\moddev\artifacts\neoforge-21.2.1-beta-sources.jar")
def grep(p, keys, n=8):
    try: s=z.read(p).decode("utf-8","replace").splitlines()
    except KeyError: print("MISSING", p); return
    print("##", p); c=0
    for i,l in enumerate(s):
        if any(k in l for k in keys):
            print("  ", i+1, l.strip()[:160]); c+=1
            if c>=n: break
grep("net/minecraft/world/entity/EntityType.java", ["public EntityType<T> build(", "public static class Builder"], 6)
grep("net/neoforged/neoforge/registries/DeferredRegister.java", ["createDataComponents", "class DataComponents", "createItems"], 6)
grep("net/neoforged/neoforge/attachment/AttachmentType.java", ["public static <S extends Tag", "public static <T> Builder<T> builder", "public Builder<T> build("], 6)
grep("net/minecraft/world/item/Item.java", ["public void appendHoverText(", "public InteractionResultHolder<ItemStack> use("], 6)
