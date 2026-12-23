import json,sys,io
from collections import Counter
sys.stdout=io.TextIOWrapper(sys.stdout.buffer,encoding="utf-8",errors="replace")
base=r"D:\minecraft-magicraft-1.21.2\_gamedata"
rc=json.loads(open(base+r"\RelicConfig.json","rb").read().decode("utf-8"))
print("abilityType dist:", Counter(r["abilityType"] for r in rc).most_common(40))
