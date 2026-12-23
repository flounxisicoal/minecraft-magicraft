package com.magicraft.dim;

import com.magicraft.MagicraftMod;
import net.minecraft.core.registries.Registries;
import net.minecraft.resources.ResourceKey;
import net.minecraft.world.level.Level;
import net.minecraft.world.level.dimension.DimensionType;

/**
 * The dimension keys. Datapack files name these exactly, so they live in one place instead of being
 * spelled out as strings wherever a level is looked up.
 */
public final class MagDimensions {

    /** The dungeon level itself: {@code data/magicraft/dimension/dungeon.json}. */
    public static final ResourceKey<Level> DUNGEON =
            ResourceKey.create(Registries.DIMENSION, MagicraftMod.id("dungeon"));

    /** Its rules of physics: {@code data/magicraft/dimension_type/dungeon.json}. */
    public static final ResourceKey<DimensionType> DUNGEON_TYPE =
            ResourceKey.create(Registries.DIMENSION_TYPE, MagicraftMod.id("dungeon"));

    private MagDimensions() {}

    /** Convenience for callers that only hold a {@link Level}. */
    public static boolean isDungeon(Level level) {
        return level.dimension().equals(DUNGEON);
    }
}
