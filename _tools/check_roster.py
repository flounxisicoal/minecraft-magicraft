"""Quick read-back of the generated MonsterDefs.java: parse every add(...) row and report the
shape of the decoded roster, so a balance regression shows up as numbers rather than as code.
"""
import collections
import re

path = r"D:\minecraft-magicraft-1.21.2\src\main\java\com\magicraft\mob\MonsterDefs.java"
src = open(path, encoding="utf-8").read()

ROW = re.compile(
    r'add\(new MonsterDef\((\d+), (\d+), (\d+), "([^"]*)", "((?:[^"\\]|\\.)*)", "((?:[^"\\]|\\.)*)", '
    r'(-?\d+|Integer\.MIN_VALUE), (true|false), (\d+), ([0-9.]+)f, ([0-9.]+)f, (true|false), '
    r'Form\.(\w+), Archetype\.(\w+), ([0-9.]+)f, ([0-9.]+)f, ([0-9.]+)f, ([0-9.]+)f, (\d+), '
    r'"((?:[^"\\]|\\.)*)", "((?:[^"\\]|\\.)*)"\)\);')
rows = ROW.findall(src)
print("parsed rows:", len(rows))


def dec(s):
    return s.encode("latin-1", "backslashreplace").decode("unicode_escape") if "\\u" in s else s


def name(r):
    return dec(r[4])

print("\n-- highest health")
for r in sorted(rows, key=lambda r: -float(r[15]))[:10]:
    print("  %s %-22s %-7s hp %6s (src %s) %s/%s" % (r[0], name(r), r[3], r[15], r[9], r[12], r[13]))

print("\n-- lowest health")
for r in sorted(rows, key=lambda r: float(r[15]))[:6]:
    print("  %s %-22s %-7s hp %6s (src %s)" % (r[0], name(r), r[3], r[15], r[9]))

print("\n-- chapter 1 monster health buckets")
b = collections.Counter()
for r in rows:
    if r[6] == "1" and r[3] == "Monster":
        b[int(float(r[15]) // 5) * 5] += 1
print(" ", sorted(b.items()))

print("\n-- grade x chapter counts")
g = collections.Counter((r[3], "endless" if r[6].startswith("Integer") else r[6]) for r in rows)
for k in sorted(g, key=lambda k: (k[0], str(k[1]))):
    print("  %-8s ch%-8s %d" % (k[0], k[1], g[k]))

print("\n-- forms", dict(collections.Counter(r[12] for r in rows)))
print("-- archetypes", dict(collections.Counter(r[13] for r in rows)))
print("\n-- rows whose note is set:", sum(1 for r in rows if r[19]))

print("\n-- sample rows")
for r in rows[:3] + rows[150:153]:
    print("  %s %-20s %s %s/%s scale %s hp %s dmg %s spd %s w %s" % (
        r[0], name(r), r[3], r[12], r[13], r[14], r[15], r[16], r[17], r[18]))
