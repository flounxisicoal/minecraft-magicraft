package com.magicraft.spell;

import com.magicraft.data.SpellDef;
import com.magicraft.wand.WandData;
import com.magicraft.entity.MagicBolt;
import com.magicraft.item.WandItem;
import com.magicraft.registry.MagComponents;
import net.minecraft.core.particles.ParticleTypes;
import net.minecraft.server.level.ServerLevel;
import net.minecraft.server.level.ServerPlayer;
import net.minecraft.sounds.SoundEvents;
import net.minecraft.sounds.SoundSource;
import net.minecraft.world.entity.LivingEntity;
import net.minecraft.world.entity.player.Player;
import net.minecraft.world.item.ItemStack;
import net.minecraft.world.phys.AABB;
import net.minecraft.world.phys.Vec3;

import java.util.Map;
import java.util.UUID;
import java.util.concurrent.ConcurrentHashMap;

/**
 * The three 符文石 passives: they answer the wand's events instead of the wand's stats.
 *
 * <p>阿希尔 fires an extra slash on some hits, 纳依鲁 converts spent mana into bolts and 帕拉提
 * banks shockwaves on a timer. All three need the owner and a moment of the wand's life, which the
 * wand itself never sees, so they are driven from the bolt's hit path and from the cast's mana bill
 * via the static hooks below.</p>
 */
public final class RuneWards {

    /** 帕拉提符文石 stack state per player: banked charges and the tick the next one is due. */
    private static final Map<UUID, int[]> GREEN_CHARGES = new ConcurrentHashMap<>();
    private static final Map<UUID, Float> BLUE_DEBT = new ConcurrentHashMap<>();

    private RuneWards() {}

    /** Reads the rune rows out of every wand a player carries; the best row of each kind wins. */
    private static SpellDef rune(Player player, com.magicraft.spell.Behavior behavior) {
        SpellDef best = null;
        for (int i = 0; i < player.getInventory().getContainerSize(); i++) {
            ItemStack stack = player.getInventory().getItem(i);
            if (!(stack.getItem() instanceof WandItem)) {
                continue;
            }
            WandData data = stack.get(MagComponents.WAND_DATA.get());
            if (data == null) {
                continue;
            }
            for (int id : data.spells()) {
                SpellDef def = id == 0 ? null : com.magicraft.data.SpellDefs.get(id);
                if (def != null && def.behavior() == behavior) {
                    if (best == null || def.level() > best.level()) {
                        best = def;
                    }
                }
            }
        }
        return best;
    }

    /**
     * 阿希尔符文石: a spell that lands has a chance to also cut the target with a rune slash.
     *
     * <p>The slash is a thin extra hit rather than a second projectile, so it reads as a crit-like
     * spike and cannot chain through the bolt's pierce budget.</p>
     */
    public static void onSpellHit(LivingEntity victim, LivingEntity attacker, float amount) {
        if (!(attacker instanceof Player player) || !(victim.level() instanceof ServerLevel level)) {
            return;
        }
        SpellDef rune = rune(player, com.magicraft.spell.Behavior.P_RUNE_RED);
        if (rune == null || level.random.nextFloat() * 100.0f >= rune.float2()) {
            return;
        }
        float slash = Math.max(1.0f, amount * 0.5f);
        victim.hurtServer(level, level.damageSources().indirectMagic(attacker, attacker), slash);
        level.sendParticles(ParticleTypes.SWEEP_ATTACK,
                victim.getX(), victim.getY() + 1.0, victim.getZ(), 1, 0.0, 0.0, 0.0, 0.0);
        level.playSound(null, victim.getX(), victim.getY(), victim.getZ(),
                SoundEvents.PLAYER_ATTACK_SWEEP, SoundSource.PLAYERS, 0.6f, 1.6f);
    }

    /**
     * 纳依鲁符文石: mana spent by the wand is tracked and paid back as rune bolts.
     *
     * <p>The row's threshold is a running debt rather than a per-cast check: a cheap spell still
     * contributes, and several casts can add up to one volley.</p>
     */
    public static void onManaSpent(Player player, float mana) {
        if (mana <= 0.0f || !(player.level() instanceof ServerLevel level)) {
            return;
        }
        SpellDef rune = rune(player, com.magicraft.spell.Behavior.P_RUNE_BLUE);
        if (rune == null) {
            return;
        }
        float threshold = Math.max(1.0f, rune.float2());
        float debt = BLUE_DEBT.getOrDefault(player.getUUID(), 0.0f) + mana;
        if (debt < threshold) {
            BLUE_DEBT.put(player.getUUID(), debt);
            return;
        }
        BLUE_DEBT.put(player.getUUID(), debt - threshold);
        int bolts = Math.max(1, rune.int1());
        Vec3 look = player.getLookAngle();
        Vec3 origin = player.getEyePosition();
        for (int i = 0; i < bolts; i++) {
            double yaw = Math.toRadians((i - (bolts - 1) / 2.0) * 9.0);
            Vec3 dir = SpellCaster.rotate(look, yaw, 0.0);
            MagicBolt bolt = new MagicBolt(level, player, rune.id(), Math.max(2.0f, rune.float1() * 0.1f),
                    dir, 0.6);
            bolt.setPos(origin);
            bolt.setLifetime(60);
            level.addFreshEntity(bolt);
        }
        level.playSound(null, player.getX(), player.getY(), player.getZ(),
                SoundEvents.AMETHYST_BLOCK_RESONATE, SoundSource.PLAYERS, 0.5f, 1.7f);
    }

    /**
     * 帕拉提符文石: a shockwave charges on a timer and is spent the moment something comes close.
     *
     * <p>The trigger is proximity, not a hit, so it works as a defence against mobs that walk into
     * the caster. Charges are capped by the row's int1.</p>
     */
    public static void tick(ServerPlayer player) {
        SpellDef rune = rune(player, com.magicraft.spell.Behavior.P_RUNE_GREEN);
        if (rune == null) {
            return;
        }
        int cap = Math.max(1, rune.int1());
        int[] held = GREEN_CHARGES.computeIfAbsent(player.getUUID(), key -> new int[] {0, 0});
        if (held[1]++ >= Math.max(1, Math.round(rune.float2() * 20.0f)) && held[0] < cap) {
            held[1] = 0;
            held[0]++;
        }
        if (held[0] <= 0) {
            return;
        }
        double radius = Math.max(1.5, rune.radius());
        AABB area = player.getBoundingBox().inflate(radius);
        boolean any = false;
        for (LivingEntity target : player.level().getEntitiesOfClass(LivingEntity.class, area,
                e -> e != player && e.isAlive() && !(e instanceof Player))) {
            target.hurtServer(player.serverLevel(), player.damageSources().indirectMagic(player, player),
                    Math.max(1.0f, rune.float1() * 0.1f));
            target.push(0.0, 0.35, 0.0);
            any = true;
        }
        if (!any) {
            return;
        }
        held[0]--;
        player.serverLevel().sendParticles(ParticleTypes.SONIC_BOOM,
                player.getX(), player.getY() + 1.0, player.getZ(), 1, 0.0, 0.0, 0.0, 0.0);
        player.level().playSound(null, player.getX(), player.getY(), player.getZ(),
                SoundEvents.WARDEN_SONIC_BOOM, SoundSource.PLAYERS, 0.35f, 1.9f);
    }

    /** Clears the per-player state when a player leaves so the maps cannot grow forever. */
    public static void forget(UUID playerId) {
        GREEN_CHARGES.remove(playerId);
        BLUE_DEBT.remove(playerId);
    }
}
