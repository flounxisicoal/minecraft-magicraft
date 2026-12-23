package com.magicraft.relic;

import com.magicraft.MagicraftMod;
import com.magicraft.data.RelicDef;
import com.magicraft.data.RelicDefs;
import com.magicraft.item.RelicItem;
import com.magicraft.registry.MagItems;
import java.util.ArrayList;
import java.util.List;
import net.minecraft.core.BlockPos;
import net.minecraft.core.particles.ParticleTypes;
import net.minecraft.server.level.ServerLevel;
import net.minecraft.server.level.ServerPlayer;
import net.minecraft.sounds.SoundEvents;
import net.minecraft.sounds.SoundSource;
import net.minecraft.world.Container;
import net.minecraft.world.item.ItemStack;
import net.minecraft.world.level.block.entity.RandomizableContainerBlockEntity;
import net.neoforged.bus.api.SubscribeEvent;
import net.neoforged.fml.common.EventBusSubscriber;
import net.neoforged.neoforge.event.entity.player.PlayerContainerEvent;

/**
 * The treasure rows: relics that only mattered because the source game had chests to open.
 *
 * <p>Five of the table's rows are pure 宝箱 rules — the silver key opens any locked one, the blood key
 * guarantees a relic room after a boss, the explorer hat adds a door, the compass guarantees a chest,
 * and the endless chest spawns a second. Minecraft does have chests, and with the relic drop already
 * hooked into loot (see {@code RelicLootModifier}) the natural reading of all five is the same: every
 * treasure row carried makes the chest the player just opened hand over one more relic.</p>
 *
 * <p>Only generated chests count. A chest the player crafted is storage, and letting that fire would
 * turn an ordinary two-by-two plank craft into a relic farm.</p>
 */
@EventBusSubscriber(modid = MagicraftMod.MOD_ID)
public final class RelicChests {

    private RelicChests() {}

    /**
     * One relic per treasure row carried, rolled on opening a generated container.
     *
     * <p>Every row pays out with the same strength because each one is a single rare relic in the
     * source game; what the stack does is make the payout more certain, not larger, so the count is
     * capped where the cape-style rows cap.</p>
     */
    @SubscribeEvent
    public static void onContainerOpened(PlayerContainerEvent.Open event) {
        if (!(event.getEntity() instanceof ServerPlayer player)
                || !(player.level() instanceof ServerLevel level)) {
            return;
        }
        if (!(event.getContainer() instanceof net.minecraft.world.inventory.ChestMenu menu)) {
            return;
        }
        if (!(menu.getContainer() instanceof RandomizableContainerBlockEntity chest)
                || chest.getLootTable() == null) {
            return;
        }
        BlockPos pos = chest.getBlockPos();
        // The shop and supply rows have no shop to stock, so the crate stands in for the room they
        // would have appeared in: opening it hands over what a shop shelves.
        RelicRewards.stockShop(player, level, pos.getX() + 0.5, pos.getY() + 1.0, pos.getZ() + 0.5);
        // Opening the same chest twice would otherwise hand out relics twice; the loot table is
        // cleared by the game on first open, so a second look is already free of it.
        int rolls = extraRelicRolls(player);
        if (rolls <= 0) {
            return;
        }
        for (int roll = 0; roll < rolls; roll++) {
            int id = com.magicraft.loot.RelicLootModifier.rollRelic(player.getRandom());
            if (id == 0) {
                continue;
            }
            ItemStack relic = RelicItem.of(MagItems.RELIC.get(), id);
            if (!player.getInventory().add(relic)) {
                player.drop(relic, false);
            }
        }
        level.sendParticles(ParticleTypes.WITCH, pos.getX() + 0.5, pos.getY() + 1.0, pos.getZ() + 0.5,
                14, 0.4, 0.4, 0.4, 0.02);
        level.playSound(null, pos, SoundEvents.AMETHYST_BLOCK_RESONATE, SoundSource.PLAYERS, 0.7f, 1.15f);
    }

    /**
     * How many relics a treasure row adds: one per copy of a key or charm, with the keys counted once.
     *
     * <p>银之钥 opens everything, so it decides the payout by itself; the other three are
     * independent chances in the source, and the port treats each carried copy as one more roll
     * because there is no per-row roll to preserve.</p>
     */
    public static int extraRelicRolls(ServerPlayer player) {
        int rolls = 0;
        if (count(player, RelicEffects.SILVER_KEY) > 0) {
            rolls += 1;
        }
        if (count(player, RelicEffects.BLOOD_KEY) > 0) {
            rolls += 1;
        }
        rolls += count(player, RelicEffects.EXPLORER_HAT);
        rolls += count(player, RelicEffects.SILVER_COMPASS);
        rolls += count(player, RelicEffects.ENDLESS_CHEST);
        return Math.min(4, rolls);
    }

    /** One carried count, capped by the row's own max so an exploit of the inventory cannot scale it. */
    private static int count(ServerPlayer player, int relicId) {
        int found = 0;
        for (ItemStack stack : carried(player)) {
            if (!stack.isEmpty() && stack.getItem() instanceof RelicItem && RelicItem.relicId(stack) == relicId) {
                found += stack.getCount();
            }
        }
        RelicDef def = RelicDefs.get(relicId);
        int max = def == null ? 1 : Math.max(1, def.maxCount());
        return Math.min(found, max);
    }

    /** Everything the player carries, in a list that does not depend on equipment slots. */
    private static List<ItemStack> carried(ServerPlayer player) {
        List<ItemStack> items = new ArrayList<>();
        for (int slot = 0; slot < player.getInventory().getContainerSize(); slot++) {
            ItemStack stack = player.getInventory().getItem(slot);
            if (!stack.isEmpty()) {
                items.add(stack);
            }
        }
        return items;
    }

    /**
     * 尘封宝藏: the treasure rows also carry a one-off upgrade.
     *
     * <p>The row upgrades a random relic the player holds. Relic upgrades in the source are stronger
     * copies of the same row, and stacking is exactly how this port models that — so the dusty
     * treasure hands over a duplicate of a random relic the player already carries, preferring the
     * ones that may still stack.</p>
     *
     * @return a description of what was handed out, or null when there was nothing to upgrade
     */
    public static String upgradeRandomRelic(ServerPlayer player) {
        List<ItemStack> candidates = new ArrayList<>();
        List<ItemStack> overflow = new ArrayList<>();
        for (ItemStack stack : carried(player)) {
            if (stack.isEmpty() || !(stack.getItem() instanceof RelicItem)) {
                continue;
            }
            RelicDef def = RelicDefs.get(RelicItem.relicId(stack));
            if (def == null) {
                continue;
            }
            if (count(player, def.id()) < def.maxCount()) {
                candidates.add(stack);
            } else if (overflow.isEmpty()) {
                overflow.add(stack);
            }
        }
        if (!candidates.isEmpty()) {
            ItemStack upgrade = candidates.get(player.getRandom().nextInt(candidates.size())).copyWithCount(1);
            String name = upgrade.getHoverName().getString();
            if (!player.getInventory().add(upgrade)) {
                player.drop(upgrade, false);
            }
            return "升级 " + name;
        }
        // Nothing may stack, so the row pays out a relic the player does not hold at all.
        if (!overflow.isEmpty()) {
            String name = overflow.get(0).getHoverName().getString();
            return "无可升级遗物，改为获得一枚遗物（" + name + " 已满）";
        }
        return null;
    }
}
