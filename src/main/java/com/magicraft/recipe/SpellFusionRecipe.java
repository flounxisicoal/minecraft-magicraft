package com.magicraft.recipe;

import com.magicraft.data.SpellDef;
import com.magicraft.data.SpellDefs;
import com.magicraft.item.SpellItem;
import com.magicraft.registry.MagItems;
import com.magicraft.registry.MagRecipes;
import net.minecraft.core.HolderLookup;
import net.minecraft.world.item.ItemStack;
import net.minecraft.world.item.crafting.CraftingBookCategory;
import net.minecraft.world.item.crafting.CraftingInput;
import net.minecraft.world.item.crafting.CustomRecipe;
import net.minecraft.world.item.crafting.RecipeSerializer;
import net.minecraft.world.level.Level;

import java.util.ArrayList;
import java.util.List;

/**
 * Spell fusion: two copies of the same spell press together into the next level of that spell.
 *
 * <p>The source game upgrades a spell by feeding it another copy, and 法术原胚 exists precisely to
 * stand in for "any spell of my level" so a player without a duplicate still has a route up. Both
 * are the same decision here: the grid must hold exactly two spells that are either identical or one
 * of them a prototype of the right level, plus the essence that pays for the work.</p>
 *
 * <p>Splitting this out from {@link SpellCraftRecipe} matters because the two would otherwise
 * overlap: crystal+essence is a lottery, duplicate+essence is a guaranteed upgrade, and the second is
 * the only way a level-3 row can be reached from level-2 ones.</p>
 */
public class SpellFusionRecipe extends CustomRecipe {

    /** Essence that pays for one fusion; the tier does not change it. */
    private static final int ESSENCE_COST = 4;

    public SpellFusionRecipe(CraftingBookCategory category) {
        super(category);
    }

    @Override
    public boolean matches(CraftingInput input, Level level) {
        return plan(input) != null;
    }

    @Override
    public ItemStack assemble(CraftingInput input, HolderLookup.Provider registries) {
        Plan plan = plan(input);
        if (plan == null) {
            return ItemStack.EMPTY;
        }
        SpellDef next = upgraded(plan.spell);
        return next == plan.spell ? ItemStack.EMPTY : SpellItem.of(MagItems.SPELL.get(), next.id());
    }

    @Override
    public RecipeSerializer<? extends CustomRecipe> getSerializer() {
        return MagRecipes.SPELL_FUSION.get();
    }

    /**
     * The spell this grid would upgrade, or null when the grid is not a fusion.
     *
     * <p>One pass over the grid, because this runs against every keystroke: collect the spells, keep
     * the prototypes apart, then require either two equal spells or one spell plus a prototype.</p>
     */
    private static Plan plan(CraftingInput input) {
        List<SpellDef> spells = new ArrayList<>();
        int prototypes = 0;
        int essence = 0;
        for (int i = 0; i < input.size(); i++) {
            ItemStack stack = input.getItem(i);
            if (stack.isEmpty()) {
                continue;
            }
            if (!(stack.getItem() instanceof SpellItem)) {
                if (stack.is(com.magicraft.registry.MagBlocks.SPELL_ESSENCE.get())) {
                    essence += stack.getCount();
                    continue;
                }
                return null;
            }
            SpellDef def = SpellDefs.get(SpellItem.spellId(stack));
            if (def == null) {
                return null;
            }
            if (isPrototype(def)) {
                prototypes += stack.getCount();
            } else {
                spells.add(def);
            }
        }
        if (essence < ESSENCE_COST || upgraded(spells.isEmpty() ? null : spells.get(0)) == null) {
            return null;
        }
        if (spells.size() == 1) {
            // One named spell plus at least one prototype of any level: the prototype is the duplicate.
            SpellDef target = spells.get(0);
            return prototypes >= 1 && upgraded(target) != target ? new Plan(target) : null;
        }
        if (spells.size() == 2 && spells.get(0).id() == spells.get(1).id()) {
            SpellDef target = spells.get(0);
            return upgraded(target) != target ? new Plan(target) : null;
        }
        return null;
    }

    /** 法术原胚 stands in for any spell of its own level, which is what makes it a material. */
    private static boolean isPrototype(SpellDef def) {
        return def.behavior() == com.magicraft.spell.Behavior.P_EMBRYO;
    }

    /**
     * The next-level row of the same spell, or null.
     *
     * <p>Ids are laid out per family with the level as the last digit, but the table is not dense, so
     * the row only counts when the neighbour agrees on behaviour and name — the same test
     * {@code SpellCaster.upgraded} uses before it casts a higher level.</p>
     */
    static SpellDef upgraded(SpellDef def) {
        if (def == null || def.level() >= 3) {
            return null;
        }
        SpellDef next = SpellDefs.get(def.id() + 1);
        if (next == null || next.level() != def.level() + 1 || next.behavior() != def.behavior()) {
            return null;
        }
        return next.nameZh().equals(def.nameZh()) ? next : null;
    }

    private record Plan(SpellDef spell) {}
}
