import zipfile,sys,io,re
sys.stdout=io.TextIOWrapper(sys.stdout.buffer,encoding="utf-8",errors="replace")
z=zipfile.ZipFile(r"D:\minecraft-magicraft-1.21.2\build\moddev\artifacts\neoforge-21.2.1-beta-sources.jar")
def grep(path,pat,n=8,ctx=110):
    try: s=z.read(path).decode()
    except KeyError: print("MISSING",path); return
    print("=== "+path)
    c=0
    for m in re.finditer(pat,s):
        a=max(0,m.start()-ctx); print("   ...",s[a:m.end()+ctx].replace("\n","\n   "))
        c+=1
        if c>=n: break
grep("net/neoforged/neoforge/network/registration/PayloadRegistrar.java",r"playToServer|handler\(",4,140)
grep("net/neoforged/neoforge/network/event/RegisterPayloadHandlersEvent.java",r"registrar\(",2,90)
grep("net/neoforged/neoforge/network/PacketDistributor.java",r"sendToServer",2,80)
grep("net/neoforged/neoforge/network/handling/IPayloadContext.java",r".+",6,80)
