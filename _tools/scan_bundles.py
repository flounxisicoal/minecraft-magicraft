import os
import sys
import UnityPy

SA = r"D:\steam\steamapps\common\Magicraft\Magicraft_Data\StreamingAssets\ContentArchives"


def main():
    UnityPy.config.FALLBACK_UNITY_VERSION = "2022.3.62f1"
    for fn in sorted(os.listdir(SA)):
        p = os.path.join(SA, fn)
        if not os.path.isfile(p) or fn.endswith(('.txt', '.bin', '.md')):
            continue
        try:
            env = UnityPy.load(p)
        except Exception as e:
            print("ERR", fn, e)
            continue
        counts = {}
        for obj in env.objects:
            counts[obj.type.name] = counts.get(obj.type.name, 0) + 1
        if counts:
            print(fn, os.path.getsize(p), counts)


if __name__ == "__main__":
    main()
