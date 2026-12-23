package com.magicraft.relic;

import com.magicraft.MagicraftMod;
import com.magicraft.wand.RelicMana;
import net.minecraft.core.particles.ParticleTypes;
import net.minecraft.server.level.ServerLevel;
import net.minecraft.server.level.ServerPlayer;
import net.minecraft.sounds.SoundEvents;
import net.minecraft.sounds.SoundSource;
import net.minecraft.world.effect.MobEffectInstance;
import net.minecraft.world.effect.MobEffects;
import net.minecraft.world.entity.LivingEntity;
import net.minecraft.world.entity.player.Player;
import net.minecraft.world.item.ItemStack;
import net.minecraft.world.phys.AABB;
import net.neoforged.bus.api.SubscribeEvent;
import net.neoforged.fml.common.EventBusSubscriber;
import net.neoforged.neoforge.common.NeoForgeMod;
import net.neoforged.neoforge.event.tick.PlayerTickEvent;
import net.minecraft.world.entity.ai.attributes.AttributeInstance;
import net.minecraft.world.entity.ai.attributes.AttributeModifier;
import net.minecraft.world.entity.ai.attributes.Attributes;
import net.minecraft.resources.ResourceLocation;

/**
 * Applies the always-on half of the relic table once per player tick.
 *
 * <p>Health, speed and flight are attribute or ability modifiers, so they must be re-asserted when
 * a relic enters or leaves the inventory: the pass below adds what is carried now and removes the
 * transient modifiers of relics that were dropped, which keeps the player's stats exactly equal to
 * their bag contents at all times.</p>
 */
@EventBusSubscriber(modid = MagicraftMod.MOD_ID)
public final class RelicTicker {

    private static final ResourceLocation HEALTH_ID = MagicraftMod.id("relic_health");
    private static final ResourceLocation SPEED_ID = MagicraftMod.id("relic_speed");
    private static final ResourceLocation FLIGHT_ID = MagicraftMod.id("relic_flight");

    private RelicTicker() {}

    @SubscribeEvent
    public static void onPlayerTick(PlayerTickEvent.Post event) {
        if (!(event.getEntity() instanceof ServerPlayer player)) {
            return;
        }
        applyHealth(player);
        applySpeed(player);
        applyFlight(player);
        applyPendant(player);
        applyAuras(player);
        tickStateRelics(player);
        tickFiniteGloves(player);
        applyCurses(player);
        com.magicraft.spell.RuneWards.tick(player);
        grantRuneStones(player);
        com.magicraft.relic.BianSwords.tick(player);
        RelicMana.sync(player);
    }

    /**
     * 符文法师: the three rune stones are handed out once, and only while the relic is carried.
     *
     * <p>The source row picks a rune at the start of a run; with no run to start, the relic is what
     * makes the three warding rows reachable at all. The check is a persistent flag rather than an
     * inventory scan so dropping the relic and picking it back up cannot farm stones.</p>
     */
    private static void grantRuneStones(ServerPlayer player) {
        if (!RelicEffects.grantsRuneStones(player)) {
            return;
        }
        RelicState state = RelicState.of(player);
        if (state.flag("rune_stones_granted")) {
            return;
        }
        state.setFlag("rune_stones_granted", true);
        for (int spellId : RUNE_STONES) {
            net.minecraft.world.item.ItemStack stone =
                    com.magicraft.item.SpellItem.of(com.magicraft.registry.MagItems.SPELL.get(), spellId);
            if (!player.getInventory().add(stone)) {
                player.drop(stone, false);
            }
        }
        player.displayClientMessage(net.minecraft.network.chat.Component
                .translatable("message.magicraft.rune_stones")
                .withStyle(net.minecraft.ChatFormatting.LIGHT_PURPLE), false);
    }

    /** 符文法师 hands out one of each stone: 阿希尔, 纳依鲁 and 帕拉提. */
    private static final int[] RUNE_STONES = {40251, 40261, 40271};

    /**
     * 压制符文 / 辟邪护符: curses are the enchantments and debuffs a player cannot shake off.
     *
     * <p>消失诅咒 and 绑定诅咒 on worn gear plus the two long debuffs stand in for the source game's
     * curse counters. The rune suppresses a fixed number of them for good; the charm rolls once per
     * dimension change (see {@link RelicHooks}) to strip one outright.</p>
     */
    private static void applyCurses(ServerPlayer player) {
        int suppress = RelicEffects.suppressedCurses(player);
        if (suppress <= 0) {
            return;
        }
        if (player.level().getGameTime() % 20 != 0) {
            return;
        }
        int budget = suppress;
        for (ItemStack stack : cursedGear(player)) {
            if (budget <= 0) {
                return;
            }
            var enchants = stack.get(net.minecraft.core.component.DataComponents.ENCHANTMENTS);
            if (enchants == null) {
                continue;
            }
            var mutable = new net.minecraft.world.item.enchantment.ItemEnchantments.Mutable(enchants);
            boolean changed = false;
            for (var entry : enchants.entrySet()) {
                if (entry.getKey().is(net.minecraft.world.item.enchantment.Enchantments.VANISHING_CURSE)
                        || entry.getKey().is(net.minecraft.world.item.enchantment.Enchantments.BINDING_CURSE)) {
                    mutable.set(entry.getKey(), 0);
                    changed = true;
                    budget--;
                }
            }
            if (changed) {
                stack.set(net.minecraft.core.component.DataComponents.ENCHANTMENTS, mutable.toImmutable());
            }
        }
        for (var effect : java.util.List.copyOf(player.getActiveEffects())) {
            if (budget <= 0) {
                return;
            }
            if (effect.getEffect().is(MobEffects.BAD_OMEN) || effect.getEffect().is(MobEffects.UNLUCK)) {
                player.removeEffect(effect.getEffect());
                budget--;
            }
        }
    }

    /** The worn or held stacks of a player, in the order the curse harvester should visit them. */
    private static java.util.List<ItemStack> cursedGear(ServerPlayer player) {
        java.util.List<ItemStack> gear = new java.util.ArrayList<>();
        player.getInventory().armor.forEach(gear::add);
        gear.add(player.getMainHandItem());
        gear.add(player.getOffhandItem());
        return gear;
    }

    /** The curses 欠条 can hand out, by registry id, in the order they are more or less painful. */
    private static final net.minecraft.resources.ResourceKey<net.minecraft.world.item.enchantment.Enchantment>[]
            CURSE_POOL = new net.minecraft.resources.ResourceKey[] {
                net.minecraft.world.item.enchantment.Enchantments.VANISHING_CURSE,
                net.minecraft.world.item.enchantment.Enchantments.BINDING_CURSE
            };

    /** Curse-debuff effects that stand in for the source game's curse counters. */
    private static final net.minecraft.core.Holder<net.minecraft.world.effect.MobEffect>[] CURSE_EFFECTS =
            new net.minecraft.core.Holder[] {MobEffects.BAD_OMEN, MobEffects.UNLUCK};

    /**
     * 欠条: charges the debt with one random curse.
     *
     * <p>Half the time it lands on worn gear (the two enchantment curses), half the time on the
     * player (bad omen or unluck). Bounded by the same curse set 辟邪护符 lifts, so the charm stays
     * the answer to this note.</p>
     */
    public static void applyRandomCurse(ServerPlayer player) {
        var random = player.getRandom();
        if (random.nextBoolean()) {
            var enchants = player.getMainHandItem();
            if (!enchants.isEmpty()) {
                var key = CURSE_POOL[random.nextInt(CURSE_POOL.length)];
                var registry = player.registryAccess().lookupOrThrow(net.minecraft.core.registries.Registries.ENCHANTMENT);
                var holder = registry.getOrThrow(key);
                var existing = enchants.get(net.minecraft.core.component.DataComponents.ENCHANTMENTS);
                var mutable = new net.minecraft.world.item.enchantment.ItemEnchantments.Mutable(
                        existing == null
                                ? net.minecraft.world.item.enchantment.ItemEnchantments.EMPTY
                                : existing);
                mutable.set(holder, 1);
                enchants.set(net.minecraft.core.component.DataComponents.ENCHANTMENTS, mutable.toImmutable());
                return;
            }
        }
        var effect = CURSE_EFFECTS[random.nextInt(CURSE_EFFECTS.length)];
        player.addEffect(new MobEffectInstance(effect, 20 * 120, 0, false, true));
    }

    /**
     * 辟邪护符: strip a single curse and report whether one was there.
     *
     * <p>Gear curses go first because a vanishing curse is the one that costs the player an item;
     * a debuff is only removed when no enchantment carried one.</p>
     */
    public static boolean liftOneCurse(ServerPlayer player) {
        for (ItemStack stack : cursedGear(player)) {
            var enchants = stack.get(net.minecraft.core.component.DataComponents.ENCHANTMENTS);
            if (enchants == null) {
                continue;
            }
            var mutable = new net.minecraft.world.item.enchantment.ItemEnchantments.Mutable(enchants);
            for (var entry : enchants.entrySet()) {
                if (entry.getKey().is(net.minecraft.world.item.enchantment.Enchantments.VANISHING_CURSE)
                        || entry.getKey().is(net.minecraft.world.item.enchantment.Enchantments.BINDING_CURSE)) {
                    mutable.set(entry.getKey(), 0);
                    stack.set(net.minecraft.core.component.DataComponents.ENCHANTMENTS, mutable.toImmutable());
                    return true;
                }
            }
        }
        for (var effect : player.getActiveEffects()) {
            if (effect.getEffect().is(MobEffects.BAD_OMEN) || effect.getEffect().is(MobEffects.UNLUCK)) {
                player.removeEffect(effect.getEffect());
                return true;
            }
        }
        return false;
    }

    /**
     * 有限手套: every so often the gloves snap their fingers and half of the ordinary monsters
     * standing nearby drop dead.
     *
     * <p>Bosses are exempt, exactly as in the source game: anything with a large health pool
     * survives, which keeps the relic from ending a fight by itself.</p>
     */
    private static void tickFiniteGloves(ServerPlayer player) {
        int seconds = RelicEffects.finiteGlovesIntervalSeconds(player);
        if (seconds <= 0 || player.tickCount % (seconds * 20) != 0) {
            return;
        }
        float share = RelicEffects.finiteGlovesCullShare(player);
        if (share <= 0.0f || !(player.level() instanceof ServerLevel level)) {
            return;
        }
        java.util.List<net.minecraft.world.entity.Mob> victims = new java.util.ArrayList<>();
        for (net.minecraft.world.entity.Mob mob : level.getEntitiesOfClass(net.minecraft.world.entity.Mob.class,
                player.getBoundingBox().inflate(12.0), e -> e.isAlive() && e.getMaxHealth() < 40.0f)) {
            victims.add(mob);
        }
        if (victims.isEmpty()) {
            return;
        }
        java.util.Collections.shuffle(victims, new java.util.Random(player.getRandom().nextLong()));
        int cull = Math.max(1, Math.round(victims.size() * share));
        for (int i = 0; i < cull && i < victims.size(); i++) {
            net.minecraft.world.entity.Mob mob = victims.get(i);
            level.sendParticles(ParticleTypes.SOUL, mob.getX(), mob.getY() + 0.8, mob.getZ(),
                    8, 0.3, 0.4, 0.3, 0.02);
            mob.hurtServer(level, level.damageSources().indirectMagic(player, player), mob.getHealth());
        }
        level.playSound(null, player.getX(), player.getY(), player.getZ(),
                SoundEvents.ITEM_BREAK, SoundSource.PLAYERS, 0.8f, 0.6f);
    }

    private static void applyHealth(ServerPlayer player) {
        AttributeInstance instance = player.getAttribute(Attributes.MAX_HEALTH);
        if (instance == null) {
            return;
        }
        float bonus = RelicEffects.maxHealthBonus(player);
        if (bonus <= 0.0f) {
            instance.removeModifier(HEALTH_ID);
            return;
        }
        instance.addOrUpdateTransientModifier(
                new AttributeModifier(HEALTH_ID, bonus, AttributeModifier.Operation.ADD_VALUE));
    }

    private static void applySpeed(ServerPlayer player) {
        AttributeInstance instance = player.getAttribute(Attributes.MOVEMENT_SPEED);
        if (instance == null) {
            return;
        }
        // 符文战锤 is a wand passive rather than a relic, but it lands on the same attribute, so it
        // rides along with the relic multiplier instead of fighting it for the modifier slot.
        float mult = RelicEffects.speedMultiplier(player)
                * (1.0f + com.magicraft.spell.WandPassives.moveSpeedBonus(player));
        RelicState state = RelicState.of(player);
        // 顺风耳's burst sits on top of the resting multiplier while it lasts.
        if (state.dashTicks() > 0) {
            mult *= 1.0f + RelicEffects.dashSpeed(player);
            state.setDashTicks(state.dashTicks() - 1);
        }
        if (Math.abs(mult - 1.0f) < 0.001f) {
            instance.removeModifier(SPEED_ID);
            return;
        }
        instance.addOrUpdateTransientModifier(new AttributeModifier(SPEED_ID, mult - 1.0f,
                AttributeModifier.Operation.ADD_MULTIPLIED_BASE));
    }

    /** 精灵羽翼 / 灵之镜 / 隐形的翅膀: real creative-style flight, via the NeoForge attribute. */
    private static void applyFlight(ServerPlayer player) {
        AttributeInstance instance = player.getAttribute(NeoForgeMod.CREATIVE_FLIGHT);
        if (instance == null) {
            return;
        }
        if (RelicEffects.hasFlight(player)) {
            if (instance.getModifier(FLIGHT_ID) == null) {
                instance.addTransientModifier(new AttributeModifier(FLIGHT_ID, 1.0,
                        AttributeModifier.Operation.ADD_VALUE));
                // Flying relic newly equipped: allow the player to leave the ground immediately.
                player.onUpdateAbilities();
            }
        } else {
            instance.removeModifier(FLIGHT_ID);
            // Stop hovering once the wings are gone; the next flight attempt needs them again.
            if (player.getAbilities().flying && !player.isCreative() && !player.isSpectator()) {
                player.getAbilities().flying = false;
                player.onUpdateAbilities();
            }
        }
    }

    /** 树精吊坠: once per second, health creeps back up to the relic's floor. */
    private static void applyPendant(ServerPlayer player) {
        float floor = RelicEffects.pendantFloor(player);
        if (floor <= 0.0f || player.tickCount % 20 != 0) {
            return;
        }
        if (player.getHealth() < floor && player.getHealth() > 0.0f) {
            player.heal(1.0f);
        }
    }

    /** 火绒心 / 德鲁伊之环: standing damage and healing auras, applied once per second. */
    private static void applyAuras(ServerPlayer player) {
        if (player.tickCount % 20 != 0) {
            return;
        }
        float emberRadius = RelicEffects.emberRadius(player);
        float emberDamage = RelicEffects.emberDamage(player);
        float druidRadius = RelicEffects.druidRadius(player);
        if (emberRadius <= 0.0f && druidRadius <= 0.0f) {
            return;
        }
        if (!(player.level() instanceof ServerLevel level)) {
            return;
        }
        double radius = Math.max(emberRadius, druidRadius);
        AABB box = player.getBoundingBox().inflate(radius);
        for (LivingEntity target : level.getEntitiesOfClass(LivingEntity.class, box, e -> e.isAlive())) {
            if (target == player) {
                continue;
            }
            if (emberDamage > 0.0f && emberRadius > 0.0f && target.distanceToSqr(player) <= emberRadius * emberRadius
                    && !(target instanceof Player)) {
                target.hurtServer(level, level.damageSources().indirectMagic(player, player), emberDamage);
                level.sendParticles(ParticleTypes.FLAME, target.getX(), target.getY() + 0.6, target.getZ(),
                        3, 0.25, 0.3, 0.25, 0.01);
            }
            float healShare = RelicEffects.druidHealShare(player);
            boolean sameTeam = target instanceof net.minecraft.world.entity.TamableAnimal pet && pet.isTame()
                    && pet.getOwner() == player;
            if (druidRadius > 0.0f && sameTeam && healShare > 0.0f
                    && target.distanceToSqr(player) <= druidRadius * druidRadius) {
                target.heal(player.getMaxHealth() * healShare);
            }
            float damageShare = RelicEffects.druidDamageShare(player);
            if (druidRadius > 0.0f && damageShare > 0.0f && !(target instanceof Player) && !sameTeam
                    && target.distanceToSqr(player) <= druidRadius * druidRadius) {
                target.hurtServer(level, level.damageSources().indirectMagic(player, player),
                        player.getMaxHealth() * damageShare);
            }
        }
    }

    /** Relics whose state has to advance every tick: cloak, greed seed, shields, sprites. */
    private static void tickStateRelics(ServerPlayer player) {
        RelicState state = RelicState.of(player);

        // 潜行者斗篷: after a while without attacking the player fades out of sight.
        float cloakSeconds = RelicEffects.cloakSeconds(player);
        if (cloakSeconds > 0.0f) {
            int quiet = state.quietTicks() + 1;
            state.setQuietTicks(quiet);
            boolean hidden = quiet >= cloakSeconds * 20.0f;
            player.setInvisible(hidden);
            if (hidden) {
                player.addEffect(new MobEffectInstance(MobEffects.MOVEMENT_SPEED, 40, 1, false, false));
            }
        } else {
            state.setQuietTicks(0);
            if (player.isInvisible() && player.getPersistentData().getBoolean("MagicraftCloaked")) {
                player.setInvisible(false);
            }
        }

        // 贪婪种子: healing is swallowed until it grows, then the cap rises once and for all.
        float threshold = RelicEffects.seedThreshold(player);
        if (threshold > 0.0f && state.absorbedHealing() >= threshold) {
            state.setAbsorbedHealing(0.0f);
            player.getPersistentData().putFloat("MagicraftSeedBonus",
                    player.getPersistentData().getFloat("MagicraftSeedBonus") + RelicEffects.seedBonus(player));
            if (player.level() instanceof ServerLevel level) {
                level.sendParticles(ParticleTypes.HAPPY_VILLAGER, player.getX(), player.getY() + 1.2, player.getZ(),
                        24, 0.5, 0.7, 0.5, 0.08);
            }
        }

        // 隐形的翅膀: the flight window opened by a hit expires after a minute.
        if (player.getPersistentData().getInt("MagicraftFlightTicks") > 0) {
            int left = player.getPersistentData().getInt("MagicraftFlightTicks") - 1;
            player.getPersistentData().putInt("MagicraftFlightTicks", left);
            if (left <= 0) {
                player.getPersistentData().putBoolean("MagicraftFlight", false);
            }
        }
    }

    /** Movement helper shared by the relic tick and the item code that reads gold. */
    public static Player playerOf(LivingEntity entity) {
        return entity instanceof Player player ? player : null;
    }
}
