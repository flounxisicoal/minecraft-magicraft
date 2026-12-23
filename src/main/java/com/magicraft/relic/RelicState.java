package com.magicraft.relic;

import net.minecraft.nbt.CompoundTag;
import net.minecraft.world.entity.player.Player;

/**
 * Per-player relic bookkeeping that has to survive a relog.
 *
 * <p>Magicraft keeps most relic state on the run rather than on the player, and Minecraft has no
 * run object, so the numbers live in the player's NeoForge persistent data. Keeping them in one
 * small holder means every relic reads and writes the same tags instead of inventing its own.</p>
 */
public final class RelicState {

    private static final String ROOT = "MagicraftRelic";

    private final CompoundTag tag;

    private RelicState(CompoundTag tag) {
        this.tag = tag;
    }

    public static RelicState of(Player player) {
        CompoundTag data = player.getPersistentData();
        if (!data.contains(ROOT)) {
            data.put(ROOT, new CompoundTag());
        }
        return new RelicState(data.getCompound(ROOT));
    }

    /** 魂骨护肩 / 树精花环 / 护心镜: temporary hit points that soak damage before health. */
    public float shield() {
        return tag.getFloat("shield");
    }

    public void setShield(float value) {
        tag.putFloat("shield", Math.max(0.0f, value));
    }

    public void addShield(float amount) {
        if (amount > 0.0f) {
            setShield(shield() + amount);
        }
    }

    /** Consumes as much of the incoming damage as the shield can take; returns what is left. */
    public float absorb(float damage) {
        float current = shield();
        if (current <= 0.0f) {
            return damage;
        }
        float taken = Math.min(current, damage);
        setShield(current - taken);
        return damage - taken;
    }

    /** 淘金者 series: the run's coin purse. */
    public int gold() {
        return tag.getInt("gold");
    }

    public void setGold(int value) {
        tag.putInt("gold", Math.max(0, value));
    }

    public void addGold(int amount) {
        setGold(gold() + amount);
    }

    /** 思维锁孔 / 宝物袋: keys held. */
    public int keys() {
        return tag.getInt("keys");
    }

    public void setKeys(int value) {
        tag.putInt("keys", Math.max(0, value));
    }

    /** 魂骨 series: how many kills have accumulated toward the next shield charge. */
    public int killProgress() {
        return tag.getInt("kills");
    }

    public void setKillProgress(int value) {
        tag.putInt("kills", Math.max(0, value));
    }

    /** 贪婪种子: healing absorbed so far. */
    public float absorbedHealing() {
        return tag.getFloat("absorbed");
    }

    public void setAbsorbedHealing(float value) {
        tag.putFloat("absorbed", Math.max(0.0f, value));
    }

    /** 时光沙漏: charges spent, so the relic can be used up without touching the item. */
    public int hourglassCharges() {
        return tag.getInt("hourglass");
    }

    public void setHourglassCharges(int value) {
        tag.putInt("hourglass", Math.max(0, value));
    }

    /** 顺风耳: ticks left on the post-hit speed burst and its invulnerability. */
    public int dashTicks() {
        return tag.getInt("dash");
    }

    public void setDashTicks(int value) {
        tag.putInt("dash", Math.max(0, value));
    }

    /** 潜行者斗篷: ticks since the player last attacked. */
    public int quietTicks() {
        return tag.getInt("quiet");
    }

    public void setQuietTicks(int value) {
        tag.putInt("quiet", Math.max(0, value));
    }

    /** 狴犴: ticks left before the flying swords can be recalled again. */
    public int bianCooldown() {
        return tag.getInt("bian_cd");
    }

    public void setBianCooldown(int value) {
        tag.putInt("bian_cd", Math.max(0, value));
    }

    /** 骑士之靴 / 游侠短靴: whether the boots' immunities are currently active. */
    public boolean flag(String name) {
        return tag.getBoolean(name);
    }

    public void setFlag(String name, boolean value) {
        tag.putBoolean(name, value);
    }
}
