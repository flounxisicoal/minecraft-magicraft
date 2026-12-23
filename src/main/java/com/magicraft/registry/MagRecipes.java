package com.magicraft.registry;

import com.magicraft.MagicraftMod;
import com.magicraft.recipe.SpellCraftRecipe;
import com.magicraft.recipe.SpellFusionRecipe;
import com.magicraft.recipe.WandSocketRecipe;
import net.minecraft.core.registries.Registries;
import net.minecraft.world.item.crafting.CustomRecipe;
import net.minecraft.world.item.crafting.RecipeSerializer;
import net.neoforged.neoforge.registries.DeferredHolder;
import net.neoforged.neoforge.registries.DeferredRegister;

/**
 * Recipe types for the two crafting-table routes into the spell system.
 *
 * <p>Both are {@code CustomRecipe}s: they take whole-grid decisions (counts, free sockets) that a
 * shaped or shapeless pattern cannot express, and {@code CustomRecipe.Serializer} already gives
 * them a category-only codec, so no per-rule data is needed in the json.</p>
 */
public final class MagRecipes {

    public static final DeferredRegister<RecipeSerializer<?>> SERIALIZERS =
            DeferredRegister.create(Registries.RECIPE_SERIALIZER, MagicraftMod.MOD_ID);

    /** Crystals + essence -> a random spell of the tier those counts pay for. */
    public static final DeferredHolder<RecipeSerializer<?>, RecipeSerializer<SpellCraftRecipe>> SPELL_CRAFT =
            SERIALIZERS.register("spell_craft", () -> new CustomRecipe.Serializer<>(SpellCraftRecipe::new));

    /** One wand + one spell -> the wand with that spell socketed. */
    public static final DeferredHolder<RecipeSerializer<?>, RecipeSerializer<WandSocketRecipe>> WAND_SOCKET =
            SERIALIZERS.register("wand_socket", () -> new CustomRecipe.Serializer<>(WandSocketRecipe::new));

    /** Two copies of one spell (or one copy plus a prototype) -> the next level of that spell. */
    public static final DeferredHolder<RecipeSerializer<?>, RecipeSerializer<SpellFusionRecipe>> SPELL_FUSION =
            SERIALIZERS.register("spell_fusion", () -> new CustomRecipe.Serializer<>(SpellFusionRecipe::new));

    private MagRecipes() {}
}
