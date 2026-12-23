import re,io,sys
sys.stdout=io.TextIOWrapper(sys.stdout.buffer,encoding="utf-8",errors="replace")
t=open(r"D:\minecraft-magicraft-1.21.2\src\main\java\com\magicraft\data\RelicDefs.java",encoding="utf-8").read()
rows=re.findall(r'new RelicDef\((\d+),\s*"((?:[^"\\]|\\.)*)",\s*"((?:[^"\\]|\\.)*)",\s*"((?:[^"\\]|\\.)*)",\s*([-\d]+),\s*([-\d]+),\s*([-\d]+),\s*([-\d]+),\s*([-\d.]+)f,\s*([-\d.]+)f,\s*([-\d.]+)f\)',t)
print(len(rows))
def u(s):
    return s.encode().decode("unicode_escape")
for r in rows:
    i,name,en,desc,mc,i1,i2,i3,f1,f2,f3=r
    print(f"{i}|{u(name)}|{u(en)}|{u(desc)}|max={mc}|i={i1},{i2},{i3}|f={f1},{f2},{f3}")
