package com.magicraft.data;

import com.magicraft.spell.Behavior;
import com.magicraft.spell.SpellType;

/**
 * One row of Magicraft's SpellConfig, plus its localised name and description.
 *
 * <p>Damage units are the source game's own: Magicraft player HP sits around 100 while a tier-1
 * Magic Bullet deals 10, so spell numbers are mapped to Minecraft hearts with {@link #mcDamage()}
 * rather than being used raw.</p>
 */
public record SpellDef(
        int id,
        Behavior behavior,
        SpellType type,
        int level,
        float damage,
        int manaCost,
        int slotCost,
        int shootCount,
        float speed,
        float duration,
        float radius,
        float knockback,
        float criticalChance,
        float float1,
        float float2,
        float float3,
        int int1,
        int int2,
        int int3,
        boolean isDps,
        String nameZh,
        String nameEn,
        String descZh,
        String descEn,
        String icon) {

    /** Magicraft damage -> Minecraft damage. One Magicraft "100" is about 10 hearts. */
    public static final float DAMAGE_TO_MC = 0.1f;

    public float mcDamage() {
        // Every spell deals at least half a heart so utility spells still hurt.
        return Math.max(1.0f, damage * DAMAGE_TO_MC);
    }

    /** Magicraft speeds are in metres per second; Minecraft entities move per tick. */
    public float mcSpeed() {
        return Math.max(0.2f, speed * 0.05f);
    }

    public int mcDurationTicks() {
        return Math.max(10, Math.round(duration * 20.0f));
    }

    public boolean isEnhancer() {
        return type == SpellType.ENHANCE;
    }

    public boolean isPassive() {
        return type == SpellType.PASSIVE;
    }

    public boolean isProjectile() {
        return type == SpellType.MISSILE || type == SpellType.SUMMON;
    }

    public String name(boolean chinese) {
        return chinese ? nameZh : nameEn;
    }

    public String description(boolean chinese) {
        String d = chinese ? descZh : descEn;
        return d == null || d.isEmpty() ? "" : d;
    }
}
