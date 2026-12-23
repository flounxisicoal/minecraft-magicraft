import zipfile, re
z=zipfile.ZipFile(r"D:\minecraft-magicraft-1.21.2\build\moddev\artifacts\neoforge-21.2.1-beta-sources.jar")
def show(path, pat):
    s=z.read(path).decode("utf-8","replace")
    for m in re.finditer(pat, s, re.M):
        print(m.group(0))
print("=== RegisterGuiLayersEvent public API ===")
show("net/neoforged/neoforge/client/event/RegisterGuiLayersEvent.java", r"public .*register.*\(.*")
print("=== RegisterMenuScreensEvent ===")
show("net/neoforged/neoforge/client/event/RegisterMenuScreensEvent.java", r"public .*\(.*")
