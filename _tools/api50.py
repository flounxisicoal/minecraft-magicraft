import zipfile,sys,io,re
sys.stdout=io.TextIOWrapper(sys.stdout.buffer,encoding="utf-8",errors="replace")
z=zipfile.ZipFile(r"D:\minecraft-magicraft-1.21.2\build\moddev\artifacts\neoforge-21.2.1-beta-sources.jar")
t=z.read("net/minecraft/world/item/Item.java").decode()
for pat in [r"public void onUseTick\([^\n{]*",r"public int getUseDuration\([^\n{]*",r"public void releaseUsing\([^\n{]*",r"public boolean canAttackBlock\([^\n{]*",r"public boolean isBarVisible\([^\n{]*",r"public int getBarWidth\([^\n{]*",r"public int getBarColor\([^\n{]*",r"public void inventoryTick\([^\n{]*",r"public Component getName\([^\n{]*",r"public void appendHoverText\([^\n{]*",r"public ItemUseAnimation getUseAnimation\([^\n{]*"]:
    print("###",pat)
    for m in re.finditer(pat,t): print("   ",m.group(0).strip())
