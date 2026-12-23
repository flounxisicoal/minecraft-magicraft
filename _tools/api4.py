import zipfile, re
z=zipfile.ZipFile(r"D:\minecraft-magicraft-1.21.2\build\moddev\artifacts\neoforge-21.2.1-beta-client-extra-aka-minecraft-resources.jar")
n=[x for x in z.namelist() if "models/item" in x][:5]
print("sample:",n)
# check a 1.21.2 item model with predicate
s=z.read("assets/minecraft/models/item/bow.json").decode()
print(s[:400])
