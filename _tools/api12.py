import zipfile, re, sys, io
sys.stdout=io.TextIOWrapper(sys.stdout.buffer,encoding="utf-8",errors="replace")
z=zipfile.ZipFile(r"D:\minecraft-magicraft-1.21.2\build\moddev\artifacts\neoforge-21.2.1-beta-sources.jar")
def grep(p, keys, maxn=14):
    try: s=z.read(p).decode("utf-8","replace").splitlines()
    except KeyError: print("MISSING", p); return
    print("##", p.split("/")[-1]); n=0
    for i,l in enumerate(s):
        if any(k in l for k in keys):
            print("  ", i+1, l.strip()[:165]); n+=1
            if n>=maxn: break
grep("net/minecraft/core/component/DataComponents.java", ["CUSTOM_MODEL_DATA","LORE","RARITY","TOOLTIP_STYLE","ENCHANTMENT_GLINT"], 6)
grep("net/minecraft/world/item/component/CustomModelData.java", ["record CustomModelData","public CustomModelData("], 3)
grep("net/minecraft/world/inventory/AbstractContainerMenu.java", ["protected static void addPlayerInventory","protected Slot addSlot","public void removed(", "protected static void addInventoryHotbar"], 6)
grep("net/neoforged/neoforge/event/BuildCreativeModeTabContentsEvent.java", ["public void accept(", "public CreativeModeTab getTab(", "public boolean "], 5)
