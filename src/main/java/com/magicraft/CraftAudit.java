package com.magicraft;

import com.magicraft.data.SpellDef;
import com.magicraft.data.SpellDefs;
import com.magicraft.item.SpellItem;
import com.magicraft.registry.MagBlocks;
import com.magicraft.registry.MagItems;
import com.magicraft.registry.MagRecipes;
import net.minecraft.core.NonNullList;
import net.minecraft.server.MinecraftServer;
import net.minecraft.world.item.ItemStack;
import net.minecraft.world.item.crafting.CraftingInput;
import net.minecraft.world.item.crafting.RecipeHolder;
import net.minecraft.world.item.crafting.RecipeType;
import net.minecraft.world.level.Level;

import java.util.ArrayList;
import java.util.List;

/**
 * Runs the spell crafting rules the way a player would, instead of trusting the json to be right.
 *
 * <p>A custom recipe that never matches and one that matches everything both compile; the only way to
 * tell them apart is to build grids and ask the recipe manager which of them it accepts. This pass
 * covers the whole survival route through spells: the tier lottery, the duplicate fusion, and the
 * prototype shortcut 法术原胚 exists for.</p>
 */
final class CraftAudit {

    private CraftAudit() {}

    static void append(MinecraftServer server, List<String> lines) {
        lines.add("== 合成 ==");
        Level level = server.overworld();
        List<String> failures = new ArrayList<>();

        // The lottery: one crystal and two essence is the cheapest tier-1 grid.
        check(server, level, lines, failures, "水晶抽奖 T1",
                grid(stack(MagBlocks.SPELL_CRYSTAL.get(), 1), stack(MagBlocks.SPELL_ESSENCE.get(), 2)), 1);
        check(server, level, lines, failures, "水晶抽奖 T2",
                grid(stack(MagBlocks.SPELL_CRYSTAL.get(), 3), stack(MagBlocks.SPELL_ESSENCE.get(), 4)), 2);
        check(server, level, lines, failures, "水晶抽奖 T3",
                grid(stack(MagBlocks.SPELL_CRYSTAL.get(), 6), stack(MagBlocks.SPELL_ESSENCE.get(), 6)), 3);

        // Fusion: two copies of the same spell must yield exactly its next level. The pair is found
        // by shape rather than by a hard-coded id, because the table's ids are per family (10011 is
        // 魔法弹 L1, 10012 its L2) and a fixture written against a guessed id proves nothing.
        SpellDef base = null;
        SpellDef upgraded = null;
        for (SpellDef def : SpellDefs.all().values()) {
            if (def.level() != 1 || !def.isProjectile()) {
                continue;
            }
            SpellDef next = SpellDefs.get(def.id() + 1);
            if (next != null && next.level() == 2 && next.behavior() == def.behavior()
                    && next.nameZh().equals(def.nameZh())) {
                base = def;
                upgraded = next;
                break;
            }
        }
        if (base != null && upgraded != null) {
            ItemStack fused = craft(server, level, grid(spell(base), spell(base),
                    stack(MagBlocks.SPELL_ESSENCE.get(), 4)));
            boolean ok = fused != null && fused.getItem() instanceof SpellItem
                    && SpellItem.spellId(fused) == upgraded.id();
            lines.add((ok ? "PASS " : "FAIL ") + "法术融合 " + base.nameZh() + " -> " + upgraded.nameZh()
                    + (fused == null ? " (无结果)" : ""));
            if (!ok) {
                failures.add("fusion:" + base.id());
            }
        } else {
            lines.add("FAIL 法术融合 找不到 1001/1002 行");
            failures.add("fusion:rows");
        }

        // 法术原胚 stands in for the duplicate, so one copy plus a prototype is a legal fusion.
        SpellDef embryo = null;
        for (SpellDef def : SpellDefs.all().values()) {
            if (def.behavior() == com.magicraft.spell.Behavior.P_EMBRYO && def.level() == (base == null ? 1 : base.level())) {
                embryo = def;
                break;
            }
        }
        if (base != null && upgraded != null && embryo != null) {
            ItemStack fused = craft(server, level, grid(spell(base), spell(embryo),
                    stack(MagBlocks.SPELL_ESSENCE.get(), 4)));
            boolean ok = fused != null && fused.getItem() instanceof SpellItem
                    && SpellItem.spellId(fused) == upgraded.id();
            lines.add((ok ? "PASS " : "FAIL ") + "法术原胚替代融合");
            if (!ok) {
                failures.add("fusion:embryo");
            }
        }

        // A grid of two different spells must not fuse: that would be a free upgrade for anything.
        SpellDef other = null;
        for (SpellDef def : SpellDefs.all().values()) {
            if (def.isProjectile() && def.level() == 1 && (base == null || def.behavior() != base.behavior())) {
                other = def;
                break;
            }
        }
        if (base != null && other != null) {
            ItemStack fused = craft(server, level, grid(spell(base), spell(other),
                    stack(MagBlocks.SPELL_ESSENCE.get(), 4)));
            boolean ok = fused == null;
            lines.add((ok ? "PASS " : "FAIL ") + "不同法术不融合");
            if (!ok) {
                failures.add("fusion:mismatch");
            }
        }

        lines.add(failures.isEmpty() ? "合成 结论: 全部可用" : "合成 结论: FAIL " + String.join(",", failures));
    }

    private static void check(MinecraftServer server, Level level, List<String> lines, List<String> failures,
                              String label, CraftingInput input, int expectedTier) {
        ItemStack made = craft(server, level, input);
        SpellDef def = made != null && made.getItem() instanceof SpellItem
                ? SpellDefs.get(SpellItem.spellId(made)) : null;
        boolean ok = def != null && def.level() == expectedTier;
        lines.add((ok ? "PASS " : "FAIL ") + label + (def == null ? " (无结果)" : " -> " + def.nameZh()));
        if (!ok) {
            failures.add(label);
        }
    }

    /**
     * Assembles the spell this grid makes, or null when no spell recipe matches.
     *
     * <p>Walks the loaded recipes rather than going through {@code getRecipeFor}, because the point
     * of this pass is to see which of *our* serializers claim the grid — a vanilla recipe matching
     * the same item counts as a collision, not a hit, so the filter has to be ours either way.</p>
     */
    private static ItemStack craft(MinecraftServer server, Level level, CraftingInput input) {
        for (RecipeHolder<?> holder : server.getRecipeManager().getRecipes()) {
            if (holder.value().getType() != RecipeType.CRAFTING) {
                continue;
            }
            if (holder.value().getSerializer() != MagRecipes.SPELL_CRAFT.get()
                    && holder.value().getSerializer() != MagRecipes.SPELL_FUSION.get()) {
                continue;
            }
            // Both of our serializers are crafting-table recipes, so the cast is a formality of the
            // wildcard the recipe manager hands back, not a guess about the type.
            net.minecraft.world.item.crafting.Recipe<CraftingInput> recipe = asCrafting(holder.value());
            if (recipe.matches(input, level)) {
                return recipe.assemble(input, server.registryAccess());
            }
        }
        return null;
    }

    @SuppressWarnings("unchecked")
    private static net.minecraft.world.item.crafting.Recipe<CraftingInput> asCrafting(
            net.minecraft.world.item.crafting.Recipe<?> recipe) {
        return (net.minecraft.world.item.crafting.Recipe<CraftingInput>) recipe;
    }

    private static ItemStack spell(SpellDef def) {
        return SpellItem.of(MagItems.SPELL.get(), def.id());
    }

    private static ItemStack stack(net.minecraft.world.level.ItemLike item, int count) {
        return new ItemStack(item, count);
    }

    /** A 3x3 grid filled from the top-left, which is how a player lays these out. */
    private static CraftingInput grid(ItemStack... items) {
        NonNullList<ItemStack> list = NonNullList.withSize(9, ItemStack.EMPTY);
        for (int i = 0; i < items.length && i < 9; i++) {
            list.set(i, items[i]);
        }
        return CraftingInput.of(3, 3, list);
    }
}
