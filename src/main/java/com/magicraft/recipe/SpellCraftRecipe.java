package com.magicraft.recipe;

import com.magicraft.data.SpellDef;
import com.magicraft.data.SpellDefs;
import com.magicraft.item.SpellItem;
import com.magicraft.registry.MagBlocks;
import com.magicraft.registry.MagItems;
import com.magicraft.registry.MagRecipes;
import net.minecraft.core.HolderLookup;
import net.minecraft.util.RandomSource;
import net.minecraft.world.item.ItemStack;
import net.minecraft.world.item.crafting.CraftingBookCategory;
import net.minecraft.world.item.crafting.CraftingInput;
import net.minecraft.world.item.crafting.CustomRecipe;
import net.minecraft.world.item.crafting.RecipeSerializer;
import net.minecraft.world.level.Level;

import java.util.ArrayList;
import java.util.List;

/**
 * The spell forge: mana crystals and essence pressed together yield one spell of the matching tier.
 *
 * <p>Magicraft hands spells out from shops and drops rather than from a fixed pattern, and 184
 * first-tier spells share the same ingredients, so the tier is decided by how much is in the grid
 * and one spell of that tier is drawn from the whole table. One recipe file then covers all 404
 * spells and keeps every one of them reachable in survival.</p>
 *
 * <p>Costs, in crystals/essence: 1/2 for tier 1, 3/4 for tier 2, 6/6 for tier 3. Anything else in
 * the grid means the grid is not a forge.</p>
 */
public class SpellCraftRecipe extends CustomRecipe {

    /** crystals, essence, tier — cheapest first. */
    private static final int[][] COSTS = {
            {1, 2, 1},
            {3, 4, 2},
            {6, 6, 3},
    };

    public SpellCraftRecipe(CraftingBookCategory category) {
        super(category);
    }

    @Override
    public boolean matches(CraftingInput input, Level level) {
        return costFor(input) != null;
    }

    @Override
    public ItemStack assemble(CraftingInput input, HolderLookup.Provider registries) {
        int[] cost = costFor(input);
        if (cost == null) {
            return ItemStack.EMPTY;
        }
        SpellDef spell = randomSpell(cost[2], RandomSource.create());
        return spell == null ? ItemStack.EMPTY : SpellItem.of(MagItems.SPELL.get(), spell.id());
    }

    @Override
    public RecipeSerializer<? extends CustomRecipe> getSerializer() {
        return MagRecipes.SPELL_CRAFT.get();
    }

    /**
     * The cost row this grid satisfies, or null.
     *
     * <p>Matching runs on every keystroke in a crafting grid, so this is a single pass: count the
     * two ingredients, reject anything else, then take the best tier the counts pay for.</p>
     */
    private static int[] costFor(CraftingInput input) {
        int crystals = 0;
        int essence = 0;
        for (int i = 0; i < input.size(); i++) {
            ItemStack stack = input.getItem(i);
            if (stack.isEmpty()) {
                continue;
            }
            if (stack.is(MagBlocks.SPELL_CRYSTAL.get())) {
                crystals += stack.getCount();
            } else if (stack.is(MagBlocks.SPELL_ESSENCE.get())) {
                essence += stack.getCount();
            } else {
                return null;
            }
        }
        int[] best = null;
        for (int[] cost : COSTS) {
            if (crystals >= cost[0] && essence >= cost[1]) {
                best = cost;
            }
        }
        return best;
    }

    /**
     * One spell of {@code tier}, drawn from the whole table.
     *
     * <p>Passives and enhancers are included on purpose: they cannot be cast alone, but they are
     * exactly what a wand wants in the sockets before a bolt, so skipping them would make half the
     * spell system unreachable.</p>
     */
    public static SpellDef randomSpell(int tier, RandomSource random) {
        List<SpellDef> pool = new ArrayList<>();
        for (SpellDef def : SpellDefs.all().values()) {
            if (def.level() == tier) {
                pool.add(def);
            }
        }
        if (pool.isEmpty()) {
            return null;
        }
        return pool.get(random.nextInt(pool.size()));
    }
}
