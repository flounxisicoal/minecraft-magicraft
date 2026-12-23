package com.magicraft.relic;

import com.magicraft.MagicraftMod;
import com.magicraft.entity.MagicBolt;
import com.magicraft.spell.SpellCaster;
import com.magicraft.wand.RelicMana;
import net.minecraft.core.particles.ParticleTypes;
import net.minecraft.server.level.ServerLevel;
import net.minecraft.server.level.ServerPlayer;
import net.minecraft.sounds.SoundEvents;
import net.minecraft.sounds.SoundSource;
import net.minecraft.world.damagesource.DamageSource;
import net.minecraft.world.effect.MobEffectInstance;
import net.minecraft.world.effect.MobEffects;
import net.minecraft.world.entity.LivingEntity;
import net.minecraft.world.entity.monster.Monster;
import net.minecraft.world.entity.player.Player;
import net.neoforged.bus.api.EventPriority;
import net.neoforged.bus.api.SubscribeEvent;
import net.neoforged.fml.common.EventBusSubscriber;
import net.neoforged.neoforge.event.entity.living.LivingDeathEvent;
import net.neoforged.neoforge.event.entity.living.LivingIncomingDamageEvent;

/**
 * The combat half of the relic table: damage taken, damage dealt, and whatever happens on a kill.
 *
 * <p>Incoming damage is rewritten in one place so the defensive relics compose predictably: dodge
 * first, then the shield, then the flat cap, then the multiplier. Everything that reads the dead
 * enemy's health hooks {@link LivingDeathEvent}, which is the only point where the victim's stats
 * are still readable.</p>
 */
@EventBusSubscriber(modid = MagicraftMod.MOD_ID)
public final class RelicCombat {

    private RelicCombat() {}

    // ------------------------------------------------------------ damage taken

    @SubscribeEvent(priority = EventPriority.HIGH)
    public static void onIncomingDamage(LivingIncomingDamageEvent event) {
        if (!(event.getEntity() instanceof ServerPlayer player) || !(player.level() instanceof ServerLevel level)) {
            return;
        }
        RelicState state = RelicState.of(player);

        // 四叶草: the hit never lands.
        float dodge = RelicEffects.dodgeChance(player);
        if (dodge > 0.0f && player.getRandom().nextFloat() < dodge) {
            event.setAmount(0.0f);
            level.sendParticles(ParticleTypes.CLOUD, player.getX(), player.getY() + 1.0, player.getZ(),
                    10, 0.35, 0.45, 0.35, 0.02);
            return;
        }

        // 魂骨/树精 shields soak damage before health: absorb() spends the shield and returns the
        // part that still has to reach the player.
        float amount = state.absorb(event.getAmount());
        if (amount < event.getAmount()) {
            level.sendParticles(ParticleTypes.SOUL_FIRE_FLAME, player.getX(), player.getY() + 1.0, player.getZ(),
                    8, 0.3, 0.5, 0.3, 0.01);
        }

        amount *= RelicEffects.damageTakenMultiplier(player);
        amount = Math.min(amount, RelicEffects.damageCap(player));
        // 守护精灵: sprites eat part of the hit before it reaches the player.
        int sprites = RelicEffects.spriteCharges(player);
        if (sprites > 0 && amount > 0.0f) {
            amount *= Math.max(0.0f, 1.0f - 0.3f * sprites);
        }
        event.setAmount(amount);

        // 感电王冠: getting hit discharges into everything nearby.
        float share = RelicEffects.crownDamage(player);
        if (share > 0.0f) {
            DamageSource source = event.getSource();
            if (source.getEntity() instanceof LivingEntity attacker && attacker != player) {
                float damage = attacker.getMaxHealth() * share + RelicEffects.crownFlat(player);
                for (LivingEntity around : level.getEntitiesOfClass(LivingEntity.class,
                        player.getBoundingBox().inflate(6.0), e -> e != player && e.isAlive() && !(e instanceof Player))) {
                    around.hurtServer(level, level.damageSources().indirectMagic(player, player), damage);
                }
                level.sendParticles(ParticleTypes.ELECTRIC_SPARK, player.getX(), player.getY() + 1.0,
                        player.getZ(), 24, 1.2, 1.0, 1.2, 0.15);
            }
        }

        // 顺风耳: a hit grants a short burst of speed and invulnerability.
        int dash = RelicEffects.dashTicks(player);
        if (dash > 0) {
            state.setDashTicks(dash);
            player.addEffect(new MobEffectInstance(MobEffects.MOVEMENT_SPEED, dash, 2, false, false));
            player.invulnerableTime = Math.max(player.invulnerableTime, dash);
        }
    }

    // ------------------------------------------------------------ damage dealt

    /** 死神面具 executes ordinary monsters outright; nothing else in the mod kills this early. */
    @SubscribeEvent
    public static void onDamageDealt(net.neoforged.neoforge.event.entity.living.LivingDamageEvent.Post event) {
        if (!(event.getSource().getEntity() instanceof ServerPlayer player)) {
            return;
        }
        if (!(event.getEntity() instanceof Monster monster) || event.getNewDamage() <= 0.0f) {
            return;
        }
        float chance = RelicEffects.executeChance(player);
        if (chance <= 0.0f || monster.getHealth() > monster.getMaxHealth() * 0.35f
                || player.getRandom().nextFloat() >= chance) {
            return;
        }
        if (monster.level() instanceof ServerLevel level) {
            monster.hurtServer(level, level.damageSources().indirectMagic(player, player), monster.getHealth());
            level.sendParticles(ParticleTypes.SOUL, monster.getX(), monster.getY() + 1.0, monster.getZ(),
                    16, 0.4, 0.6, 0.4, 0.03);
            level.playSound(null, monster.getX(), monster.getY(), monster.getZ(),
                    SoundEvents.SOUL_ESCAPE.value(), SoundSource.PLAYERS, 0.8f, 0.7f);
        }
    }

    // --------------------------------------------------------------- kill side

    @SubscribeEvent
    public static void onDeath(LivingDeathEvent event) {
        if (!(event.getEntity() instanceof LivingEntity victim) || victim instanceof Player) {
            return;
        }
        if (!(victim.level() instanceof ServerLevel level)) {
            return;
        }
        Player killer = killerOf(victim, event.getSource());
        if (killer == null) {
            return;
        }
        RelicState state = RelicState.of(killer);

        float heal = RelicEffects.lifestealOnKill(killer);
        if (heal > 0.0f) {
            gainHealth(killer, heal);
            level.sendParticles(ParticleTypes.HEART, killer.getX(), killer.getY() + 1.6, killer.getZ(),
                    3, 0.3, 0.2, 0.3, 0.0);
        }

        float mana = RelicEffects.manaOnKill(killer);
        if (mana > 0.0f) {
            RelicMana.grant(killer, mana);
        }

        float tail = RelicEffects.tailDamageShare(killer);
        if (tail > 0.0f) {
            MagicBolt bolt = new MagicBolt(level, killer, 10011,
                    Math.max(1.0f, victim.getMaxHealth() * tail), killer.getLookAngle(), 0.45);
            bolt.setLifetime(60);
            level.addFreshEntity(bolt);
            level.sendParticles(ParticleTypes.SOUL, victim.getX(), victim.getY() + 0.5, victim.getZ(),
                    8, 0.3, 0.4, 0.3, 0.02);
        }

        // 魂骨之匣: a hunting soul drifts out of the corpse.
        if (killer.getRandom().nextFloat() < RelicEffects.casketChance(killer)) {
            MagicBolt soul = new MagicBolt(level, killer, 10013, RelicEffects.casketDamage(killer),
                    killer.getLookAngle(), 0.3);
            soul.setHomingTurn(12.0f);
            soul.setLifetime(120);
            soul.setPos(victim.getX(), victim.getY() + 0.8, victim.getZ());
            level.addFreshEntity(soul);
        }

        // 魂骨铠甲 / 魂骨王冠 / 魂骨护肩: kills build the shield.
        float perKill = RelicEffects.shieldPerKill(killer);
        if (perKill > 0.0f) {
            state.addShield(perKill);
        }
        if (RelicEffects.armorShieldChance(killer) > 0
                && killer.getRandom().nextFloat() < RelicEffects.armorShieldChance(killer)) {
            state.addShield(4.0f);
            level.sendParticles(ParticleTypes.ENCHANT, killer.getX(), killer.getY() + 1.0, killer.getZ(),
                    18, 0.5, 0.6, 0.5, 0.1);
        }

        // 淘金者手套: coins spill out of the corpse.
        float goldChance = RelicEffects.goldDropChance(killer);
        if (goldChance > 0.0f && killer.getRandom().nextFloat() < goldChance) {
            int coins = 1 + killer.getRandom().nextInt(2);
            // 存钱罐 / 矿机 / 招财铃铛 / 财富铃铛 / 捷径奖章: every payout is inflated.
            coins = Math.round(coins * (1.0f + RelicEffects.goldBonusPercent(killer) / 100.0f));
            if (RelicEffects.vestHealsOnGold(killer) && killer.getHealth() < killer.getMaxHealth()) {
                gainHealth(killer, coins);
            } else {
                state.addGold(coins);
            }
            level.sendParticles(ParticleTypes.HAPPY_VILLAGER, victim.getX(), victim.getY() + 0.6, victim.getZ(),
                    6, 0.3, 0.3, 0.3, 0.05);
        }
    }

    /** The player credited with a kill, whether the spell or the wand owner carries the credit. */
    public static Player killerOf(LivingEntity victim, DamageSource source) {
        if (source.getEntity() instanceof Player direct) {
            return direct;
        }
        if (victim.getLastHurtByMob() instanceof Player last) {
            return last;
        }
        return null;
    }

    /** Healing that respects 贪婪种子 and 护心镜 instead of being thrown away at full health. */
    public static void gainHealth(Player player, float amount) {
        if (amount <= 0.0f) {
            return;
        }
        if (player.getHealth() >= player.getMaxHealth()) {
            if (RelicEffects.convertsOverheal(player)) {
                RelicState.of(player).addShield(amount);
            }
            return;
        }
        player.heal(amount);
    }

    /** A monster's spell projectiles can be slowed by 凝滞水滴; called by the bolt tick. */
    public static boolean nearDroplet(LivingEntity projectile, Player owner) {
        float radius = RelicEffects.dropletRadius(owner);
        return radius > 0.0f && projectile.distanceToSqr(owner) < radius * radius;
    }
}
