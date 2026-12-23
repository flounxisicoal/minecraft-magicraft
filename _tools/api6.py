import zipfile, re
z=zipfile.ZipFile(r"D:\minecraft-magicraft-1.21.2\build\moddev\artifacts\neoforge-21.2.1-beta-sources.jar")
s=z.read("net/neoforged/neoforge/registries/DeferredRegister.java").decode()
for m in re.finditer(r"public (static )?<[^>]+> [A-Za-z]+ [a-zA-Z]+\(|public DeferredRegister<[^>]+>|public static <[^>]+> DeferredRegister", s):
    print(m.group(0)[:160])
print("---- DataComponentType builder ----")
s2=z.read("net/minecraft/core/component/DataComponentType.java").decode()
for m in re.finditer(r"public static .*Builder.*", s2):
    print(m.group(0)[:200])
for m in re.finditer(r"public interface Builder<T> \{|Builder<T> persistent|Builder<T> networkSynchronized|Builder<T> cacheEncoding|DataComponentType<T> build", s2):
    print("  ", m.group(0)[:120])
