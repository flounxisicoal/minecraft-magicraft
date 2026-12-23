package com.magicraft.mob;

import com.magicraft.entity.MagicBolt;
import com.magicraft.loot.MonsterLoot;
import com.magicraft.registry.MagEntities;
import javax.annotation.Nullable;
import net.minecraft.core.BlockPos;
import net.minecraft.core.particles.ParticleTypes;
import net.minecraft.nbt.CompoundTag;
import net.minecraft.network.syncher.EntityDataAccessor;
import net.minecraft.network.syncher.EntityDataSerializers;
import net.minecraft.network.syncher.SynchedEntityData;
import net.minecraft.server.level.ServerLevel;
import net.minecraft.sounds.SoundEvent;
import net.minecraft.sounds.SoundEvents;
import net.minecraft.world.damagesource.DamageSource;
import net.minecraft.world.entity.EntityDimensions;
import net.minecraft.world.entity.EntitySpawnReason;
import net.minecraft.world.entity.EntityType;
import net.minecraft.world.entity.LivingEntity;
import net.minecraft.world.entity.Pose;
import net.minecraft.world.entity.ai.attributes.Attribute;
import net.minecraft.world.entity.ai.attributes.AttributeInstance;
import net.minecraft.world.entity.ai.attributes.AttributeSupplier;
import net.minecraft.world.entity.ai.attributes.Attributes;
import net.minecraft.world.entity.ai.goal.FloatGoal;
import net.minecraft.world.entity.ai.goal.LookAtPlayerGoal;
import net.minecraft.world.entity.ai.goal.MeleeAttackGoal;
import net.minecraft.world.entity.ai.goal.RandomLookAroundGoal;
import net.minecraft.world.entity.ai.goal.WaterAvoidingRandomStrollGoal;
import net.minecraft.world.entity.ai.goal.target.HurtByTargetGoal;
import net.minecraft.world.entity.ai.goal.target.NearestAttackableTargetGoal;
import net.minecraft.world.entity.monster.Monster;
import net.minecraft.world.entity.player.Player;
import net.minecraft.world.level.Level;
import net.minecraft.world.phys.Vec3;

/**
 * Every monster in Magicraft's roster, as one entity.
 *
 * <p>The source game ships 378 monsters as 378 prefabs driven by 166 controller scripts.
 * Reproducing that literally would be 378 entity classes and a save format nobody could maintain;
 * instead a monster is <em>data</em>. Its row in {@link MonsterDefs} says what it looks like
 * ({@link Form}), what grade it is, and what it does ({@link Archetype}); this class is the one body
 * that plays any row, and it reads its row id off synchronised data so the client can pick the
 * model, the tint and the name while holding no copy of the table.</p>
 *
 * <p>The AI is built from vanilla goals rather than a hand-rolled brain. Vanilla already solves the
 * hard parts — pathfinding, target acquisition, melee reach, wandering — so the {@link Archetype}
 * only has to answer "how far away do I want to be, how often do I shoot, how hard do I commit",
 * which is exactly what {@link Archetype} carries. That split is what lets a chapter-5 boss and a
 * chapter-1 spider share one class: they differ in numbers and in whether a ranged attack exists,
 * not in kind.</p>
 *
 * <p>Archetypes that vanilla goals cannot express get a step of their own in
 * {@link #customServerAiStep}: chargers sprint in a straight line, leapers jump, blinkers teleport,
 * summoners call help, exploders blow up, and emplacements hold a firing line.</p>
 */
public class MagicMonster extends Monster {

    /** Roster id, or -1 for a body spawned without a row. */
    private static final EntityDataAccessor<Integer> DATA_DEF =
            SynchedEntityData.defineId(MagicMonster.class, EntityDataSerializers.INT);

    /** The row's size multiplier, mirrored to the client so the model can scale with it. */
    private static final EntityDataAccessor<Float> DATA_SCALE =
            SynchedEntityData.defineId(MagicMonster.class, EntityDataSerializers.FLOAT);

    /** Spawned by a 召唤 spell or a 分裂 relic: belongs to a player and never drops loot. */
    private static final EntityDataAccessor<Boolean> DATA_MINION =
            SynchedEntityData.defineId(MagicMonster.class, EntityDataSerializers.BOOLEAN);

    private static final float DEFAULT_SCALE = 1.0f;
    /** The 魔法弹 row: the shot any ranged monster falls back to when its own row has no spell. */
    private static final int DEFAULT_SPELL = 10011;
    /** 光之柱's ring: what a {@link Archetype#TURRET} or {@link Archetype#LASER} fires. */
    private static final int BEAM_SPELL = 10041;

    private MonsterDef def;
    private int attackCooldown;
    /** Ticks until a {@link Archetype#BLINKER} may teleport again. */
    private int blinkCooldown;
    /** Ticks left in a {@link Archetype#LEAPER}'s crouch before it launches. */
    private int crouchTicks;
    /** Ticks until a {@link Archetype#SUMMONER} calls another body. */
    private int summonCooldown;
    /** Set once an {@link Archetype#EXPLODER} has started its fuse. */
    private boolean lit;

    public MagicMonster(EntityType<? extends MagicMonster> type, Level level) {
        super(type, level);
        this.xpReward = 1;
    }

    public static AttributeSupplier.Builder createAttributes() {
        return Monster.createMonsterAttributes()
                .add(Attributes.MAX_HEALTH, MonsterDef.DEFAULT_HEALTH)
                .add(Attributes.MOVEMENT_SPEED, 0.23)
                .add(Attributes.ATTACK_DAMAGE, 3.0)
                .add(Attributes.FOLLOW_RANGE, 28.0)
                .add(Attributes.KNOCKBACK_RESISTANCE, 0.0);
    }

    @Override
    protected void defineSynchedData(SynchedEntityData.Builder builder) {
        super.defineSynchedData(builder);
        builder.define(DATA_DEF, -1);
        builder.define(DATA_SCALE, DEFAULT_SCALE);
        builder.define(DATA_MINION, false);
    }

    // ---------------------------------------------------------------- the row

    /**
     * The roster row this body plays, or null when it was spawned without one.
     *
     * <p>Cached per body because the AI reads it several times a tick and the table lookup is a
     * hash map hit plus an unbox; the id in synchronised data is what actually persists.</p>
     */
    @Nullable
    public MonsterDef def() {
        if (this.def == null && this.entityData.get(DATA_DEF) >= 0) {
            this.def = MonsterDefs.get(this.entityData.get(DATA_DEF));
        }
        return this.def;
    }

    public int defId() {
        return this.entityData.get(DATA_DEF);
    }

    /**
     * Points this body at a row and applies that row's numbers.
     *
     * <p>Called on spawn and again whenever a save is read, because the attributes must be rewritten
     * from the row: a chapter-5 boss and a chapter-1 spider are one class and differ only in these
     * numbers. Dimensions are refreshed afterwards so a re-pointed body takes its new hitbox at
     * once, and the navigation is cleared so it cannot keep walking the previous row's path.</p>
     */
    public void applyDef(@Nullable MonsterDef row) {
        this.def = row;
        this.entityData.set(DATA_DEF, row == null ? -1 : row.id());
        float scale = row == null ? DEFAULT_SCALE : row.scale();
        this.entityData.set(DATA_SCALE, scale);
        this.setAttr(Attributes.MAX_HEALTH, row == null ? MonsterDef.DEFAULT_HEALTH : row.mcHealth());
        this.setAttr(Attributes.MOVEMENT_SPEED, row == null ? 0.23 : 0.16 + Math.min(0.14, row.mcSpeed()));
        this.setAttr(Attributes.ATTACK_DAMAGE, row == null ? 3.0 : Math.max(1.0, row.damage() * 0.5));
        this.setAttr(Attributes.FOLLOW_RANGE, row != null && row.archetype().isRanged() ? 40.0 : 28.0);
        this.setAttr(Attributes.KNOCKBACK_RESISTANCE, row != null && row.isMajor() ? 0.6 : 0.0);
        this.setHealth(this.getMaxHealth());
        this.xpReward = row == null ? 1 : Math.max(1, Math.round(row.mcHealth() / 8.0f));
        if (row != null && row.fly()) {
            this.setNoGravity(true);
        }
        this.refreshDimensions();
        if (this.getNavigation() != null) {
            this.getNavigation().stop();
        }
    }

    /** Writes one attribute when the body actually carries it, so an absent one cannot NPE. */
    private void setAttr(net.minecraft.core.Holder<Attribute> attribute, double value) {
        AttributeInstance instance = this.getAttribute(attribute);
        if (instance != null) {
            instance.setBaseValue(value);
        }
    }

    public float visualScale() {
        float scale = this.entityData.get(DATA_SCALE);
        return scale <= 0.0f ? DEFAULT_SCALE : scale;
    }

    public boolean isMajor() {
        MonsterDef row = this.def();
        return row != null && row.isMajor();
    }

    public boolean isMinion() {
        return this.entityData.get(DATA_MINION);
    }

    public void setMinion(boolean value) {
        this.entityData.set(DATA_MINION, value);
    }

    // ---------------------------------------------------------------- body

    @Override
    public EntityDimensions getDefaultDimensions(Pose pose) {
        MonsterDef row = this.def();
        float scale = this.visualScale();
        return EntityDimensions.scalable(row == null ? 0.6f : row.form().width(),
                        row == null ? 1.8f : row.form().height())
                .scale(scale);
    }

    @Override
    protected void registerGoals() {
        this.goalSelector.addGoal(0, new FloatGoal(this));
        this.goalSelector.addGoal(2, new MeleeAttackGoal(this, 1.0, false));
        this.goalSelector.addGoal(7, new WaterAvoidingRandomStrollGoal(this, 0.8));
        this.goalSelector.addGoal(8, new LookAtPlayerGoal(this, Player.class, 12.0f));
        this.goalSelector.addGoal(9, new RandomLookAroundGoal(this));
        this.targetSelector.addGoal(1, new HurtByTargetGoal(this));
        this.targetSelector.addGoal(2, new NearestAttackableTargetGoal<>(this, Player.class, true));
    }

    /**
     * Pays out this body's own drops, which no loot table knows about.
     *
     * <p>A roster monster is one entity type playing 378 different rows, so vanilla's "this entity
     * type has this loot table" model cannot express its drops: a chapter-6 boss and a chapter-1
     * spider are the same class. {@link MonsterLoot} reads the row instead, so the drop always
     * matches the body that died. This hook runs for every death cause, which is what lets a body
     * that burned or fell pay the same as one a player killed.</p>
     */
    @Override
    protected void dropCustomDeathLoot(ServerLevel level, DamageSource source, boolean hitByPlayer) {
        super.dropCustomDeathLoot(level, source, hitByPlayer);
        MonsterLoot.drop(level, this, level.random);
    }

    /**
     * Flying rows hold an altitude over the ground beneath them.
     *
     * <p>Vanilla's own flyers get this from a custom {@code MoveControl}; these are ordinary
     * pathfinding monsters that merely have {@code noGravity}, so without a nudge they sink out of
     * a room's air. Keeping the altitude relative to the floor under the body means a flyer follows
     * a corridor instead of drifting into a wall.</p>
     */
    @Override
    public void baseTick() {
        super.baseTick();
        MonsterDef row = this.def();
        if (row == null || !row.fly() || this.level().isClientSide) {
            return;
        }
        BlockPos below = this.getOnPos();
        double target = below.getY() + Math.min(2.4, 1.0 + row.height() * 0.6);
        double dy = target - this.getY();
        if (Math.abs(dy) > 0.1) {
            this.setDeltaMovement(this.getDeltaMovement()
                    .add(0.0, Math.max(-0.08, Math.min(0.08, dy * 0.12)), 0.0));
            this.hurtMarked = true;
        }
    }

    @Override
    protected void customServerAiStep(ServerLevel level) {
        MonsterDef row = this.def();
        if (row == null) {
            return;
        }
        if (this.attackCooldown > 0) {
            this.attackCooldown--;
        }
        if (this.blinkCooldown > 0) {
            this.blinkCooldown--;
        }
        LivingEntity target = this.getTarget();
        if (target == null) {
            this.crouchTicks = 0;
            return;
        }
        Archetype archetype = row.archetype();
        double distance = this.distanceTo(target);
        switch (archetype) {
            case EXPLODER -> this.exploderStep(level, distance);
            case LEAPER -> this.leaperStep(level, target, distance);
            case BLINKER -> this.blinkerStep(level, target, distance);
            case SUMMONER -> this.summonerStep(level, target, distance);
            case TURRET, LASER, SNIPER -> this.emplacementStep(level, target, distance, archetype);
            case CHARGER, MELEE -> {
                if (distance <= 3.0) {
                    this.doHurtTarget(level, target);
                } else {
                    this.charge(target, archetype, distance);
                }
            }
            default -> {
                if (archetype.isRanged()) {
                    this.keepRange(target, archetype, distance);
                    this.tryRangedAttack(level, target, archetype);
                } else if (archetype == Archetype.AMBUSHER && distance < archetype.range()) {
                    this.doHurtTarget(level, target);
                }
            }
        }
    }

    /** Ranged rows step back once they are closer than they like to shoot from. */
    private void keepRange(LivingEntity target, Archetype archetype, double distance) {
        if (distance >= archetype.range() * 0.6) {
            return;
        }
        Vec3 away = this.position().subtract(target.position());
        if (away.lengthSqr() < 1.0E-4) {
            return;
        }
        Vec3 step = away.normalize().scale(archetype.chase() * 0.07);
        this.setDeltaMovement(this.getDeltaMovement().add(step.x, 0.0, step.z));
        this.hurtMarked = true;
    }

    /**
     * {@link Archetype#CHARGER}: a straight sprint rather than a path, so it reads as a ram.
     *
     * <p>Impulse rather than navigation because a pathfinder walks around the obstacle a charger is
     * supposed to break through. Re-applied every ten ticks so the body keeps its line while the
     * velocity is being damped by friction between applications.</p>
     */
    private void charge(LivingEntity target, Archetype archetype, double distance) {
        if (distance > 3.0 && this.tickCount % 10 == 0) {
            Vec3 dir = target.position().subtract(this.position());
            if (dir.lengthSqr() > 1.0E-4) {
                this.setDeltaMovement(dir.normalize().scale(0.26 * Math.max(1.0, archetype.chase())));
                this.hurtMarked = true;
            }
        }
    }

    /** Emplacements never path: they exist to hold a line of sight and keep firing. */
    private void emplacementStep(ServerLevel level, LivingEntity target, double distance, Archetype archetype) {
        this.getNavigation().stop();
        this.getLookControl().setLookAt(target.getX(), target.getEyeY(), target.getZ());
        if (distance <= archetype.range()) {
            this.tryRangedAttack(level, target, archetype);
        }
    }

    /**
     * 自爆怪: closes in, starts a fuse inside {@link Archetype#range()}, then goes off.
     *
     * <p>Fifteen ticks of warning rather than instant damage is what makes it fair to fight, which
     * is also how the source paces it. The explosion is attributed to the body, so a summoner's
     * spawn still credits the summoner's side.</p>
     */
    private void exploderStep(ServerLevel level, double distance) {
        if (this.lit) {
            if (this.attackCooldown <= 0) {
                this.burst(level);
            }
            return;
        }
        if (distance <= 2.6) {
            this.lit = true;
            this.attackCooldown = 15;
            level.sendParticles(ParticleTypes.FLASH, this.getX(), this.getY() + 0.6, this.getZ(),
                    1, 0.0, 0.0, 0.0, 0.0);
            this.playSound(SoundEvents.CREEPER_PRIMED, 1.0f, 0.8f);
        }
    }

    private void burst(ServerLevel level) {
        MonsterDef row = this.def();
        float power = row == null ? 3.0f : row.damage();
        level.explode(this, this.getX(), this.getY() + 0.4, this.getZ(),
                1.6f + Math.min(2.4f, power * 0.2f), Level.ExplosionInteraction.MOB);
        this.discard();
    }

    /**
     * 跳劈怪: a telegraph, an arc, then a slam that also shakes the ground it lands on.
     *
     * <p>Velocity rather than navigation for the same reason as {@link #charge}: a leaper is
     * supposed to clear the obstacle a pathfinder would walk around.</p>
     */
    private void leaperStep(ServerLevel level, LivingEntity target, double distance) {
        if (this.crouchTicks > 0) {
            this.crouchTicks--;
            if (this.crouchTicks == 0 && this.onGround()) {
                Vec3 dir = target.position().subtract(this.position());
                double flat = Math.max(0.4, dir.horizontalDistance());
                this.setDeltaMovement(new Vec3(dir.x / flat * 0.42,
                        Archetype.LEAPER.hop() + 0.42, dir.z / flat * 0.42));
                this.hurtMarked = true;
            }
            return;
        }
        if (distance < 3.0) {
            this.doHurtTarget(level, target);
        } else if (this.onGround() && distance < Archetype.LEAPER.range() && this.attackCooldown <= 0) {
            this.crouchTicks = 10;
            this.attackCooldown = Archetype.LEAPER.period();
        }
    }

    /** 瞬移怪: vanishes and reappears behind its prey, then strikes. */
    private void blinkerStep(ServerLevel level, LivingEntity target, double distance) {
        if (this.blinkCooldown > 0 || distance > Archetype.BLINKER.range() * 1.5) {
            return;
        }
        this.blinkCooldown = Archetype.BLINKER.period();
        Vec3 behind = target.position().subtract(target.getLookAngle().scale(1.8));
        this.teleportTo(behind.x, target.getY(), behind.z);
        level.sendParticles(ParticleTypes.PORTAL, this.getX(), this.getY() + 1.0, this.getZ(),
                16, 0.3, 0.6, 0.3, 0.1);
        level.playSound(null, this.getX(), this.getY(), this.getZ(),
                SoundEvents.ENDERMAN_TELEPORT, this.getSoundSource(), 0.6f, 1.4f);
        this.doHurtTarget(level, target);
    }

    /**
     * 召唤怪: calls a weaker body of its own family.
     *
     * <p>The spawn is capped by how many children are already nearby, because a summoner on an
     * uncapped timer fills a room until the server crawls — the source caps it the same way. The
     * child is the roster row one family tier down ({@code id - 100}), which keeps a chapter's
     * minion in that chapter instead of importing a boss.</p>
     */
    private void summonerStep(ServerLevel level, LivingEntity target, double distance) {
        if (distance > Archetype.SUMMONER.range()) {
            return;
        }
        if (this.summonCooldown > 0) {
            this.summonCooldown--;
            return;
        }
        long children = level.getEntitiesOfClass(MagicMonster.class,
                this.getBoundingBox().inflate(12.0), other -> other.isMinion() && other.isAlive()).size();
        if (children >= 4) {
            this.summonCooldown = 40;
            return;
        }
        MonsterDef row = this.def();
        MonsterDef child = row == null ? null : MonsterDefs.get(row.id() - 100);
        this.summonCooldown = Archetype.SUMMONER.period();
        if (child == null) {
            return;
        }
        MagicMonster spawn = MagEntities.MAGIC_MONSTER.get().create(level, EntitySpawnReason.MOB_SUMMONED);
        if (spawn == null) {
            return;
        }
        spawn.moveTo(this.getX() + (this.random.nextDouble() - 0.5) * 2.0, this.getY(),
                this.getZ() + (this.random.nextDouble() - 0.5) * 2.0,
                this.random.nextFloat() * 360.0f, 0.0f);
        spawn.applyDef(child);
        spawn.setMinion(true);
        spawn.setTarget(target);
        level.addFreshEntity(spawn);
        level.sendParticles(ParticleTypes.POOF, spawn.getX(), spawn.getY() + 0.5, spawn.getZ(),
                8, 0.3, 0.3, 0.3, 0.02);
    }

    // ---------------------------------------------------------------- attacks

    /**
     * The archetype's periodic attack: one bolt, a three-bolt spread, a ring, or a heavy sniper shot.
     *
     * <p>Every shot here is the same {@link MagicBolt} the player's wand fires, so a monster's shot
     * has the silhouette of the spell its archetype is named after rather than being a generic
     * fireball. Damage is halved against the row's own damage number because a monster fires far
     * more often than a player casts.</p>
     */
    private void tryRangedAttack(ServerLevel level, LivingEntity target, Archetype archetype) {
        MonsterDef row = this.def();
        if (this.attackCooldown > 0 || row == null || archetype.period() <= 0) {
            return;
        }
        this.attackCooldown = archetype.period();
        float damage = Math.max(1.0f, row.damage() * 0.5f);
        Vec3 from = new Vec3(this.getX(), this.getEyeY() - 0.1, this.getZ());
        Vec3 dir = target.getBoundingBox().getCenter().subtract(from).normalize();
        switch (archetype) {
            case SHOTGUNNER -> {
                for (int i = -1; i <= 1; i++) {
                    this.fireBolt(level, DEFAULT_SPELL, damage * 0.8f, rotate(dir, i * 0.16), 0.62);
                }
                this.playSound(SoundEvents.BLAZE_SHOOT, 0.8f, 0.9f);
            }
            case NOVA -> {
                for (int i = 0; i < 8; i++) {
                    this.fireBolt(level, 10081, damage * 0.6f, rotate(dir, i * (Math.PI / 4.0)), 0.5);
                }
            }
            case LASER -> this.fireBolt(level, BEAM_SPELL, damage * 1.3f, dir, 0.9);
            case SNIPER -> {
                this.fireBolt(level, BEAM_SPELL, damage * 2.2f, dir, 1.5);
                this.playSound(SoundEvents.ARROW_SHOOT, 1.0f, 0.6f);
            }
            default -> this.fireBolt(level, row.form() == Form.TURRET ? BEAM_SPELL : DEFAULT_SPELL,
                    damage, dir, 0.62);
        }
        this.getLookControl().setLookAt(target, 30.0f, 30.0f);
        level.sendParticles(ParticleTypes.SMOKE, from.x + dir.x * 0.7, from.y, from.z + dir.z * 0.7,
                2, 0.05, 0.05, 0.05, 0.0);
    }

    private void fireBolt(ServerLevel level, int spellId, float damage, Vec3 direction, double speed) {
        MagicBolt bolt = new MagicBolt(level, this, spellId, damage, direction, speed);
        bolt.setPos(this.getX(), this.getEyeY() - 0.1, this.getZ());
        // A monster's bolt is short-lived: one that outlives its shooter's aggro becomes
        // unexplainable damage arriving from across the map.
        bolt.setLifetime(70);
        level.addFreshEntity(bolt);
    }

    /** Rotates a direction about the vertical axis, for spreads and rings. */
    private static Vec3 rotate(Vec3 dir, double angle) {
        double cos = Math.cos(angle);
        double sin = Math.sin(angle);
        return new Vec3(dir.x * cos - dir.z * sin, dir.y, dir.x * sin + dir.z * cos);
    }

    // ---------------------------------------------------------------- bookkeeping

    @Nullable
    @Override
    protected SoundEvent getAmbientSound() {
        MonsterDef row = this.def();
        if (row == null) {
            return null;
        }
        return switch (row.form()) {
            case SLIME -> SoundEvents.SLIME_SQUISH;
            case SPIDER -> SoundEvents.SPIDER_AMBIENT;
            case SKULL -> SoundEvents.SKELETON_AMBIENT;
            case GHOST -> SoundEvents.SOUL_ESCAPE.value();
            case MECH, TURRET -> SoundEvents.IRON_GOLEM_STEP;
            default -> null;
        };
    }

    @Override
    protected SoundEvent getHurtSound(DamageSource source) {
        MonsterDef row = this.def();
        if (row == null) {
            return SoundEvents.GENERIC_HURT;
        }
        return switch (row.form()) {
            case SLIME -> SoundEvents.SLIME_HURT;
            case SKULL -> SoundEvents.SKELETON_HURT;
            case GHOST -> SoundEvents.SOUL_ESCAPE.value();
            case MECH, TURRET -> SoundEvents.IRON_GOLEM_HURT;
            default -> SoundEvents.GENERIC_HURT;
        };
    }

    @Override
    protected SoundEvent getDeathSound() {
        MonsterDef row = this.def();
        return row != null && row.form() == Form.MECH
                ? SoundEvents.IRON_GOLEM_DEATH : SoundEvents.GENERIC_DEATH;
    }

    @Override
    public boolean isPersistenceRequired() {
        return this.isMinion() || super.isPersistenceRequired();
    }

    @Override
    public void addAdditionalSaveData(CompoundTag tag) {
        super.addAdditionalSaveData(tag);
        tag.putInt("MagicraftDef", this.defId());
        tag.putBoolean("MagicraftMinion", this.isMinion());
    }

    @Override
    public void readAdditionalSaveData(CompoundTag tag) {
        super.readAdditionalSaveData(tag);
        // Re-resolved through the table rather than stored as a row, so a rebuilt roster applies
        // its retuned numbers to a world that already exists.
        this.applyDef(MonsterDefs.get(tag.getInt("MagicraftDef")));
        this.setMinion(tag.getBoolean("MagicraftMinion"));
    }
}
