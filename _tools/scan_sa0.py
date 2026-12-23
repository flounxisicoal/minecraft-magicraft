import UnityPy
UnityPy.config.FALLBACK_UNITY_VERSION = "2022.3.62f1"
p = r"D:\steam\steamapps\common\Magicraft\Magicraft_Data\sharedassets0.assets"
env = UnityPy.load(p)
c = {}
for o in env.objects:
    c[o.type.name] = c.get(o.type.name,0)+1
print(c.get("Texture2D"), "textures")
names=[]
for o in env.objects:
    if o.type.name=="Texture2D":
        d=o.read(); names.append((d.m_Name,d.m_Width,d.m_Height))
names.sort()
for n,w,h in names[:60]: print(n,w,h)
print("total",len(names))
