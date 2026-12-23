import UnityPy, re
UnityPy.config.FALLBACK_UNITY_VERSION = "2022.3.62f1"
for p in [r"D:\steam\steamapps\common\Magicraft\Magicraft_Data\resources.assets",
          r"D:\steam\steamapps\common\Magicraft\Magicraft_Data\globalgamemanagers.assets"]:
    env = UnityPy.load(p)
    names=[]
    for o in env.objects:
        if o.type.name=="Texture2D":
            try:
                d=o.read(); names.append(d.m_Name)
            except Exception: pass
    print(p.split("\\")[-1], "tex:", len(names))
    for n in names[:40]: print("  ", n)
