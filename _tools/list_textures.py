import os
import re
import UnityPy

SA = r"D:\steam\steamapps\common\Magicraft\Magicraft_Data\StreamingAssets\ContentArchives"


def dump(bundle_file, out_txt):
    UnityPy.config.FALLBACK_UNITY_VERSION = "2022.3.62f1"
    env = UnityPy.load(os.path.join(SA, bundle_file))
    names = []
    for obj in env.objects:
        if obj.type.name != "Texture2D":
            continue
        try:
            data = obj.read()
            names.append((data.m_Name, data.m_Width, data.m_Height))
        except Exception as e:
            names.append((f"<err {e}>", 0, 0))
    names.sort()
    with open(out_txt, "w", encoding="utf-8") as f:
        for n, w, h in names:
            f.write(f"{n}\t{w}x{h}\n")
    print(bundle_file, len(names))
    for n, w, h in names[:15]:
        print("   ", n, w, h)


dump("87bbc0d7d814e4fc229a612871048843", r"D:\minecraft-magicraft-1.21.2\_tools\tex_atlas.txt")
dump("8cd8e76bd921f31cc8d78d74ef18b440", r"D:\minecraft-magicraft-1.21.2\_tools\tex_b.txt")
dump("5f6e081296203eda0112dcc742a9499b", r"D:\minecraft-magicraft-1.21.2\_tools\tex_c.txt")
