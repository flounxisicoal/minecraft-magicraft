import os
import UnityPy

OUT = r"D:\minecraft-magicraft-1.21.2\_gamedata"
os.makedirs(OUT, exist_ok=True)
UnityPy.config.FALLBACK_UNITY_VERSION = "2022.3.62f1"

env = UnityPy.load(r"D:\steam\steamapps\common\Magicraft\Magicraft_Data\resources.assets")
wanted = {
    "SpellConfig", "TextConfig_Spell", "TextConfig_Relic", "TextConfig_Wand",
    "WandConfig", "RelicConfig", "TextConfig", "TextConfig_Update",
    "CurseConfig", "TextConfig_Curse", "EndlessSpellGrowth", "SetConfig",
    "TextConfig_Set", "RelicGroupConfig", "TextConfig_RelicGroup",
    "HandbookConfig", "TextConfig_Handbook",
}

found = {}
for o in env.objects:
    if o.type.name != "TextAsset":
        continue
    d = o.read()
    n = d.m_Name
    if n in wanted and n not in found:
        raw = d.m_Script
        if isinstance(raw, str):
            raw = raw.encode("utf-8", "surrogatepass")
        p = os.path.join(OUT, n + ".json")
        with open(p, "wb") as f:
            f.write(raw)
        found[n] = len(raw)
        print("wrote", n, len(raw))
print("missing:", sorted(wanted - set(found)))
