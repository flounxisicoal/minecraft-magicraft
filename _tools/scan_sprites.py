import UnityPy
UnityPy.config.FALLBACK_UNITY_VERSION = "2022.3.62f1"
env = UnityPy.load(r"D:\steam\steamapps\common\Magicraft\Magicraft_Data\resources.assets")
sprites=[]
for o in env.objects:
    if o.type.name=="Sprite":
        try:
            d=o.read(); sprites.append(d.m_Name)
        except Exception: pass
print("sprites:", len(sprites))
import re
num=[s for s in sprites if re.match(r"^7\d{6}", s)]
print("7xxxxxx sprites:", len(num), num[:20])
print("sample:", sprites[:20])
