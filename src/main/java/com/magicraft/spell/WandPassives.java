package com.magicraft.spell;

import com.magicraft.wand.WandData;
import com.magicraft.item.WandItem;
import com.magicraft.registry.MagComponents;
import net.minecraft.world.entity.player.Player;
import net.minecraft.world.item.ItemStack;

/**
 * Passive spells read straight off the wands a player is carrying.
 *
 * <p>Most passives retune the wand they sit in, which the wand's own tick can do on its own. A few
 * of them reach out to the holder instead (符文战锤 moves faster), and those need a pass over the
 * inventory rather than over a single stack.</p>
 */
public final class WandPassives {

    /** 符文战锤 + similar: keeping one wand's worth of movement bonuses from stacking forever. */
    private static final float MAX_MOVE_SPEED_BONUS = 1.0f;

    private WandPassives() {}

    /**
     * Movement speed multiplier from every wand in the player's inventory.
     *
     * <p>Only the best wand counts: the source game merges the modifiers of the wand being held, and
     * letting three wands in a bag each add 60% would turn a mild passive into free flight speed.</p>
     */
    public static float moveSpeedBonus(Player player) {
        float best = 0.0f;
        for (int i = 0; i < player.getInventory().getContainerSize(); i++) {
            ItemStack stack = player.getInventory().getItem(i);
            if (!(stack.getItem() instanceof WandItem)) {
                continue;
            }
            WandData data = stack.get(MagComponents.WAND_DATA.get());
            if (data == null) {
                continue;
            }
            best = Math.max(best, PassiveSet.of(data.spells()).moveSpeedBonus());
        }
        return Math.min(MAX_MOVE_SPEED_BONUS, best);
    }
}
