package com.magicraft.registry;

import com.magicraft.MagicraftMod;
import com.magicraft.dim.DungeonChunkGenerator;
import net.minecraft.core.registries.Registries;
import net.minecraft.world.level.chunk.ChunkGenerator;
import net.neoforged.neoforge.registries.DeferredHolder;
import net.neoforged.neoforge.registries.DeferredRegister;

/**
 * The chunk generator the dungeon dimension names in its data file.
 *
 * <p>A dimension's JSON stores a reference to its generator by id, so the generator has to exist in
 * the registry before the level is created — otherwise the world fails to load with a message
 * about an unknown generator rather than about this class.</p>
 */
public final class MagChunkGenerators {

    public static final DeferredRegister<com.mojang.serialization.MapCodec<? extends ChunkGenerator>> CODECS =
            DeferredRegister.create(Registries.CHUNK_GENERATOR, MagicraftMod.MOD_ID);

    public static final DeferredHolder<com.mojang.serialization.MapCodec<? extends ChunkGenerator>,
            com.mojang.serialization.MapCodec<? extends ChunkGenerator>> DUNGEON =
            CODECS.register("dungeon", () -> DungeonChunkGenerator.CODEC);

    private MagChunkGenerators() {}
}
