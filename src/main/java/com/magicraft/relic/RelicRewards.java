package com.magicraft.relic;

import com.magicraft.MagicraftMod;
import com.magicraft.data.SpellDef;
import com.magicraft.item.RelicItem;
import com.magicraft.item.SpellItem;
import com.magicraft.recipe.SpellCraftRecipe;
import com.magicraft.registry.MagItems;
import java.util.ArrayList;
import java.util.List;
import net.minecraft.core.particles.ParticleTypes;
import net.minecraft.server.level.ServerLevel;
import net.minecraft.server.level.ServerPlayer;
import net.minecraft.sounds.SoundEvents;
import net.minecraft.sounds.SoundSource;
import net.minecraft.world.item.ItemStack;
import net.neoforged.bus.api.SubscribeEvent;
import net.neoforged.fml.common.EventBusSubscriber;
import net.neoforged.neoforge.event.entity.living.LivingDeathEvent;

/**
 * The reward rows: relics that only worked because the source game offered loot as a room full of
 * cards. Minecraft has no such room, so the offer is read against the two moments loot actually
 * arrives — a kill and a forged spell — and the rows widen those.
 *
 * <p>Two of the rows cannot be read that way at all. 重启之钥 rebuilds the run and deletes itself, and
 * 潘多拉的宝盒 reforges the first few spells of the pack on every arrival. Both are "rebuild what you
 * carry", so both are charged where the pack can be read: the key once, when it is carried into a new
 * dimension, and the box every time the same thing happens.</p>
 */
@EventBusSubscriber(modid = MagicraftMod.MOD_ID)
public final class RelicRewards {

    /** Hard ceiling on rows handed out at once, so a stacked set cannot flood the inventory. */
    private static final int MAX_PAYOUT = 4;

    private RelicRewards() {}

    /**
     * 幸运耳坠 / 第二大脑: a killed monster may hand over more than the one relic that was rolled.
     *
     * <p>The base drop is a loot modifier, which cannot see the killer's relics; this runs on the
     * death event instead so the rows that widen the offer can see who did the killing.</p>
     */
    @SubscribeEvent
    public static void onDeath(LivingDeathEvent event) {
        if (!(event.getEntity() instanceof net.minecraft.world.entity.LivingEntity victim)
                || victim instanceof ServerPlayer) {
            return;
        }
        if (!(victim.level() instanceof ServerLevel level)) {
            return;
        }
        if (!(RelicCombat.killerOf(victim, event.getSource()) instanceof ServerPlayer killer)) {
            return;
        }
        int extra = RelicEffects.extraRelicPicks(killer);
        if (extra <= 0) {
            return;
        }
        // The extra picks are the widened offer, so they arrive at the base drop's rarity rather than
        // at certainty: one carried pair is a fatter roll, not a guaranteed relic.
        int rolls = Math.min(MAX_PAYOUT, extra);
        List<ItemStack> drops = new ArrayList<>();
        for (int roll = 0; roll < rolls; roll++) {
            if (killer.getRandom().nextFloat() >= 0.5f) {
                continue;
            }
            int id = com.magicraft.loot.RelicLootModifier.rollRelic(killer.getRandom());
            if (id == 0) {
                continue;
            }
            drops.add(RelicItem.of(MagItems.RELIC.get(), id));
        }
        if (drops.isEmpty()) {
            return;
        }
        for (ItemStack drop : drops) {
            if (!killer.getInventory().add(drop)) {
                killer.drop(drop, false);
            }
        }
        level.sendParticles(ParticleTypes.WITCH, victim.getX(), victim.getY() + 0.8, victim.getZ(),
                12, 0.4, 0.4, 0.4, 0.02);
        level.playSound(null, victim.getX(), victim.getY(), victim.getZ(),
                SoundEvents.ENCHANTMENT_TABLE_USE, SoundSource.PLAYERS, 0.5f, 1.4f);
    }

    /**
     * 幸运兔耳 / 学者眼镜 / 六面骰子 / 八面骰子: a forged spell pays out more, and may be redrawn.
     *
     * <p>The forge draws one spell from the whole table. These rows turn that single draw into an
     * offer of several, which is what the card room did: the extra draws are handed out with the
     * first, and the dies decide how many additional rows come out of the same ingredients.</p>
     */
    public static int widenForge(ServerPlayer player) {
        int extra = RelicEffects.extraSpellPicks(player);
        int rerolls = RelicEffects.rerollCharges(player);
        int draws = Math.min(MAX_PAYOUT + 2, extra + rerolls);
        int handed = 0;
        for (int draw = 0; draw < draws; draw++) {
            SpellDef pick = SpellCraftRecipe.randomSpell(1, player.getRandom());
            if (pick == null) {
                break;
            }
            ItemStack stack = SpellItem.of(MagItems.SPELL.get(), pick.id());
            if (!player.getInventory().add(stack)) {
                player.drop(stack, false);
            }
            handed++;
        }
        return handed;
    }

    /**
     * The forge only pays out wider when the crafter is known, which the crafted event supplies.
     *
     * <p>Assembling a recipe cannot see the player, so the widening runs here instead: the output
     * slot already holds the first spell, and the extra rows are dropped straight into the pack.</p>
     */
    @SubscribeEvent
    public static void onCrafted(net.neoforged.neoforge.event.entity.player.PlayerEvent.ItemCraftedEvent event) {
        if (!(event.getEntity() instanceof ServerPlayer player)) {
            return;
        }
        ItemStack crafted = event.getCrafting();
        if (crafted.isEmpty() || !(crafted.getItem() instanceof SpellItem)) {
            return;
        }
        widenForge(player);
    }

    /**
     * 重启之钥: one rebuild that costs the key.
     *
     * <p>The source row rerolls every wand, spell, relic and potion, then the run restarts at the
     * top of its chapter and the key is gone. There is no chapter to restart, so the rebuild is
     * pointed at what the run's floor actually was — the player's health, hunger and effects — and
     * the key turns into a single full restore plus a fresh spell and relic, consumed on use.</p>
     */
    public static boolean useRebootKey(ServerPlayer player, ServerLevel level) {
        if (!RelicEffects.hasRebootKey(player)) {
            return false;
        }
        int slot = findRelicSlot(player, RelicEffects.REBOOT_KEY);
        if (slot < 0) {
            return false;
        }
        player.getInventory().removeItem(slot, 1);
        player.setHealth(player.getMaxHealth());
        player.getFoodData().setFoodLevel(20);
        player.getFoodData().setSaturation(5.0f);
        for (var effect : List.copyOf(player.getActiveEffects())) {
            player.removeEffect(effect.getEffect());
        }
        SpellDef def = SpellCraftRecipe.randomSpell(1, player.getRandom());
        if (def != null) {
            ItemStack stack = SpellItem.of(MagItems.SPELL.get(), def.id());
            if (!player.getInventory().add(stack)) {
                player.drop(stack, false);
            }
        }
        int relicId = com.magicraft.loot.RelicLootModifier.rollRelic(player.getRandom());
        if (relicId != 0) {
            ItemStack relic = RelicItem.of(MagItems.RELIC.get(), relicId);
            if (!player.getInventory().add(relic)) {
                player.drop(relic, false);
            }
        }
        level.sendParticles(ParticleTypes.TOTEM_OF_UNDYING, player.getX(), player.getY() + 1.0, player.getZ(),
                50, 0.5, 0.8, 0.5, 0.25);
        level.playSound(null, player.getX(), player.getY(), player.getZ(),
                SoundEvents.BEACON_ACTIVATE, SoundSource.PLAYERS, 1.0f, 1.0f);
        player.displayClientMessage(net.minecraft.network.chat.Component
                .translatable("message.magicraft.reboot_key")
                .withStyle(net.minecraft.ChatFormatting.LIGHT_PURPLE), false);
        return true;
    }

    /**
     * 潘多拉的宝盒: the first few spells in the pack are reforged on arrival.
     *
     * <p>"Reforged" is taken literally: each of the first N spell items the player carries is
     * replaced by a fresh draw of the same tier, so a box in the pack keeps the slot count but
     * changes what the wand can do.</p>
     */
    public static void reforgeSpells(ServerPlayer player) {
        int count = RelicEffects.pandoraReforge(player);
        if (count <= 0) {
            return;
        }
        int reforged = 0;
        for (int slot = 0; slot < player.getInventory().getContainerSize() && reforged < count; slot++) {
            ItemStack stack = player.getInventory().getItem(slot);
            if (stack.isEmpty() || !(stack.getItem() instanceof SpellItem)) {
                continue;
            }
            SpellDef old = com.magicraft.data.SpellDefs.get(SpellItem.spellId(stack));
            int tier = old == null ? 1 : Math.max(1, old.level());
            SpellDef fresh = SpellCraftRecipe.randomSpell(tier, player.getRandom());
            if (fresh == null) {
                continue;
            }
            player.getInventory().setItem(slot, SpellItem.of(MagItems.SPELL.get(), fresh.id()));
            reforged++;
        }
        if (reforged > 0 && player.level() instanceof ServerLevel level) {
            level.sendParticles(ParticleTypes.WITCH, player.getX(), player.getY() + 1.0, player.getZ(),
                    24, 0.5, 0.6, 0.5, 0.03);
            level.playSound(null, player.getX(), player.getY(), player.getZ(),
                    SoundEvents.ENCHANTMENT_TABLE_USE, SoundSource.PLAYERS, 0.7f, 0.8f);
        }
    }

    /**
     * 财物袋: the pouch's own payout — keys and coins, handed over once.
     *
     * <p>The row lists three fixed carrying slots plus keys and gold. Slots have no analogue in a
     * fixed inventory, so the fixed part is paid out as the keys and coins it names, once per copy.</p>
     */
    public static void payOutPouch(ServerPlayer player) {
        RelicState state = RelicState.of(player);
        int keys = RelicEffects.pouchKeys(player);
        int gold = RelicEffects.pouchGold(player);
        if (keys <= 0 && gold <= 0) {
            return;
        }
        // Paid per pouch picked up: the flag records the count already paid for, so carrying the
        // pouch around cannot be harvested on every arrival, while a second copy pays again.
        int copies = RelicEffects.pouchCopies(player);
        String flag = "pouch_paid_" + copies;
        if (state.flag(flag)) {
            return;
        }
        state.setFlag(flag, true);
        state.setKeys(state.keys() + keys);
        state.setGold(state.gold() + gold);
        player.displayClientMessage(net.minecraft.network.chat.Component
                .translatable("message.magicraft.pouch", keys, gold)
                .withStyle(net.minecraft.ChatFormatting.GOLD), false);
    }

    /**
     * 药水带 / 备用杖套 / 巨无霸背包: the carrying rows, paid out as bundles.
     *
     * <p>Those rows widen the pack; the closest thing Minecraft has to a wider pack is a bundle, so
     * each row hands over as many bundles as the slots it names, once, when it is first carried.</p>
     */
    public static void payOutCapacity(ServerPlayer player) {
        int bundles = RelicEffects.carryBundles(player);
        if (bundles <= 0) {
            return;
        }
        RelicState state = RelicState.of(player);
        String flag = "capacity_paid_" + bundles;
        if (state.flag(flag)) {
            return;
        }
        state.setFlag(flag, true);
        ItemStack bundle = new ItemStack(net.minecraft.world.item.Items.BUNDLE, bundles);
        if (!player.getInventory().add(bundle)) {
            player.drop(bundle, false);
        }
        player.displayClientMessage(net.minecraft.network.chat.Component
                .translatable("message.magicraft.capacity", bundles)
                .withStyle(net.minecraft.ChatFormatting.AQUA), false);
    }

    /** Inventory slot of the first copy of a relic, or -1. */
    private static int findRelicSlot(ServerPlayer player, int relicId) {
        for (int slot = 0; slot < player.getInventory().getContainerSize(); slot++) {
            ItemStack stack = player.getInventory().getItem(slot);
            if (!stack.isEmpty() && stack.getItem() instanceof RelicItem
                    && RelicItem.relicId(stack) == relicId) {
                return slot;
            }
        }
        return -1;
    }

    /**
     * One supplied crate: a rolled wand, and the goods a stocked shop would have shelved.
     *
     * <p>Wands are the one thing the table has that nothing in survival hands out, so the supply
     * crate is where the 150 wand rows stay reachable: every crate that pays out goods rolls a wand
     * from {@link com.magicraft.data.WandDefs}, preferring the ones the player does not already own
     * so a repeat crate is not just a spare copy.</p>
     */
    static ItemStack rollWand(ServerPlayer player) {
        java.util.List<com.magicraft.data.WandDef> pool = new java.util.ArrayList<>();
        for (com.magicraft.data.WandDef def : com.magicraft.data.WandDefs.all().values()) {
            // Damaged rows are the same wand with fewer sockets; they are not a separate reward.
            if (def.id() % 10 >= 1 && def.id() % 10 <= 3 && def.id() > 10 && def.id() < 20) {
                continue;
            }
            if (!ownsWand(player, def.id())) {
                pool.add(def);
            }
        }
        if (pool.isEmpty()) {
            return ItemStack.EMPTY;
        }
        com.magicraft.data.WandDef pick = pool.get(player.getRandom().nextInt(pool.size()));
        return com.magicraft.item.WandItem.create(MagItems.WAND.get(), pick.id());
    }

    private static boolean ownsWand(ServerPlayer player, int wandId) {
        for (int slot = 0; slot < player.getInventory().getContainerSize(); slot++) {
            ItemStack stack = player.getInventory().getItem(slot);
            if (stack.isEmpty() || !(stack.getItem() instanceof com.magicraft.item.WandItem)) {
                continue;
            }
            if (com.magicraft.item.WandItem.wandDef(stack).id() == wandId) {
                return true;
            }
        }
        return false;
    }

    /**
     * 补给信号枪 / 商人宝珠 / 黑色印记 and the shop rows.
     *
     * <p>There is no shop to stock, so the rows are answered with a crate: every crate the player
     * opens while these are carried hands over what a shop would have given — a relic, a spell and
     * the free goods the row names.</p>
     */
    public static void stockShop(ServerPlayer player, ServerLevel level, double x, double y, double z) {
        int goods = RelicEffects.freeShopItems(player) + RelicEffects.extraSupplyCrates(player);
        if (goods <= 0 && !RelicEffects.guaranteesMerchant(player)) {
            return;
        }
        goods = Math.max(goods, 1);
        for (int index = 0; index < Math.min(MAX_PAYOUT, goods); index++) {
            ItemStack stack;
            if (index == 0) {
                // The shelf always leads with a wand: it is the one row the loot tables cannot reach.
                stack = rollWand(player);
            } else if (index % 2 == 1) {
                int id = com.magicraft.loot.RelicLootModifier.rollRelic(player.getRandom());
                stack = id == 0 ? ItemStack.EMPTY : RelicItem.of(MagItems.RELIC.get(), id);
            } else {
                SpellDef def = SpellCraftRecipe.randomSpell(1, player.getRandom());
                stack = def == null ? ItemStack.EMPTY : SpellItem.of(MagItems.SPELL.get(), def.id());
            }
            if (!stack.isEmpty() && !player.getInventory().add(stack)) {
                player.drop(stack, false);
            }
        }
        level.sendParticles(ParticleTypes.HAPPY_VILLAGER, x, y + 1.0, z, 18, 0.5, 0.5, 0.5, 0.05);
        level.playSound(null, x, y, z, SoundEvents.VILLAGER_YES, SoundSource.PLAYERS, 0.6f, 1.2f);
    }

}
