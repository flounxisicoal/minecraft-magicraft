package com.magicraft.wand;

import com.magicraft.data.WandDef;
import com.magicraft.item.WandItem;
import com.magicraft.registry.MagComponents;
import com.magicraft.relic.RelicEffects;
import com.magicraft.spell.PassiveSet;
import net.minecraft.world.entity.player.Player;
import net.minecraft.world.item.ItemStack;

/**
 * Mana bookkeeping shared by the wand item and the relic pass.
 *
 * <p>The wand's tank is the definition's size plus whatever the carried relics grant, so every
 * read of the cap goes through {@link #maxMana(Player, WandDef)}; relics that refund mana on a kill
 * push it back in through {@link #grant(Player, float)}.</p>
 */
public final class RelicMana {

    private RelicMana() {}

    /** Effective tank size for this player's relics. */
    public static float maxMana(Player player, WandDef def) {
        return maxMana(player, def, PassiveSet.EMPTY);
    }

    /**
     * Effective tank size, including the passive spells seated in this particular wand.
     *
     * <p>储魔之匣 raises the tank by a percentage of the whole pool and 奥术屏障 adds a flat
     * amount, so both are applied after the relic bonus rather than replacing it.</p>
     */
    public static float maxMana(Player player, WandDef def, PassiveSet passives) {
        float base = def.maxMana() + RelicEffects.manaBonus(player);
        base *= 1.0f + passives.maxManaBonusPercent() / 100.0f;
        float[] tendril = passives.tendrilPerSlot();
        if (tendril[1] > 0.0f) {
            base *= 1.0f + tendril[1] / 100.0f;
        }
        return base + passives.maxManaFlat();
    }

    /** Reads the passives out of a wand stack's slot list. */
    public static PassiveSet passives(ItemStack stack) {
        WandData data = stack.get(MagComponents.WAND_DATA.get());
        return data == null ? PassiveSet.EMPTY : PassiveSet.of(data.spells());
    }

    /** Adds mana to every wand the player carries, clamped to each wand's own cap. */
    public static void grant(Player player, float amount) {
        if (amount <= 0.0f) {
            return;
        }
        for (int i = 0; i < player.getInventory().getContainerSize(); i++) {
            ItemStack stack = player.getInventory().getItem(i);
            if (!(stack.getItem() instanceof WandItem)) {
                continue;
            }
            WandDef def = WandItem.wandDef(stack);
            WandData data = stack.get(MagComponents.WAND_DATA.get());
            if (data == null) {
                continue;
            }
            float cap = maxMana(player, def, passives(stack));
            if (data.mana() >= cap) {
                continue;
            }
            stack.set(MagComponents.WAND_DATA.get(), data.withMana(Math.min(cap, data.mana() + amount)));
        }
    }

    /** Keeps stored mana inside the cap after relics are added or lost. */
    public static void sync(Player player) {
        for (int i = 0; i < player.getInventory().getContainerSize(); i++) {
            ItemStack stack = player.getInventory().getItem(i);
            if (!(stack.getItem() instanceof WandItem)) {
                continue;
            }
            WandDef def = WandItem.wandDef(stack);
            WandData data = stack.get(MagComponents.WAND_DATA.get());
            if (data == null) {
                continue;
            }
            float cap = maxMana(player, def, PassiveSet.of(data.spells()));
            if (data.mana() > cap) {
                stack.set(MagComponents.WAND_DATA.get(), data.withMana(cap));
            }
        }
    }
}
