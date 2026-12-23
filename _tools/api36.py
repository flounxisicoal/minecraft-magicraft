import zipfile,sys,io,re
sys.stdout=io.TextIOWrapper(sys.stdout.buffer,encoding="utf-8",errors="replace")
z=zipfile.ZipFile(r"D:\minecraft-magicraft-1.21.2\build\moddev\artifacts\neoforge-21.2.1-beta-sources.jar")
def grep(path,pat,n=6,ctx=120):
    try: s=z.read(path).decode()
    except KeyError: print("MISSING",path); return
    print("=== "+path)
    c=0
    for m in re.finditer(pat,s):
        a=max(0,m.start()-ctx); print("   ...",s[a:m.end()+ctx].replace("\n","\n   "))
        c+=1
        if c>=n: break
grep("net/minecraft/client/renderer/entity/EntityRenderer.java",r"public void render\(",2,220)
grep("net/minecraft/client/renderer/RenderType.java",r"entityTranslucentEmissive",2,80)
grep("net/minecraft/client/renderer/MultiBufferSource.java",r"getBuffer\(",2,60)
grep("net/neoforged/neoforge/client/event/EntityRenderersEvent.java",r"registerEntityRenderer",2,80)
