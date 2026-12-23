package com.magicraft.spell;

import com.magicraft.data.SpellDef;
import com.magicraft.data.SpellDefs;
import java.util.ArrayList;
import java.util.List;

/**
 * The passive spells slotted into a wand, read out as one bundle of modifiers.
 *
 * <p>A passive spell is a spell that does nothing on the cast path: it changes how the wand itself
 * behaves instead. The source game keeps them inside the wand's slot list like any other spell, so
 * they are read the same way {@link SpellModifiers} reads enhancers, then folded into the handful of
 * numbers the wand loop needs.</p>
 *
 * <p>Passives that describe something Minecraft cannot express (resonance with other wands, wide
 * area sharing, rune stones) are recorded in {@link #unsupported()} so the tooltip can say so
 * instead of silently promising an effect.</p>
 */
public final class PassiveSet {

    public static final PassiveSet EMPTY = new PassiveSet(List.of());

    private final List<SpellDef> spells;

    private PassiveSet(List<SpellDef> spells) {
        this.spells = spells;
    }

    /** Walks a wand's slots and collects every passive spell, whatever its behaviour. */
    public static PassiveSet of(List<Integer> slots) {
        List<SpellDef> found = new ArrayList<>();
        for (int id : slots) {
            if (id == 0) {
                continue;
            }
            SpellDef def = SpellDefs.get(id);
            if (def != null && def.isPassive()) {
                found.add(def);
            }
        }
        return found.isEmpty() ? EMPTY : new PassiveSet(List.copyOf(found));
    }

    public boolean isEmpty() {
        return this.spells.isEmpty();
    }

    public List<SpellDef> all() {
        return this.spells;
    }

    /** 储魔之匣: raises the wand's mana tank by a percentage. */
    public float maxManaBonusPercent() {
        float total = 0.0f;
        for (SpellDef def : this.spells) {
            if (def.behavior() == Behavior.P_EMPTY) {
                total += def.float1();
            }
        }
        return total;
    }

    /** 宁静之花: flat mana per second added to the wand's own regeneration. */
    public float manaRegenFlat() {
        float total = 0.0f;
        for (SpellDef def : this.spells) {
            if (def.behavior() == Behavior.P_MANA_ESSENCE) {
                total += def.float1();
            }
        }
        return total;
    }

    /** 守护杖灵 raises the wand's regeneration by a multiplier; the value is a percentage. */
    public float manaRegenMultiplier() {
        float total = 1.0f;
        for (SpellDef def : this.spells) {
            if (def.behavior() == Behavior.P_WAND_SPIRIT) {
                total *= 1.0f + def.float1() / 100.0f;
            }
        }
        return total;
    }

    /** 扩容石: a final damage multiplier, stored as a percentage. */
    public float finalDamageMultiplier() {
        float total = 1.0f;
        for (SpellDef def : this.spells) {
            if (def.behavior() == Behavior.P_EXTENDER) {
                total *= def.float2() / 100.0f;
            }
        }
        return total;
    }

    /** 符文战锤: holder movement speed, stored as a percentage bonus. */
    public float moveSpeedBonus() {
        float total = 0.0f;
        for (SpellDef def : this.spells) {
            if (def.behavior() == Behavior.P_HAMMER) {
                total += def.float2() / 100.0f;
            }
        }
        return total;
    }

    /** 奥术屏障 gives the wand a flat mana bonus on top of its tank. */
    public int maxManaFlat() {
        int total = 0;
        for (SpellDef def : this.spells) {
            if (def.behavior() == Behavior.P_UMBRELLA) {
                total += def.int2();
            }
        }
        return total;
    }

    /** 蓄力模式: how many casts a held button may bank, and how fast they bank. */
    public int chargeCapacity() {
        int best = 0;
        for (SpellDef def : this.spells) {
            if (def.behavior() == Behavior.P_CHARGE) {
                best = Math.max(best, def.int1());
            }
        }
        return best;
    }

    /** Seconds per banked charge for 蓄力模式. */
    public float chargeInterval() {
        float best = Float.MAX_VALUE;
        for (SpellDef def : this.spells) {
            if (def.behavior() == Behavior.P_CHARGE) {
                best = Math.min(best, Math.max(0.05f, def.float2()));
            }
        }
        return best == Float.MAX_VALUE ? 0.0f : best;
    }

    /** 强制冷却 prices a stronger cast with a longer delay; the percentage is the cooldown bonus. */
    public float cooldownPenaltyPercent() {
        float total = 0.0f;
        for (SpellDef def : this.spells) {
            if (def.behavior() == Behavior.P_FORCE_CD) {
                total += Math.max(50.0f, def.float1());
            }
        }
        return total;
    }

    /** 均匀散射: all projectiles leave in an even fan instead of a random cone. */
    public boolean evenSpread() {
        return this.has(Behavior.P_EQUAL_ANGLE);
    }

    /** 棱镜核心: every hit adds a stacking damage bonus while casts keep landing. */
    public float prismDamagePerSecond() {
        float total = 0.0f;
        for (SpellDef def : this.spells) {
            if (def.behavior() == Behavior.P_LASER_BEAM) {
                total += def.int1();
            }
        }
        return total;
    }

    /** 狴犴飞剑: one flying sword per this many points of the wand's max mana. */
    public float swordManaStep() {
        float best = 0.0f;
        for (SpellDef def : this.spells) {
            if (def.behavior() == Behavior.P_LETHAL_BLADE) {
                best = best == 0.0f ? def.float1() : Math.min(best, def.float1());
            }
        }
        return best;
    }

    /** 魔力藤蔓: passive spells that also eat the empty slots to their right. */
    public boolean fillsRightSlots() {
        return this.has(Behavior.P_MANA_TENDRIL);
    }

    /** 魔力藤蔓 regen/max-mana bonus percentages per occupied slot. */
    public float[] tendrilPerSlot() {
        float regen = 0.0f;
        float mana = 0.0f;
        for (SpellDef def : this.spells) {
            if (def.behavior() == Behavior.P_MANA_TENDRIL) {
                regen += def.float1();
                mana += def.float2();
            }
        }
        return new float[] {regen, mana};
    }

    /** 魔能转化仪: the wand stops regenerating and turns regen into charge instead. */
    public boolean stopsRegeneration() {
        return this.has(Behavior.P_MANA_TO_CHARGE);
    }

    /** How many of the wand's occupants are passives with no effect yet. */
    public List<String> unsupported() {
        List<String> out = new ArrayList<>();
        for (SpellDef def : this.spells) {
            Behavior behavior = def.behavior();
            if (!IMPLEMENTED.contains(behavior) && isPassiveKind(behavior)) {
                out.add(def.nameZh());
            }
        }
        return out;
    }

    /**
     * Every passive row now has a home in the code.
     *
     * <p>Kept as an explicit list rather than a default, because a passive added to the table later
     * must land in {@link #unsupported()} until someone decides what it does — silence is the one
     * outcome a tooltip must never promise.</p>
     */
    private static final java.util.Set<Behavior> IMPLEMENTED = java.util.EnumSet.of(
            Behavior.P_EMPTY, Behavior.P_MANA_ESSENCE, Behavior.P_WAND_SPIRIT, Behavior.P_EXTENDER,
            Behavior.P_HAMMER, Behavior.P_UMBRELLA, Behavior.P_CHARGE, Behavior.P_FORCE_CD,
            Behavior.P_EQUAL_ANGLE, Behavior.P_LASER_BEAM, Behavior.P_LETHAL_BLADE,
            Behavior.P_MANA_TENDRIL, Behavior.P_MANA_TO_CHARGE, Behavior.P_ECHO,
            Behavior.P_ALL_FIELD, Behavior.P_SACRIFICE_BALL, Behavior.P_EMBRYO,
            Behavior.P_HARPOON, Behavior.P_RUNE_RED, Behavior.P_RUNE_GREEN, Behavior.P_RUNE_BLUE);

    /** Behaviours that only exist as passive rows; enhancer kinds are not this wand's business. */
    private static boolean isPassiveKind(Behavior behavior) {
        return switch (behavior) {
            case P_EMPTY, P_MANA_ESSENCE, P_WAND_SPIRIT, P_EXTENDER, P_HAMMER, P_UMBRELLA, P_CHARGE,
                 P_FORCE_CD, P_EQUAL_ANGLE, P_LASER_BEAM, P_LETHAL_BLADE, P_MANA_TENDRIL,
                 P_MANA_TO_CHARGE, P_ECHO, P_ALL_FIELD, P_SACRIFICE_BALL, P_EMBRYO, P_HARPOON,
                 P_RUNE_RED, P_RUNE_GREEN, P_RUNE_BLUE -> true;
            default -> false;
        };
    }

    /** Per-slot mana drain from 悬浮球, in mana per second. */
    public float continuousManaDrain() {
        float total = 0.0f;
        for (SpellDef def : this.spells) {
            if (def.behavior() == Behavior.P_SACRIFICE_BALL) {
                total += def.float1();
            }
        }
        return total;
    }

    private boolean has(Behavior behavior) {
        for (SpellDef def : this.spells) {
            if (def.behavior() == behavior) {
                return true;
            }
        }
        return false;
    }

    /** The highest-level row of one kind in this wand, or null when it carries none. */
    public SpellDef best(Behavior behavior) {
        SpellDef found = null;
        for (SpellDef def : this.spells) {
            if (def.behavior() == behavior && (found == null || def.level() > found.level())) {
                found = def;
            }
        }
        return found;
    }

    /**
     * 悬浮球 turns the wand into a caster whose orb does the fighting, not its spells.
     *
     * <p>The row also decides the orb's per-second bill, which the orb pays from the wand itself.</p>
     */
    public SpellDef sacrificeBall() {
        return best(Behavior.P_SACRIFICE_BALL);
    }

    /** 捕鱼叉: the passive that appends a linking harpoon to every cast. */
    public SpellDef harpoon() {
        return best(Behavior.P_HARPOON);
    }
}
