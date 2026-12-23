package com.magicraft.wand;

import com.magicraft.data.WandDef;
import com.magicraft.relic.RelicEffects;
import net.minecraft.world.entity.player.Player;

/**
 * The spell sockets a wand actually has once the player's relics are taken into account.
 *
 * <p>Magicraft sells sockets as relics: 钻孔器 and 魔法枷锁 widen a wand by a slot each. Reading the
 * count here instead of from {@link WandDef#slotCount()} keeps the cast loop, the assembly menu and
 * the item tooltip in agreement about how many spells a wand can hold.</p>
 */
public final class WandSlots {

    /** Hard ceiling: the assembly GUI lays sockets out six per row over three rows. */
    public static final int MAX = 18;

    /** Sockets drawn per row in the assembly view. */
    public static final int PER_ROW = 6;

    private WandSlots() {}

    /** Sockets a wand has when nobody is holding it. */
    public static int baseSlots(WandDef def) {
        return Math.max(1, def.slotCount());
    }

    /** Sockets the wand itself already stores data for, which must never shrink on save. */
    public static int storedSlots(WandData data) {
        return data == null ? 0 : data.slotCount();
    }

    /** Sockets the wand has for this player, clamped to what the GUI can show. */
    public static int slotsFor(Player player, WandDef def) {
        int slots = baseSlots(def);
        if (player != null) {
            slots += RelicEffects.extraSpellSlots(player);
        }
        return Math.min(MAX, slots);
    }

    /** Socket count to draw and edit: relics can add sockets, but stored spells are never lost. */
    public static int visibleSlots(Player player, WandDef def, WandData data) {
        return Math.min(MAX, Math.max(slotsFor(player, def), storedSlots(data)));
    }

    /** How many rows of {@link #PER_ROW} sockets the assembly view needs. */
    public static int rowsFor(int slots) {
        return Math.max(1, (Math.max(0, slots) + PER_ROW - 1) / PER_ROW);
    }
}
