package com.magicraft.relic;

import com.magicraft.MagicraftMod;
import com.magicraft.item.RelicItem;
import com.magicraft.registry.MagItems;
import net.minecraft.core.particles.ParticleTypes;
import net.minecraft.server.level.ServerLevel;
import net.minecraft.server.level.ServerPlayer;
import net.minecraft.sounds.SoundEvents;
import net.minecraft.sounds.SoundSource;
import net.minecraft.world.entity.item.ItemEntity;
import net.minecraft.world.entity.projectile.FishingHook;
import net.minecraft.world.item.ItemStack;
import net.minecraft.world.phys.Vec3;
import net.neoforged.bus.api.SubscribeEvent;
import net.neoforged.fml.common.EventBusSubscriber;
import net.neoforged.neoforge.event.entity.player.PlayerContainerEvent;
import net.neoforged.neoforge.event.tick.PlayerTickEvent;

import java.util.List;
import java.util.UUID;

/**
 * The two harpoon rows that live outside the moment of a cast: 潜水服 and 自动鱼叉.
 *
 * <p>Everything else in the tip set changes the harpoon 捕鱼叉 fires and is read at cast time by
 * {@link RelicEffects}. These two instead hang off a container being opened and off a tick, which is
 * why they need their own subscriber rather than another accessor.</p>
 */
@EventBusSubscriber(modid = MagicraftMod.MOD_ID)
public final class HarpoonRelics {

    /** Cooldown of the automatic reel, keyed by player; a free action per tick would be absurd. */
    private static final java.util.Map<UUID, Long> LAST_REEL = new java.util.HashMap<>();

    private static final int REEL_INTERVAL_TICKS = 20;
    private static final float REEL_SPEED = 1.6f;

    private HarpoonRelics() {}

    /**
     * 潜水服: a container holding a loot table may yield one random harpoon tip.
     *
     * <p>The source promises "opening a chest drops one random enhanced harpoon tip". Reading the
     * block entity's loot table is the closest Minecraft equivalent of "this was a chest", and it
     * keeps ordinary storage (a crafted chest, a barrel full of dirt) from showering the player in
     * tips.</p>
     */
    @SubscribeEvent
    public static void onContainerOpened(PlayerContainerEvent.Open event) {
        if (!(event.getEntity() instanceof ServerPlayer player)
                || !(player.level() instanceof ServerLevel level)) {
            return;
        }
        if (RelicEffects.harpoonTipDropChance(player) <= 0) {
            return;
        }
        if (!(event.getContainer() instanceof net.minecraft.world.inventory.ChestMenu chestMenu)) {
            return;
        }
        // Only a chest that was generated with a loot table counts; a crafted chest does not.
        if (!hasLootTable(chestMenu.getContainer())) {
            return;
        }
        int tip = TIPS.get(player.getRandom().nextInt(TIPS.size()));
        ItemStack drop = RelicItem.of(MagItems.RELIC.get(), tip);
        ItemEntity item = new ItemEntity(level, player.getX(), player.getY() + 0.5, player.getZ(), drop);
        item.setPickUpDelay(10);
        level.addFreshEntity(item);
        level.sendParticles(ParticleTypes.BUBBLE,
                player.getX(), player.getY() + 1.0, player.getZ(), 10, 0.3, 0.4, 0.3, 0.02);
    }

    private static boolean hasLootTable(net.minecraft.world.Container container) {
        return container instanceof net.minecraft.world.level.block.entity.RandomizableContainerBlockEntity lootable
                && lootable.getLootTable() != null;
    }

    /** The harness tips the diving suit can hand out; 潜水服 and 自动鱼叉 are not among them. */
    private static final List<Integer> TIPS = List.of(
            RelicEffects.STRONG_HARPOON,
            RelicEffects.POISON_HARPOON,
            RelicEffects.LIGHTNING_HARPOON,
            RelicEffects.ICE_HARPOON,
            RelicEffects.FLAME_HARPOON,
            RelicEffects.EXPANDED_HARPOON);

    /**
     * 自动鱼叉: with a hook in the water, the harpoon reels it in without being pressed.
     *
     * <p>Magicraft's row automates a harpoon gun's trigger. The port has no gun, so the automatic
     * action is given to the thing that already flies out and pulls: a sent harpoon that yanks the
     * caster's own fishing line home, which is what the weapon does to whatever it catches.</p>
     */
    @SubscribeEvent
    public static void onPlayerTick(PlayerTickEvent.Post event) {
        if (!(event.getEntity() instanceof ServerPlayer player)
                || !(player.level() instanceof ServerLevel level)) {
            return;
        }
        if (!RelicEffects.autoHarpoon(player)) {
            return;
        }
        long now = level.getGameTime();
        Long last = LAST_REEL.get(player.getUUID());
        if (last != null && now - last < REEL_INTERVAL_TICKS) {
            return;
        }
        FishingHook hook = findHook(level, player);
        if (hook == null) {
            return;
        }
        LAST_REEL.put(player.getUUID(), now);
        Vec3 towards = player.position().subtract(hook.position()).normalize().scale(REEL_SPEED);
        hook.setDeltaMovement(towards);
        hook.hurtMarked = true;
        level.playSound(null, hook.getX(), hook.getY(), hook.getZ(),
                SoundEvents.FISHING_BOBBER_RETRIEVE, SoundSource.PLAYERS, 0.4f, 1.4f);
        level.sendParticles(ParticleTypes.SPLASH,
                hook.getX(), hook.getY(), hook.getZ(), 6, 0.2, 0.1, 0.2, 0.05);
    }

    /** The player's own hook, if it is still out. */
    private static FishingHook findHook(ServerLevel level, ServerPlayer player) {
        for (FishingHook hook : level.getEntitiesOfClass(FishingHook.class,
                player.getBoundingBox().inflate(48.0), h -> h.getOwner() == player && h.isAlive())) {
            return hook;
        }
        return null;
    }
}
