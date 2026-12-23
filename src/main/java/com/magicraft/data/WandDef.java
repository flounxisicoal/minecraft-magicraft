package com.magicraft.data;

/**
 * One row of Magicraft's WandConfig: a wand's mana capacity, regeneration, fire rate and the
 * spells it starts with.
 */
public record WandDef(
        int id,
        String nameZh,
        String nameEn,
        int specialAbility,
        float shootInterval,
        float cooldown,
        float angle,
        float maxMana,
        float manaRegen,
        int shootCount,
        float costCorrection,
        float criticalChance,
        float damageCorrection,
        int slotCount,
        String lockedSlots,
        String startSpells,
        int price) {

    public String name(boolean chinese) {
        return chinese ? nameZh : nameEn;
    }

    /** Ticks between shots. Magicraft's shootInterval is already in seconds. */
    public int fireDelayTicks() {
        return Math.max(1, Math.round(shootInterval * 20.0f));
    }

    public int cooldownTicks() {
        return Math.max(0, Math.round(cooldown * 20.0f));
    }

    public boolean isSlotLocked(int index) {
        if (lockedSlots == null || lockedSlots.isEmpty()) {
            return false;
        }
        String[] parts = lockedSlots.split(",");
        return index < parts.length && "true".equals(parts[index]);
    }
}
