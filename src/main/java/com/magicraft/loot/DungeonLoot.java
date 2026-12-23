package com.magicraft.loot;

import com.magicraft.data.RelicDef;
import com.magicraft.data.RelicDefs;
import com.magicraft.data.SpellDef;
import com.magicraft.data.SpellDefs;
import com.magicraft.data.WandDefs;
import com.magicraft.dim.DungeonGrid;
import com.magicraft.item.RelicItem;
import com.magicraft.item.SpellItem;
import com.magicraft.item.WandItem;
import com.magicraft.registry.MagBlocks;
import com.magicraft.registry.MagItems;
import java.util.ArrayList;
import java.util.List;
import net.minecraft.server.level.ServerLevel;
import net.minecraft.util.RandomSource;
import net.minecraft.world.item.ItemStack;
import net.minecraft.world.item.Items;
import net.minecraft.world.level.block.entity.ChestBlockEntity;

/**
 * What a cleared dungeon room pays out.
 *
 * <p>This is the port's answer to Magicraft's shop: the source game sells wands, spells and relics
 * for gold between floors, and a port with no shop has to hand them out somewhere or the three
 * tables are unreachable in survival. Shops become rooms — clear one, open the chest — so the
 * dungeon's difficulty curve is also the equipment curve.</p>
 *
 * <p>Gear comes in three tiers, keyed to the chapter the room sits in rather than to the player's
 * progress: chapter 1 hands out tier-1 spells because that is what a chapter-1 monster can be
 * fought with, and the ring index is already imprinted on the floor the player is standing on.
 * Gradient scrolls are the deliberate exception — they are flat-rate utility and appear at any
 * depth.</p>
 *
 * <p>Relics skip the tier system on purpose. There are 121 of them and {@code maxCount} already
 * encodes how rare each is, so the reward maths reuses {@link RelicLootModifier#rollRelic} instead
 * of inventing a second rarity scale that could disagree with the overworld drops.</p>
 */
public final class DungeonLoot {

    /** Spell ids at or above this are monster-only projectiles, never player gear. */
    private static final int MONSTER_SPELL_FLOOR = 90000;

    /** Chapters per spell tier: 1-2, 3-4, 5-6. */
    private static final int CHAPTERS_PER_TIER = 2;

    private DungeonLoot() {}

    /**
     * Fills a room's chest according to what the room asked of the player.
     *
     * <p>The chest is overwritten rather than appended: a room pays out exactly once, and the
     * caller has already decided that this is that moment.</p>
     */
    public static void fill(ServerLevel level, ChestBlockEntity chest, DungeonGrid.Kind kind, int chapter) {
        RandomSource random = level.getRandom();
        // A chest has 27 slots; the layout below walks them and stops when out of stacks.
        int slot = 0;
        slot = put(chest, slot, crystals(chapter, random));

        for (ItemStack stack : gear(kind, chapter, random)) {
            slot = put(chest, slot, stack);
        }
        chest.setChanged();
    }

    /** Puts a stack in the next slot, returning the slot after it. */
    private static int put(ChestBlockEntity chest, int slot, ItemStack stack) {
        if (slot < chest.getContainerSize() && !stack.isEmpty()) {
            chest.setItem(slot, stack);
            return slot + 1;
        }
        return slot;
    }

    /**
     * Mana crystals, the currency every cast spends.
     *
     * <p>Depth pays: a chapter-1 room gives a few crystals and a chapter-6 room several times that,
     * because the wands found at that depth cost proportionally more per cast. Essence rides along
     * as the filler, exactly as it does in the crafting recipes.</p>
     */
    private static ItemStack crystals(int chapter, RandomSource random) {
        int base = 2 + chapter * 2;
        int amount = base + random.nextInt(base + 1);
        return new ItemStack(MagBlocks.SPELL_CRYSTAL.get(), amount);
    }

    /**
     * The non-currency half of a chest: spells, wands, relics and experience.
     *
     * <p>The grade of the room decides how many rolls there are, not how good each roll is — an
     * elite room that dropped a better class of spell than a boss would make clearing optional.
     * Quality stays pinned to the chapter, so the player who wants better gear has to go deeper
     * rather than farm the same room.</p>
     */
    private static List<ItemStack> gear(DungeonGrid.Kind kind, int chapter, RandomSource random) {
        List<ItemStack> out = new ArrayList<>();
        int tier = tierOf(chapter);

        int spellRolls = switch (kind) {
            case BOSS -> 2;
            case ELITE, TREASURE -> 1;
            default -> random.nextInt(3) == 0 ? 1 : 0;
        };
        for (int i = 0; i < spellRolls; i++) {
            int id = pickSpell(tier, random);
            if (id != 0) {
                out.add(SpellItem.of(MagItems.SPELL.get(), id));
            }
        }

        // Wands are the rarer half of the pair: one wand should last several chapters, so a room
        // offers one about a third of the time and a boss always does.
        double wandChance = kind == DungeonGrid.Kind.BOSS ? 1.0 : 0.3;
        if (random.nextDouble() < wandChance) {
            int id = pickWand(tier, random);
            if (id != 0) {
                out.add(WandItem.create(MagItems.WAND.get(), id));
            }
        }

        // A relic is the room's trophy. Bosses guarantee one; everything else is a coin flip on a
        // boss's odds, which keeps relics meaningful without starving a player who avoids bosses.
        double relicChance = kind == DungeonGrid.Kind.BOSS ? 1.0 : 0.45;
        if (random.nextDouble() < relicChance) {
            int id = RelicLootModifier.rollRelic(random);
            if (id != 0) {
                out.add(RelicItem.of(MagItems.RELIC.get(), id));
            }
        }

        // Experience pays for the enchanting-free half of the economy: it is how a player levels
        // while the dungeon keeps them away from ores and mobs.
        if (kind == DungeonGrid.Kind.BOSS || random.nextDouble() < 0.5) {
            out.add(new ItemStack(Items.EXPERIENCE_BOTTLE, 2 + random.nextInt(4)));
        }
        if (kind == DungeonGrid.Kind.TREASURE) {
            // A treasure room is a detour, so it pays in materials rather than gear the player
            // would have earned by fighting.
            out.add(new ItemStack(MagBlocks.SPELL_ESSENCE.get(), 4 + random.nextInt(8)));
        }
        return out;
    }

    /** Which gear tier a chapter's rooms hold. */
    private static int tierOf(int chapter) {
        return Math.max(1, Math.min(3, (chapter + CHAPTERS_PER_TIER - 1) / CHAPTERS_PER_TIER));
    }

    /**
     * One spell from a tier, or 0 when the tier is empty.
     *
     * <p>A spell's tier is its own level, so the table does not need a second per-row axis: a
     * level-1 Magic Bullet is a tier-1 spell wherever it appears.</p>
     */
    public static int pickSpell(int tier, RandomSource random) {
        List<Integer> pool = spells(tier);
        if (pool.isEmpty()) {
            pool = spells(tier > 1 ? tier - 1 : tier + 1);
        }
        if (pool.isEmpty()) {
            return 0;
        }
        return pool.get(random.nextInt(pool.size()));
    }

    /** One wand from a tier, or 0 when the tier is empty. */
    public static int pickWand(int tier, RandomSource random) {
        List<Integer> pool = wands(tier);
        if (pool.isEmpty()) {
            pool = wands(1);
        }
        if (pool.isEmpty()) {
            return 0;
        }
        return pool.get(random.nextInt(pool.size()));
    }

    /** Spell ids whose level puts them in this tier. Cached: the table never changes at runtime. */
    private static List<Integer> spells(int tier) {
        return SpellTiers.of(tier);
    }

    private static List<Integer> wands(int tier) {
        return WandTiers.of(tier);
    }

    /** Lazily-built spell pool per tier, filtered to rows a player can actually hold. */
    private static final class SpellTiers {
        private static final List<List<Integer>> TIERS = new ArrayList<>();

        static synchronized List<Integer> of(int tier) {
            if (TIERS.isEmpty()) {
                for (int i = 0; i < 3; i++) {
                    TIERS.add(new ArrayList<>());
                }
                for (SpellDef def : SpellDefs.all().values()) {
                    if (def.id() >= MONSTER_SPELL_FLOOR) {
                        // Boss and monster projectile rows look like spells but are ammo.
                        continue;
                    }
                    int level = Math.max(1, Math.min(3, def.level()));
                    TIERS.get(level - 1).add(def.id());
                }
            }
            return TIERS.get(Math.max(0, Math.min(2, tier - 1)));
        }
    }

    /**
     * Wand pool per tier, cut by the wand's own slot count.
     *
     * <p>The wand table has no level column, but slot count is the same axis from the other side:
     * a two-slot wand cannot hold a late-game build, so it belongs to the shallow rooms and the
     * big-slot wands belong below.</p>
     */
    private static final class WandTiers {
        private static final List<List<Integer>> TIERS = new ArrayList<>();

        static synchronized List<Integer> of(int tier) {
            if (TIERS.isEmpty()) {
                for (int i = 0; i < 3; i++) {
                    TIERS.add(new ArrayList<>());
                }
                var all = WandDefs.all();
                int min = Integer.MAX_VALUE;
                int max = Integer.MIN_VALUE;
                for (var def : all.values()) {
                    min = Math.min(min, def.slotCount());
                    max = Math.max(max, def.slotCount());
                }
                if (max < min) {
                    return List.of();
                }
                int span = Math.max(1, max - min + 1);
                for (var def : all.values()) {
                    int band = 1 + (def.slotCount() - min) * 3 / span;
                    TIERS.get(Math.max(0, Math.min(2, band - 1))).add(def.id());
                }
            }
            return TIERS.get(Math.max(0, Math.min(2, tier - 1)));
        }
    }
}
