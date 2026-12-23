import zipfile, re, sys, io
sys.stdout=io.TextIOWrapper(sys.stdout.buffer,encoding="utf-8",errors="replace")
z=zipfile.ZipFile(r"D:\minecraft-magicraft-1.21.2\build\moddev\artifacts\neoforge-21.2.1-beta-sources.jar")
def read(p): return z.read(p).decode("utf-8","replace")
s=read("net/neoforged/neoforge/registries/DeferredRegister.java")
i=s.find("public static <T> DeferredRegister<T> create(")
while i>0:
    print(">>", s[i:i+260].replace("\n"," "))
    i=s.find("public static <T> DeferredRegister<T> create(", i+1)
print("=== Attachments/attachment helper ===")
s2=read("net/neoforged/neoforge/atta")
