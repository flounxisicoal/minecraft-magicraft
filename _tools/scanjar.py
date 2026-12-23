import os,re
root=r"D:\minecraft-magicraft-1.21.2\_tools\moddev"
hits={}
for dp,dn,fn in os.walk(root):
    for f in fn:
        if not f.endswith(".class"): continue
        p=os.path.join(dp,f)
        b=open(p,'rb').read()
        for m in re.finditer(rb'[ -~]{12,}', b):
            s=m.group().decode('latin1')
            if 'neoforged.net' in s or 'https://maven' in s or 'forgecdn' in s:
                hits.setdefault(s,set()).add(f)
for s in sorted(hits):
    print(s, '||', ','.join(sorted(hits[s]))[:120])
