import zipfile, re, sys, io
sys.stdout=io.TextIOWrapper(sys.stdout.buffer,encoding="utf-8",errors="replace")
z=zipfile.ZipFile(r"D:\minecraft-magicraft-1.21.2\build\moddev\artifacts\neoforge-21.2.1-beta-sources.jar")
def read(p): return z.read(p).decode("utf-8","replace")
def find(p, pat, n=6):
    s=read(p); out=[]
    for m in re.finditer(pat, s, re.M):
        out.append(m.group(0).replace("\n"," ").strip()[:210])
        if len(out)>=n: break
    print("##", p.split("/")[-1]); [print("   ", o) for o in out]
find("net/neoforged/neoforge/registries/DeferredRegister.java", r"public static <[^\n]{0,120}create\(")
find("net/neoforged/neoforge/registries/DeferredRegister.java", r"public DeferredRegister<T> \w+\(")
find("net/minecraft/core/component/DataComponentType.java", r"public Builder<T> \w+\(|public DataComponentType<T> build\(", 8)
find("net/neoforged/neoforge/attachment/AttachmentType.java", r"public static <[^\n]{0,100}\w+\(|Builder<T> \w+\(", 10)
find("net/neoforged/neoforge/network/event/RegisterPayloadHandlersEvent.java", r"public \w+.*registrar\(", 3)
find("net/minecraft/network/protocol/common/custom/CustomPacketPayload.java", r"interface \w+|Type<", 6)
