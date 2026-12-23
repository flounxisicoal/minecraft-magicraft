package com.magicraft.loot;

import java.util.ArrayList;
import java.util.List;

import com.magicraft.data.SpellDefs;
import com.magicraft.item.SpellItem;
import com.magicraft.mob.MagicMonster;
import com.magicraft.mob.MonsterDef;
import com.magicraft.registry.MagBlocks;
import com.magicraft.registry.MagItems;
import net.minecraft.server.level.ServerLevel;
import net.minecraft.util.RandomSource;
import net.minecraft.world.item.ItemStack;
import net.minecraft.world.item.Items;

/**
 * What a monster of the roster leaves behind when it dies.
 *
 * <p>A roster monster is not a vanilla mob: it has no loot table of its own, because its identity is
 * a row of data rather than an entity type. So the drop is computed from the row that the body was
 * playing — the same row that gave it its health, its look and its behaviour. That keeps the port's
 * single-source-of-truth rule: retune a row and its drops follow.</p>
 *
 * <p>The drops answer one question the source game never asks, because it has no materials: how
 * does a survivor in a dungeon refill their mana? Magicraft's monsters drop gold and the player buys
 * crystals; here every body drops a little crystal, elites drop essence, and a boss drops both plus
 * a spell — so a fight always pays a fraction of a cast and a boss pays a new ability.</p>
 */
public final class MonsterLoot {

    /** Roughly one crystal per two hearts of the body's health, plus a random half. */
    private static final float CRYSTALS_PER_HEART = 0.5f;

    private MonsterLoot() {}

    /**
     * Adds this body's drops to the loot it is about to generate.
     *
     * <p>Called from the entity's own death path so the drops sit in the same place vanilla would
     * have put a loot table's, and so an entity that dies to a fall, a fire or a player gets the
     * same reward.</p>
     */
    public static void drop(ServerLevel level, MagicMonster body, RandomSource random) {
        for (ItemStack stack : roll(body.def(), body.isMinion(), random)) {
            body.spawnAtLocation(level, stack);
        }
    }

    /**
     * The stacks one body pays, as data.
     *
     * <p>Split out of {@link #drop} so the drop table can be checked without a world: an item a
     * body spawns during its death tick lands in the level's pending-entity queue and only becomes
     * a live entity on the next tick, which makes copy-paste counting inside the same tick read as
     * zero. Pure data has no such timing, and the spawn loop above stays a one-liner.</p>
     *
     * @param row     the roster row the body was playing, or null for an unassigned body
     * @param minion  whether the body was summoned by another monster
     */
    public static List<ItemStack> roll(MonsterDef row, boolean minion, RandomSource random) {
        List<ItemStack> out = new ArrayList<>(4);
        // Minions are summoned bodies, not roster encounters: paying for them would turn a
        // summoner boss into a crystal farm.
        if (minion) {
            return out;
        }

        int hearts = row == null ? 4 : Math.max(2, Math.round(row.mcHealth()));
        int crystals = Math.max(1, Math.round(hearts * CRYSTALS_PER_HEART)) + random.nextInt(2);
        out.add(new ItemStack(MagBlocks.SPELL_CRYSTAL.get(), crystals));

        // Essence is the crafting half of the economy; every tenth body or so carries some.
        if (random.nextFloat() < 0.18f) {
            out.add(new ItemStack(MagBlocks.SPELL_ESSENCE.get(), 1 + random.nextInt(2)));
        }

        if (row == null) {
            return out;
        }
        if (row.isElite() || row.isBoss()) {
            out.add(new ItemStack(MagBlocks.SPELL_ESSENCE.get(), 2 + random.nextInt(3)));
            out.add(new ItemStack(Items.EXPERIENCE_BOTTLE, 1 + random.nextInt(3)));
        }
        if (row.isBoss()) {
            // A boss is the only place a spell drops off a body rather than out of a chest, which
            // makes hunting the named monsters worthwhile even after the chapter gate is open.
            int spell = bossSpell(row, random);
            if (spell != 0) {
                out.add(SpellItem.of(MagItems.SPELL.get(), spell));
            }
        }
        return out;
    }

    /**
     * A spell that belongs to the boss's own chapter, or 0 when the chapter has none.
     *
     * <p>Reusing {@link DungeonLoot} keeps the two reward paths on one tier scale: a player who
     * farms bosses and a player who opens chests end up in the same progression.</p>
     */
    private static int bossSpell(MonsterDef row, RandomSource random) {
        int tier = Math.max(1, Math.min(3, (row.chapter() + 1) / 2));
        int id = DungeonLoot.pickSpell(tier, random);
        if (id != 0 && SpellDefs.get(id) == null) {
            return 0;
        }
        return id;
    }
}
