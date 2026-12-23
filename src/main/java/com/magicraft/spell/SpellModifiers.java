package com.magicraft.spell;

import com.magicraft.data.SpellDef;
import com.magicraft.data.SpellDefs;

/**
 * Accumulated effect of every enhancer that sits to the left of one spell in a wand.
 *
 * <p>Magicraft's enhancers are modifiers attached in the wand's slot list, so casting walks the
 * slots left to right: enhancers collect here and are then applied to the next castable spell.
 * All percentages follow the source tables (for example 伤害强化 L1 stores 25 and means +25%).</p>
 */
public final class SpellModifiers {

    public float damageMult = 1.0f;
    public float manaMult = 1.0f;
    public float speedAdd = 0.0f;
    public float speedMult = 1.0f;
    public float durationAdd = 0.0f;
    public float durationMult = 1.0f;
    public float radiusMult = 1.0f;
    public float critAdd = 0.0f;
    public float scaleMult = 1.0f;

    /** How many extra projectiles the volley-style enhancers add. */
    public int countAdd = 0;
    /** Extra full repeat casts (多重施法). */
    public int extraCast = 0;
    public int scatterDeg = 0;
    public int pierce = 0;
    public int bounce = 0;
    public int split = 0;
    public int chain = 0;
    public int refract = 0;

    public boolean homing = false;
    public float homingTurn = 0.0f;
    public boolean followCursor = false;
    public boolean reverse = false;
    public boolean endTeleport = false;
    public boolean orbit = false;
    public boolean hover = false;
    public boolean fallFromSky = false;
    public boolean followOwner = false;

    public float freezeSeconds = 0.0f;
    public float venomSeconds = 0.0f;
    public int venomStacks = 0;
    public float mucusSeconds = 0.0f;
    public float burnSeconds = 0.0f;
    public float thunderChance = 0.0f;
    public float thunderRadius = 0.0f;
    public float thunderPercent = 0.0f;

    /** Level granted by 魔能升阶 (魔能升阶 raises the level of the spells beside it). */
    public int levelBonus = 0;
    /** Spell cast when this one ends (二重奏 / 绚丽烟火 / 连环). */
    public int onEndSpell = 0;
    public int onEndRepeat = 1;
    public float onEndDamagePercent = 100.0f;

    public SpellModifiers copy() {
        SpellModifiers m = new SpellModifiers();
        m.damageMult = damageMult;
        m.manaMult = manaMult;
        m.speedAdd = speedAdd;
        m.speedMult = speedMult;
        m.durationAdd = durationAdd;
        m.durationMult = durationMult;
        m.radiusMult = radiusMult;
        m.critAdd = critAdd;
        m.scaleMult = scaleMult;
        m.countAdd = countAdd;
        m.extraCast = extraCast;
        m.scatterDeg = scatterDeg;
        m.pierce = pierce;
        m.bounce = bounce;
        m.split = split;
        m.chain = chain;
        m.refract = refract;
        m.homing = homing;
        m.homingTurn = homingTurn;
        m.followCursor = followCursor;
        m.reverse = reverse;
        m.endTeleport = endTeleport;
        m.orbit = orbit;
        m.hover = hover;
        m.fallFromSky = fallFromSky;
        m.followOwner = followOwner;
        m.freezeSeconds = freezeSeconds;
        m.venomSeconds = venomSeconds;
        m.venomStacks = venomStacks;
        m.mucusSeconds = mucusSeconds;
        m.burnSeconds = burnSeconds;
        m.thunderChance = thunderChance;
        m.thunderRadius = thunderRadius;
        m.thunderPercent = thunderPercent;
        m.levelBonus = levelBonus;
        m.onEndSpell = onEndSpell;
        m.onEndRepeat = onEndRepeat;
        m.onEndDamagePercent = onEndDamagePercent;
        return m;
    }

    /**
     * Folds one enhancer into this modifier set. Values come straight from the enhancer's own
     * SpellDef row, which is how the source game drives them.
     */
    public void applyEnhancer(SpellDef e) {
        float f1 = e.float1();
        float f2 = e.float2();
        float f3 = e.float3();
        int i1 = e.int1();
        int i2 = e.int2();
        int i3 = e.int3();
        switch (e.behavior()) {
            case E_DAMAGE -> damageMult += f1 / 100.0f;
            case E_DURATION -> durationAdd += f1;
            case E_POWER_SAVE -> {
                manaMult *= Math.max(0.1f, 1.0f - i1 / 100.0f);
                durationMult *= f2 / 100.0f;
                damageMult *= f3 / 100.0f;
            }
            case E_CRIT -> critAdd += f1;
            case E_SPEED -> speedAdd += f1;
            case E_RADIUS -> radiusMult *= 1.0f + f1 / 100.0f;
            case E_RADIUS_DOWN -> {
                radiusMult *= f1 / 100.0f;
                damageMult *= 1.0f + f2 / 100.0f;
            }
            case E_THUNDER -> {
                thunderChance = Math.max(thunderChance, f3 / 100.0f);
                thunderRadius = Math.max(thunderRadius, f1);
                thunderPercent = Math.max(thunderPercent, f2 / 100.0f);
            }
            case E_FIRE -> {
                damageMult += f1 / 100.0f;
                burnSeconds = Math.max(burnSeconds, f2);
            }
            case E_END_TELEPORT -> endTeleport = true;
            case E_REFRACTION -> {
                refract = Math.max(refract, i1);
                damageMult *= f2 / 100.0f;
            }
            case E_OVERDRIVE -> damageMult += f1 / 100.0f;
            case E_FAT -> scaleMult *= 1.0f + f1 / 100.0f;
            case E_REVERSE -> {
                reverse = true;
                speedAdd += f1;
            }
            case E_LEVEL -> levelBonus += Math.max(1, i1);
            case E_SPEED_TO_DURATION -> {
                speedMult *= f1 / 100.0f;
                durationAdd += f2;
            }
            case E_ON_OVER -> onEndDamagePercent = i2;
            case E_ON_OVER_SPLIT -> {
                onEndRepeat = Math.max(onEndRepeat, i2);
                onEndDamagePercent = i3;
            }
            case E_ON_MOVE, E_ON_ROTATE, E_ON_HIT -> onEndDamagePercent = Math.max(1, i1);
            case E_VOLLEY -> {
                countAdd += i1;
                scatterDeg += i2;
                if (f1 > 0) {
                    manaMult *= f1 / 100.0f;
                }
            }
            case E_MULTISHOT -> extraCast += i1;
            case E_TOTAL_SCATTER -> countAdd += i1;
            case E_PIERCE -> pierce += i1;
            case E_LIGHTNING_CHAIN -> chain += 1;
            case E_HOVER -> hover = true;
            case E_ORBIT -> {
                orbit = true;
                durationAdd += f1;
            }
            case E_FOLLOW_CURSOR -> {
                followCursor = true;
                speedAdd += f1;
                durationAdd += f2;
            }
            case E_HOMING -> {
                homing = true;
                homingTurn = Math.max(homingTurn, f1);
            }
            case E_BOUNCE -> {
                bounce += i1;
                durationAdd += f1;
            }
            case E_SPLIT -> {
                split += i1;
                damageMult *= i2 / 100.0f;
            }
            case E_FREEZE -> freezeSeconds = Math.max(freezeSeconds, f1);
            case E_VENOM -> {
                venomStacks += i2;
                venomSeconds = Math.max(venomSeconds, f1);
            }
            case E_MUCUS -> mucusSeconds = Math.max(mucusSeconds, f1);
            case E_FOLLOW_OWNER -> followOwner = true;
            case E_LIFELINE, E_PARASITE, E_FUSION_SUMMON, E_SACRIFICE, E_TEAM_SPRITE,
                 E_PULL_CRYSTAL, E_UNYIELDING, E_RANDOM_ROT, E_RANDOM_TP, E_SOULMATE, E_MIMIC -> {
                // Summon-focused enhancers: recorded for the summon path, no projectile effect.
            }
            default -> {
            }
        }
    }

    /** Applies enhancers in slot order, which is what makes stacking behave like the original. */
    public static SpellModifiers forSlot(java.util.List<Integer> spells, int slot) {
        SpellModifiers mods = new SpellModifiers();
        for (int i = 0; i < slot; i++) {
            int id = spells.get(i);
            if (id == 0) {
                continue;
            }
            SpellDef def = SpellDefs.get(id);
            if (def != null && def.isEnhancer()) {
                mods.applyEnhancer(def);
            }
        }
        return mods;
    }
}
