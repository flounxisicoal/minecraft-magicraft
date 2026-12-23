import zipfile, sys, io
sys.stdout=io.TextIOWrapper(sys.stdout.buffer,encoding="utf-8",errors="replace")
z=zipfile.ZipFile(r"D:\minecraft-magicraft-1.21.2\build\moddev\artifacts\neoforge-21.2.1-beta-sources.jar")
n=z.namelist()
print("ItemModel class?", [x for x in n if "renderer/item/ItemModel" in x][:3])
print("ItemModelProperties?", [x for x in n if "ItemModelProperties" in x][:3])
print("ItemOverrides?", [x for x in n if "ItemOverrides" in x][:3])
print("ItemProperties?", [x for x in n if "ItemProperties" in x][:3])
print("ItemModelGenerators/ModelBakery items dir?", [x for x in n if "ItemModelGenerators" in x][:2])
