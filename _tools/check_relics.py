import os
import re

ROOT = r'src\main\java\com\magicraft'
files = []
for base, _dirs, names in os.walk(ROOT):
    for n in names:
        if n.endswith('.java'):
            files.append(os.path.join(base, n))

blob = ''
for f in files:
    blob += open(f, encoding='utf-8').read() + '\n'

eff = open(os.path.join(ROOT, 'relic', 'RelicEffects.java'), encoding='utf-8').read()
consts = dict((k, int(v)) for k, v in re.findall(r'public static final int (\w+) = (\d+);', eff))

defs = open(os.path.join(ROOT, 'data', 'RelicDefs.java'), encoding='utf-8').read()


def unesc(s):
    return re.sub(r'\\u([0-9a-fA-F]{4})', lambda m: chr(int(m.group(1), 16)), s)


names = {}
for rid, args in re.findall(r'BY_ID\.put\((\d+), new RelicDef\((.*?)\)\);', defs, re.S):
    first = args.split(',')[1].strip()
    names[int(rid)] = unesc(first.strip('"'))

missing = []
for name, rid in consts.items():
    # A relic counts as honoured when something outside RelicEffects uses its constant.
    used = re.search(r'RelicEffects\.' + name + r'\b', blob) is not None
    if not used:
        missing.append((rid, name, names.get(rid, '?')))

missing.sort()
print('relics with a constant but no behaviour hook:', len(missing))
for rid, name, label in missing:
    print(f'  {rid:>6} {name:<24} {label}')
