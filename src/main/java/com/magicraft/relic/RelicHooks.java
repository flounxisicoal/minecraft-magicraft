package com.magicraft.relic;

import com.magicraft.MagicraftMod;
import net.minecraft.core.particles.ParticleTypes;
import net.minecraft.server.level.ServerLevel;
import net.minecraft.server.level.ServerPlayer;
import net.minecraft.sounds.SoundEvents;
import net.minecraft.sounds.SoundSource;
import net.minecraft.world.effect.MobEffects;
import net.minecraft.world.entity.LivingEntity;
import net.minecraft.world.entity.item.ItemEntity;
import net.minecraft.world.entity.player.Player;
import net.minecraft.world.item.ItemStack;
import net.minecraft.world.item.Items;
import net.minecraft.world.item.alchemy.PotionContents;
import net.minecraft.world.level.Level;
import net.minecraft.world.phys.Vec3;
import net.neoforged.bus.api.SubscribeEvent;
import net.neoforged.fml.common.EventBusSubscriber;
import net.neoforged.neoforge.event.entity.living.LivingEntityUseItemEvent;
import net.neoforged.neoforge.event.entity.living.LivingFallEvent;
import net.neoforged.neoforge.event.entity.player.PlayerEvent;

/**
 * Relics that react to events outside combat: potions, falling, travelling, dying.
 *
 * <p>Magicraft's "enter a door" maps onto Minecraft's dimension change and respawn, which is the
 * closest thing a sandbox has to a new room; 原样 turns a fall into a slam, 时光沙漏 intercepts a
 * death, and the potion relics ride on the vanilla use-item event.</p>
 */
@EventBusSubscriber(modid = MagicraftMod.MOD_ID)
public final class RelicHooks {

    private RelicHooks() {}

    /** 原样: landing converts the fall into area damage instead of hurting the player. */
    @SubscribeEvent
    public static void onFall(LivingFallEvent event) {
        if (!(event.getEntity() instanceof ServerPlayer player)) {
            return;
        }
        if (count2(player, RelicEffects.ORIGINAL_FORM) <= 0 || event.getDistance() < 3.0f) {
            return;
        }
        if (player.getPersistentData().getInt("MagicraftSlamCooldown") > 0) {
            return;
        }
        if (!(player.level() instanceof ServerLevel level)) {
            return;
        }
        com.magicraft.data.RelicDef def = com.magicraft.data.RelicDefs.get(RelicEffects.ORIGINAL_FORM);
        if (def == null) {
            return;
        }
        float radius = def.float1();
        float bossShare = def.int2() / 100.0f;
        float share = def.int1() / 100.0f;
        boolean killed = false;
        for (LivingEntity target : level.getEntitiesOfClass(LivingEntity.class,
                player.getBoundingBox().inflate(radius), e -> e != player && e.isAlive())) {
            boolean boss = target.getMaxHealth() >= 40.0f;
            float damage = target.getMaxHealth() * (boss ? bossShare : share);
            target.hurtServer(level, level.damageSources().indirectMagic(player, player), damage);
            if (!target.isAlive()) {
                killed = true;
            }
        }
        level.sendParticles(ParticleTypes.EXPLOSION_EMITTER, player.getX(), player.getY(), player.getZ(),
                1, 0.0, 0.0, 0.0, 0.0);
        level.playSound(null, player.getX(), player.getY(), player.getZ(),
                SoundEvents.GENERIC_EXPLODE, SoundSource.PLAYERS, 0.7f, 1.1f);
        // The slam replaces the fall damage entirely; a kill removes the relic's cooldown.
        event.setDamageMultiplier(0.0f);
        player.getPersistentData().putInt("MagicraftSlamCooldown",
                killed ? 0 : Math.round(def.float2() * 20.0f));
    }

    /** 骑士之靴 / 游侠短靴: fall damage is shrugged off by the boots. */
    @SubscribeEvent
    public static void onBootsFall(LivingFallEvent event) {
        if (event.getEntity() instanceof Player player && RelicEffects.ignoresGroundHazards(player)) {
            event.setDamageMultiplier(0.0f);
        }
    }

    /** Potion relics: 疗愈腰带 raises the caps, 无尽药瓶 may return the bottle, 鸟嘴面具 heals. */
    @SubscribeEvent
    public static void onPotionFinished(LivingEntityUseItemEvent.Finish event) {
        if (!(event.getEntity() instanceof ServerPlayer player)) {
            return;
        }
        ItemStack used = event.getItem();
        if (!used.has(net.minecraft.core.component.DataComponents.POTION_CONTENTS)) {
            return;
        }
        PotionContents contents = used.get(net.minecraft.core.component.DataComponents.POTION_CONTENTS);
        if (contents == null || contents == PotionContents.EMPTY) {
            return;
        }
        RelicState state = RelicState.of(player);

        // 疗愈腰带: each potion permanently raises both caps.
        float perPotion = RelicEffects.capPerPotion(player);
        if (perPotion > 0.0f) {
            player.getPersistentData().putFloat("MagicraftPotionBonus",
                    player.getPersistentData().getFloat("MagicraftPotionBonus") + perPotion);
        }

        // 无尽药瓶: a chance to keep the bottle.
        com.magicraft.data.RelicDef elixir = com.magicraft.data.RelicDefs.get(RelicEffects.ENDLESS_ELIXIR);
        if (elixir != null && count2(player, RelicEffects.ENDLESS_ELIXIR) > 0
                && player.getRandom().nextFloat() < elixir.int1() / 100.0f) {
            ItemStack copy = used.copy();
            copy.setCount(1);
            if (!player.getInventory().add(copy)) {
                player.drop(copy, false);
            }
            player.level().playSound(null, player.getX(), player.getY(), player.getZ(),
                    SoundEvents.BREWING_STAND_BREW, SoundSource.PLAYERS, 0.5f, 1.4f);
        }

        // 鸟嘴面具: drinking heals for the relic's flat amount.
        com.magicraft.data.RelicDef mask = com.magicraft.data.RelicDefs.get(RelicEffects.BEAKED_MASK);
        if (mask != null && count2(player, RelicEffects.BEAKED_MASK) > 0) {
            RelicCombat.gainHealth(player, mask.int3());
        }

        // 贪婪种子: healing swallowed by the potion still counts toward the seed.
        if (RelicEffects.seedThreshold(player) > 0.0f) {
            state.setAbsorbedHealing(state.absorbedHealing() + 4.0f);
        }
    }

    /** 树精花环 / 树精长袍: a new dimension counts as a new room. */
    @SubscribeEvent
    public static void onChangedDimension(PlayerEvent.PlayerChangedDimensionEvent event) {
        if (event.getEntity() instanceof ServerPlayer player) {
            travelBenefits(player);
        }
    }

    @SubscribeEvent
    public static void onRespawn(PlayerEvent.PlayerRespawnEvent event) {
        if (event.getEntity() instanceof ServerPlayer player) {
            travelBenefits(player);
        }
    }

    /** Shield and healing handed out when the player arrives somewhere new. */
    private static void travelBenefits(ServerPlayer player) {
        RelicState state = RelicState.of(player);
        // 尘封宝藏: arriving somewhere new is the port's "finishing a room", so the dusty treasure
        // pays out its relic upgrade here.
        if (RelicEffects.hasDustyTreasure(player)) {
            String upgraded = RelicChests.upgradeRandomRelic(player);
            if (upgraded != null) {
                player.displayClientMessage(net.minecraft.network.chat.Component
                        .translatable("message.magicraft.dusty_treasure", upgraded)
                        .withStyle(net.minecraft.ChatFormatting.GOLD), false);
            }
        }
        // 辟邪护符: a chance per arrival to lift one curse outright.
        float ward = RelicEffects.wardCharmChance(player);
        if (ward > 0.0f && player.getRandom().nextFloat() < ward) {
            RelicTicker.liftOneCurse(player);
        }
        // 潘多拉的宝盒: "every time you step through a door" is arrival here, and what it reforges is
        // the pack — so the first few spell rows are redrawn on every arrival.
        RelicRewards.reforgeSpells(player);
        // 重启之钥: one full rebuild, paid for by the key itself.
        RelicRewards.useRebootKey(player, player.serverLevel());
        // 财物袋: its keys and coins, paid once when it is first carried.
        RelicRewards.payOutPouch(player);
        // 药水带 / 备用杖套 / 巨无霸背包: the carrying rows buy bundles of space.
        RelicRewards.payOutCapacity(player);
        float shield = RelicEffects.shieldOnTravel(player);
        if (shield > 0.0f) {
            state.addShield(shield);
        }
        float heal = RelicEffects.healOnTravel(player);
        if (heal > 0.0f && player.getHealth() < player.getMaxHealth()) {
            RelicCombat.gainHealth(player, heal);
        }
        // 淘金者金杯: arriving somewhere new pays a cut of the purse.
        int stipend = RelicEffects.gobletPayout(player);
        if (stipend > 0) {
            state.addGold(stipend);
        }
        if (player.level() instanceof ServerLevel level) {
            level.sendParticles(ParticleTypes.HAPPY_VILLAGER, player.getX(), player.getY() + 1.0, player.getZ(),
                    12, 0.4, 0.5, 0.4, 0.05);
        }
    }

    /**
     * Intercepts lethal damage for 黄金甲 and 时光沙漏.
     *
     * <p>Both relics act after the damage has been computed but before death, which on Forge is the
     * incoming-damage event: the amount is final there and can still be reduced to zero.</p>
     */
    @SubscribeEvent(priority = net.neoforged.bus.api.EventPriority.LOWEST)
    public static void onLethalHit(net.neoforged.neoforge.event.entity.living.LivingIncomingDamageEvent event) {
        if (!(event.getEntity() instanceof ServerPlayer player) || !(player.level() instanceof ServerLevel level)) {
            return;
        }
        float amount = event.getAmount();
        if (amount <= 0.0f || amount < player.getHealth()) {
            return;
        }
        RelicState state = RelicState.of(player);

        // 黄金甲: coins pay for the damage, one coin per point, before death is considered.
        if (RelicEffects.hasGoldenArmor(player) && state.gold() > 0) {
            int coins = Math.min(state.gold(), (int) Math.ceil(amount));
            state.addGold(-coins);
            float remaining = amount - coins;
            if (remaining <= 0.0f) {
                event.setAmount(0.0f);
                level.sendParticles(ParticleTypes.HAPPY_VILLAGER, player.getX(), player.getY() + 1.0, player.getZ(),
                        20, 0.5, 0.6, 0.5, 0.1);
                return;
            }
            event.setAmount(remaining);
            amount = remaining;
            if (amount < player.getHealth()) {
                return;
            }
        }

        // 欠条: with an empty purse the debt is paid in one random curse instead of coins.
        if (RelicEffects.hasIou(player)) {
            event.setAmount(0.0f);
            RelicTicker.applyRandomCurse(player);
            level.sendParticles(ParticleTypes.SOUL, player.getX(), player.getY() + 1.0, player.getZ(),
                    18, 0.5, 0.6, 0.5, 0.05);
            level.playSound(null, player.getX(), player.getY(), player.getZ(),
                    SoundEvents.SOUL_ESCAPE.value(), SoundSource.PLAYERS, 0.8f, 0.7f);
            return;
        }

        // 时光沙漏: consume a revive instead of dying, restoring a share of maximum health.
        int revives = RelicEffects.revives(player);
        if (revives > 0) {
            state.setHourglassCharges(state.hourglassCharges() + 1);
            event.setAmount(0.0f);
            player.setHealth(Math.max(1.0f, player.getMaxHealth() * RelicEffects.reviveHealthShare(player)));
            player.addEffect(new net.minecraft.world.effect.MobEffectInstance(MobEffects.ABSORPTION, 200, 2));
            player.addEffect(new net.minecraft.world.effect.MobEffectInstance(MobEffects.DAMAGE_RESISTANCE, 100, 3));
            level.sendParticles(ParticleTypes.TOTEM_OF_UNDYING, player.getX(), player.getY() + 1.0, player.getZ(),
                    60, 0.5, 0.8, 0.5, 0.3);
            level.playSound(null, player.getX(), player.getY(), player.getZ(),
                    SoundEvents.TOTEM_USE, SoundSource.PLAYERS, 1.0f, 1.0f);
        }
    }

    /** 隐形的翅膀: being hurt opens a flight window until the next room. */
    @SubscribeEvent
    public static void onHurtFlight(net.neoforged.neoforge.event.entity.living.LivingIncomingDamageEvent event) {
        if (!(event.getEntity() instanceof ServerPlayer player) || event.getAmount() <= 0.0f) {
            return;
        }
        if (count2(player, RelicEffects.INVISIBLE_WINGS) <= 0) {
            return;
        }
        player.getPersistentData().putBoolean("MagicraftFlight", true);
        player.getPersistentData().putInt("MagicraftFlightTicks", 20 * 60);
    }

    /** 猎金者: gold is drawn to the player from a distance while 淘金者 gear is carried. */
    @SubscribeEvent
    public static void onPlayerTick(net.neoforged.neoforge.event.tick.PlayerTickEvent.Post event) {
        if (!(event.getEntity() instanceof ServerPlayer player)) {
            return;
        }
        // 原样: the slam's cooldown runs down every tick.
        int slamCooldown = player.getPersistentData().getInt("MagicraftSlamCooldown");
        if (slamCooldown > 0) {
            player.getPersistentData().putInt("MagicraftSlamCooldown", slamCooldown - 1);
        }
        if (player.tickCount % 5 != 0) {
            return;
        }
        boolean magnet = count2(player, RelicEffects.PROSPECTOR_GLOVES) > 0
                || count2(player, RelicEffects.PROSPECTOR_PICKAXE) > 0;
        if (!magnet) {
            return;
        }
        for (ItemEntity item : player.level().getEntitiesOfClass(ItemEntity.class,
                player.getBoundingBox().inflate(6.0), e -> e.getItem().is(Items.GOLD_NUGGET) || e.getItem().is(Items.GOLD_INGOT))) {
            Vec3 pull = player.position().add(0.0, 0.6, 0.0).subtract(item.position()).normalize().scale(0.12);
            item.push(pull.x, pull.y, pull.z);
            item.hurtMarked = true;
        }
    }

    private static int count2(Player player, int relicId) {
        return RelicEffects.count(player, relicId);
    }
}
