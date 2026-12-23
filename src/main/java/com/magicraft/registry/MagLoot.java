package com.magicraft.registry;

import com.magicraft.MagicraftMod;
import com.magicraft.loot.RelicLootModifier;
import com.mojang.serialization.MapCodec;
import net.neoforged.neoforge.common.loot.IGlobalLootModifier;
import net.neoforged.neoforge.registries.DeferredHolder;
import net.neoforged.neoforge.registries.DeferredRegister;
import net.neoforged.neoforge.registries.NeoForgeRegistries;

/**
 * NeoForge-level registries that are not part of the item or block world.
 *
 * <p>The relic drop hook lives here rather than in {@link MagRecipes} because it is registered
 * against a NeoForge registry: the table is what the game consults while looting, so this is the
 * only place a survival player can meet a relic without a shop.</p>
 */
public final class MagLoot {

    public static final DeferredRegister<MapCodec<? extends IGlobalLootModifier>> SERIALIZERS =
            DeferredRegister.create(NeoForgeRegistries.Keys.GLOBAL_LOOT_MODIFIER_SERIALIZERS, MagicraftMod.MOD_ID);

    /** Drops relics from ordinary monster loot, at a rate that makes them a find, not a tax. */
    public static final DeferredHolder<MapCodec<? extends IGlobalLootModifier>, MapCodec<RelicLootModifier>> RELIC_DROP =
            SERIALIZERS.register("relic_drop", () -> RelicLootModifier.CODEC);

    private MagLoot() {}
}
