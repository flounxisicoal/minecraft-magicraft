import re

src = open(r'src\main\java\com\magicraft\data\RelicDefs.java', encoding='utf-8').read()
print_len = 0


def unesc(s):
    return re.sub(r'\\u([0-9a-fA-F]{4})', lambda m: chr(int(m.group(1), 16)), s)


rows = re.findall(r'BY_ID\.put\((\d+), new RelicDef\((.*?)\)\);', src, re.S)
want = [63, 72, 932, 933, 935, 937, 938, 940, 961, 962, 963, 964, 965, 966, 967, 968,
        1005, 1006, 1011, 10082, 1001, 1010, 27, 31, 44, 80, 901, 902, 903, 65, 76, 82, 84, 85, 37, 38, 40, 70, 73]
out = []
for rid, args in rows:
    if int(rid) not in want:
        continue
    parts = []
    depth = 0
    cur = ''
    for ch in args:
        if ch == '"':
            depth ^= 1
        if ch == ',' and depth == 0:
            parts.append(cur.strip())
            cur = ''
        else:
            cur += ch
    parts.append(cur.strip())
    name = unesc(parts[1]).strip('"') if len(parts) > 1 else '?'
    desc = unesc(parts[3]).strip('"') if len(parts) > 3 else ''
    params = ','.join(parts[5:11]) if len(parts) > 10 else ''
    out.append(f'{rid} | {name} | {desc} | {params}')
open(r'_tools\missing_ids.txt', 'w', encoding='utf-8').write('\n'.join(out))
print('wrote', len(out))
