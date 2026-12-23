package com.magicraft.relic;

import com.magicraft.data.RelicDef;
import com.magicraft.data.RelicDefs;
import com.magicraft.item.RelicItem;
import net.minecraft.world.entity.player.Player;
import net.minecraft.world.item.ItemStack;

import java.util.HashMap;
import java.util.Map;

/**
 * Reads the relics a player carries and turns them into modifiers.
 *
 * <p>Magicraft keeps relics as passive items in the player's bag, so every query here re-counts
 * the inventory: cheap enough for the handful of calls made per tick, and immune to the bookkeeping
 * errors a cached bonus layer would bring when relics are dropped or stacked.</p>
 *
 * <p>Room, shop and economy relics (doors, chests, refresh counts) have no meaning in Minecraft and
 * are intentionally absent; everything that touches health, damage, mana or movement lives here.</p>
 */
public final class RelicEffects {

    /** Relic ids, named after the rows they refer to in {@link RelicDefs}. */
    public static final int TITAN_PAULDRONS = 1;
    public static final int RANGER_BOOTS = 2;
    public static final int TREE_PENDANT = 3;
    public static final int FOCUS_TALISMAN = 4;
    public static final int REPLICA_GLOVES = 5;
    public static final int BLOODTHIRSTY_GAZE = 6;
    public static final int SOULBONE_CASKET = 7;
    public static final int SOULBONE_ARMOR = 8;
    public static final int ELECTRIFIED_CROWN = 9;
    public static final int DEMONBONE_TAIL = 10;
    public static final int KNIGHT_BOOTS = 11;
    public static final int GUARDIAN_SPRITE = 12;
    public static final int SPRITE_WINGS = 13;
    public static final int PROSPECTOR_GLOVES = 14;
    public static final int PROSPECTOR_VEST = 15;
    public static final int SOULBONE_PAULDRONS = 16;
    public static final int TREANT_SHOULDERGUARDS = 17;
    public static final int PROSPECTOR_GOBLET = 18;
    public static final int TREANT_ROBE = 19;
    public static final int REAPER_MASK = 20;
    public static final int CRIMSON_ANKLET = 21;
    public static final int MERLIN_HAT = 22;
    public static final int MERLIN_ROBE = 23;
    public static final int FORTUNE_EARRINGS = 24;
    public static final int MERLIN_BEARD = 25;
    public static final int HEALING_BELT = 26;
    public static final int ENDLESS_ELIXIR = 27;
    public static final int MERCHANT_ORB = 28;
    public static final int MERLIN_BOOTS = 29;
    public static final int TREANT_CIRCLET = 30;
    public static final int MAGIC_SHACKLES = 31;
    public static final int SMOKING_PIPE = 32;
    public static final int DEMON_HEART = 33;
    public static final int KNIGHT_BREASTPLATE = 34;
    public static final int STAGNANT_DROPLET = 35;
    public static final int SOULBONE_CROWN = 36;
    public static final int MASK_OF_THE_HEXER = 37;
    public static final int SIX_SIDED_DIE = 38;
    public static final int ELVEN_EARS = 39;
    public static final int DUSTY_TREASURE = 40;
    public static final int MAGICIAN_ROBE = 41;
    public static final int FOUR_LEAF_CLOVER = 42;
    public static final int PROSPECTOR_PICKAXE = 43;
    public static final int DRILL = 44;
    public static final int ROGUE_CLOAK = 45;
    public static final int HOURGLASS = 46;
    public static final int EMBERHEART = 47;
    public static final int DEMON_MASK = 48;
    public static final int SEED_OF_GREED = 49;
    public static final int HUNTER_TALISMAN = 50;
    public static final int BEAST_FANGS = 51;
    public static final int CLOUD_PIERCER = 52;
    public static final int WAND_LENS = 53;
    public static final int KNIGHT_HELM = 54;
    public static final int BLADE_OF_FURY = 55;
    public static final int MAGNIFYING_GLASS = 56;
    public static final int WILD_TENTACLES = 57;
    public static final int RESILIENT_PHYSIQUE = 58;
    public static final int SILVER_KEY = 59;
    public static final int RAGEFUL_EYE = 60;
    public static final int CLOSE_OBSERVATION = 61;
    public static final int BLOOD_KEY = 62;
    public static final int FINITE_GLOVES = 63;
    public static final int EXPLORER_HAT = 64;
    public static final int INFUSION_HAND_SEAL = 65;
    public static final int BLACK_MARK = 66;
    public static final int SILVER_COMPASS = 67;
    public static final int ENDLESS_CHEST = 68;
    public static final int REBOOT_KEY = 69;
    public static final int PANDORAS_BOX = 70;
    public static final int KEEN_EAR = 71;
    public static final int COLORFUL_CLOAK = 72;
    public static final int WARD_CHARM = 73;
    public static final int INVISIBLE_WINGS = 74;
    public static final int BERSERKER = 75;
    public static final int COOLANT = 76;
    public static final int IOU = 77;
    public static final int HEARTGUARD_MIRROR = 78;
    public static final int VALUABLES_POUCH = 79;
    public static final int SECOND_BRAIN = 80;
    public static final int TONIC_BOOSTER = 81;
    public static final int LUCKY_BELL = 82;
    public static final int MIND_KEYHOLE = 83;
    public static final int POTION_BELT = 84;
    public static final int SPARE_WAND_HOLSTER = 85;
    public static final int SUPPRESSION_RUNE = 86;
    public static final int LUCKY_BUNNY_EARS = 901;
    public static final int EIGHT_SIDED_DIE = 902;
    public static final int SCHOLARS_GLASSES = 903;
    public static final int SPIRIT_MIRROR = 931;
    public static final int SWORDSMAN_CLOAK = 932;
    public static final int BIAN = 933;
    public static final int REAPER = 934;
    public static final int ORIGINAL_FORM = 935;
    public static final int DRUID_CIRCLET = 936;
    public static final int BEAKED_MASK = 937;
    public static final int DIVING_SUIT = 938;
    public static final int RUNE_MAGE = 939;
    public static final int RECURSION_DEVICE = 940;
    public static final int STRONG_HARPOON = 961;
    public static final int POISON_HARPOON = 962;
    public static final int LIGHTNING_HARPOON = 963;
    public static final int ICE_HARPOON = 964;
    public static final int FLAME_HARPOON = 965;
    public static final int EXPANDED_HARPOON = 966;
    public static final int AUTO_HARPOON = 967;
    public static final int AUTO_RECALL = 968;
    public static final int MYSTICAL_ARTIFACT = 999;
    public static final int BODY_MODIFICATION = 1000;
    public static final int PIGGY_BANK = 1001;
    public static final int SUPPLY_FLARE = 1002;
    public static final int VIP_CARD = 1003;
    public static final int JUMBO_BACKPACK = 1004;
    public static final int EXPERT_ARTISAN = 1005;
    public static final int SHORTCUT_MEDAL = 1006;
    public static final int GLASS_CANNON = 1007;
    public static final int PARCHMENT_SCROLL = 1008;
    public static final int GOLDEN_ARMOR = 1009;
    public static final int MINING_RIG = 1010;
    public static final int REFORGE_CARD = 1011;
    public static final int BELL_OF_WEALTH = 10082;

    private RelicEffects() {}

    /** How many copies of one relic the player carries. */
    public static int count(Player player, int relicId) {
        if (player == null || relicId <= 0) {
            return 0;
        }
        int total = 0;
        for (int i = 0; i < player.getInventory().getContainerSize(); i++) {
            ItemStack stack = player.getInventory().getItem(i);
            if (stack.getItem() instanceof RelicItem && RelicItem.relicId(stack) == relicId) {
                total++;
            }
        }
        return total;
    }

    /** All relic ids the player carries, with their stack sizes. */
    public static Map<Integer, Integer> tally(Player player) {
        Map<Integer, Integer> out = new HashMap<>();
        if (player == null) {
            return out;
        }
        for (int i = 0; i < player.getInventory().getContainerSize(); i++) {
            ItemStack stack = player.getInventory().getItem(i);
            if (stack.getItem() instanceof RelicItem) {
                int id = RelicItem.relicId(stack);
                if (id > 0) {
                    out.merge(id, 1, Integer::sum);
                }
            }
        }
        return out;
    }

    private static float intParam(int relicId, int which) {
        RelicDef def = RelicDefs.get(relicId);
        if (def == null) {
            return 0.0f;
        }
        return switch (which) {
            case 1 -> def.int1();
            case 2 -> def.int2();
            default -> def.int3();
        };
    }

    private static float floatParam(int relicId, int which) {
        RelicDef def = RelicDefs.get(relicId);
        if (def == null) {
            return 0.0f;
        }
        return switch (which) {
            case 1 -> def.float1();
            case 2 -> def.float2();
            default -> def.float3();
        };
    }

    /** The definition's int parameter times the number of copies carried. */
    private static float scaledInt(Player player, int relicId, int which) {
        int copies = count(player, relicId);
        return copies <= 0 ? 0.0f : intParam(relicId, which) * copies;
    }

    // ------------------------------------------------------------------ mana

    /** 梅林帽 / 疗愈腰带 / 魂骨 series: flat bonus to the wand's mana tank. */
    public static float manaBonus(Player player) {
        return scaledInt(player, MERLIN_HAT, 1);
    }

    /** 梅林法袍: extra mana per second. */
    public static float manaRegenBonus(Player player) {
        return scaledInt(player, MERLIN_ROBE, 1);
    }

    /** 梅林长靴: mana refunded whenever anything dies near the player. */
    public static float manaOnKill(Player player) {
        return scaledInt(player, MERLIN_BOOTS, 1);
    }

    // ---------------------------------------------------------------- health

    /** 泰坦护肩 / 身体改造: extra maximum health. */
    public static float maxHealthBonus(Player player) {
        float bonus = scaledInt(player, TITAN_PAULDRONS, 1);
        // 身体改造: int1 is the flat part, int2 the per-level part.
        bonus += scaledInt(player, BODY_MODIFICATION, 1);
        bonus += scaledInt(player, BODY_MODIFICATION, 2) * player.experienceLevel;
        return bonus;
    }

    /** 树精吊坠: health level the relic slowly drags the player back up to. */
    public static float pendantFloor(Player player) {
        return scaledInt(player, TREE_PENDANT, 1);
    }

    /** 渴血魔眼: heal amount on kill, 0 when the player is at full health. */
    public static float lifestealOnKill(Player player) {
        int copies = count(player, BLOODTHIRSTY_GAZE);
        if (copies <= 0 || player.getHealth() >= player.getMaxHealth()) {
            return 0.0f;
        }
        float chance = intParam(BLOODTHIRSTY_GAZE, 1) * copies / 100.0f;
        if (player.getRandom().nextFloat() >= chance) {
            return 0.0f;
        }
        return intParam(BLOODTHIRSTY_GAZE, 2);
    }

    // ------------------------------------------------------------- movement

    /** 游侠短靴 / 赤色脚环 / 野生触须: movement speed as a multiplier over the vanilla base. */
    public static float speedMultiplier(Player player) {
        float mult = 1.0f;
        mult *= 1.0f + scaledInt(player, RANGER_BOOTS, 1) / 100.0f;
        mult *= 1.0f + scaledInt(player, WILD_TENTACLES, 1) / 100.0f;
        if (count(player, CRIMSON_ANKLET) > 0) {
            // int1 is the resting multiplier, int2 the one reached after float1 seconds unhurt.
            float rest = intParam(CRIMSON_ANKLET, 1) / 100.0f;
            float peak = intParam(CRIMSON_ANKLET, 2) / 100.0f;
            float ramp = rampProgress(player);
            mult *= rest + (peak - rest) * ramp;
        }
        return mult;
    }

    /** How far 赤色脚环 has ramped up, 0 right after a hit and 1 once float1 seconds passed. */
    private static float rampProgress(Player player) {
        float seconds = Math.max(0.01f, floatParam(CRIMSON_ANKLET, 1));
        return Math.min(1.0f, player.tickCount / (seconds * 20.0f));
    }

    /** 精灵羽翼 / 灵之镜 / 隐形的翅膀: relics that grant creative-style flight. */
    public static boolean hasFlight(Player player) {
        return count(player, SPRITE_WINGS) > 0
                || count(player, SPIRIT_MIRROR) > 0
                || (count(player, INVISIBLE_WINGS) > 0
                    && player.getPersistentData().getBoolean("MagicraftFlight"));
    }

    // --------------------------------------------------------------- defence

    /** 骑士胸甲 / 玻璃大炮: incoming damage multiplier. */
    public static float damageTakenMultiplier(Player player) {
        float mult = 1.0f;
        if (count(player, KNIGHT_BREASTPLATE) > 0) {
            mult *= 1.0f - floatParam(KNIGHT_BREASTPLATE, 3) / 100.0f;
        }
        if (count(player, GLASS_CANNON) > 0) {
            mult *= intParam(GLASS_CANNON, 1) / 100.0f;
        }
        if (count(player, RESILIENT_PHYSIQUE) > 0) {
            mult *= 1.0f + intParam(RESILIENT_PHYSIQUE, 2) / 100.0f;
        }
        return mult;
    }

    /** 骑士头盔: incoming damage cannot exceed this much per hit while carried. */
    public static float damageCap(Player player) {
        int copies = count(player, KNIGHT_HELM);
        return copies <= 0 ? Float.MAX_VALUE : floatParam(KNIGHT_HELM, 1);
    }

    /** 四叶草: chance to ignore a hit entirely. */
    public static float dodgeChance(Player player) {
        int copies = count(player, FOUR_LEAF_CLOVER);
        if (copies <= 0) {
            return 0.0f;
        }
        return Math.min(0.75f, floatParam(FOUR_LEAF_CLOVER, 3) / 100.0f * copies);
    }

    /**
     * 魂骨王冠 / 魂骨护肩: shield granted per kill.
     *
     * <p>The crown pays {@code int2} shield every {@code int1} kills; the pauldrons pay {@code int3}
     * every {@code int2} kills. Both are per-copy rates, so copies multiply the rate instead of being
     * added once.</p>
     */
    public static float shieldPerKill(Player player) {
        float per = 0.0f;
        int crown = count(player, SOULBONE_CROWN);
        if (crown > 0) {
            per += intParam(SOULBONE_CROWN, 2) / (float) Math.max(1, intParam(SOULBONE_CROWN, 1)) * crown;
        }
        int pauldrons = count(player, SOULBONE_PAULDRONS);
        if (pauldrons > 0) {
            per += intParam(SOULBONE_PAULDRONS, 3) / (float) Math.max(1, intParam(SOULBONE_PAULDRONS, 2)) * pauldrons;
        }
        return per;
    }

    /** 魂骨护肩: shield handed out the moment the relic is picked up. */
    public static float shieldOnPickup(Player player) {
        return scaledInt(player, SOULBONE_PAULDRONS, 1);
    }

    /** 护心镜: overheal becomes shield instead of being wasted. */
    public static boolean convertsOverheal(Player player) {
        return count(player, HEARTGUARD_MIRROR) > 0;
    }

    // ---------------------------------------------------------------- offence

    /**
     * Everything that multiplies outgoing damage, as a single factor.
     *
     * <p>The terms follow Magicraft's own additive percentage model: every "所有伤害+N%" relic adds
     * into one percentage bucket, while 恶魔之心 and 玻璃大炮 multiply the finished number.</p>
     */
    public static float damageMultiplier(Player player) {
        float percent = 0.0f;
        percent += scaledInt(player, BEAST_FANGS, 1);
        percent += scaledInt(player, MYSTICAL_ARTIFACT, 1);
        percent += scaledInt(player, RESILIENT_PHYSIQUE, 1);
        // 嗜咒者面具: each debuff the player carries is worth its own percentage.
        percent += hexerDamagePercent(player);

        // 淘金者镐: one percent per int1 coins held, one stack multiplies the per-coin rate.
        int pickaxe = count(player, PROSPECTOR_PICKAXE);
        if (pickaxe > 0) {
            int gold = RelicState.of(player).gold();
            percent += (gold / (float) Math.max(1, intParam(PROSPECTOR_PICKAXE, 1)))
                    * intParam(PROSPECTOR_PICKAXE, 2) * pickaxe;
        }
        // 思维锁孔: per key.
        int keyhole = count(player, MIND_KEYHOLE);
        if (keyhole > 0) {
            int keys = RelicState.of(player).keys();
            percent += (keys / (float) Math.max(1, intParam(MIND_KEYHOLE, 1)))
                    * intParam(MIND_KEYHOLE, 2) * keyhole;
        }
        // 狂暴之眼: every int1 points of missing health add float1 percent.
        int eye = count(player, RAGEFUL_EYE);
        if (eye > 0) {
            float missing = player.getMaxHealth() - player.getHealth();
            percent += (missing / Math.max(1.0f, intParam(RAGEFUL_EYE, 1)))
                    * floatParam(RAGEFUL_EYE, 1) * eye;
        }
        // 狂战士: below int1% health every hit gains int2%.
        if (count(player, BERSERKER) > 0
                && player.getHealth() < player.getMaxHealth() * intParam(BERSERKER, 1) / 100.0f) {
            percent += intParam(BERSERKER, 2);
        }

        float mult = 1.0f + percent / 100.0f;
        if (count(player, DEMON_HEART) > 0) {
            mult *= intParam(DEMON_HEART, 1) / 100.0f;
        }
        if (count(player, GLASS_CANNON) > 0) {
            mult *= intParam(GLASS_CANNON, 2) / 100.0f;
        }
        return mult;
    }

    /** 恶魔面具 / 暴怒之刃: critical chance and the extra damage a critical carries. */
    public static float critChance(Player player) {
        return Math.min(0.9f, scaledInt(player, DEMON_MASK, 1) / 100.0f);
    }

    public static float critMultiplier(Player player) {
        return 1.5f + scaledInt(player, BLADE_OF_FURY, 1) / 100.0f;
    }

    /** 死神面具: execute chance against ordinary monsters. */
    public static float executeChance(Player player) {
        int copies = count(player, REAPER_MASK);
        return copies <= 0 ? 0.0f : Math.min(1.0f, floatParam(REAPER_MASK, 1) / 100.0f * copies);
    }

    /** 魔骨尾: share of the dead enemy's health carried by the trailing bolt. */
    public static float tailDamageShare(Player player) {
        return scaledInt(player, DEMONBONE_TAIL, 1) / 100.0f;
    }

    /** 感电王冠: retaliation damage as a share of the attacker's maximum health. */
    public static float crownDamage(Player player) {
        return scaledInt(player, ELECTRIFIED_CROWN, 1) / 100.0f;
    }

    /** 感电王冠: flat term added to the retaliation, scaled by the crown's own percentage. */
    public static float crownFlat(Player player) {
        return scaledInt(player, ELECTRIFIED_CROWN, 1);
    }

    /** 法术击退: extra knockback, used by the bolt when it lands. */
    public static float knockbackBonus(Player player) {
        return scaledInt(player, WAND_LENS, 1) / 100.0f;
    }

    // ---------------------------------------------------------------- harpoons

    /*
     * The harpoon tips are written as upgrades to a weapon this port does not have: Magicraft's
     * harpoon gun is a separate tool with its own charge and capacity. The port gives them to 捕鱼叉
     * instead — the passive spell that already fires a linking harpoon — so a tip is a change to
     * how that spell behaves rather than a dead row. Every accessor returns the neutral value when
     * the player has no 捕鱼叉, which is also what keeps a tip harmless on its own.
     */

    /** 潜水服: how many harpoon tips a chest found by this player may contain. */
    public static int harpoonTipDropChance(Player player) {
        return count(player, DIVING_SUIT) > 0 ? 100 : 0;
    }

    /** 强力鱼叉刺 / 火焰鱼叉刺: percentage added to the harpoon's damage. */
    public static float harpoonDamagePercent(Player player) {
        return scaledInt(player, STRONG_HARPOON, 1) + scaledInt(player, FLAME_HARPOON, 1);
    }

    /** 剧毒鱼叉刺: poison stacks the harpoon lands. */
    public static int harpoonPoison(Player player) {
        return (int) scaledInt(player, POISON_HARPOON, 1);
    }

    /** 寒冰鱼叉刺: seconds the harpoon freezes its target for. */
    public static float harpoonFreezeSeconds(Player player) {
        return scaledInt(player, ICE_HARPOON, 1);
    }

    /** 闪电鱼叉刺: chain radius in blocks, 0 when the tip is not carried. */
    public static float harpoonChainRadius(Player player) {
        return count(player, LIGHTNING_HARPOON) > 0 ? floatParam(LIGHTNING_HARPOON, 2) : 0.0f;
    }

    /** 闪电鱼叉刺: share of the previous link's damage each further link deals. */
    public static float harpoonChainMultiplier(Player player) {
        return count(player, LIGHTNING_HARPOON) > 0 ? floatParam(LIGHTNING_HARPOON, 1) / 100.0f : 0.0f;
    }

    /** 火焰鱼叉刺: share of the target's maximum health burned per second. */
    public static float harpoonBurnShare(Player player, boolean boss) {
        if (count(player, FLAME_HARPOON) <= 0) {
            return 0.0f;
        }
        return (boss ? floatParam(FLAME_HARPOON, 2) : floatParam(FLAME_HARPOON, 1)) / 100.0f;
    }

    /** 扩容鱼叉刺: extra links the harpoon may hold on to. */
    public static int harpoonExtraCapacity(Player player) {
        return (int) scaledInt(player, EXPANDED_HARPOON, 1);
    }

    /** 自动鱼叉: whether a charged harpoon fires on its own. */
    public static boolean autoHarpoon(Player player) {
        return count(player, AUTO_HARPOON) > 0;
    }

    /** 自动收剑: the harpoon turns around and comes back to the caster. */
    public static boolean harpoonReturns(Player player) {
        return count(player, AUTO_RECALL) > 0;
    }

    // ---------------------------------------------------------------- runes

    /**
     * 符文法师: how many rune stones the player can discover, and how many they start with.
     *
     * <p>The source makes the rune stones a character choice at the start of a run. With no run,
     * the row becomes the way runes are obtained at all: one of each stone, placed in the inventory
     * once, so the three warding rows are reachable in survival.</p>
     */
    public static boolean grantsRuneStones(Player player) {
        return count(player, RUNE_MAGE) > 0;
    }

    /** 递归器: how many extra orbs circle the caster's 悬浮球. */
    public static int extraOrbs(Player player) {
        return (int) scaledInt(player, RECURSION_DEVICE, 1);
    }

    /** 烟斗: one extra charge for every relic that works on a cooldown. */
    public static int extraCharges(Player player) {
        return (int) scaledInt(player, SMOKING_PIPE, 1);
    }

    /**
     * 欠条: death is paid with a curse instead of coins.
     *
     * <p>The source row lets a purchase go through on credit when the purse is short. There is no
     * shop here, so the debt is collected where a purse already matters: the lethal hit 黄金甲 would
     * have paid for. With the armor worn the coins still go first and the note only covers the rest.</p>
     */
    public static boolean hasIou(Player player) {
        return count(player, IOU) > 0;
    }

    /** 尘封宝藏: the relic upgrade handed out on arrival, paid from the carried relic table. */
    public static boolean hasDustyTreasure(Player player) {
        return count(player, DUSTY_TREASURE) > 0;
    }

    /**
     * 狴犴: the flying-sword recall the row describes.
     *
     * <p>Its key costs 1/5 of the harpoon's life and casts no spell of its own, so the Lua hook is
     * spread out here: on a key press the bolt is swapped for {@code charge} bolts that fly back
     * with {@code bias} and {@code spread} on their tubes. At one copy those are 0/1.5, so the row
     * gives a hit for about 6 damage plus a 0.6 second slow per press (see {@link BianSwords}).</p>
     */
    public static boolean hasBian(Player player) {
        return count(player, BIAN) > 0;
    }

    /** One flying sword per copy of 狴犴. */
    public static int bianSwords(Player player) {
        return Math.min(3, count(player, BIAN));
    }

    public static float bianCooldownSeconds(Player player) {
        return count(player, BIAN) > 0 ? floatParam(BIAN, 1) : 0.0f;
    }

    // ------------------------------------------------------------ casting

    /** 复制手套: how many extra copies of a cast to fire, rolled per cast. */
    public static int replicaCopies(Player player) {
        int copies = count(player, REPLICA_GLOVES);
        if (copies <= 0) {
            return 0;
        }
        float chance = intParam(REPLICA_GLOVES, 1) * copies / 100.0f;
        int extra = 0;
        float rest = chance;
        while (rest > 0.0f && extra < 4) {
            if (player.getRandom().nextFloat() < Math.min(1.0f, rest)) {
                extra++;
            }
            rest -= 1.0f;
        }
        return extra;
    }

    /**
     * 专注护符: casting interval, cooldown and scatter shrink while the player stays put, so the
     * bonus only applies while standing still.
     */
    public static float cooldownMultiplier(Player player, boolean standingStill) {
        int copies = count(player, FOCUS_TALISMAN);
        if (copies <= 0 || !standingStill) {
            return 1.0f;
        }
        float reduction = intParam(FOCUS_TALISMAN, 1) * copies / 100.0f;
        return Math.max(0.1f, 1.0f - reduction);
    }

    /** 精灵耳: casting no longer slows the player down. */
    public static boolean ignoresCastSlow(Player player) {
        return count(player, ELVEN_EARS) > 0;
    }

    /** 魔术长袍 / 放大镜: percentage applied to every spell's effect radius. */
    public static float radiusMultiplier(Player player) {
        float percent = scaledInt(player, MAGNIFYING_GLASS, 1);
        percent += scaledInt(player, MAGICIAN_ROBE, 1);
        return Math.max(0.1f, 1.0f + percent / 100.0f);
    }

    /** 穿云箭: spells pass through walls. */
    public static boolean piercesBlocks(Player player) {
        return count(player, CLOUD_PIERCER) > 0;
    }

    /** 收割者: poison stacks applied by spells are multiplied. */
    public static float venomMultiplier(Player player) {
        int copies = count(player, REAPER);
        return copies <= 0 ? 1.0f : Math.max(1.0f, floatParam(REAPER, 1));
    }

    /** 火绒心: per-second aura damage and its radius. */
    public static float emberRadius(Player player) {
        return count(player, EMBERHEART) > 0 ? floatParam(EMBERHEART, 1) : 0.0f;
    }

    public static float emberDamage(Player player) {
        return scaledInt(player, EMBERHEART, 2) * floatParam(EMBERHEART, 3);
    }

    /** 德鲁伊之环: radius that heals summons and burns enemies, as a share of max health. */
    public static float druidRadius(Player player) {
        return count(player, DRUID_CIRCLET) > 0 ? floatParam(DRUID_CIRCLET, 1) : 0.0f;
    }

    public static float druidHealShare(Player player) {
        return scaledInt(player, DRUID_CIRCLET, 1) / 100.0f;
    }

    public static float druidDamageShare(Player player) {
        return scaledInt(player, DRUID_CIRCLET, 2) / 100.0f;
    }

    /** 黄金甲: coins spendable to survive a lethal hit. */
    public static boolean hasGoldenArmor(Player player) {
        return count(player, GOLDEN_ARMOR) > 0;
    }

    /** 时光沙漏: how many revives the player still holds. */
    public static int revives(Player player) {
        int copies = count(player, HOURGLASS);
        if (copies <= 0) {
            return 0;
        }
        return copies - RelicState.of(player).hourglassCharges();
    }

    public static float reviveHealthShare(Player player) {
        return intParam(HOURGLASS, 1) / 100.0f;
    }

    /** 淘金者手套: chance that a kill drops coins. */
    public static float goldDropChance(Player player) {
        return Math.min(1.0f, scaledInt(player, PROSPECTOR_GLOVES, 1) / 100.0f);
    }

    /** 淘金者软甲: coins picked up heal instead of being banked while hurt. */
    public static boolean vestHealsOnGold(Player player) {
        return count(player, PROSPECTOR_VEST) > 0;
    }

    /** 贪婪种子: healing swallowed before it grows into extra health. */
    public static float seedThreshold(Player player) {
        return count(player, SEED_OF_GREED) > 0 ? intParam(SEED_OF_GREED, 1) : 0.0f;
    }

    public static float seedBonus(Player player) {
        return count(player, SEED_OF_GREED) > 0 ? intParam(SEED_OF_GREED, 2) : 0.0f;
    }

    /** 顺风耳: post-hit speed burst length in ticks. */
    public static int dashTicks(Player player) {
        return count(player, KEEN_EAR) > 0 ? Math.round(floatParam(KEEN_EAR, 1) * 20.0f) : 0;
    }

    public static float dashSpeed(Player player) {
        return count(player, KEEN_EAR) > 0 ? intParam(KEEN_EAR, 1) / 100.0f : 0.0f;
    }

    /** 潜行者斗篷: seconds without attacking before the cloak hides the player. */
    public static float cloakSeconds(Player player) {
        int copies = count(player, ROGUE_CLOAK);
        return copies <= 0 ? 0.0f : floatParam(ROGUE_CLOAK, 1) / copies;
    }

    /** 骑士之靴 / 游侠短靴: the boots that ignore ground hazards. */
    public static boolean ignoresGroundHazards(Player player) {
        return count(player, KNIGHT_BOOTS) > 0 || count(player, RANGER_BOOTS) > 0;
    }

    /** 凝滞水滴: radius in which enemy projectiles are slowed. */
    public static float dropletRadius(Player player) {
        return count(player, STAGNANT_DROPLET) > 0 ? floatParam(STAGNANT_DROPLET, 1) : 0.0f;
    }

    /** 狩猎玉佩: multiplier on the client's view distance while carried. */
    public static float viewBonus(Player player) {
        int copies = count(player, HUNTER_TALISMAN);
        return copies <= 0 ? 0.0f : floatParam(HUNTER_TALISMAN, 1) * copies;
    }

    /** 近距观察: relic that shows unit health, true when it is carried. */
    public static boolean showsHealth(Player player) {
        return count(player, CLOSE_OBSERVATION) > 0;
    }

    /** 魂骨之匣: chance and damage for the soul that spawns on a kill. */
    public static float casketChance(Player player) {
        return Math.min(1.0f, scaledInt(player, SOULBONE_CASKET, 1) / 100.0f);
    }

    public static float casketDamage(Player player) {
        return scaledInt(player, SOULBONE_CASKET, 2) * floatParam(SOULBONE_CASKET, 3);
    }

    /** 魂骨铠甲: chance that a kill wraps the player in a shield bubble. */
    public static float armorShieldChance(Player player) {
        return Math.min(1.0f, scaledInt(player, SOULBONE_ARMOR, 1) / 100.0f);
    }

    /** 守护精灵: how many projectiles the sprites absorb before fading. */
    public static int spriteCharges(Player player) {
        return Math.max(0, (int) scaledInt(player, GUARDIAN_SPRITE, 1));
    }

    /** 树精花环 / 树精肩甲: shield granted whenever the player enters somewhere new. */
    public static float shieldOnTravel(Player player) {
        return scaledInt(player, TREANT_CIRCLET, 1) + scaledInt(player, TREANT_SHOULDERGUARDS, 1);
    }

    /** 树精长袍: heal on travelling somewhere new. */
    public static float healOnTravel(Player player) {
        return scaledInt(player, TREANT_ROBE, 1);
    }

    /** 疗愈腰带: potion use raises both caps. */
    public static float capPerPotion(Player player) {
        return scaledInt(player, HEALING_BELT, 1);
    }

    /** 有限手套: seconds between rings. Zero when the gloves are not carried. */
    public static int finiteGlovesIntervalSeconds(Player player) {
        return count(player, FINITE_GLOVES) > 0 ? 30 : 0;
    }

    /** 有限手套: how much of the field one ring culls, as a share. */
    public static float finiteGlovesCullShare(Player player) {
        return count(player, FINITE_GLOVES) > 0 ? 0.5f : 0.0f;
    }

    /** 七彩披风: every cast rolls one random elemental rider. */
    public static boolean randomElementSpells(Player player) {
        return count(player, COLORFUL_CLOAK) > 0;
    }

    // -------------------------------------------------------------- economy

    /** 招财铃铛 / 存钱罐 / 矿机 / 财富铃铛 / 捷径奖章: percentage added to every coin payout. */
    public static float goldBonusPercent(Player player) {
        float percent = 0.0f;
        percent += scaledInt(player, LUCKY_BELL, 1);
        percent += scaledInt(player, PIGGY_BANK, 1);
        percent += scaledInt(player, MINING_RIG, 1);
        percent += scaledInt(player, BELL_OF_WEALTH, 1);
        percent += scaledInt(player, SHORTCUT_MEDAL, 1);
        // 强心剂 has no 生命房 to boost, so its "life room yield" becomes coin yield instead.
        percent += scaledInt(player, TONIC_BOOSTER, 1);
        return percent;
    }

    /** 淘金者金杯: coins handed out whenever the player arrives somewhere new. */
    public static int gobletPayout(Player player) {
        int copies = count(player, PROSPECTOR_GOBLET);
        if (copies <= 0) {
            return 0;
        }
        int share = Math.round(Math.max(0, RelicState.of(player).gold()) * intParam(PROSPECTOR_GOBLET, 1) / 100.0f);
        return Math.max(0, Math.min((int) intParam(PROSPECTOR_GOBLET, 2), share));
    }

    // --------------------------------------------------------- casting extras

    /** 注能手印: later slots in a wand recharge faster, easing the volley's cooldown. */
    public static float infusionCooldownMultiplier(Player player, int castableSpells) {
        int copies = count(player, INFUSION_HAND_SEAL);
        if (copies <= 0 || castableSpells <= 1) {
            return 1.0f;
        }
        float reduction = intParam(INFUSION_HAND_SEAL, 1) * copies / 100.0f;
        return Math.max(0.4f, 1.0f - reduction);
    }

    /** 冷却剂: a flat cut to every wand cooldown. */
    public static float coolantCooldownMultiplier(Player player) {
        int copies = count(player, COOLANT);
        if (copies <= 0) {
            return 1.0f;
        }
        return Math.max(0.4f, 1.0f - intParam(COOLANT, 1) * copies / 100.0f);
    }

    /** 钻孔器 / 魔法枷锁: extra spell sockets a wand gains while these are carried. */
    public static int extraSpellSlots(Player player) {
        int extra = count(player, DRILL) * Math.max(1, (int) intParam(DRILL, 1));
        if (count(player, MAGIC_SHACKLES) > 0) {
            extra += Math.max(1, (int) intParam(MAGIC_SHACKLES, 2));
        }
        return extra;
    }

    /** 嗜咒者面具: every debuff the player is under boosts their damage. */
    public static float hexerDamagePercent(Player player) {
        int copies = count(player, MASK_OF_THE_HEXER);
        if (copies <= 0) {
            return 0.0f;
        }
        int debuffs = 0;
        for (var effect : player.getActiveEffects()) {
            if (!effect.getEffect().value().isBeneficial()) {
                debuffs++;
            }
        }
        return debuffs * intParam(MASK_OF_THE_HEXER, 1) * copies;
    }

    /** 剑士披风: seconds between free sprint casts and the invulnerability it grants. */
    public static float swordsmanCooldown(Player player) {
        int copies = count(player, SWORDSMAN_CLOAK);
        return copies <= 0 ? 0.0f : Math.max(0.1f, floatParam(SWORDSMAN_CLOAK, 1) / copies);
    }

    public static int swordsmanInvulnTicks(Player player) {
        return count(player, SWORDSMAN_CLOAK) > 0 ? 10 : 0;
    }

    /**
     * 辟邪护符 / 压制符文: how many of the player's curses stay suppressed.
     *
     * <p>Minecraft has no curse counters, so "curses" are read as the enchantments 消失诅咒 and
     * 绑定诅咒 plus unlucky debuff effects: they are the effects a player cannot shake off. The
     * rune cancels that many of them.</p>
     */
    public static int suppressedCurses(Player player) {
        return count(player, SUPPRESSION_RUNE) > 0 ? Math.max(0, (int) intParam(SUPPRESSION_RUNE, 1)) : 0;
    }

    /** 辟邪护符: chance per dimension change that a curse is lifted anyway. */
    public static float wardCharmChance(Player player) {
        int copies = count(player, WARD_CHARM);
        return copies <= 0 ? 0.0f : Math.min(100.0f, intParam(WARD_CHARM, 1)) / 100.0f * copies;
    }

    // ------------------------------------------------------------ reward rooms
    //
    // The source game hands out its loot as a room with several picks: relics and spells are offered
    // as cards, the player keeps one, and rows exist only to widen or reroll that offer. There is no
    // room here — loot arrives as a death drop and a chest — so the rows are read against the payout
    // itself: how many rows fall out at once, and how often.

    /** 幸运耳坠 / 第二大脑: extra relics from one treasure payout. */
    public static int extraRelicPicks(Player player) {
        int extra = count(player, FORTUNE_EARRINGS) * Math.max(1, (int) intParam(FORTUNE_EARRINGS, 1));
        extra += count(player, SECOND_BRAIN) * Math.max(1, (int) intParam(SECOND_BRAIN, 1));
        return Math.min(6, extra);
    }

    /** 幸运兔耳 / 学者眼镜: extra spells from one forge output. */
    public static int extraSpellPicks(Player player) {
        int extra = count(player, LUCKY_BUNNY_EARS) * Math.max(1, (int) intParam(LUCKY_BUNNY_EARS, 1));
        extra += count(player, SCHOLARS_GLASSES) * Math.max(1, (int) intParam(SCHOLARS_GLASSES, 1));
        return Math.min(6, extra);
    }

    /**
     * 六面骰子 / 八面骰子: how many times a payout may be redrawn.
     *
     * <p>Rerolling an offer is the same thing as asking for another draw, so a carried die buys that
     * many extra draws — the pick is what rerolls, not the payout.</p>
     */
    public static int rerollCharges(Player player) {
        return Math.min(16, count(player, SIX_SIDED_DIE) * Math.max(1, (int) intParam(SIX_SIDED_DIE, 1))
                + count(player, EIGHT_SIDED_DIE) * Math.max(1, (int) intParam(EIGHT_SIDED_DIE, 1)));
    }

    /** 商人宝珠 / 进阶工匠: shop rows, read here as the guarantee that a shop exists at all. */
    public static boolean guaranteesMerchant(Player player) {
        return count(player, MERCHANT_ORB) > 0 || count(player, EXPERT_ARTISAN) > 0;
    }

    /** 黑色印记 / 贵宾卡 / 羊皮纸卷轴 / 重铸卡: extra free goods from one shop visit. */
    public static int freeShopItems(Player player) {
        int items = count(player, BLACK_MARK) * Math.max(1, (int) intParam(BLACK_MARK, 1));
        items += count(player, VIP_CARD) * Math.max(1, (int) intParam(VIP_CARD, 1));
        items += count(player, PARCHMENT_SCROLL) * Math.max(1, (int) intParam(PARCHMENT_SCROLL, 1));
        if (count(player, REFORGE_CARD) > 0) {
            items += 1;
        }
        return Math.min(12, items);
    }

    /** 补给信号枪: extra crates from one supply drop. */
    public static int extraSupplyCrates(Player player) {
        return Math.min(8, count(player, SUPPLY_FLARE) * Math.max(1, (int) intParam(SUPPLY_FLARE, 1)));
    }

    /** 重启之钥: whether the one-shot rebuild is still unused. */
    public static boolean hasRebootKey(Player player) {
        return count(player, REBOOT_KEY) > 0;
    }

    /** 潘多拉的宝盒: how many wand spell slots are reforged on arrival, per copy. */
    public static int pandoraReforge(Player player) {
        return Math.min(18, count(player, PANDORAS_BOX) * Math.max(1, (int) intParam(PANDORAS_BOX, 1)));
    }

    /** 财物袋: keys and coins handed out with it, as a one-off payout. */
    public static int pouchKeys(Player player) {
        return count(player, VALUABLES_POUCH) * Math.max(0, (int) intParam(VALUABLES_POUCH, 2));
    }

    public static int pouchGold(Player player) {
        return count(player, VALUABLES_POUCH) * Math.max(0, (int) intParam(VALUABLES_POUCH, 3));
    }

    /** 财物袋: how many copies are carried, so the payout can be paid once per copy. */
    public static int pouchCopies(Player player) {
        return count(player, VALUABLES_POUCH);
    }

    /**
     * 药水带 / 备用杖套 / 巨无霸背包: carrying rows, paid out as bundles.
     *
     * <p>The three rows widen what the pack can hold, and Minecraft has no variable pack — but it
     * does have a bundle, which is exactly "carry more of one thing". Each row buys bundles equal to
     * the slot count it names, so the capacity they sold survives as real carrying space.</p>
     */
    public static int carryBundles(Player player) {
        int bundles = count(player, POTION_BELT) * Math.max(1, (int) intParam(POTION_BELT, 1));
        bundles += count(player, SPARE_WAND_HOLSTER) * Math.max(1, (int) intParam(SPARE_WAND_HOLSTER, 1));
        bundles += count(player, JUMBO_BACKPACK) * Math.max(1, (int) intParam(JUMBO_BACKPACK, 1));
        return Math.min(12, bundles);
    }

}
