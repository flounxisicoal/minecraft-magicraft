package com.magicraft.relic;

import java.util.HashMap;
import java.util.Map;

/**
 * Notes for the relic rows that have no faithful Minecraft counterpart.
 *
 * <p>Magicraft is a room-to-room roguelike: doors, chests, shops, rerolls and per-floor income are
 * elements of that run structure. Minecraft has no run, so those rows keep their definition and
 * their tooltip but say plainly what they used to do and what, if anything, replaced them. Keeping
 * the note next to the id makes the port honest: nothing silently pretends to work.</p>
 */
public final class RelicNotes {

    private static final Map<Integer, String> NOTES = new HashMap<>();

    static {
        // ----- run structure: doors, chests, rooms -----
        note(RelicEffects.SILVER_KEY, "开启战利品箱时额外获得一枚遗物");
        note(RelicEffects.BLOOD_KEY, "开启战利品箱时额外获得一枚遗物");
        note(RelicEffects.EXPLORER_HAT, "每顶开箱时各 +1 遗物");
        note(RelicEffects.SILVER_COMPASS, "开箱时额外获得一枚遗物");
        note(RelicEffects.ENDLESS_CHEST, "开箱时额外获得一枚遗物");
        note(RelicEffects.REBOOT_KEY, "换维度或重生时用掉：满血清状态，并补发一份法术与遗物");
        note(RelicEffects.PANDORAS_BOX, "换维度或重生时，背包前 int1 个法术道具重新抽取");
        note(RelicEffects.DUSTY_TREASURE, "换维度或重生时，随机复制一件未满上限的遗物");
        note(RelicEffects.WARD_CHARM, "换维度时按 int1% 移除一个诅咒");
        note(RelicEffects.MERCHANT_ORB, "开启战利品箱时必定供货（原本让商店必现）");
        note(RelicEffects.BLACK_MARK, "开箱时额外一件免费货品（原本让商店一件商品免费）");
        note(RelicEffects.EXPERT_ARTISAN, "开箱时必定供货（原本让合成器常驻商店）");
        note(RelicEffects.REFORGE_CARD, "开箱时额外一件货品（原本提高免费重铸器频率）");
        note(RelicEffects.SUPPLY_FLARE, "开箱时额外一件补给（原本让补给箱多一个）");
        note(RelicEffects.VIP_CARD, "开箱时按 int1 额外供货（原本增加杂货位）");
        note(RelicEffects.PARCHMENT_SCROLL, "开箱时按 int1 额外供货（原本增加血色房间货品）");

        // ----- draft and reroll economy -----
        note(RelicEffects.FORTUNE_EARRINGS, "击杀时按 int1 增大遗物掉落（原本让遗物选项多一个）");
        note(RelicEffects.SECOND_BRAIN, "击杀时按 int1 增大遗物掉落（原本让遗物奖励多选一个）");
        note(RelicEffects.LUCKY_BUNNY_EARS, "合成法术时按 int1 多抽（原本让法术选项多一个）");
        note(RelicEffects.SCHOLARS_GLASSES, "合成法术时按 int1 多抽（原本让法术奖励多选一个）");
        note(RelicEffects.SIX_SIDED_DIE, "合成法术时可重抽 int1 次（原本刷新遗物选项）");
        note(RelicEffects.EIGHT_SIDED_DIE, "合成法术时可重抽 int1 次（原本刷新法术选项）");
        note(RelicEffects.MASK_OF_THE_HEXER, "诅咒越多伤害越高，随附魔与状态异常结算");
        note(RelicEffects.SUPPRESSION_RUNE, "身上前 int1 个诅咒（消失/绑定）失效");
        note(RelicEffects.FINITE_GLOVES, "每 30 秒弹响一次，抹杀附近一半非首领生物");

        // ----- carrying capacity: the pack is fixed, so the rows buy bundles of space -----
        note(RelicEffects.POTION_BELT, "拿到时兑付：药水上限 +int1（已兑换为收纳袋）");
        note(RelicEffects.SPARE_WAND_HOLSTER, "拿到时兑付：法杖上限 +int1（已兑换为收纳袋）");
        note(RelicEffects.VALUABLES_POUCH, "拿到时兑付：钥匙 +int2、金币 +int3（原本是格位）");
        note(RelicEffects.JUMBO_BACKPACK, "拿到时兑付：背包 +int1（已兑换为收纳袋）");

        // ----- shops, income and coins -----
        note(RelicEffects.TONIC_BOOSTER, "金币收益 +int1%");
        note(RelicEffects.IOU, "黄金甲金币不足时，用一次致命伤害抵账，代价是一个随机诅咒");
        note(RelicEffects.MAGIC_SHACKLES, "每件为法杖增加一个法术格，但会占用法杖栏位");

        // ----- weapons this port does not have -----
        note(RelicEffects.SMOKING_PIPE, "狴犴飞剑每次多一发");
        note(RelicEffects.COOLANT, "缩短法杖冷却");
        note(RelicEffects.BIAN, "施法时另行放出飞剑，命中后折返再斩一次");
        note(RelicEffects.RECURSION_DEVICE, "为悬浮球增加一枚环绕的球体");
        note(RelicEffects.RUNE_MAGE, "开局额外获得三枚符文石");
        // The harpoon tips are no longer listed here: they now upgrade 捕鱼叉, the passive that fires
        // the port's one harpoon. See Com.magicraft.relic.HarpoonRelics and RelicEffects#harpoon*.
        note(RelicEffects.DIVING_SUIT, "开启战利品宝箱时掉落一枚随机鱼叉刺");
        note(RelicEffects.STRONG_HARPOON, "捕鱼叉伤害提升");
        note(RelicEffects.POISON_HARPOON, "捕鱼叉命中时施加中毒");
        note(RelicEffects.LIGHTNING_HARPOON, "捕鱼叉命中后向周围连锁闪电，逐跳衰减");
        note(RelicEffects.ICE_HARPOON, "捕鱼叉命中后冻结目标");
        note(RelicEffects.FLAME_HARPOON, "捕鱼叉伤害提升，命中后按最大生命灼烧");
        note(RelicEffects.EXPANDED_HARPOON, "捕鱼叉可多牵引一个目标");
        note(RelicEffects.AUTO_HARPOON, "无需上钩：自动收线自动回钩");
        note(RelicEffects.AUTO_RECALL, "鱼叉命中后自行飞回");
        note(RelicEffects.SWORDSMAN_CLOAK, "手持法杖冲刺时自动免费施法并获得短暂无敌");
        note(RelicEffects.DRILL, "为法杖增加一个法术格");
        note(RelicEffects.INFUSION_HAND_SEAL, "多法术法杖的冷却缩短");
        note(RelicEffects.COLORFUL_CLOAK, "每次施法随机附带冰、火、雷或毒效果");
        note(RelicEffects.PROSPECTOR_GOBLET, "进入新维度或重生时按金币比例发钱");
        note(RelicEffects.LUCKY_BELL, "金币收益提升");
        note(RelicEffects.BELL_OF_WEALTH, "金币收益提升");
        note(RelicEffects.PIGGY_BANK, "金币收益提升");
        note(RelicEffects.MINING_RIG, "金币收益提升");
        note(RelicEffects.SHORTCUT_MEDAL, "金币收益提升");
    }

    private RelicNotes() {}

    private static void note(int relicId, String text) {
        NOTES.put(relicId, text);
    }

    /** The note for a relic, or null when its tooltip needs no explanation. */
    public static String of(int relicId) {
        return NOTES.get(relicId);
    }
}
