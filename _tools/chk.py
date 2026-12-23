import io,sys
sys.stdout=io.TextIOWrapper(sys.stdout.buffer,encoding="utf-8",errors="replace")
s=open(r"D:\minecraft-magicraft-1.21.2\src\main\java\com\magicraft\data\SpellDefs.java",encoding="utf-8").read()
i=s.find("10011")
print(s[i:i+430])
