"""Generate SpellDefs.java / RelicDefs.java from the extracted Magicraft config tables."""
import json
import os
import re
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


# abilityType -> Behavior enum constant. Anything unmapped falls back to a generic
# behaviour chosen from the spell's own shape so every spell still does something sane.
BEHAVIOR = {
    1000: "NONE",
    1001: "BOLT",
    1002: "ROLLBALL",
    1003: "BUTTERFLY",
    1004: "LASER",
    1005: "FUSE",
    1006: "WISP",
    1007: "BLACK_HOLE",
    1008: "NOVA",
    1009: "MANA_ABSORB",
    1010: "SERPENT",
    1011: "DISINTEGRATE",
    1012: "MINE",
    1013: "METEOR",
    1014: "RAINBOW",
    1015: "NOVA",
    1016: "DASH",
    1017: "SERPENT",
    1018: "AURA",
    1019: "WASHER",
    1020: "COIN",
    1021: "BREAKER",
    1022: "BOOMERANG",
    1023: "BLADE",
    1024: "BUBBLE",
    1025: "BREATH",
    1026: "STAR",
    1027: "NOVA",
    1028: "BOLT",
    1029: "TELEPORT",
    1030: "HARPOON",
    1031: "SHOTGUN",
    1032: "STAR",
    1033: "MIST",
    # summons are represented as allied magic constructs
    2001: "SUMMON", 2002: "SUMMON", 2003: "SUMMON", 2004: "SUMMON",
    2005: "SUMMON", 2006: "SUMMON", 2007: "SUMMON", 2008: "SUMMON", 2009: "SUMMON",
    # enhancers
    3102: "E_DAMAGE", 3103: "E_DURATION", 3104: "E_POWER_SAVE", 3105: "E_CRIT",
    3106: "E_SPEED", 3107: "E_RADIUS", 3108: "E_SUMMON_HP", 3101: "E_THUNDER",
    3111: "E_FIRE", 3113: "E_RADIUS_DOWN", 3116: "E_END_TELEPORT", 3117: "E_RANDOM_ROT",
    3118: "E_SACRIFICE", 3120: "E_TEAM_SPRITE", 3121: "E_REFRACTION", 3122: "E_UNYIELDING",
    3123: "E_OVERDRIVE", 3124: "E_FAT", 3125: "E_REVERSE", 3126: "E_LEVEL",
    3127: "E_SOULMATE", 3128: "E_SPEED_TO_DURATION", 3130: "E_RANDOM_TP",
    3201: "E_ON_OVER", 3202: "E_ON_OVER_SPLIT", 3203: "E_ON_MOVE", 3204: "E_ON_ROTATE",
    3205: "E_ON_HIT",
    # projectile-shaping enhancers
    3001: "E_VOLLEY", 3002: "E_MULTISHOT", 3003: "E_TOTAL_SCATTER", 3006: "E_PIERCE",
    3007: "E_LIGHTNING_CHAIN", 3008: "E_HOVER", 3009: "E_ORBIT", 3010: "E_FOLLOW_CURSOR",
    3011: "E_HOMING", 3012: "E_BOUNCE", 3013: "E_SPLIT", 3014: "E_FREEZE",
    3015: "E_PARASITE", 3004: "E_MUCUS", 3005: "E_VENOM",
    3114: "E_FOLLOW_OWNER", 3115: "E_FUSION_SUMMON", 3112: "E_PULL_CRYSTAL",
    3110: "E_LIFELINE", 3109: "E_MIMIC", 3001: "E_VOLLEY",
    # rune / container passives
    4001: "P_SACRIFICE_BALL", 4002: "P_EMPTY", 4003: "P_MANA_ESSENCE", 4004: "P_CHARGE",
    4005: "P_WAND_SPIRIT", 4006: "P_FORCE_CD", 4007: "P_EXTENDER", 4008: "P_ECHO",
    4009: "P_MANA_INTERFACE", 4010: "P_ALL_FIELD", 4011: "P_EQUAL_ANGLE",
    4012: "P_UMBRELLA", 4013: "P_HAMMER", 4014: "P_LASER_BEAM", 4019: "P_LETHAL_BLADE",
    4020: "P_EMBRYO", 4021: "P_MANA_TENDRIL", 4023: "P_MANA_TO_CHARGE",
    4024: "P_HARPOON", 4025: "P_RUNE_RED", 4026: "P_RUNE_GREEN", 4027: "P_RUNE_BLUE",
}

ENHANCE_PREFIX = "E_"


def jstr(s):
    if s is None:
        return '""'
    s = str(s)
    s = s.replace("\\", "\\\\").replace('"', '\\"').replace("\r", "").replace("\n", " ")
    # Keep the generated sources pure ASCII so javac's platform encoding can never mangle names.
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
    v = float(x or 0)
    return "%.4ff" % v


def main():
    sc = load("SpellConfig")
    texts = {int(t["id"]): t for t in load("TextConfig_Spell")}

    def txt(i, off, field="chineseS"):
        t = texts.get(off + i)
        return t.get(field, "") if t else ""

    rows = []
    for s in sorted(sc, key=lambda x: x["id"]):
        sid = int(s["id"])
        if sid in (20000, 30000, 10001):
            continue  # editor placeholder rows
        beh = BEHAVIOR.get(int(s.get("abilityType") or 0))
        if beh is None:
            beh = "BOLT"
        zh = txt(sid, 7000000, "chineseS")
        en = txt(sid, 7000000, "english")
        desc_zh = txt(sid, 7100000, "chineseS") or txt(sid, 7200000, "chineseS")
        desc_en = txt(sid, 7100000, "english") or txt(sid, 7200000, "english")
        if not zh:
            continue
        rows.append(dict(
            id=sid, beh=beh, zh=zh, en=en or zh, dzh=desc_zh, den=desc_en or desc_zh,
            useType=int(s.get("useType") or 0), level=int(s.get("level") or 1),
            damage=float(s.get("damage") or 0), mp=int(s.get("mpCost") or 0),
            slotCost=int(s.get("slotCost") or 1), shootCount=int(s.get("shootCount") or 1),
            speed=float(s.get("speed") or 0), duration=float(s.get("duration") or 0),
            radius=float(s.get("radius") or 0), knockback=float(s.get("knockback") or 0),
            recoil=float(s.get("recoil") or 0), crit=float(s.get("criticalChance") or 0),
            gravity=float(s.get("gravity") or 0), upSpeed=float(s.get("upSpeed") or 0),
            f1=float(s.get("float1") or 0), f2=float(s.get("float2") or 0), f3=float(s.get("float3") or 0),
            i1=int(s.get("int1") or 0), i2=int(s.get("int2") or 0), i3=int(s.get("int3") or 0),
            isDps=bool(s.get("isDPS")), icon=str(s.get("icon") or ""),
        ))

    os.makedirs(OUT, exist_ok=True)
    lines = []
    lines.append("package com.magicraft.data;")
    lines.append("")
    lines.append("import com.magicraft.spell.Behavior;")
    lines.append("import com.magicraft.spell.SpellType;")
    lines.append("import java.util.LinkedHashMap;")
    lines.append("import java.util.Map;")
    lines.append("")
    lines.append("/**")
    lines.append(" * Spell table generated from Magicraft's own SpellConfig / TextConfig_Spell tables,")
    lines.append(" * so names, damage, mana cost and slot cost match the source game.")
    lines.append(" */")
    lines.append("public final class SpellDefs {")
    lines.append("    private static final Map<Integer, SpellDef> BY_ID = new LinkedHashMap<>();")
    lines.append("")
    lines.append("    private static void add(SpellDef d) {")
    lines.append("        BY_ID.put(d.id(), d);")
    lines.append("    }")
    lines.append("")
    lines.append("    static {")
    for r in rows:
        stype = "MISSILE"
        if r["beh"].startswith(ENHANCE_PREFIX):
            stype = "ENHANCE"
        elif r["beh"].startswith("P_"):
            stype = "PASSIVE"
        elif r["useType"] == 1:
            stype = "SUMMON"
        lines.append(
            "        add(new SpellDef({id}, Behavior.{beh}, SpellType.{st}, {level}, {fdamage}, {mp}, {slot}, "
            "{shoot}, {speed}, {dur}, {radius}, {knock}, {crit}, {f1}, {f2}, {f3}, {i1}, {i2}, {i3}, {dps}, "
            "{zh}, {en}, {dzh}, {den}, {icon}));".format(
                id=r["id"], beh=r["beh"], st=stype, level=r["level"],
                fdamage=jf(r["damage"]), mp=r["mp"], slot=r["slotCost"], shoot=r["shootCount"],
                speed=jf(r["speed"]), dur=jf(r["duration"]), radius=jf(r["radius"]),
                knock=jf(r["knockback"]), crit=jf(r["crit"]),
                f1=jf(r["f1"]), f2=jf(r["f2"]), f3=jf(r["f3"]),
                i1=r["i1"], i2=r["i2"], i3=r["i3"], dps="true" if r["isDps"] else "false",
                zh=jstr(r["zh"]), en=jstr(r["en"]), dzh=jstr(r["dzh"]), den=jstr(r["den"]),
                icon=jstr(r["icon"])))
    lines.append("    }")
    lines.append("")
    lines.append("    private SpellDefs() {}")
    lines.append("")
    lines.append("    public static Map<Integer, SpellDef> all() {")
    lines.append("        return BY_ID;")
    lines.append("    }")
    lines.append("")
    lines.append("    public static SpellDef get(int id) {")
    lines.append("        return BY_ID.get(id);")
    lines.append("    }")
    lines.append("}")
    with open(os.path.join(OUT, "SpellDefs.java"), "w", encoding="utf-8") as f:
        f.write("\n".join(lines) + "\n")
    print("spells written:", len(rows))

    # ---- relics ----
    rc = load("RelicConfig")
    rt = {int(t["id"]): t for t in load("TextConfig_Relic")}
    rrows = []
    for r in sorted(rc, key=lambda x: x["id"]):
        rid = int(r["id"])
        t = rt.get(4000000 + rid) or {}
        zh = t.get("chineseS", "")
        en = t.get("english", "") or zh
        desc = t.get("chineseS", "")
        if not zh:
            continue
        rrows.append(dict(id=rid, zh=zh, en=en,
                          maxCount=int(r.get("maxCount") or 1),
                          i1=r["int1"]["value"], i2=r["int2"]["value"], i3=r["int3"]["value"],
                          f1=r["float1"]["value"], f2=r["float2"]["value"], f3=r["float3"]["value"]))

    # relic descriptions live in TextConfig_Relic under 4100000+id
    rdesc = {int(t["id"]) - 4100000: t for t in load("TextConfig_Relic") if int(t["id"]) >= 4100000}

    rl = []
    rl.append("package com.magicraft.data;")
    rl.append("")
    rl.append("import java.util.LinkedHashMap;")
    rl.append("import java.util.Map;")
    rl.append("")
    rl.append("/** Relic table generated from Magicraft's RelicConfig / TextConfig_Relic tables. */")
    rl.append("public final class RelicDefs {")
    rl.append("    private static final Map<Integer, RelicDef> BY_ID = new LinkedHashMap<>();")
    rl.append("")
    rl.append("    static {")
    for r in rrows:
        d = rdesc.get(r["id"]) or {}
        rl.append(
            "        BY_ID.put({id}, new RelicDef({id}, {zh}, {en}, {dzh}, {max}, {i1}, {i2}, {i3}, {f1}, {f2}, {f3}));".format(
                id=r["id"], zh=jstr(r["zh"]), en=jstr(r["en"]),
                dzh=jstr(d.get("chineseS", "") or ""),
                max=r["maxCount"], i1=r["i1"], i2=r["i2"], i3=r["i3"],
                f1=jf(r["f1"]), f2=jf(r["f2"]), f3=jf(r["f3"])))
    rl.append("    }")
    rl.append("")
    rl.append("    private RelicDefs() {}")
    rl.append("")
    rl.append("    public static Map<Integer, RelicDef> all() {")
    rl.append("        return BY_ID;")
    rl.append("    }")
    rl.append("")
    rl.append("    public static RelicDef get(int id) {")
    rl.append("        return BY_ID.get(id);")
    rl.append("    }")
    rl.append("}")
    with open(os.path.join(OUT, "RelicDefs.java"), "w", encoding="utf-8") as f:
        f.write("\n".join(rl) + "\n")
    print("relics written:", len(rrows))


main()
