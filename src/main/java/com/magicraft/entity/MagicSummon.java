package com.magicraft.entity;

import com.magicraft.data.SpellDef;
import com.magicraft.registry.MagEntities;
import java.util.Optional;
import java.util.UUID;
import javax.annotation.Nullable;
import net.minecraft.core.particles.ParticleTypes;
import net.minecraft.nbt.CompoundTag;
import net.minecraft.network.syncher.EntityDataAccessor;
import net.minecraft.network.syncher.EntityDataSerializers;
import net.minecraft.network.syncher.SynchedEntityData;
import net.minecraft.server.level.ServerLevel;
import net.minecraft.sounds.SoundEvents;
import net.minecraft.sounds.SoundSource;
import net.minecraft.util.Mth;
import net.minecraft.world.entity.EntityType;
import net.minecraft.world.entity.LivingEntity;
import net.minecraft.world.entity.Mob;
import net.minecraft.world.entity.ai.attributes.AttributeSupplier;
import net.minecraft.world.entity.ai.attributes.Attributes;
import net.minecraft.world.entity.monster.Monster;
import net.minecraft.world.entity.player.Player;
import net.minecraft.world.level.Level;
import net.minecraft.world.phys.Vec3;

/**
 * One summoned minion: the thirteen 召唤 spells of Magicraft all end up here.
 *
 * <p>Magicraft's summons are a family rather than one creature: 啵啵 shoots pellets, 克总之颅 homes in
 * and heals from the damage it deals, 克总之手 is a fast melee hand, 光之柱 is a stationary pillar,
 * 自行魔导书 copies a wand, 巨灵 hits hard and 自爆虫巢 bursts into bugs. The numeric table cannot
 * express that, so the behaviour group is decoded from the spell id's family digit
 * ({@code 20011} -> 2001 -> 啵啵) exactly the way the base game keys its prefabs.</p>
 *
 * <p>Everything is driven from {@link #aiStep()} instead of a pathfinder goal set: a summon must
 * hover, chase and fire without a navigation graph, and Magicraft's own minions fly.</p>
 */
public class MagicSummon extends Mob {

    public static final int KIND_POP = 1;
    public static final int KIND_SKULL = 2;
    public static final int KIND_HAND = 3;
    public static final int KIND_LIGHT = 4;
    public static final int KIND_GRIMOIRE = 5;
    public static final int KIND_GENIE = 6;
    public static final int KIND_HIVE = 7;

    private static final EntityDataAccessor<Integer> DATA_KIND =
            SynchedEntityData.defineId(MagicSummon.class, EntityDataSerializers.INT);
    private static final EntityDataAccessor<Float> DATA_POWER =
            SynchedEntityData.defineId(MagicSummon.class, EntityDataSerializers.FLOAT);

    private UUID ownerUUID;
    private int spellId;
    private float power = 5.0f;
    private int lifeTicks;
    private int maxLifeTicks = 1200;
    private int attackCooldown;
    private int hiveTimer;

    public MagicSummon(EntityType<? extends MagicSummon> type, Level level) {
        super(type, level);
        this.setNoGravity(true);
        this.xpReward = 0;
    }

    public static AttributeSupplier.Builder createAttributes() {
        return Mob.createMobAttributes()
                .add(Attributes.MAX_HEALTH, 20.0)
                .add(Attributes.MOVEMENT_SPEED, 0.28)
                .add(Attributes.ATTACK_DAMAGE, 4.0)
                .add(Attributes.FOLLOW_RANGE, 24.0)
                .add(Attributes.KNOCKBACK_RESISTANCE, 0.6);
    }

    @Override
    protected void defineSynchedData(SynchedEntityData.Builder builder) {
        super.defineSynchedData(builder);
        builder.define(DATA_KIND, KIND_POP);
        builder.define(DATA_POWER, 5.0f);
    }

    /** Decodes the family digit of a summon spell id: 20011 -> 1 (啵啵). */
    public static int kindOf(int spellId) {
        int group = spellId / 10;
        return Math.max(1, Math.min(7, group - 2000));
    }

    /** Applies the spell row this minion was cast from. Called right after spawning. */
    public void configure(SpellDef def, float damageScale, @Nullable LivingEntity owner) {
        this.spellId = def.id();
        int kind = kindOf(def.id());
        this.setKind(kind);
        this.power = Math.max(1.0f, def.mcDamage() * damageScale);
        this.entityData.set(DATA_POWER, this.power);
        this.maxLifeTicks = Math.max(120, def.mcDurationTicks());
        this.lifeTicks = 0;
        // The source game's own hp column for the unit each family stands for (UnitConfig 700101,
        // 700201, 700301, 700401, 700501, 700601, 700701). Note how much wider the spread is than a
        // tidy ramp: 克总之手 is a 19 hp throwaway, 巨灵 a 150 hp wall. Rounding those into one band
        // made every family equally disposable and hid which one the player had summoned.
        this.setMaxHealthValue(switch (kind) {
            case KIND_SKULL -> 140.0;
            case KIND_HAND -> 19.0;
            case KIND_LIGHT -> 30.0;
            case KIND_GRIMOIRE -> 40.0;
            case KIND_GENIE -> 150.0;
            case KIND_HIVE -> 60.0;
            default -> 30.0;
        });
        this.setHealth(this.getMaxHealth());
        if (owner != null) {
            this.ownerUUID = owner.getUUID();
        }
    }

    /** Rewrites the base MAX_HEALTH attribute; the game has no plain setter for it. */
    private void setMaxHealthValue(double value) {
        var attribute = this.getAttribute(Attributes.MAX_HEALTH);
        if (attribute != null) {
            attribute.setBaseValue(value);
        }
    }

    public int kind() {
        return this.entityData.get(DATA_KIND);
    }

    private void setKind(int kind) {
        this.entityData.set(DATA_KIND, kind);
    }

    public float power() {
        return this.entityData.get(DATA_POWER);
    }

    public int spellId() {
        return this.spellId;
    }

    @Nullable
    public LivingEntity owner() {
        if (this.ownerUUID == null) {
            return null;
        }
        Player player = this.level().getPlayerByUUID(this.ownerUUID);
        return player;
    }

    @Override
    public void tick() {
        super.tick();
        if (this.level().isClientSide) {
            this.spawnTrail();
            return;
        }
        if (++this.lifeTicks > this.maxLifeTicks) {
            this.driftApart();
            return;
        }
        if (this.attackCooldown > 0) {
            this.attackCooldown--;
        }
        LivingEntity owner = this.owner();
        if (owner != null && (!owner.isAlive() || owner.distanceToSqr(this) > 48.0 * 48.0)) {
            this.driftApart();
        }
    }

    @Override
    protected void customServerAiStep(ServerLevel serverLevel) {
        LivingEntity owner = this.owner();
        LivingEntity target = this.findTarget(owner);
        int kind = this.kind();
        if (kind == KIND_LIGHT) {
            // 光之柱: a pillar stands where it landed and burns whatever touches it.
            this.setDeltaMovement(Vec3.ZERO);
            if (this.attackCooldown <= 0) {
                this.attackCooldown = 20;
                this.pulse();
            }
            return;
        }
        if (kind == KIND_HIVE && ++this.hiveTimer >= 40) {
            // 自爆虫巢: it eats its own health, which is what eventually makes it burst.
            this.hiveTimer = 0;
            this.setHealth(Math.max(1.0f, this.getHealth() - this.getMaxHealth() * 0.06f));
        }
        Vec3 goal;
        if (target != null) {
            goal = target.getEyePosition();
            if (this.distanceToSqr(target) < 2.2 * 2.2) {
                this.melee(target);
            } else if (kind == KIND_SKULL || kind == KIND_POP || kind == KIND_GRIMOIRE
                    || kind == KIND_GENIE) {
                this.shoot(target);
            }
        } else if (owner != null && this.distanceToSqr(owner) > 9.0) {
            goal = owner.getEyePosition().add(0.0, 0.6, 0.0);
        } else if (owner != null) {
            goal = owner.getEyePosition().add(
                    Math.sin(this.tickCount * 0.05) * 2.0, 1.4, Math.cos(this.tickCount * 0.05) * 2.0);
        } else {
            goal = this.position().add(0.0, 0.05, 0.0);
        }
        Vec3 push = goal.subtract(this.position()).normalize().scale(0.22);
        this.setDeltaMovement(this.getDeltaMovement().scale(0.7).add(push));
        this.hurtMarked = true;

        // Nothing else turns a summon: it is flown by raw velocity, never through the look or move
        // controllers, so without this its body yaw stays at 0 for its whole life and the model is
        // drawn facing the same compass direction no matter where it is heading. Turning is eased
        // rather than snapped so a summon that changes course banks round instead of popping.
        Vec3 travel = goal.subtract(this.position());
        if (travel.lengthSqr() > 1.0e-4) {
            // Minecraft yaw 0 faces +Z and grows anticlockwise seen from above, which is the
            // atan2(dz, dx) form with a quarter turn taken off.
            float wanted = (float) (Mth.atan2(travel.z, travel.x) * (180.0 / Math.PI)) - 90.0f;
            float turned = Mth.approachDegrees(18.0f, this.getYRot(), wanted);
            this.setYRot(turned);
            this.yBodyRot = turned;
            this.yHeadRot = turned;
        }
    }

    @Nullable
    private LivingEntity findTarget(@Nullable LivingEntity owner) {
        LivingEntity best = null;
        double bestDistance = 18.0 * 18.0;
        for (Monster candidate : this.level().getEntitiesOfClass(Monster.class,
                this.getBoundingBox().inflate(18.0), Monster::isAlive)) {
            if (candidate == owner) {
                continue;
            }
            double distance = candidate.distanceToSqr(this);
            if (distance < bestDistance) {
                bestDistance = distance;
                best = candidate;
            }
        }
        return best;
    }

    /** Close-range summons simply strike; the damage source is attributed to the caster. */
    private void melee(LivingEntity target) {
        if (this.attackCooldown > 0) {
            return;
        }
        this.attackCooldown = 12;
        target.hurtServer((ServerLevel) this.level(),
                this.damageSources().indirectMagic(this, this.owner()), this.power);
        this.playSound(SoundEvents.PLAYER_ATTACK_STRONG, 0.5f, 1.4f);
    }

    /** Ranged summons fire the same projectile the wand would have, so enhancers carried over. */
    private void shoot(LivingEntity target) {
        if (this.attackCooldown > 0) {
            return;
        }
        this.attackCooldown = this.kind() == KIND_GRIMOIRE ? 14 : 18;
        Vec3 from = this.getEyePosition();
        Vec3 dir = target.getBoundingBox().getCenter().subtract(from).normalize();
        MagicBolt bolt = new MagicBolt(this.level(), this, this.spellId, this.power, dir, 0.45);
        if (this.kind() == KIND_SKULL) {
            // 克总之颅: 任由魔法操控的谜之生物 — it steers after its prey.
            bolt.setHomingTurn(6.0f);
        }
        bolt.setLifetime(80);
        this.level().addFreshEntity(bolt);
        this.playSound(SoundEvents.BLAZE_SHOOT, 0.4f, this.kind() == KIND_GENIE ? 0.7f : 1.5f);
    }

    /** 光之柱 keeps a low, constant area pressure around itself. */
    private void pulse() {
        ServerLevel level = (ServerLevel) this.level();
        for (LivingEntity target : level.getEntitiesOfClass(LivingEntity.class,
                this.getBoundingBox().inflate(2.4), e -> e != this && !(e instanceof MagicSummon))) {
            if (target == this.owner()) {
                continue;
            }
            target.hurtServer(level, level.damageSources().indirectMagic(this, this.owner()),
                    Math.max(1.0f, this.power));
        }
        level.sendParticles(ParticleTypes.END_ROD,
                this.getX(), this.getY() + 1.0, this.getZ(), 6, 0.5, 1.2, 0.5, 0.02);
    }

    @Override
    public boolean hurtServer(ServerLevel level, net.minecraft.world.damagesource.DamageSource source,
                              float amount) {
        boolean hurt = super.hurtServer(level, source, amount);
        if (!hurt) {
            return false;
        }
        if (this.kind() == KIND_HIVE && source.getEntity() != this) {
            // 自爆虫巢: taking a hit shakes loose a bug, dying shakes loose the swarm.
            this.spawnBug(level, 1);
        }
        return true;
    }

    @Override
    public void die(net.minecraft.world.damagesource.DamageSource source) {
        if (this.level() instanceof ServerLevel level && this.kind() == KIND_HIVE) {
            this.spawnBug(level, 2);
        }
        super.die(source);
    }

    private void spawnBug(ServerLevel level, int count) {
        for (int i = 0; i < count; i++) {
            MagicSummon bug = MagEntities.MAGIC_SUMMON.get().create(level, net.minecraft.world.entity.EntitySpawnReason.MOB_SUMMONED);
            if (bug == null) {
                continue;
            }
            bug.moveTo(this.getX() + (this.random.nextDouble() - 0.5) * 1.5,
                    this.getY() + 0.4,
                    this.getZ() + (this.random.nextDouble() - 0.5) * 1.5,
                    this.random.nextFloat() * 360.0f, 0.0f);
            bug.setKind(KIND_POP);
            bug.power = 2.0f;
            bug.entityData.set(DATA_POWER, 2.0f);
            bug.ownerUUID = this.ownerUUID;
            bug.maxLifeTicks = 200;
            bug.setMaxHealthValue(Math.max(3.0, this.getMaxHealth() * 0.3));
            bug.setHealth(bug.getMaxHealth());
            level.addFreshEntity(bug);
        }
    }

    /** Vanishes without loot or exp: a summon is not a kill. */
    private void driftApart() {
        ServerLevel level = this.level() instanceof ServerLevel server ? server : null;
        if (level != null) {
            level.sendParticles(ParticleTypes.CLOUD,
                    this.getX(), this.getY() + 0.5, this.getZ(), 8, 0.3, 0.3, 0.3, 0.02);
            level.playSound(null, this.getX(), this.getY(), this.getZ(),
                    SoundEvents.ILLUSIONER_MIRROR_MOVE, SoundSource.PLAYERS, 0.5f, 1.3f);
        }
        this.discard();
    }

    private void spawnTrail() {
        if (this.tickCount % 4 != 0) {
            return;
        }
        int kind = this.kind();
        var particle = switch (kind) {
            case KIND_SKULL, KIND_GENIE -> ParticleTypes.SOUL_FIRE_FLAME;
            case KIND_HAND -> ParticleTypes.ENCHANT;
            case KIND_LIGHT -> ParticleTypes.END_ROD;
            case KIND_GRIMOIRE -> ParticleTypes.ENCHANTED_HIT;
            case KIND_HIVE -> ParticleTypes.CRIT;
            default -> ParticleTypes.ELECTRIC_SPARK;
        };
        this.level().addParticle(particle,
                this.getX() + (this.random.nextDouble() - 0.5) * 0.6,
                this.getY() + this.random.nextDouble() * 0.9,
                this.getZ() + (this.random.nextDouble() - 0.5) * 0.6,
                0.0, 0.02, 0.0);
    }

    @Override
    public boolean isPersistenceRequired() {
        return true;
    }

    @Override
    public boolean removeWhenFarAway(double distance) {
        return false;
    }

    @Override
    public void addAdditionalSaveData(CompoundTag tag) {
        super.addAdditionalSaveData(tag);
        tag.putInt("MagicraftSpell", this.spellId);
        tag.putInt("MagicraftKind", this.kind());
        tag.putFloat("MagicraftPower", this.power);
        tag.putInt("MagicraftLife", this.lifeTicks);
        tag.putInt("MagicraftMaxLife", this.maxLifeTicks);
        if (this.ownerUUID != null) {
            tag.putUUID("MagicraftOwner", this.ownerUUID);
        }
    }

    @Override
    public void readAdditionalSaveData(CompoundTag tag) {
        super.readAdditionalSaveData(tag);
        this.spellId = tag.getInt("MagicraftSpell");
        this.setKind(tag.getInt("MagicraftKind"));
        this.power = tag.getFloat("MagicraftPower");
        this.entityData.set(DATA_POWER, this.power);
        this.lifeTicks = tag.getInt("MagicraftLife");
        this.maxLifeTicks = Math.max(120, tag.getInt("MagicraftMaxLife"));
        if (tag.hasUUID("MagicraftOwner")) {
            this.ownerUUID = tag.getUUID("MagicraftOwner");
        }
    }
}
