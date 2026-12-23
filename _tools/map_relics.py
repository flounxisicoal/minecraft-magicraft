import io
import json
import sys

sys.stdout = io.TextIOWrapper(sys.stdout.buffer, encoding="utf-8")

BASE = r"D:\minecraft-magicraft-1.21.2\_gamedata"

names = {}
for line in open(r"D:\minecraft-magicraft-1.21.2\_tools\unity_names.txt", encoding="utf-8"):
    p = line.rstrip("\n").split("\t")
    if len(p) < 3:
        continue
    names.setdefault(p[0], set()).add(p[1])

sp = names.get("Sprite", set())
tx = names.get("Texture2D", set())
allnames = sp | tx

relics = json.loads(open(BASE + r"\RelicConfig.json", "rb").read().decode("utf-8"))
spells = json.loads(open(BASE + r"\SpellConfig.json", "rb").read().decode("utf-8"))

print("spell icons present:", sum(1 for s in spells if s.get("icon") in sp), "of", len(spells))

# relic candidate schemes
schemes = {
    "nameID": lambda r: str(r["nameID"]),
    "nameID-4M": lambda r: str(r["nameID"] - 4000000),
    "id": lambda r: str(r["id"]),
    "id+8M": lambda r: str(r["id"] + 8000000),
    "relic_icon_id": lambda r: "relic_%d" % r["id"],
}
for k, f in schemes.items():
    hit = sum(1 for r in relics if f(r) in allnames)
    print(k, "hits", hit, "of", len(relics))

# how many numeric sprite names in ranges?
import collections
nums = sorted(int(n) for n in allnames if n.isdigit())
print("numeric names count", len(nums), "min", nums[0], "max", nums[-1])
buckets = collections.Counter()
for n in nums:
    buckets[n // 100000] += 1
print("numeric bucket (hundred-thousands):", sorted(buckets.items())[:40])
