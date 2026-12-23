"""Generate MonsterDefs.java: Magicraft's 378 monster rows, decoded for Minecraft.

Two decisions live here rather than in Java because they are judgements about the roster, and the
roster is a data table:

  form      which one of the 13 body shapes a row is built from
  archetype what it does in a fight

Everything else is arithmetic, but the arithmetic is not the obvious one: Magicraft's HP range
(15 .. 1,230,000) has to fit under Minecraft's 1024 attribute ceiling while still leaving a
chapter-1 spider killable in three hits and a chapter-5 boss a real fight. The curve is
logged then soft-saturating, and the docstring of `health` below records why.
"""
import json
import math
import os
import sys
import io
import collections

sys.stdout = io.TextIOWrapper(sys.stdout.buffer, encoding="utf-8", errors="replace")

BASE = r"D:\minecraft-magicraft-1.21.2"
GD = os.path.join(BASE, "_gamedata")
OUT = os.path.join(BASE, "src", "main", "java", "com", "magicraft", "mob")

# ---------------------------------------------------------------- form table

# family -> body. Grouped by what the family is called in the source tables.
FAMILY_FORM = {
    # chapter 1
    1001: "SPIDER", 1002: "ORB", 1003: "SLIME", 1004: "SLIME", 1005: "FLYER",
    1008: "PLANT", 1009: "PLANT", 1010: "ORB", 1012: "SLIME", 1016: "BRUTE",
    1018: "WORM", 1020: "WORM", 1023: "FLYER", 1041: "PLANT", 1055: "WORM",
    # chapter 2
    1006: "WORM", 1007: "GHOST", 1011: "EYE", 1013: "BRUTE", 1014: "PLANT",
    1015: "SLIME", 1017: "SPIDER", 1019: "ORB", 1021: "GHOST", 1022: "GHOST",
    1034: "SLIME", 1039: "WALKER", 1056: "WALKER",
    1101: "WALKER", 1102: "WALKER", 1103: "WALKER", 1104: "WALKER", 1105: "WALKER",
    1106: "FLYER", 1107: "WALKER", 1108: "WALKER", 1109: "WALKER", 1110: "SLIME",
    1111: "GHOST", 1112: "GHOST",
    # chapter 3
    1024: "BRUTE", 1025: "EYE", 1026: "SKULL", 1027: "FLYER", 1028: "BRUTE",
    1029: "BRUTE", 1030: "WALKER", 1031: "EYE", 1032: "WORM", 1033: "ORB",
    1035: "WORM", 1037: "BRUTE", 1038: "ORB", 1040: "WORM", 1050: "GHOST",
    # chapter 4
    1036: "FLYER", 1042: "WORM", 1043: "GHOST", 1044: "WALKER", 1045: "ORB",
    1046: "ORB", 1047: "SLIME", 1048: "BRUTE", 1049: "BRUTE", 1051: "WALKER",
    1052: "WALKER", 1053: "FLYER", 1054: "SPIDER",
    # chapter 5
    3011: "PLANT", 3012: "BRUTE", 3014: "WORM",
    # endless era: the machines
    1301: "MECH", 1302: "MECH", 1303: "MECH", 1304: "FLYER", 1305: "TURRET",
    1306: "TURRET", 1307: "FLYER", 1309: "MECH", 1310: "MECH", 1311: "ORB",
    1312: "ORB", 1313: "MECH", 1314: "MECH", 1315: "MECH", 1316: "ORB",
    1317: "FLYER", 1318: "FLYER", 1319: "MECH", 1321: "FLYER", 1322: "FLYER",
    1323: "MECH", 1325: "MECH", 1326: "WORM", 1327: "MECH", 1328: "MECH",
    1329: "MECH", 1330: "ORB", 1331: "FLYER", 1332: "ORB", 1333: "MECH",
    1334: "SLIME", 1335: "ORB",
}

# Name keywords, tried in order when the family is not in the table. Longer, more specific
# words first: 食腐球 must beat 球, 幽灵容器 must beat 容器.
NAME_FORM = [
    ("蜘蛛", "SPIDER"), ("蛛", "SPIDER"), ("蜈蚣", "WORM"), ("骨虫", "WORM"),
    ("蠕虫", "WORM"), ("蛆", "WORM"), ("水螅", "WORM"), ("双头肠", "WORM"),
    ("脸蛇", "WORM"), ("多足虫", "WORM"), ("钻地虫", "WORM"),
    ("幽灵", "GHOST"), ("鬼", "GHOST"), ("虚空", "GHOST"), ("汲取", "GHOST"),
    ("眼球", "EYE"), ("之眼", "EYE"), ("眼", "EYE"), ("窥视", "EYE"),
    ("头骨", "SKULL"), ("骷髅", "WALKER"),
    ("蘑菇", "PLANT"), ("花", "PLANT"), ("睡莲", "PLANT"), ("藤蔓", "PLANT"),
    ("蝇", "FLYER"), ("蝙蝠", "FLYER"), ("蜂", "FLYER"), ("蝶", "FLYER"),
    ("飞行器", "FLYER"), ("侦察机", "FLYER"), ("直升机", "FLYER"), ("轰炸机", "FLYER"),
    ("无人机", "FLYER"), ("飞机", "FLYER"),
    ("史莱姆", "SLIME"), ("淤泥", "SLIME"), ("聚合", "SLIME"), ("套娃", "SLIME"),
    ("跳球", "SLIME"), ("方块", "SLIME"), ("冰块", "SLIME"),
    ("岩石", "BRUTE"), ("冰巨人", "BRUTE"), ("撕裂", "BRUTE"), ("蹒跚", "BRUTE"),
    ("巨角兽", "BRUTE"), ("筋肉", "BRUTE"), ("暗影之柱", "BRUTE"), ("腐化", "BRUTE"),
    ("肉蝇", "FLYER"),
    ("食腐球", "ORB"), ("毒囊", "ORB"), ("环绕球", "ORB"), ("飞轮", "ORB"),
    ("心脏", "ORB"), ("棱镜", "ORB"), ("魔方", "ORB"), ("射线核", "ORB"),
    ("脉冲", "ORB"), ("节点", "ORB"), ("电荷罐", "ORB"), ("燃料罐", "ORB"),
    ("液氮罐", "ORB"), ("毒素罐", "ORB"), ("增幅", "ORB"),
    ("炮台", "TURRET"), ("塔", "TURRET"), ("阵列", "TURRET"), ("投射器", "TURRET"),
    ("发射器", "TURRET"),
    ("机", "MECH"), ("坦克", "MECH"), ("熔炉", "MECH"), ("兵器", "MECH"),
    ("装甲", "MECH"), ("母舰", "MECH"), ("统御", "MECH"), ("清扫", "MECH"),
    ("液压", "MECH"), ("行进", "MECH"), ("融合", "MECH"), ("爬行", "MECH"),
    ("突击", "MECH"), ("截击", "MECH"), ("漫游", "MECH"), ("维修", "MECH"),
    ("护盾", "MECH"), ("导弹", "MECH"), ("扑击", "MECH"), ("犬", "MECH"),
    ("枪", "WALKER"), ("怪", "WALKER"), ("兵", "WALKER"), ("法师", "WALKER"),
    ("狱卒", "WALKER"), ("虐待", "WALKER"), ("处女", "WALKER"), ("琪琪", "WALKER"),
    ("女妖", "WALKER"), ("容器", "GHOST"), ("球", "ORB"), ("虫", "WORM"),
]

# Specific unit overrides, where one family holds two bodies or the family table is wrong.
ID_FORM = {
    103921: "ORB",   # 环绕球: the family is the animated armour, this row is the orb it throws
    101121: "EYE",   # 深渊窥视者_身体: the eye is the whole creature
    101122: "EYE",
    101821: "WORM",  # 脸蛇脸
}

# Archetype overrides where the roster column is missing or too coarse.
ID_ARCH = {
    199801: "PASSIVE",  # 测试不动: a stationary test unit
    199902: "SUMMONER",  # 筋肉人母体
    199904: "PASSIVE",  # 筋肉人购买游戏: a shop keeper
}

# The roster's own archetype column, decoded. This is the authority: the column was filled in by
# reading each unit's controller script, so a keyword guess can only lose information.
ROSTER_ARCH = {
    "boss": "BOSS", "boss-mock": "BOSS", "elite": "ELITE",
    "ranged-shooter": "SHOOTER", "kite-shooter": "KITER", "spin-shooter": "SHOOTER",
    "jump-shooter": "SHOOTER", "blinker-shooter": "BLINKER", "swim-shooter": "SHOOTER",
    "burrower-shooter": "SHOOTER", "mixed-shooter": "SHOOTER", "jump-slam-shooter": "SHOOTER",
    "laser-beam": "LASER", "drain-beam": "LASER",
    "minion-swarm": "MELEE", "melee-bite": "MELEE", "tentacle-smash": "MELEE",
    "spin-blade": "NOVA",
    "passive-wanderer": "PASSIVE", "support-buffer": "PASSIVE",
    "summoner": "SUMMONER", "splitter-clone": "SUMMONER",
    "blinker-charger": "BLINKER", "teleport-trapper": "BLINKER", "ambusher": "AMBUSHER",
    "hide-ambush": "AMBUSHER",
    "ram-charger": "CHARGER", "charger-burst": "CHARGER",
    "turret": "TURRET", "exploder": "EXPLODER", "exploder-summoner": "EXPLODER",
}

NAME_ARCH = [
    ("卵", "SUMMONER"), ("母体", "SUMMONER"), ("母", "SUMMONER"), ("主教", "SUMMONER"),
    ("孵化", "SUMMONER"), ("子嗣", "MELEE"),
    ("激光", "LASER"), ("光束", "LASER"), ("射线", "LASER"), ("狙击", "SNIPER"),
    ("霰弹", "SHOTGUNNER"), ("导弹", "SHOOTER"), ("枪", "SHOOTER"), ("射击", "SHOOTER"),
    ("射手", "SHOOTER"), ("炮", "TURRET"), ("台", "TURRET"), ("塔", "TURRET"),
    ("阵列", "TURRET"), ("投射器", "TURRET"), ("投射", "TURRET"),
    ("自爆", "EXPLODER"), ("爆炸", "EXPLODER"), ("手雷", "EXPLODER"),
    ("扑击", "LEAPER"), ("跳", "LEAPER"), ("截击", "CHARGER"), ("突击", "CHARGER"),
    ("冲", "CHARGER"), ("扑", "CHARGER"),
    ("瞬移", "BLINKER"), ("传送", "BLINKER"), ("空间", "BLINKER"),
    ("护盾", "PASSIVE"), ("维修", "PASSIVE"), ("增幅", "PASSIVE"), ("燃料", "PASSIVE"),
    ("液氮", "PASSIVE"), ("毒素罐", "PASSIVE"), ("电荷罐", "PASSIVE"), ("油箱", "PASSIVE"),
    ("切割", "NOVA"), ("旋", "NOVA"), ("环绕", "NOVA"), ("飞轮", "NOVA"),
    ("漫游", "DRIFTER"), ("侦察", "KITER"), ("清扫", "KITER"),
]

LARGE = ("大型", "巨型", "重型", "超级", "王", "领主", "霸主", "首脑", "无尽", "变异")

# ---------------------------------------------------------------- balance

HP_CAP = 400.0

# A grade ceiling, because the source table has rows whose health was never meant to be fought
# (a 毒囊 minion carries 1e8 so a wave's scaling never kills it). Without these, a chapter-1
# Monster would out-tank the final boss.
GRADE_CAP = {"Monster": 110.0, "Elite": 220.0, "Boss": HP_CAP}


def health(hp, unit_type):
    """Magicraft HP -> Minecraft health.

    Source HP spans eight orders of magnitude in one roster (5 for a bone worm, 123,000,000 for a
    test dummy), against a vanilla ceiling of 1024 and a player holding 20. A power law anchored
    on the 50-HP spider — three hearts, two wand hits — keeps the source curve's shape at both
    ends: the 30-HP slime is 7, a 5,000-HP chapter-1 brute is 46, the 1.23M final boss is 372.
    """
    hp = max(1.0, float(hp or 1))
    h = 8.0 * math.pow(hp / 50.0, 0.38)
    return min(GRADE_CAP.get(unit_type, 110.0), max(2.0, h))


def damage(h):
    """Damage a body of that much health deals: sublinear, because a 300-health boss that hit
    for 30 would delete a full-health player in one shot."""
    return min(30.0, max(1.0, 1.0 + 0.55 * math.sqrt(h)))


def speed(s):
    s = float(s or 0)
    if s <= 0:
        return 0.0
    return min(0.34, max(0.10, 0.16 + s * 0.012))


def scale_for(name, unit_type, hp):
    if unit_type == "Boss":
        return 1.0
    size = 1.0
    if any(w in (name or "") for w in LARGE):
        size = 1.3
    if unit_type == "Elite":
        size = max(size, 1.15)
    if hp and hp >= 100000:
        size = max(size, 1.25)
    return round(min(1.6, size), 2)


def form_of(row):
    uid = row["id"]
    if uid in ID_FORM:
        return ID_FORM[uid]
    fam = row["family"]
    if fam in FAMILY_FORM:
        return FAMILY_FORM[fam]
    name = row["nameZh"] or ""
    for word, form in NAME_FORM:
        if word in name:
            return form
    return "WALKER"


def arch_of(row):
    """Decode an archetype, most authoritative source first: unit grade, the roster's controller
    column, hand overrides, then the name. Returns (archetype, note)."""
    if row["id"] in ID_ARCH:
        return ID_ARCH[row["id"]], ""
    if row["unitType"] == "Boss":
        return "BOSS", ""
    if row["unitType"] == "Elite":
        return "ELITE", ""
    col = row["archetype"]
    if col and col in ROSTER_ARCH:
        return ROSTER_ARCH[col], ""
    name = row["nameZh"] or ""
    for word, arch in NAME_ARCH:
        if word in name:
            return arch, "archetype guessed from the name: roster column is %r" % (col,)
    # No controller in the source data means the unit really does just stand or drift there.
    return "PASSIVE", "archetype guessed from the name: roster column is %r" % (col,)


def jstr(s):
    if s is None:
        return '""'
    s = str(s).replace("\\", "\\\\").replace('"', '\\"').replace("\r", "").replace("\n", " ")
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


def main():
    rows = json.load(open(os.path.join(GD, "enemy_roster.json"), encoding="utf-8"))

    # Endless spawn weights come from the endless wave table; the story chapters spawn per room.
    weights = {}
    p = os.path.join(GD, "EndlessUnitConfig.json")
    if os.path.exists(p):
        for e in json.load(open(p, encoding="utf-8")):
            weights[int(e["id"])] = int(e.get("spawnWeight") or 1)

    defs = []
    for r in sorted(rows, key=lambda x: x["id"]):
        form = form_of(r)
        if r["unitType"] == "Boss":
            form = "BOSS"
        elif r["unitType"] == "Elite" and form in ("SPIDER", "SLIME", "ORB", "EYE", "SKULL", "PLANT"):
            # Elites are read as bigger bodies, and a boss-shaped rig sells that better than a
            # scaled-up mushroom.
            form = "BOSS" if r["maxHP"] and r["maxHP"] >= 200000 else form

        arch, note = arch_of(r)

        hp = health(r["maxHP"], r["unitType"])
        d = dict(
            id=r["id"], family=r["family"], variant=r["variant"], unitType=r["unitType"],
            zh=r["nameZh"], en=r["nameEn"], chapter=r["chapter"], endless=r["endless"],
            difficulty=r["difficulty"], sourceHp=r["maxHP"] or 0, sourceSpeed=r["moveSpeed"] or 0,
            fly=r["isFly"], form=form, arch=arch,
            scale=scale_for(r["nameZh"], r["unitType"], r["maxHP"]),
            hp=round(hp, 1), dmg=round(damage(hp), 1), spd=round(speed(r["moveSpeed"]), 3),
            weight=weights.get(r["id"], 1 if r["endless"] else 1),
            controller=r["controller"] or "", note=note,
        )
        defs.append(d)

    os.makedirs(OUT, exist_ok=True)
    L = []
    a = L.append
    a("package com.magicraft.mob;")
    a("")
    a("import java.util.Collection;")
    a("import java.util.LinkedHashMap;")
    a("import java.util.Map;")
    a("")
    a("/**")
    a(" * The monster roster: one row per unit in Magicraft's {@code UnitConfig}, decoded into the")
    a(" * {@link Form} and {@link Archetype} axes Minecraft entities are built on.")
    a(" *")
    a(" * <p>Generated by {@code _tools/gen_roster.py} from {@code _gamedata/enemy_roster.json}.")
    a(" * Do not hand-edit: change the generator's tables and regenerate, so the audit and the")
    a(" * generated file cannot disagree.</p>")
    a(" */")
    a("public final class MonsterDefs {")
    a("")
    a("    private static final Map<Integer, MonsterDef> BY_ID = new LinkedHashMap<>();")
    a("")
    a("    private static void add(MonsterDef d) {")
    a("        BY_ID.put(d.id(), d);")
    a("    }")
    a("")
    a("    static {")
    for d in defs:
        a("        add(new MonsterDef({id}, {fam}, {var}, {ut}, {zh}, {en}, {ch}, {end}, {dif}, {hp0}, {sp0}f, {fly}, "
          "Form.{form}, Archetype.{arch}, {scale}f, {hp}f, {dmg}f, {spd}f, {w}, {ctrl}, {note}));".format(
              id=d["id"], fam=d["family"], var=d["variant"], ut=jstr(d["unitType"]),
              zh=jstr(d["zh"]), en=jstr(d["en"]),
              ch=("Integer.MIN_VALUE" if d["chapter"] == "endless" else str(d["chapter"])),
              end="true" if d["endless"] else "false",
              dif=d["difficulty"], hp0=str(int(d["sourceHp"])), sp0=("%.2f" % float(d["sourceSpeed"])),
              fly="true" if d["fly"] else "false",
              form=d["form"], arch=d["arch"], scale=("%.2f" % d["scale"]),
              hp=("%.1f" % d["hp"]), dmg=("%.1f" % d["dmg"]), spd=("%.3f" % d["spd"]),
              w=d["weight"], ctrl=jstr(d["controller"]), note=jstr(d["note"])))
    a("    }")
    a("")
    a("    private MonsterDefs() {}")
    a("")
    a("    public static MonsterDef get(int id) {")
    a("        return BY_ID.get(id);")
    a("    }")
    a("")
    a("    public static Collection<MonsterDef> all() {")
    a("        return BY_ID.values();")
    a("    }")
    a("")
    a("    public static int size() {")
    a("        return BY_ID.size();")
    a("    }")

    # ------------------------------------------------------------ per-chapter index
    #
    # The dungeon spawns per room, and a room knows exactly two things: its chapter and its grade.
    # So the interesting query is "which rows may spawn in chapter 3 as an ordinary monster", and
    # the answer has to be cheap: a room controller that walked 378 rows per room would scan the
    # roster once per chunk it touches.
    #
    # The index is materialised as arrays rather than maps so the runtime never allocates while
    # spawning. Endless rows (chapter is MIN_VALUE in the source data) are folded into the last
    # chapter, the same clamp DungeonGrid.chapter applies to late rings: they are what the endless
    # arena spawns, and the arena *is* chapter 6.
    a("")
    a("    /** Rows that may spawn in each chapter, indexed by {@code chapter - 1}. */")
    a("    private static final int[][] BY_CHAPTER;")
    a("")
    a("    /** Rows of each grade in each chapter. Grades are 0 Monster, 1 Elite, 2 Boss. */")
    a("    private static final int[][][] BY_GRADE;")
    a("")
    a("    static {")
    a("        int chapters = 6;")
    a("        java.util.List<java.util.List<Integer>> perChapter = new java.util.ArrayList<>();")
    a("        java.util.List<java.util.List<java.util.List<Integer>>> perGrade = new java.util.ArrayList<>();")
    a("        for (int i = 0; i < chapters; i++) {")
    a("            perChapter.add(new java.util.ArrayList<>());")
    a("            java.util.List<java.util.List<Integer>> grades = new java.util.ArrayList<>();")
    a("            for (int g = 0; g < 3; g++) {")
    a("                grades.add(new java.util.ArrayList<>());")
    a("            }")
    a("            perGrade.add(grades);")
    a("        }")
    a("        for (MonsterDef d : BY_ID.values()) {")
    a("            int chapter = d.endless() ? chapters : Math.max(1, Math.min(chapters, d.chapter()));")
    a("            int grade = d.isBoss() ? 2 : d.isElite() ? 1 : 0;")
    a("            perChapter.get(chapter - 1).add(d.id());")
    a("            perGrade.get(chapter - 1).get(grade).add(d.id());")
    a("        }")
    a("        BY_CHAPTER = new int[chapters][];")
    a("        BY_GRADE = new int[chapters][3][];")
    a("        for (int i = 0; i < chapters; i++) {")
    a("            BY_CHAPTER[i] = toArray(perChapter.get(i));")
    a("            for (int g = 0; g < 3; g++) {")
    a("                BY_GRADE[i][g] = toArray(perGrade.get(i).get(g));")
    a("            }")
    a("        }")
    a("    }")
    a("")
    a("    private static int[] toArray(java.util.List<Integer> ids) {")
    a("        int[] out = new int[ids.size()];")
    a("        for (int i = 0; i < out.length; i++) {")
    a("            out[i] = ids.get(i);")
    a("        }")
    a("        return out;")
    a("    }")
    a("")
    a("    /** Row ids that may spawn in a chapter, clamped into the table. */")
    a("    public static int[] inChapter(int chapter) {")
    a("        return BY_CHAPTER[Math.max(0, Math.min(BY_CHAPTER.length - 1, chapter - 1))];")
    a("    }")
    a("")
    a("    /** Row ids of one grade in one chapter. Grade: 0 Monster, 1 Elite, 2 Boss. */")
    a("    public static int[] inGrade(int chapter, int grade) {")
    a("        return BY_GRADE[Math.max(0, Math.min(BY_GRADE.length - 1, chapter - 1))]")
    a("                [Math.max(0, Math.min(2, grade))];")
    a("    }")
    a("")
    a("    /** Chapter count the index covers, which is {@code DungeonGrid.LAST_CHAPTER}. */")
    a("    public static int chapters() {")
    a("        return BY_CHAPTER.length;")
    a("    }")
    a("}")
    open(os.path.join(OUT, "MonsterDefs.java"), "w", encoding="utf-8", newline="\n").write("\n".join(L) + "\n")

    print("wrote MonsterDefs.java:", len(defs))
    print("forms:", dict(collections.Counter(d["form"] for d in defs)))
    print("archetypes:", dict(collections.Counter(d["arch"] for d in defs)))
    print("health range: %.1f .. %.1f" % (min(d["hp"] for d in defs), max(d["hp"] for d in defs)))
    for label, sel in (("ch1 monster", lambda d: d["chapter"] == 1 and d["unitType"] == "Monster"),
                       ("ch5 boss", lambda d: d["chapter"] == 5 and d["unitType"] == "Boss"),
                       ("elite", lambda d: d["unitType"] == "Elite")):
        pick = [d for d in defs if sel(d)]
        if pick:
            print("  %s: %d rows, health %.1f..%.1f, dmg %.1f..%.1f" % (
                label, len(pick), min(d["hp"] for d in pick), max(d["hp"] for d in pick),
                min(d["dmg"] for d in pick), max(d["dmg"] for d in pick)))
    print("drifted (inferred) rows:", sum(1 for d in defs if d["note"]))


main()
