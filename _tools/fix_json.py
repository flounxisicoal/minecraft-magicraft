import os
root = r"D:\minecraft-magicraft-1.21.2\src\main\resources"
n = 0
for dp, dn, fn in os.walk(root):
    for f in fn:
        if not f.endswith(".json"):
            continue
        p = os.path.join(dp, f)
        b = open(p, "rb").read()
        if b.startswith(b"\xef\xbb\xbf"):
            open(p, "wb").write(b[3:].replace(b"\r\n", b"\n"))
            n += 1
        else:
            # normalise CRLF produced by PowerShell elsewhere
            nb = b.replace(b"\r\n", b"\n")
            if nb != b:
                open(p, "wb").write(nb)
                n += 1
print("cleaned", n)
