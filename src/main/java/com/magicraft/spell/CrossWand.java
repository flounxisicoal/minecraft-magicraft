package com.magicraft.spell;

import com.magicraft.data.SpellDef;
import com.magicraft.data.SpellDefs;
import com.magicraft.data.WandDef;
import com.magicraft.data.WandDefs;
import com.magicraft.entity.MagicBolt;
import com.magicraft.item.WandItem;
import com.magicraft.registry.MagComponents;
import net.minecraft.core.particles.ParticleTypes;
import net.minecraft.server.level.ServerLevel;
import net.minecraft.sounds.SoundEvents;
import net.minecraft.sounds.SoundSource;
import net.minecraft.world.entity.player.Player;
import net.minecraft.world.item.ItemStack;
import net.minecraft.world.phys.Vec3;

import java.util.List;

/**
 * The passives that reach across wands: 共鸣符文, 广域增幅 and 捕鱼叉.
 *
 * <p>These three are not modifiers of one wand; they change what the player's *other* wands do.
 * 共鸣符文 lets a second wand echo a cast, 广域增幅 broadcasts one spell to every wand carried and
 * 捕鱼叉 appends a linking harpoon to whatever the wand fires. All of them therefore hang off the
 * moment a wand finishes casting rather than off any single wand's own numbers.</p>
 */
public final class CrossWand {

    /** Set while a resonance cast is running so echoing wands cannot echo each other forever. */
    private static boolean echoing;

    private CrossWand() {}

    /**
     * Handles the cross-wand passives carried by wands other than the one that just fired.
     *
     * <p>Only the best row of each kind counts, and a wand never resonates with itself.</p>
     */
    public static void afterCast(ServerLevel level, Player caster, ItemStack fired, Vec3 aim) {
        if (echoing) {
            return;
        }
        for (int slot = 0; slot < caster.getInventory().getContainerSize(); slot++) {
            ItemStack stack = caster.getInventory().getItem(slot);
            if (stack == fired || !(stack.getItem() instanceof WandItem)) {
                continue;
            }
            com.magicraft.wand.WandData data = stack.get(MagComponents.WAND_DATA.get());
            if (data == null) {
                continue;
            }
            PassiveSet passives = PassiveSet.of(data.spells());
            SpellDef echo = best(passives, Behavior.P_ECHO);
            if (echo != null && level.random.nextFloat() * 100.0f < echo.float1()) {
                // 共鸣施法: the free-cast chance is rolled against the wand's own mana bill.
                boolean free = level.random.nextFloat() * 100.0f < echo.float2();
                resonanceCast(level, caster, stack, data, aim, free);
                continue;
            }
            SpellDef field = best(passives, Behavior.P_ALL_FIELD);
            if (field != null) {
                broadcast(level, caster, stack, data, field, aim);
            }
        }
    }

    /**
     * 捕鱼叉: adds a linking harpoon to a cast and raises how many enemies it can chain to.
     *
     * <p>The source row styles this as "harpoon capacity +3", i.e. the harpoon holds on to several
     * targets. Here it becomes a blade-styled bolt with that many chains.</p>
     */
    public static void fireHarpoon(ServerLevel level, Player caster, SpellDef harpoon, Vec3 aim, float damageScale) {
        // 扩容鱼叉刺 raises how many links the harpoon holds; 强力/火焰鱼叉刺 raise its damage.
        int capacity = Math.max(1, harpoon.int1() - 1)
                + com.magicraft.relic.RelicEffects.harpoonExtraCapacity(caster);
        float damage = Math.max(1.0f, harpoon.mcDamage() * damageScale)
                * (1.0f + com.magicraft.relic.RelicEffects.harpoonDamagePercent(caster) / 100.0f);
        MagicBolt bolt = new MagicBolt(level, caster, harpoon.id(),
                damage, aim, 0.75);
        bolt.setChains(capacity);
        bolt.setHarpoonTips(
                com.magicraft.relic.RelicEffects.harpoonPoison(caster),
                com.magicraft.relic.RelicEffects.harpoonFreezeSeconds(caster),
                com.magicraft.relic.RelicEffects.harpoonBurnShare(caster, false),
                false,
                com.magicraft.relic.RelicEffects.harpoonChainRadius(caster),
                com.magicraft.relic.RelicEffects.harpoonChainMultiplier(caster));
        bolt.setReturnsHome(com.magicraft.relic.RelicEffects.harpoonReturns(caster));
        bolt.setLifetime(Math.max(40, harpoon.mcDurationTicks() * 2));
        level.addFreshEntity(bolt);
        level.playSound(null, caster.getX(), caster.getY(), caster.getZ(),
                SoundEvents.TRIDENT_THROW.value(), SoundSource.PLAYERS, 0.5f, 1.5f);
    }

    /** Casts a wand's own spells as a resonance cast, optionally without paying for it. */
    private static void resonanceCast(ServerLevel level, Player caster, ItemStack stack,
                                     com.magicraft.wand.WandData data, Vec3 aim, boolean free) {
        WandDef def = WandDefs.get(stack.get(MagComponents.WAND_ID.get()));
        if (def == null) {
            return;
        }
        echoing = true;
        try {
            com.magicraft.wand.WandData paid = free ? data.withMana(def.maxMana()) : data;
            SpellCaster.CastResult result = SpellCaster.castWand(level, caster, def, paid, aim,
                    SpellCaster.isCreative(caster));
            if (result.cast()) {
                stack.set(MagComponents.WAND_DATA.get(),
                        free ? result.data().withMana(data.mana()) : result.data());
                level.sendParticles(ParticleTypes.ENCHANT,
                        caster.getX(), caster.getY() + 1.2, caster.getZ(), 12, 0.4, 0.3, 0.4, 0.1);
                level.playSound(null, caster.getX(), caster.getY(), caster.getZ(),
                        SoundEvents.AMETHYST_CLUSTER_BREAK, SoundSource.PLAYERS, 0.4f, 1.8f);
            }
        } finally {
            echoing = false;
        }
    }

    /**
     * 广域增幅: the first castable spell to the right of the field row is shared with every wand.
     *
     * <p>Broadcasting keeps the spell's own level but caps it at the field row's level, which is the
     * source rule for how far one wand's spell may be lent out.</p>
     */
    private static void broadcast(ServerLevel level, Player caster, ItemStack stack,
                                 com.magicraft.wand.WandData data, SpellDef field, Vec3 aim) {
        List<Integer> slots = data.spells();
        int at = slots.indexOf(field.id());
        SpellDef shared = null;
        for (int i = at < 0 ? 0 : at + 1; i < slots.size(); i++) {
            SpellDef candidate = SpellDefs.get(slots.get(i));
            if (candidate != null && candidate.isProjectile()
                    && candidate.behavior() != Behavior.P_ALL_FIELD) {
                shared = candidate;
                break;
            }
        }
        if (shared == null) {
            return;
        }
        while (shared.level() > field.level() && SpellDefs.get(shared.id() - 1) != null
                && SpellDefs.get(shared.id() - 1).level() == shared.level() - 1
                && SpellDefs.get(shared.id() - 1).behavior() == shared.behavior()) {
            shared = SpellDefs.get(shared.id() - 1);
        }
        echoing = true;
        try {
            SpellCaster.castAt(level, caster, caster.getEyePosition(), shared.id(), 1, 100.0f, aim);
        } finally {
            echoing = false;
        }
        level.sendParticles(ParticleTypes.ENCHANT,
                caster.getX(), caster.getY() + 1.0, caster.getZ(), 8, 0.6, 0.2, 0.6, 0.05);
    }

    private static SpellDef best(PassiveSet passives, Behavior behavior) {
        SpellDef found = null;
        for (SpellDef def : passives.all()) {
            if (def.behavior() == behavior && (found == null || def.level() > found.level())) {
                found = def;
            }
        }
        return found;
    }
}
