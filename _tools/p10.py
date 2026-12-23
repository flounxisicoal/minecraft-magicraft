import json, sys, io
sys.stdout = io.TextIOWrapper(sys.stdout.buffer, encoding="utf-8", errors="replace")
import UnityPy
UnityPy.config.FALLBACK_UNITY_VERSION = "2022.3.62f1"
base=r"D:\minecraft-magicraft-1.21.2\_gamedata"
wc=json.loads(open(base+r"\WandConfig.json","rb").read().decode("utf-8"))
env = UnityPy.load(r"D:\steam\steamapps\common\Magicraft\Magicraft_Data\resources.assets")
names=[]
for o in env.objects:
    if o.type.name=="Sprite":
        try: names.append((o.read().m_Name,o.path_id))
        except Exception: pass
wand_icons=sorted(set(w["icon"] for w in wc))
print("wand icon values:", wand_icons)
for pat in ("UIWand_","UIWandIcon","Wand_","UIWand"):
    c=[n for n,_ in names if n.startswith(pat)]
    print(pat, len(c), c[:8])
# maybe icons are textures not sprites: check Texture2D names starting UIWand
