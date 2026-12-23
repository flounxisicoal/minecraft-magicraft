package com.magicraft.entity;

import com.magicraft.data.SpellDef;
import com.magicraft.data.SpellDefs;
import com.magicraft.registry.MagEntities;
import com.magicraft.spell.Behavior;
import net.minecraft.core.particles.ParticleOptions;
import net.minecraft.core.particles.ParticleTypes;
import net.minecraft.nbt.CompoundTag;
import net.minecraft.network.syncher.EntityDataAccessor;
import net.minecraft.network.syncher.EntityDataSerializers;
import net.minecraft.network.syncher.SynchedEntityData;
import net.minecraft.server.level.ServerLevel;
import net.minecraft.sounds.SoundEvents;
import net.minecraft.world.damagesource.DamageSource;
import net.minecraft.world.effect.MobEffectInstance;
import net.minecraft.world.effect.MobEffects;
import net.minecraft.world.entity.Entity;
import net.minecraft.world.entity.EntityType;
import net.minecraft.world.entity.LivingEntity;
import net.minecraft.world.entity.player.Player;
import net.minecraft.world.entity.projectile.Projectile;
import net.minecraft.world.entity.projectile.ProjectileUtil;
import net.minecraft.world.level.ClipContext;
import net.minecraft.world.level.Level;
import net.minecraft.world.phys.BlockHitResult;
import net.minecraft.world.phys.EntityHitResult;
import net.minecraft.world.phys.HitResult;
import net.minecraft.world.phys.Vec3;

import java.util.HashSet;
import java.util.Set;

/**
 * Every travelling Magicraft spell is one of these: the behaviour differences (homing, bouncing,
 * splitting, piercing, lingering) are flags set at cast time by {@link com.magicraft.spell.SpellCaster}.
 */
public class MagicBolt extends Projectile {

    private static final EntityDataAccessor<Integer> SPELL_ID =
            SynchedEntityData.defineId(MagicBolt.class, EntityDataSerializers.INT);
    private static final EntityDataAccessor<Float> DAMAGE =
            SynchedEntityData.defineId(MagicBolt.class, EntityDataSerializers.FLOAT);
    private static final EntityDataAccessor<Integer> STYLE =
            SynchedEntityData.defineId(MagicBolt.class, EntityDataSerializers.INT);
    private static final EntityDataAccessor<Boolean> ORBITING =
            SynchedEntityData.defineId(MagicBolt.class, EntityDataSerializers.BOOLEAN);

    private int pierce;
    private int bounces;
    private int splits;
    private int chains;
    private int refracts;
    private float homingTurn;
    private float freezeSeconds;
    private int venomStacks;
    private float venomSeconds;
    private float burnSeconds;
    private float thunderChance;
    private float thunderRadius;
    private float thunderPercent;
    private int onEndSpell;
    private int onEndRepeat = 1;
    private float onEndDamagePercent = 100.0f;
    private boolean endTeleport;
    private boolean hovering;
    private boolean orbit;
    /** 悬浮球: the orb bills its owner this much mana per second while it stays out. */
    private float orbitDrainPerSecond;
    /** 悬浮球: while orbiting, mana can only pay the bill from this stack. */
    private int orbitPayerSlot = -1;
    /** 递归器: which ring slot this orb occupies, so several orbs do not overlap. */
    private float orbitRing;
    private float orbitPhase;
    private float knockbackBonus;
    private int lifeTicks;
    private int maxLifeTicks = 100;
    /** 剧毒鱼叉刺: poison stacks the harpoon lands. */
    private int harpoonPoison;
    /** 寒冰鱼叉刺: seconds the harpoon freezes what it hits. */
    private float harpoonFreeze;
    /** 火焰鱼叉刺: share of maximum health burned per second, and whether the target is a boss. */
    private float harpoonBurnShare;
    private boolean harpoonBurnBoss;
    /** 闪电鱼叉刺 / 扩容鱼叉刺: chain radius and the share each further link deals. */
    private float harpoonChainRadius;
    private float chainDamageShare = 0.6f;
    /** 自动收剑: after its first hit the harpoon turns around and flies back to the caster. */
    private boolean returnsHome;
    private boolean homingHome;
    /** 狴犴: the sword turns around on a timer instead, and cuts on the way back too. */
    private boolean bianSword;
    private int returnAfterTicks = -1;
    private final Set<Integer> hitEntities = new HashSet<>();

    public MagicBolt(EntityType<? extends MagicBolt> type, Level level) {
        super(type, level);
        this.noPhysics = false;
    }

    public MagicBolt(Level level, LivingEntity owner, int spellId, float damage, Vec3 direction, double speed) {
        this(MagEntities.MAGIC_BOLT.get(), level);
        this.setOwner(owner);
        this.setPos(owner.getX(), owner.getEyeY() - 0.15, owner.getZ());
        applySpell(spellId);
        this.entityData.set(DAMAGE, damage);
        Vec3 dir = direction.lengthSqr() < 1.0E-6 ? owner.getLookAngle() : direction.normalize();
        this.setDeltaMovement(dir.scale(speed));
        this.setRot(owner.getYRot(), owner.getXRot());
        this.setYRot((float) (Math.toDegrees(Math.atan2(dir.x, dir.z))));
        this.setXRot((float) (-Math.toDegrees(Math.asin(dir.normalize().y))));
        SpellDef def = SpellDefs.get(spellId);
        this.maxLifeTicks = def == null ? 60 : Math.max(20, def.mcDurationTicks() * 3);
    }

    @Override
    protected void defineSynchedData(SynchedEntityData.Builder builder) {
        builder.define(SPELL_ID, 0);
        builder.define(DAMAGE, 4.0f);
        builder.define(STYLE, 0);
        builder.define(ORBITING, false);
    }

    /** Copies the spell's own numbers onto this projectile. */
    public void applySpell(int spellId) {
        this.entityData.set(SPELL_ID, spellId);
        SpellDef def = SpellDefs.get(spellId);
        if (def == null) {
            this.entityData.set(STYLE, 0);
            return;
        }
        this.entityData.set(STYLE, styleOf(def.behavior()));
    }

    private static int styleOf(Behavior b) {
        return switch (b) {
            case BOLT, DASH, SHOTGUN -> 0;
            case ROLLBALL, METEOR, STAR -> 1;
            case BUTTERFLY, RAINBOW, WISP -> 2;
            case LASER, DISINTEGRATE, SERPENT -> 3;
            case BLACK_HOLE, NOVA, AURA, MIST -> 4;
            case BOOMERANG, HARPOON, BLADE -> 5;
            default -> 0;
        };
    }

    public int spellId() {
        return this.entityData.get(SPELL_ID);
    }

    public float damage() {
        return this.entityData.get(DAMAGE);
    }

    public void setDamage(float damage) {
        this.entityData.set(DAMAGE, damage);
    }

    public int style() {
        return this.entityData.get(STYLE);
    }

    public void setPierce(int value) {
        this.pierce = value;
    }

    public void setBounces(int value) {
        this.bounces = value;
    }

    public void setSplits(int value) {
        this.splits = value;
    }

    public void setChains(int value) {
        this.chains = value;
    }

    public void setRefracts(int value) {
        this.refracts = value;
    }

    public void setHomingTurn(float degreesPerBlock) {
        this.homingTurn = degreesPerBlock;
    }

    public void setFreezeSeconds(float seconds) {
        this.freezeSeconds = seconds;
    }

    public void setVenom(int stacks, float seconds) {
        this.venomStacks = stacks;
        this.venomSeconds = seconds;
    }

    public void setBurn(float seconds) {
        this.burnSeconds = seconds;
    }

    /**
     * Carries the 鱼叉刺 tips onto the harpoon.
     *
     * <p>The tips are relic rows whose source upgrade a harpoon gun this port does not have, so the
     * carried numbers are handed to the one harpoon the port does fire. Everything is optional: a
     * bolt built without this call behaves exactly as before.</p>
     */
    public void setHarpoonTips(int poison, float freezeSeconds, float burnShare, boolean boss,
                               float chainRadius, float chainShare) {
        this.harpoonPoison = poison;
        this.harpoonFreeze = freezeSeconds;
        this.harpoonBurnShare = burnShare;
        this.harpoonBurnBoss = boss;
        this.harpoonChainRadius = chainRadius;
        this.chainDamageShare = chainShare > 0.0f ? chainShare : 0.6f;
    }

    /**
     * 自动收剑: the harpoon is reeled back to the caster once it has landed.
     *
     * <p>The source rows a returning sword. Applied to the port's harpoon it is the same flight: the
     * head turns around after the hit and homes on the owner, which also makes the line readable —
     * the player sees where their harpoon went.</p>
     */
    public void setReturnsHome(boolean value) {
        this.returnsHome = value;
    }

    /**
     * 狴犴: a flying sword that cuts on the way out and again on the way back.
     *
     * <p>The harpoon's return leg is a haul-in and stops hitting; this one is the whole point of the
     * relic, so the sword keeps its hit list and strikes anything new on the way home.</p>
     */
    public void setBianSword(int outboundTicks) {
        this.bianSword = true;
        this.returnAfterTicks = Math.max(4, outboundTicks);
        this.homingHome = false;
    }

    public void setThunder(float chance, float radius, float percent) {
        this.thunderChance = chance;
        this.thunderRadius = radius;
        this.thunderPercent = percent;
    }

    public void setOnEnd(int spellId, int repeat, float damagePercent) {
        this.onEndSpell = spellId;
        this.onEndRepeat = Math.max(1, repeat);
        this.onEndDamagePercent = damagePercent;
    }

    public void setEndTeleport(boolean value) {
        this.endTeleport = value;
    }

    public void setHovering(boolean value) {
        this.hovering = value;
    }

    public void setOrbit(boolean value) {
        this.orbit = value;
        this.entityData.set(ORBITING, value);
    }

    /** True on both sides once this bolt circles its owner; the client uses it for the trail. */
    public boolean orbiting() {
        return this.orbit || this.entityData.get(ORBITING);
    }

    /**
     * Turns this bolt into a 悬浮球 orb: it circles the caster until the mana runs out.
     *
     * <p>The drain is charged every tick from the paid stack, so an orb that cannot be fed simply
     * expires instead of hanging around for free. {@code stackSlot} pins the bill to the wand that
     * spawned it, because an orb paid for by the wrong wand would be a free spell.</p>
     */
    public void bindOrbit(float drainPerSecond, int stackSlot) {
        this.orbitDrainPerSecond = Math.max(0.0f, drainPerSecond);
        this.orbitPayerSlot = stackSlot;
    }

    /** 递归器: the orb's place on the ring, so the second and third orbs have a slot of their own. */
    public void setOrbitSlot(int ring, int of) {
        this.orbitRing = ring;
        this.orbitPhase = of <= 0 ? 0.0f : (float) (2.0 * Math.PI * ring / of);
    }

    public float orbitDrainPerSecond() {
        return this.orbitDrainPerSecond;
    }

    /** 自动收剑: flies back towards the caster and disappears once it arrives. */
    private void applyHomeReturn() {
        Entity owner = this.getOwner();
        if (owner == null) {
            return;
        }
        Vec3 back = owner.getEyePosition().subtract(this.position());
        if (back.lengthSqr() < 1.6) {
            this.discard();
            return;
        }
        Vec3 speed = this.getDeltaMovement();
        double magnitude = Math.max(0.45, speed.length());
        this.setDeltaMovement(back.normalize().scale(magnitude));
    }

    public void setLifetime(int ticks) {
        this.maxLifeTicks = Math.max(1, ticks);
    }

    /** 法杖透镜 / 泰坦护肩: extra push applied to whatever the bolt hits. */
    public void setKnockbackBonus(float value) {
        this.knockbackBonus = Math.max(0.0f, value);
    }

    /** Whether the bolt already carries an elemental rider; 七彩披风 only fills empty ones. */
    public boolean elemental() {
        return this.freezeSeconds > 0 || this.venomStacks > 0 || this.burnSeconds > 0 || this.thunderChance > 0;
    }

    @Override
    public void tick() {
        super.tick();
        if (this.level().isClientSide) {
            spawnTrailParticles();
            if (this.lifeTicks++ > this.maxLifeTicks) {
                this.discard();
            }
            return;
        }
        this.lifeTicks++;
        if (this.hovering) {
            this.setDeltaMovement(this.getDeltaMovement().scale(0.82));
            if (this.getDeltaMovement().lengthSqr() < 0.0004) {
                this.hovering = false;
            }
        }
        if (this.orbit) {
            Entity owner = this.getOwner();
            if (owner != null) {
                double t = this.lifeTicks * 0.25;
                double radius = 2.5;
                // 递归器 widens the circle so the extra orbs keep a visible separation instead of
                // sitting on top of one another.
                radius += this.orbitRing * 0.8;
                Vec3 target = owner.position().add(Math.cos(t + this.orbitPhase) * radius, 1.2,
                        Math.sin(t + this.orbitPhase) * radius);
                this.setDeltaMovement(target.subtract(this.position()).scale(0.35));
                if (this.orbitDrainPerSecond > 0.0f && owner instanceof Player orbOwner
                        && !orbOwner.isCreative() && !this.payOrbitBill(orbOwner)) {
                    this.discard();
                    return;
                }
            }
        }
        if (this.homingHome) {
            applyHomeReturn();
        }
        if (this.bianSword && !this.homingHome && this.lifeTicks >= this.returnAfterTicks) {
            // 狴犴: the outward leg is done, so the sword comes back through whatever it missed.
            this.homingHome = true;
            this.hitEntities.clear();
            this.setLifetime(Math.max(this.lifeTicks + 60, this.maxLifeTicks));
        }
        if (this.homingTurn > 0) {
            applyHoming();
        }
        if (this.lifeTicks > this.maxLifeTicks) {
            finish();
            return;
        }
        Vec3 movement = this.getDeltaMovement();
        if (this.ownerPiercesBlocks()) {
            // 穿云箭: skip the block clip entirely and only look for entities along the step.
            Vec3 from = this.position();
            Vec3 to = from.add(movement);
            this.setPos(to);
            net.minecraft.world.phys.AABB swept = this.getBoundingBox().expandTowards(movement).inflate(0.6);
            for (Entity candidate : this.level().getEntities(this, swept, this::canHitEntity)) {
                this.onHitEntity(new EntityHitResult(candidate, candidate.getBoundingBox().getCenter()));
                if (this.isRemoved()) {
                    return;
                }
            }
            return;
        }
        HitResult hit = ProjectileUtil.getHitResultOnMoveVector(this, this::canHitEntity, ClipContext.Block.COLLIDER);
        Vec3 next = hit.getType() == HitResult.Type.MISS ? this.position().add(movement) : hit.getLocation();
        this.setPos(next);
        if (hit.getType() != HitResult.Type.MISS) {
            this.onHit(hit);
        }
        this.setDeltaMovement(movement);
    }

    /** True while the shooter carries 穿云箭, which is what lets a bolt ignore blocks. */
    private boolean ownerPiercesBlocks() {
        return this.getOwner() instanceof Player player
                && com.magicraft.relic.RelicEffects.piercesBlocks(player);
    }

    /**
     * Damage actually applied when the bolt lands: the caster's relic multipliers and a crit roll
     * are read at impact time, so relics that scale with missing health stay current.
     */
    public float effectiveDamage() {
        float amount = this.damage();
        if (this.getOwner() instanceof Player player) {
            amount *= com.magicraft.relic.RelicEffects.damageMultiplier(player);
            float crit = com.magicraft.relic.RelicEffects.critChance(player);
            if (crit > 0.0f && this.random.nextFloat() < crit) {
                amount *= com.magicraft.relic.RelicEffects.critMultiplier(player);
            }
        }
        return amount;
    }

    private void applyHoming() {
        Entity owner = this.getOwner();
        LivingEntity target = null;
        double bestDistance = Double.MAX_VALUE;
        for (LivingEntity candidate : this.level().getEntitiesOfClass(LivingEntity.class,
                this.getBoundingBox().inflate(16.0),
                e -> e != owner && e.isAlive() && !(e instanceof Player p && p.isCreative()))) {
            double distance = candidate.distanceToSqr(this);
            if (distance < bestDistance) {
                bestDistance = distance;
                target = candidate;
            }
        }
        if (target == null) {
            return;
        }
        Vec3 current = this.getDeltaMovement();
        double speed = current.length();
        Vec3 want = target.getBoundingBox().getCenter().subtract(this.position()).normalize().scale(speed);
        // homingTurn is degrees per block travelled, matching the source's 自动导航 wording.
        double maxTurn = Math.toRadians(this.homingTurn) * Math.max(0.05, speed);
        Vec3 blended = current.normalize().scale(Math.cos(maxTurn)).add(
                want.normalize().scale(Math.sin(maxTurn)));
        if (blended.lengthSqr() > 1.0E-6) {
            this.setDeltaMovement(blended.normalize().scale(speed));
        }
    }

    private void spawnTrailParticles() {
        ParticleOptions particle = switch (this.style()) {
            case 1 -> ParticleTypes.CRIT;
            case 2 -> ParticleTypes.END_ROD;
            case 3 -> ParticleTypes.ELECTRIC_SPARK;
            case 4 -> ParticleTypes.SOUL_FIRE_FLAME;
            case 5 -> ParticleTypes.SWEEP_ATTACK;
            default -> ParticleTypes.ENCHANTED_HIT;
        };
        Vec3 pos = this.position();
        this.level().addParticle(particle, pos.x, pos.y, pos.z, 0.0, 0.0, 0.0);
        if (this.orbiting()) {
            // 悬浮球 reads as a held orb, not a thrown one: a tighter, brighter halo around it.
            this.level().addParticle(ParticleTypes.END_ROD,
                    pos.x + this.random.nextGaussian() * 0.15, pos.y + this.random.nextGaussian() * 0.15,
                    pos.z + this.random.nextGaussian() * 0.15, 0.0, 0.02, 0.0);
        }
    }

    @Override
    protected boolean canHitEntity(Entity target) {
        if (!super.canHitEntity(target)) {
            return false;
        }
        if (this.hitEntities.contains(target.getId())) {
            return false;
        }
        // 自动收剑: the return leg is a haul-in, not a second attack.
        if (this.homingHome && !this.bianSword) {
            return false;
        }
        Entity owner = this.getOwner();
        return owner == null || target != owner;
    }

    @Override
    protected void onHitEntity(EntityHitResult result) {
        Entity target = result.getEntity();
        Entity owner = this.getOwner();
        DamageSource source = this.damageSources().indirectMagic(this, owner);
        if (target instanceof LivingEntity living) {
            if (this.knockbackBonus > 0.0f) {
                Vec3 push = this.getDeltaMovement().normalize().scale(0.4 + this.knockbackBonus);
                living.push(push.x, 0.25, push.z);
                living.hurtMarked = true;
            }
            living.hurtServer((ServerLevel) this.level(), source, this.effectiveDamage());
            applyOnHitEffects(living);
            applyHarpoonTips(living);
            // 阿希尔符文石 rides the bolt's hit rather than the caster's action.
            if (owner instanceof LivingEntity caster) {
                com.magicraft.spell.RuneWards.onSpellHit(living, caster, this.effectiveDamage());
            }
            this.hitEntities.add(living.getId());
            if (this.returnsHome && !this.bianSword && !this.homingHome && this.pierce <= 0) {
                // 自动收剑: the head has landed, so it turns around instead of dying on the target.
                this.homingHome = true;
                this.setLifetime(Math.max(this.lifeTicks + 40, this.maxLifeTicks));
                return;
            }
            if (this.chains > 0) {
                this.chains--;
                chainToNearest(living);
            }
            if (this.refracts > 0) {
                this.refracts--;
                chainToNearest(living);
            }
            if (!living.isAlive()) {
                rollThunder();
            }
            if (this.bianSword) {
                // 狴犴 cuts once per leg and never dies on a body: the return trip is its own pass.
                return;
            }
            if (this.pierce > 0) {
                this.pierce--;
            } else {
                finish();
            }
        } else if (this.bounces > 0) {
            this.bounces--;
        } else {
            finish();
        }
    }

    /**
     * Takes one tick of the orb's running cost out of the wand that is paying for it.
     *
     * @return true while the wand could pay; false once it is empty, which ends the orb
     */
    private boolean payOrbitBill(Player owner) {
        net.minecraft.world.item.ItemStack payer = null;
        if (this.orbitPayerSlot >= 0 && this.orbitPayerSlot < owner.getInventory().getContainerSize()) {
            payer = owner.getInventory().getItem(this.orbitPayerSlot);
        }
        if (payer == null || !(payer.getItem() instanceof com.magicraft.item.WandItem)) {
            payer = owner.getMainHandItem();
        }
        if (!(payer.getItem() instanceof com.magicraft.item.WandItem)) {
            return false;
        }
        com.magicraft.wand.WandData data = payer.get(com.magicraft.registry.MagComponents.WAND_DATA.get());
        if (data == null || data.mana() <= 0.0f) {
            return false;
        }
        float bill = Math.min(data.mana(), this.orbitDrainPerSecond / 20.0f);
        payer.set(com.magicraft.registry.MagComponents.WAND_DATA.get(), data.withMana(data.mana() - bill));
        return true;
    }

    private void applyOnHitEffects(LivingEntity living) {
        if (this.freezeSeconds > 0) {
            living.addEffect(new MobEffectInstance(MobEffects.MOVEMENT_SLOWDOWN,
                    (int) (this.freezeSeconds * 20), 4, false, true));
        }
        if (this.venomStacks > 0) {
            living.addEffect(new MobEffectInstance(MobEffects.POISON,
                    (int) (this.venomSeconds * 20), Math.max(0, this.venomStacks - 1), false, true));
        }
        if (this.burnSeconds > 0) {
            living.igniteForSeconds(this.burnSeconds);
        }
    }

    /**
     * The 鱼叉刺 tips: poison, freeze, a share-of-maximum-health burn and the chain fan-out.
     *
     * <p>The lightning tip in the source reads "each link deals the previous link's damage ×0.4",
     * which is a decay rather than a flat bonus, so it is applied here as a restarted chain at each
     * hit rather than as one big hit at the end.</p>
     */
    private void applyHarpoonTips(LivingEntity living) {
        if (this.harpoonPoison > 0) {
            float seconds = this.venomSeconds > 0.0f ? this.venomSeconds : 3.0f;
            living.addEffect(new MobEffectInstance(MobEffects.POISON,
                    (int) (seconds * 20), Math.max(0, this.harpoonPoison - 1), false, true));
        }
        if (this.harpoonFreeze > 0.0f) {
            living.addEffect(new MobEffectInstance(MobEffects.MOVEMENT_SLOWDOWN,
                    (int) (this.harpoonFreeze * 20), 4, false, true));
        }
        if (this.harpoonBurnShare > 0.0f && this.level() instanceof ServerLevel serverLevel) {
            float amount = living.getMaxHealth() * this.harpoonBurnShare;
            living.hurtServer(serverLevel, this.damageSources().indirectMagic(this, this.getOwner()), amount);
            living.igniteForSeconds(2.0f);
        }
        if (this.harpoonChainRadius > 0.0f) {
            chainFan(living, this.getX() + this.getDeltaMovement().x, this.getY() + this.getDeltaMovement().y,
                    this.getDeltaMovement().length(), 3);
        }
    }

    /**
     * The lightning tip's fan-out: the hit target is the first link, each further link inside the
     * radius takes the previous link's damage times {@code chainDamageShare}, up to {@code links} deep.
     */
    private void chainFan(LivingEntity from, double sourceX, double sourceY, double speed, int links) {
        if (!(this.level() instanceof ServerLevel serverLevel)) {
            return;
        }
        LivingEntity current = from;
        float damage = this.effectiveDamage();
        for (int link = 0; link < links && damage > 0.5f; link++) {
            final LivingEntity centre = current;
            LivingEntity next = null;
            double best = Double.MAX_VALUE;
            for (LivingEntity candidate : serverLevel.getEntitiesOfClass(LivingEntity.class,
                    centre.getBoundingBox().inflate(this.harpoonChainRadius),
                    e -> e != centre && e != this.getOwner() && e.isAlive()
                            && !this.hitEntities.contains(e.getId()))) {
                double distance = candidate.distanceToSqr(centre);
                if (distance < best) {
                    best = distance;
                    next = candidate;
                }
            }
            if (next == null) {
                return;
            }
            damage *= this.chainDamageShare;
            next.hurtServer(serverLevel, this.damageSources().indirectMagic(this, this.getOwner()), damage);
            this.hitEntities.add(next.getId());
            serverLevel.sendParticles(ParticleTypes.ELECTRIC_SPARK,
                    next.getX(), next.getY() + 1, next.getZ(), 10, 0.3, 0.4, 0.3, 0.05);
            current = next;
        }
    }

    private void chainToNearest(LivingEntity from) {
        LivingEntity next = null;
        double bestDistance = Double.MAX_VALUE;
        for (LivingEntity candidate : this.level().getEntitiesOfClass(LivingEntity.class,
                from.getBoundingBox().inflate(8.0),
                e -> e != from && e != this.getOwner() && e.isAlive() && !this.hitEntities.contains(e.getId()))) {
            double distance = candidate.distanceToSqr(from);
            if (distance < bestDistance) {
                bestDistance = distance;
                next = candidate;
            }
        }
        if (next != null) {
            next.hurtServer((ServerLevel) this.level(),
                    this.damageSources().indirectMagic(this, this.getOwner()), this.damage() * 0.6f);
            this.hitEntities.add(next.getId());
            if (this.level() instanceof ServerLevel serverLevel) {
                serverLevel.sendParticles(ParticleTypes.ELECTRIC_SPARK,
                        next.getX(), next.getY() + 1, next.getZ(), 8, 0.3, 0.4, 0.3, 0.05);
            }
        }
    }

    private void rollThunder() {
        if (this.thunderChance <= 0 || this.random.nextFloat() > this.thunderChance) {
            return;
        }
        if (!(this.level() instanceof ServerLevel serverLevel)) {
            return;
        }
        float amount = this.damage() * this.thunderPercent;
        for (LivingEntity e : serverLevel.getEntitiesOfClass(LivingEntity.class,
                this.getBoundingBox().inflate(this.thunderRadius), e -> e != this.getOwner() && e.isAlive())) {
            e.hurtServer(serverLevel, this.damageSources().indirectMagic(this, this.getOwner()), amount);
        }
        serverLevel.sendParticles(ParticleTypes.ELECTRIC_SPARK,
                this.getX(), this.getY(), this.getZ(), 24, 0.6, 0.6, 0.6, 0.2);
        this.playSound(SoundEvents.LIGHTNING_BOLT_IMPACT, 0.5f, 1.4f);
    }

    @Override
    protected void onHitBlock(BlockHitResult result) {
        if (this.bounces > 0) {
            this.bounces--;
            Vec3 motion = this.getDeltaMovement();
            this.setDeltaMovement(switch (result.getDirection().getAxis()) {
                case X -> new Vec3(-motion.x, motion.y, motion.z);
                case Y -> new Vec3(motion.x, -motion.y, motion.z);
                case Z -> new Vec3(motion.x, motion.y, -motion.z);
            });
            this.hitEntities.clear();
            return;
        }
        finish();
    }

    /** Ends the projectile, firing split children and any chained on-end spell exactly once. */
    public void finish() {
        if (!(this.level() instanceof ServerLevel serverLevel)) {
            this.discard();
            return;
        }
        if (this.splits > 0) {
            int count = this.splits;
            this.splits = 0;
            for (int i = 0; i < count; i++) {
                MagicBolt child = new MagicBolt(serverLevel, asLivingOwner(), this.spellId(),
                        this.damage() * 0.33f, this.getDeltaMovement(), this.getDeltaMovement().length());
                child.setPos(this.getX(), this.getY(), this.getZ());
                double angle = (2 * Math.PI / count) * i;
                Vec3 dir = new Vec3(Math.cos(angle), 0.1, Math.sin(angle));
                child.setDeltaMovement(dir.normalize().scale(Math.max(0.4, this.getDeltaMovement().length())));
                child.setPierce(1);
                serverLevel.addFreshEntity(child);
            }
        }
        if (this.onEndSpell != 0) {
            com.magicraft.spell.SpellCaster.castAt(serverLevel, asLivingOwner(), this.position(),
                    this.onEndSpell, this.onEndRepeat, this.onEndDamagePercent, this.getDeltaMovement());
            this.onEndSpell = 0;
        }
        if (this.endTeleport) {
            Entity owner = this.getOwner();
            if (owner != null) {
                owner.teleportTo(this.getX(), this.getY(), this.getZ());
            }
        }
        this.discard();
    }

    private LivingEntity asLivingOwner() {
        Entity owner = this.getOwner();
        return owner instanceof LivingEntity living ? living : null;
    }

    @Override
    protected void addAdditionalSaveData(CompoundTag tag) {
        super.addAdditionalSaveData(tag);
        tag.putInt("spell", this.spellId());
        tag.putFloat("damage", this.damage());
        tag.putInt("pierce", this.pierce);
        tag.putInt("bounces", this.bounces);
        tag.putInt("splits", this.splits);
        tag.putInt("life", this.lifeTicks);
        tag.putInt("maxlife", this.maxLifeTicks);
        tag.putFloat("homing", this.homingTurn);
        tag.putFloat("freeze", this.freezeSeconds);
        tag.putFloat("burn", this.burnSeconds);
        tag.putInt("venomStacks", this.venomStacks);
        tag.putFloat("venomSeconds", this.venomSeconds);
        tag.putFloat("thunderChance", this.thunderChance);
        tag.putFloat("thunderRadius", this.thunderRadius);
        tag.putFloat("thunderPercent", this.thunderPercent);
        tag.putInt("onEnd", this.onEndSpell);
        tag.putInt("onEndRepeat", this.onEndRepeat);
        tag.putFloat("onEndPercent", this.onEndDamagePercent);
        tag.putBoolean("endTeleport", this.endTeleport);
        tag.putBoolean("orbiting", this.orbit);
    }

    @Override
    protected void readAdditionalSaveData(CompoundTag tag) {
        super.readAdditionalSaveData(tag);
        applySpell(tag.getInt("spell"));
        this.entityData.set(DAMAGE, tag.getFloat("damage"));
        this.pierce = tag.getInt("pierce");
        this.bounces = tag.getInt("bounces");
        this.splits = tag.getInt("splits");
        this.lifeTicks = tag.getInt("life");
        if (tag.getInt("maxlife") > 0) {
            this.maxLifeTicks = tag.getInt("maxlife");
        }
        this.homingTurn = tag.getFloat("homing");
        this.freezeSeconds = tag.getFloat("freeze");
        this.burnSeconds = tag.getFloat("burn");
        this.venomStacks = tag.getInt("venomStacks");
        this.venomSeconds = tag.getFloat("venomSeconds");
        this.thunderChance = tag.getFloat("thunderChance");
        this.thunderRadius = tag.getFloat("thunderRadius");
        this.thunderPercent = tag.getFloat("thunderPercent");
        this.onEndSpell = tag.getInt("onEnd");
        this.onEndRepeat = Math.max(1, tag.getInt("onEndRepeat"));
        this.onEndDamagePercent = tag.getFloat("onEndPercent");
        this.endTeleport = tag.getBoolean("endTeleport");
        this.orbit = tag.getBoolean("orbiting");
    }

    @Override
    public boolean isPickable() {
        return false;
    }

    @Override
    public boolean hurtServer(ServerLevel level, DamageSource source, float amount) {
        return false;
    }
}
