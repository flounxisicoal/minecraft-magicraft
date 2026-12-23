import json, collections
rows = json.load(open(r'D:\minecraft-magicraft-1.21.2\_gamedata\enemy_roster.json', encoding='utf-8'))
c = collections.Counter((str(r['chapter']), r['unitType']) for r in rows)
for k in sorted(c):
    print(k, c[k])
print('total', len(rows))
