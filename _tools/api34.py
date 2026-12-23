import zipfile,sys,io,re
sys.stdout=io.TextIOWrapper(sys.stdout.buffer,encoding="utf-8",errors="replace")
z=zipfile.ZipFile(r"D:\minecraft-magicraft-1.21.2\build\moddev\artifacts\neoforge-21.2.1-beta-sources.jar")
def show(path,pat,n=6,ctx=0):
    try: s=z.read(path).decode()
    except KeyError: print("MISSING",path); return
    print("=== "+path)
    for m in re.finditer(pat,s):
        a=max(0,m.start()-ctx); print(s[a:m.end()+ctx].replace("\n","\n   "))
        n-=1
        if n<=0: break
show("net/neoforged/neoforge/common/extensions/IMenuTypeExtension.java",r"static\s*<T[^>]*>\s*MenuType<T>\s*create",2,200)
show("net/minecraft/world/MenuProvider.java",r"default |void |OptionalInt ",4,100)
show("net/minecraft/server/level/ServerPlayer.java",r"openMenu",3,60)
