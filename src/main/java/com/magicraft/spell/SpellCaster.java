package com.magicraft.spell;

import com.magicraft.data.SpellDef;
import com.magicraft.data.SpellDefs;
import com.magicraft.data.WandDef;
import com.magicraft.entity.MagicBolt;
import com.magicraft.entity.MagicSummon;
import com.magicraft.wand.WandData;
import net.minecraft.core.particles.ParticleTypes;
import net.minecraft.server.level.ServerLevel;
import net.minecraft.sounds.SoundEvents;
import net.minecraft.sounds.SoundSource;
import net.minecraft.world.effect.MobEffectInstance;
import net.minecraft.world.effect.MobEffects;
import net.minecraft.world.entity.LivingEntity;
import net.minecraft.world.entity.EntitySpawnReason;
import net.minecraft.world.entity.player.Player;
import net.minecraft.world.phys.Vec3;

import javax.annotation.Nullable;
import java.util.ArrayList;
import java.util.List;

/**
 * Turns a wand's slot list into actual casts.
 *
 * <p>The ordering mirrors the source game: slots are read left to right, enhancers modify the
 * next castable spell, and every castable spell in the wand fires together with its own mana cost
 * scaled by {@link WandDef#costCorrection()}.</p>
 */
public final class SpellCaster {

    private SpellCaster() {}

    /** Result of a cast attempt: the new wand data plus whether anything actually happened. */
    public record CastResult(WandData data, boolean cast) {}

    /**
     * Casts every castable spell in the wand, spending mana and applying the wand cooldown.
     *
     * @return the updated wand data, or the original data if the wand could not fire
     */
    public static CastResult castWand(ServerLevel level, LivingEntity caster, WandDef def, WandData data,
                                      Vec3 aim, boolean creative) {
        return castWand(level, caster, def, data, aim, creative, 1.0f);
    }

    /**
     * Casts with an extra cooldown multiplier, which is how 专注护符 and similar relics shorten the
     * interval without touching the spell itself.
     */
    public static CastResult castWand(ServerLevel level, LivingEntity caster, WandDef def, WandData data,
                                      Vec3 aim, boolean creative, float cooldownMult) {
        return castWand(level, caster, def, data, aim, creative, cooldownMult, false);
    }

    /**
     * Casts even while the wand is still cooling down.
     *
     * <p>Only the 蓄力模式 burst uses this: its charges were banked over several seconds and are
     * meant to land in one tick, so the cooldown left over by the first charge must not swallow the
     * rest of the volley.</p>
     */
    public static CastResult castWand(ServerLevel level, LivingEntity caster, WandDef def, WandData data,
                                      Vec3 aim, boolean creative, float cooldownMult, boolean ignoreCooldown) {
        if (data.cooldown() > 0 && !ignoreCooldown) {
            return new CastResult(data, false);
        }
        List<Integer> slots = data.spells();
        List<SlotCast> castable = walk(def, slots);
        if (castable.isEmpty()) {
            return new CastResult(data, false);
        }

        // Mana is charged for the whole volley up front, exactly like the source game: if every
        // spell together does not fit, nothing fires.
        float totalCost = 0;
        for (SlotCast cast : castable) {
            SpellDef spell = upgraded(SpellDefs.get(cast.spellId()), cast.mods().levelBonus);
            float perSpell = spell.manaCost() * (def.costCorrection() / 100.0f);
            totalCost += perSpell * cast.mods().manaMult;
        }
        if (!creative && data.mana() < totalCost) {
            return new CastResult(data, false);
        }
        float manaLeft = creative ? data.mana() : data.mana() - totalCost;
        // 纳依鲁符文石 pays the wand's mana bill back as rune missiles.
        if (!creative && caster instanceof Player manaPayer && totalCost > 0.0f) {
            RuneWards.onManaSpent(manaPayer, totalCost);
        }

        // 扩容石 multiplies the final damage of the whole wand, so it scales the same factor every
        // projectile already goes through instead of being folded into each spell row.
        PassiveSet passives = PassiveSet.of(slots);
        float damageScale = def.damageCorrection() / 100.0f * passives.finalDamageMultiplier();
        int fires = Math.max(1, def.shootCount());
        if (passives.evenSpread()) {
            fires = Math.max(fires, castable.size() * fires);
        }

        for (SlotCast cast : castable) {
            SpellModifiers mods = cast.mods();
            SpellDef spell = upgraded(SpellDefs.get(cast.spellId()), mods.levelBonus);
            for (int shot = 0; shot < fires; shot++) {
                // 均匀散射: spread the volley evenly across the wand's cone instead of leaving every
                // shot on the aim line.
                float spread = passives.evenSpread() && fires > 1
                        ? def.angle() * (shot - (fires - 1) / 2.0f) / Math.max(1, fires / 2.0f)
                        : def.angle();
                fireOne(level, caster, spell, mods, aim, damageScale, spread, cast.slot());
            }
            // 多重施法: repeat the whole spell as separate full casts.
            for (int extra = 0; extra < mods.extraCast; extra++) {
                fireOne(level, caster, spell, mods, aim, damageScale, def.angle(), cast.slot());
            }
        }
        // 强制冷却 makes the wand wait longer in exchange for a stronger cast.
        float cooldownFactor = cooldownMult * (1.0f + passives.cooldownPenaltyPercent() / 100.0f);
        finishCast(level, caster, def, data, manaLeft, cooldownFactor);
        return new CastResult(data.withMana(manaLeft)
                .withCooldown(Math.max(1, Math.round(def.fireDelayTicks() * Math.max(0.1f, cooldownFactor)))), true);
    }

    /** 魔能升阶: a spell next to the upgrader casts as its own next-level row, when one exists. */
    public static SpellDef upgraded(SpellDef base, int levelBonus) {
        if (base == null || levelBonus <= 0) {
            return base;
        }
        SpellDef current = base;
        for (int step = 1; step <= levelBonus; step++) {
            SpellDef next = SpellDefs.get(base.id() + step);
            // The tables store each level as its own row with a consecutive id, so a row only
            // counts as an upgrade when it is the same spell one level higher.
            if (next == null || next.behavior() != base.behavior()
                    || next.level() != base.level() + step || !next.nameZh().equals(base.nameZh())) {
                break;
            }
            current = next;
        }
        return current;
    }

    /** The shared tail of a successful cast: the wand sound, which every cast plays once. */
    private static void finishCast(ServerLevel level, LivingEntity caster, WandDef def, WandData data,
                                   float manaLeft, float cooldownMult) {
        level.playSound(null, caster.getX(), caster.getY(), caster.getZ(),
                SoundEvents.ENCHANTMENT_TABLE_USE, SoundSource.PLAYERS,
                0.45f, 1.6f + level.random.nextFloat() * 0.2f);
    }

    /**
     * Fires the same volley again at a random angle without charging mana: 复制手套's duplicate.
     */
    public static void replicaCast(ServerLevel level, LivingEntity caster, WandDef def, WandData data, Vec3 aim) {
        double yaw = (level.random.nextDouble() - 0.5) * Math.PI;
        Vec3 dir = rotate(aim, yaw, 0.0);
        // The duplicate walks the same sockets as a real cast, so a replica of a wand that leaves a
        // locked or multi-socket gap keeps the same shape as the original volley.
        for (SlotCast cast : walk(def, data.spells())) {
            SpellDef spell = upgraded(SpellDefs.get(cast.spellId()), cast.mods().levelBonus);
            fireOne(level, caster, spell, cast.mods(), dir,
                    def.damageCorrection() / 100.0f, def.angle(), cast.slot());
        }
    }

    /** One castable spell together with the socket it sits in and its accumulated enhancers. */
    public record SlotCast(int slot, int spellId, SpellModifiers mods) {}

    /**
     * Walks a wand's sockets in cast order.
     *
     * <p>Magicraft's 占格 rule: whatever occupies N sockets pushes everything after it N-1 sockets to
     * the right, so the walk skips those sockets instead of reading them as separate entries. Locked
     * sockets are sealed and take no part in a cast.</p>
     */
    private static List<SlotCast> walk(WandDef def, List<Integer> slots) {
        List<SlotCast> castable = new ArrayList<>();
        int cursor = 0;
        while (cursor < slots.size()) {
            if (def.isSlotLocked(cursor)) {
                cursor++;
                continue;
            }
            int id = slots.get(cursor);
            if (id == 0) {
                cursor++;
                continue;
            }
            SpellDef spell = SpellDefs.get(id);
            if (spell == null) {
                cursor++;
                continue;
            }
            int width = Math.max(1, spell.slotCost());
            if (spell.isProjectile()) {
                // A spell whose left neighbour is a 拟态魔方 chain still casts normally here; the
                // mimic relation only matters when the wand is inspected in the GUI.
                castable.add(new SlotCast(cursor, id, SpellModifiers.forSlot(slots, cursor)));
            }
            cursor += width;
        }
        return castable;
    }

    /** Fires one projectile (or a small volley) of a single spell. */
    public static void fireOne(ServerLevel level, LivingEntity caster, SpellDef spell, SpellModifiers mods,
                               Vec3 aim, float damageScale, float spreadAngle, int slot) {
        int count = 1 + Math.max(0, mods.countAdd) + Math.max(0, spell.shootCount() - 1);
        int scatter = Math.max(mods.scatterDeg, (int) spreadAngle);
        float damage = spell.mcDamage() * damageScale * mods.damageMult;
        double speed = Math.max(0.25, spell.mcSpeed() * mods.speedMult + mods.speedAdd * 0.05);
        int life = Math.max(10, Math.round((spell.duration() * mods.durationMult + mods.durationAdd) * 20.0f));

        // 召唤 spells place a lasting minion instead of a projectile; the wand still pays mana for it.
        if (spell.type() == SpellType.SUMMON) {
            for (int i = 0; i < count; i++) {
                Vec3 at = caster.position().add(aim.normalize().scale(1.6))
                        .add((level.random.nextDouble() - 0.5) * 1.2, 0.6,
                                (level.random.nextDouble() - 0.5) * 1.2);
                MagicSummon minion = com.magicraft.registry.MagEntities.MAGIC_SUMMON.get()
                        .create(level, EntitySpawnReason.MOB_SUMMONED);
                if (minion == null) {
                    continue;
                }
                minion.moveTo(at.x, at.y, at.z, level.random.nextFloat() * 360.0f, 0.0f);
                minion.configure(spell, damageScale * mods.damageMult, caster);
                level.addFreshEntity(minion);
                level.sendParticles(ParticleTypes.ENCHANT,
                        at.x, at.y + 0.4, at.z, 10, 0.4, 0.4, 0.4, 0.05);
                level.playSound(null, at.x, at.y, at.z,
                        SoundEvents.ILLUSIONER_PREPARE_MIRROR, SoundSource.PLAYERS, 0.6f, 1.4f);
            }
            return;
        }

        for (int i = 0; i < count; i++) {
            Vec3 dir = aim;
            if (count > 1) {
                double totalSpread = Math.toRadians(scatter);
                double t = count == 1 ? 0.0 : (double) i / (count - 1) - 0.5;
                double yaw = level.random.nextGaussian() * totalSpread * 0.35 + t * totalSpread;
                double pitch = level.random.nextGaussian() * totalSpread * 0.25;
                dir = rotate(aim, yaw, pitch);
            }
            MagicBolt bolt = new MagicBolt(level, caster, spell.id(), damage, dir, speed);
            Vec3 muzzle = muzzle(level, caster);
            bolt.setPos(muzzle.x, muzzle.y, muzzle.z);
            if (mods.reverse) {
                bolt.setDeltaMovement(dir.normalize().scale(-speed));
            }
            bolt.setPierce(mods.pierce);
            bolt.setBounces(mods.bounce);
            bolt.setSplits(mods.split);
            bolt.setChains(mods.chain);
            bolt.setRefracts(mods.refract);
            bolt.setHomingTurn(mods.homing ? mods.homingTurn : 0.0f);
            bolt.setFreezeSeconds(mods.freezeSeconds);
            // 收割者: a poisonous spell stacks deeper.
            float venomMult = caster instanceof Player venomOwner
                    ? com.magicraft.relic.RelicEffects.venomMultiplier(venomOwner) : 1.0f;
            bolt.setVenom(Math.round(mods.venomStacks * venomMult), mods.venomSeconds);
            bolt.setBurn(mods.burnSeconds);
            bolt.setThunder(mods.thunderChance, mods.thunderRadius, mods.thunderPercent);
            bolt.setEndTeleport(mods.endTeleport);
            bolt.setHovering(mods.hover);
            bolt.setOrbit(mods.orbit);
            bolt.setLifetime(life);
            if (caster instanceof Player lensOwner) {
                bolt.setKnockbackBonus(com.magicraft.relic.RelicEffects.knockbackBonus(lensOwner));
                // 七彩披风: every cast picks up one random elemental rider.
                if (com.magicraft.relic.RelicEffects.randomElementSpells(lensOwner)) {
                    applyRandomElement(level, bolt);
                }
            }
            applyBehavior(level, caster, bolt, spell, mods, aim, speed);
            level.addFreshEntity(bolt);
        }
    }

    /**
     * Where a wand's spells leave the caster.
     *
     * <p>Bolts used to start at the eye, which with a rendered wand means they appear out of the
     * player's chest and then fly past the staff that is supposedly firing them. They now start at the
     * staff's head: one reach forward, one hand's width outboard, a little below the eye. The offsets
     * come from the held-model grip in {@code WandModels}, which puts the pommel in the fist and the
     * head about two thirds of a block further along the same line.</p>
     *
     * <p>The muzzle is clamped to air. A wand raised against a wall would otherwise spawn a bolt inside
     * the wall, where it hits the block it is already inside and dies on the first tick.</p>
     */
    public static Vec3 muzzle(ServerLevel level, LivingEntity caster) {
        Vec3 look = caster.getLookAngle().normalize();
        Vec3 flat = new Vec3(look.x, 0.0, look.z);
        Vec3 side = flat.lengthSqr() < 1.0E-6 ? Vec3.ZERO : flat.normalize().cross(new Vec3(0.0, 1.0, 0.0));
        Vec3 at = caster.getEyePosition()
                .add(look.scale(0.65))
                .add(side.scale(-0.22))
                .subtract(0.0, 0.20, 0.0);
        return level.isEmptyBlock(net.minecraft.core.BlockPos.containing(at))
                ? at
                : caster.getEyePosition().subtract(0.0, 0.15, 0.0);
    }

    /**
     * 七彩披风: rolls one elemental rider onto a bolt that has none.
     *
     * <p>The four riders mirror the elemental enhancers: fire burns, frost freezes, thunder arcs and
     * venom stacks. Only a bolt without any rider rolls, so the cloak adds variety instead of
     * overwriting a deliberate element build.</p>
     */
    private static void applyRandomElement(ServerLevel level, MagicBolt bolt) {
        if (bolt.elemental()) {
            return;
        }
        switch (level.random.nextInt(4)) {
            case 0 -> bolt.setBurn(3.0f);
            case 1 -> bolt.setFreezeSeconds(1.5f);
            case 2 -> bolt.setThunder(0.35f, 3.0f, 0.4f);
            default -> bolt.setVenom(1, 3.0f);
        }
    }

    /** Behaviour-specific presentation and side effects applied as the bolt spawns. */
    private static void applyBehavior(ServerLevel level, LivingEntity caster, MagicBolt bolt, SpellDef spell,
                                      SpellModifiers mods, Vec3 aim, double speed) {
        switch (spell.behavior()) {
            case LASER, DISINTEGRATE -> {
                // Straight, fast and long lived: hitscan feel without skipping the collision test.
                bolt.setDeltaMovement(aim.normalize().scale(speed * 2.5));
                bolt.setPierce(Math.max(bolt.spellId() == 0 ? 1 : 1, 3));
            }
            case NOVA, AURA -> {
                // Bursts expand from the caster rather than travelling away.
                // 放大镜 / 魔术长袍 widen every effect radius.
                float radiusMult = caster instanceof Player owner
                        ? com.magicraft.relic.RelicEffects.radiusMultiplier(owner) : 1.0f;
                double radius = Math.max(1.5, spell.radius() * 0.1 * radiusMult);
                burst(level, caster, spell, mods, radius);
                bolt.discard();
            }
            case BLACK_HOLE -> {
                bolt.setHovering(true);
                bolt.setLifetime(40);
                pullNearby(level, caster, bolt.position(), 3.0);
            }
            case TELEPORT -> {
                Vec3 dest = caster.position().add(aim.normalize().scale(6.0));
                caster.teleportTo(dest.x, dest.y, dest.z);
                bolt.discard();
            }
            case ROLLBALL, METEOR -> bolt.setBounces(Math.max(2, mods.bounce + 2));
            case MANA_ABSORB -> bolt.setPierce(1);
            default -> {
            }
        }
    }

    /** Immediate area damage used by burst-style spells. */
    private static void burst(ServerLevel level, LivingEntity caster, SpellDef spell, SpellModifiers mods,
                              double radius) {
        float damage = spell.mcDamage() * mods.damageMult;
        for (LivingEntity target : level.getEntitiesOfClass(LivingEntity.class,
                caster.getBoundingBox().inflate(radius), e -> e != caster && e.isAlive())) {
            target.hurtServer(level, level.damageSources().indirectMagic(caster, caster), damage);
            if (mods.freezeSeconds > 0) {
                target.addEffect(new MobEffectInstance(MobEffects.MOVEMENT_SLOWDOWN,
                        (int) (mods.freezeSeconds * 20), 4));
            }
        }
        level.sendParticles(ParticleTypes.EXPLOSION,
                caster.getX(), caster.getY() + 1, caster.getZ(), 4, radius * 0.4, 0.4, radius * 0.4, 0.02);
        level.playSound(null, caster.getX(), caster.getY(), caster.getZ(),
                SoundEvents.GENERIC_EXPLODE, SoundSource.PLAYERS, 0.6f, 1.4f);
    }

    private static void pullNearby(ServerLevel level, LivingEntity caster, Vec3 center, double radius) {
        for (LivingEntity target : level.getEntitiesOfClass(LivingEntity.class,
                caster.getBoundingBox().inflate(radius), e -> e != caster && e.isAlive())) {
            Vec3 pull = center.subtract(target.position()).normalize().scale(0.28);
            target.setDeltaMovement(target.getDeltaMovement().add(pull.x, pull.y * 0.3, pull.z));
            target.hurtMarked = true;
        }
    }

    /** Rotates a direction by small yaw/pitch offsets, used for spread and scatter. */
    public static Vec3 rotate(Vec3 dir, double yaw, double pitch) {
        Vec3 norm = dir.normalize();
        double cosY = Math.cos(yaw);
        double sinY = Math.sin(yaw);
        double x = norm.x * cosY - norm.z * sinY;
        double z = norm.x * sinY + norm.z * cosY;
        double cosP = Math.cos(pitch);
        double sinP = Math.sin(pitch);
        double y = norm.y * cosP - Math.sqrt(x * x + z * z) * sinP;
        return new Vec3(x, y, z).normalize();
    }

    /**
     * Casts a single spell by id without a wand, used by on-end chained spells.
     */
    public static void castAt(ServerLevel level, @Nullable LivingEntity caster, Vec3 position, int spellId,
                              int repeat, float damagePercent, Vec3 direction) {
        SpellDef spell = SpellDefs.get(spellId);
        if (spell == null || caster == null) {
            return;
        }
        SpellModifiers mods = new SpellModifiers();
        mods.damageMult = damagePercent / 100.0f;
        for (int i = 0; i < Math.max(1, repeat); i++) {
            MagicBolt bolt = new MagicBolt(level, caster, spellId,
                    spell.mcDamage() * mods.damageMult, direction,
                    Math.max(0.25, spell.mcSpeed()));
            // A caller-supplied position is honoured, but a caster-driven call with no position of its
            // own uses the muzzle so rune wards and cross-wand casts start where a cast should.
            Vec3 at = position != null ? position : muzzle(level, caster);
            bolt.setPos(at.x, at.y, at.z);
            bolt.setLifetime(Math.max(10, spell.mcDurationTicks()));
            level.addFreshEntity(bolt);
        }
    }

    /** True when the player is in creative and should not be charged mana. */
    public static boolean isCreative(Player player) {
        return player.isCreative() || player.isSpectator();
    }
}
