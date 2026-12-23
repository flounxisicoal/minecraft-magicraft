import UnityPy
UnityPy.config.FALLBACK_UNITY_VERSION = "2022.3.62f1"
env = UnityPy.load(r"D:\steam\steamapps\common\Magicraft\Magicraft_Data\resources.assets")
for o in env.objects:
    if o.type.name in ("TextAsset",):
        try:
            d=o.read(); n=d.m_Name
            if any(k in n for k in ("Spell","Relic","Text","Wand","Config")):
                print("TA", n, len(d.m_Script))
        except Exception as e: pass
