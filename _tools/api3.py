import zipfile, re
z=zipfile.ZipFile(r"D:\minecraft-magicraft-1.21.2\build\moddev\artifacts\neoforge-21.2.1-beta-sources.jar")
names=z.namelist()
# find LayeredDraw
cand=[n for n in names if "LayeredDraw" in n]
print(cand)
for c in cand:
    s=z.read(c).decode("utf-8","replace")
    for m in re.finditer(r"(public interface Layer|void render|public <M extends)", s, re.M):
        i=m.start(); print(c, "::", s[i:i+220].replace("\n"," ")[:220])
print("=== register in RegisterMenuScreensEvent ===")
s=z.read("net/neoforged/neoforge/client/event/RegisterMenuScreensEvent.java").decode()
i=s.find("public <M extends"); print(s[i:i+320])
