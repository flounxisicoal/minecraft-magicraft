import sys,io,json
sys.stdout=io.TextIOWrapper(sys.stdout.buffer,encoding="utf-8",errors="replace")
p=r"D:\minecraft-magicraft-1.21.2\_gamedata\TextConfig_Spell.json"
b=open(p,"rb").read()
for enc in ("utf-8","utf-8-sig","gbk","gb18030"):
    try:
        s=b.decode(enc)
    except Exception as e:
        print(enc,"FAIL",e.__class__.__name__); continue
    data=json.loads(s)
    print(enc,"OK rows",len(data))
    print("  sample:",json.dumps(data[0],ensure_ascii=False)[:160])
