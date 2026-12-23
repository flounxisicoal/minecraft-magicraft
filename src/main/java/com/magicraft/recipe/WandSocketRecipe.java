package com.magicraft.recipe;

import com.magicraft.data.WandDef;
import com.magicraft.item.SpellItem;
import com.magicraft.item.WandItem;
import com.magicraft.registry.MagComponents;
import com.magicraft.registry.MagRecipes;
import com.magicraft.wand.WandData;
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
 * 镶嵌: pressing a spell item into a wand sockets it in the first free, unlocked socket.
 *
 * <p>The wand screen does this by drag and drop, which needs the wand in hand; this recipe is the
 * crafting-table route so a wand can be assembled from looted spells without opening the screen.
 * Pulling a spell back out (拆卸) is the screen's job, because a recipe can only return one stack
 * and the player wants both the wand and the spell.</p>
 */
public class WandSocketRecipe extends CustomRecipe {

    public WandSocketRecipe(CraftingBookCategory category) {
        super(category);
    }

    @Override
    public boolean matches(CraftingInput input, Level level) {
        return socketed(input) != null;
    }

    @Override
    public ItemStack assemble(CraftingInput input, HolderLookup.Provider registries) {
        ItemStack[] pair = socketed(input);
        if (pair == null) {
            return ItemStack.EMPTY;
        }
        ItemStack wand = pair[0].copy();
        WandDef def = WandItem.wandDef(wand);
        WandData data = wand.get(MagComponents.WAND_DATA.get());
        if (data == null) {
            data = WandData.empty(def.slotCount(), def.maxMana());
        }
        int spellId = SpellItem.spellId(pair[1]);
        int free = freeSlot(def, data);
        if (free < 0) {
            return ItemStack.EMPTY;
        }
        wand.set(MagComponents.WAND_DATA.get(), data.withSpell(free, spellId));
        return wand;
    }

    @Override
    public RecipeSerializer<? extends CustomRecipe> getSerializer() {
        return MagRecipes.WAND_SOCKET.get();
    }

    /** First unlocked, empty socket, or -1 when the wand is full. */
    private static int freeSlot(WandDef def, WandData data) {
        int slots = data.slotCount();
        for (int i = 0; i < slots; i++) {
            if (!def.isSlotLocked(i) && data.spellAt(i) == 0) {
                return i;
            }
        }
        return -1;
    }

    /**
     * The wand and spell stacks when the grid holds exactly one of each and the wand still has room.
     *
     * <p>A wand that cannot take the spell must not match at all, otherwise the grid would swallow
     * the spell and produce nothing.</p>
     */
    private static ItemStack[] socketed(CraftingInput input) {
        ItemStack wand = null;
        ItemStack spell = null;
        for (int i = 0; i < input.size(); i++) {
            ItemStack stack = input.getItem(i);
            if (stack.isEmpty()) {
                continue;
            }
            if (stack.getItem() instanceof WandItem && wand == null && stack.getCount() == 1) {
                wand = stack;
            } else if (stack.getItem() instanceof SpellItem && spell == null && stack.getCount() == 1) {
                spell = stack;
            } else {
                return null;
            }
        }
        if (wand == null || spell == null) {
            return null;
        }
        int spellId = SpellItem.spellId(spell);
        if (spellId == 0) {
            return null;
        }
        WandDef def = WandItem.wandDef(wand);
        WandData data = wand.get(MagComponents.WAND_DATA.get());
        if (data == null) {
            data = WandData.empty(def.slotCount(), def.maxMana());
        }
        // Already socketed or no room: the grid must not match, or the spell would vanish.
        List<Integer> held = new ArrayList<>();
        for (int i = 0; i < data.slotCount(); i++) {
            held.add(data.spellAt(i));
        }
        if (held.contains(spellId) || freeSlot(def, data) < 0) {
            return null;
        }
        return new ItemStack[] {wand, spell};
    }
}
