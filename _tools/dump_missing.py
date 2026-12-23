import re

src = open(r'src\main\java\com\magicraft\data\RelicDefs.java', encoding='utf-8').read()
rows = re.findall(r'BY_ID\.put\((\d+), new RelicDef\((.*?)\)\);', src, re.S)
want = [967, 968, 937, 10082, 933, 66, 62, 72, 76, 938, 44, 40, 902, 68, 27, 966, 1005, 64, 63, 965, 24, 964, 65, 77,
        1004, 963, 82, 901, 31, 37, 28, 25, 1010, 935, 70, 1008, 1001, 962, 84, 18, 69, 940, 1011, 939, 903, 80, 1006,
        67, 59, 38, 32, 85, 961, 1002, 86, 932, 81, 79, 1003, 73]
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
    # id, name, nameEn, desc, descEn, maxStack, int1..3, float1..3
    try:
        name = parts[1]
    except IndexError:
        name = '?'
    print(rid, '|', name[:40], '|', parts[3][:120] if len(parts) > 3 else '', '|', ','.join(parts[5:11]) if len(parts) > 10 else '')
