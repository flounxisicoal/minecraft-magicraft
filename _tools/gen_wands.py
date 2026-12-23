"""Generate WandDefs.java from Magicraft's WandConfig / TextConfig_Wand tables."""
import json
import os
import sys
import io

sys.stdout = io.TextIOWrapper(sys.stdout.buffer, encoding="utf-8", errors="replace")
BASE = r"D:\minecraft-magicraft-1.21.2\_gamedata"
OUT = r"D:\minecraft-magicraft-1.21.2\src\main\java\com\magicraft\data"


def load(n):
    b = open(os.path.join(BASE, n + ".json"), "rb").read()
    for enc in ("utf-8", "utf-8-sig", "gbk"):
        try:
            return json.loads(b.decode(enc))
        except Exception:
            pass
    raise SystemExit("cannot decode " + n)


def jstr(s):
    s = str(s if s is not None else "")
    s = s.replace("\\", "\\\\").replace('"', '\\"').replace("\r", "").replace("\n", " ")
    # Pure-ASCII escapes, so javac's platform encoding can never mangle wand names.
    out = []
    for ch in s:
        code = ord(ch)
        if 32 <= code < 127:
            out.append(ch)
        elif code > 0xFFFF:
            code -= 0x10000
            out.append("\\u%04x\\u%04x" % (0xD800 + (code >> 10), 0xDC00 + (code & 0x3FF)))
        else:
            out.append("\\u%04x" % code)
    return '"' + "".join(out) + '"'


def jf(x):
    return "%.4ff" % float(x or 0)


def slots_string(entries, spell_ids):
    """Encode fixed starting spells as space separated 'spellId:slotIndex' or empty."""
    parts = []
    for i, e in enumerate(entries or []):
        if not e:
            continue
        sid = e.get("id")
        if not sid or int(sid) not in spell_ids:
            continue
        parts.append("%d:%d" % (int(sid), i))
    return " ".join(parts)


def main():
    wc = load("WandConfig")
    tw = {int(t["id"]): t for t in load("TextConfig_Wand")}
    spells = {int(s["id"]) for s in load("SpellConfig")}
    rows = []
    for w in sorted(wc, key=lambda x: x["id"]):
        wid = int(w["id"])
        t = tw.get(5000000 + wid) or {}
        zh = t.get("chineseS", "")
        if not zh:
            continue
        en = t.get("english") or zh
        slots = w.get("normalSlots") or []
        rows.append(dict(
            id=wid, zh=zh, en=en,
            ability=int(w.get("specialAbility") or 0),
            interval=float(w.get("shootInterval") or 0.15),
            cooldown=float(w.get("coolDown") or 0),
            angle=float(w.get("angle") or 0),
            maxmp=float(w.get("maxMP") or 50),
            regen=float(w.get("mpRecovery") or 10),
            shoot=int(w.get("shootCount") or 1),
            cost=float(w.get("costCorrection") or 100),
            crit=float(w.get("criticalChance") or 0),
            dmg=float(w.get("damageCorrection") or 100),
            slotCount=len(slots),
            locked=",".join("true" if (w.get("normalSlotIsLock") or [])[i:i + 1] == [True] else "false"
                            for i in range(len(slots))) or "",
            start=slots_string(slots, spells),
            price=int(w.get("priceCoin") or 0),
        ))

    lines = ["package com.magicraft.data;", "",
             "import java.util.LinkedHashMap;", "import java.util.Map;", "",
             "/** Wand table generated from Magicraft's WandConfig / TextConfig_Wand tables. */",
             "public final class WandDefs {",
             "    private static final Map<Integer, WandDef> BY_ID = new LinkedHashMap<>();", "",
             "    static {"]
    for r in rows:
        lines.append(
            "        BY_ID.put({id}, new WandDef({id}, {zh}, {en}, {ability}, {interval}, {cd}, {angle}, {mp}, {regen}, "
            "{shoot}, {cost}, {crit}, {dmg}, {n}, {locked}, \"{start}\", {price}));".format(
                id=r["id"], zh=jstr(r["zh"]), en=jstr(r["en"]), ability=r["ability"],
                interval=jf(r["interval"]), cd=jf(r["cooldown"]), angle=jf(r["angle"]),
                mp=jf(r["maxmp"]), regen=jf(r["regen"]), shoot=r["shoot"],
                cost=jf(r["cost"]), crit=jf(r["crit"]), dmg=jf(r["dmg"]),
                n=r["slotCount"], locked=jstr(r["locked"]), start=r["start"], price=r["price"]))
    lines += ["    }", "",
              "    private WandDefs() {}", "",
              "    public static Map<Integer, WandDef> all() {", "        return BY_ID;", "    }", "",
              "    public static WandDef get(int id) {", "        return BY_ID.get(id);", "    }", "}"]
    os.makedirs(OUT, exist_ok=True)
    with open(os.path.join(OUT, "WandDefs.java"), "w", encoding="utf-8") as f:
        f.write("\n".join(lines) + "\n")
    print("wands written:", len(rows))


main()
