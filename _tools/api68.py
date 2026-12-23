import zipfile,sys,io,re
sys.stdout=io.TextIOWrapper(sys.stdout.buffer,encoding="utf-8",errors="replace")
z=zipfile.ZipFile(r"D:\minecraft-magicraft-1.21.2\build\moddev\artifacts\neoforge-21.2.1-beta-sources.jar")
t=z.read("net/neoforged/neoforge/common/NeoForgeMod.java").decode()
for m in re.finditer(r"public static final (?:DeferredHolder|Holder)<Attribute> [A-Z_]+[^\n;]*",t): print(m.group(0).strip()[:150])
