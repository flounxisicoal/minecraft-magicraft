import zipfile,sys,io,re
sys.stdout=io.TextIOWrapper(sys.stdout.buffer,encoding="utf-8",errors="replace")
z=zipfile.ZipFile(r"D:\minecraft-magicraft-1.21.2\build\moddev\artifacts\neoforge-21.2.1-beta-sources.jar")
names=[n for n in z.namelist() if re.search(r'(attachment/|event/living/LivingEntityUseItemEvent|client/event/RenderGui|event/entity/player/PlayerInteractEvent|entity/player/Player\.java|world/entity/Entity\.java)',n)]
for n in sorted(names)[:60]: print(n)
