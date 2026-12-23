package com.magicraft.dim;

import com.mojang.serialization.MapCodec;
import com.mojang.serialization.codecs.RecordCodecBuilder;
import java.util.List;
import java.util.concurrent.CompletableFuture;
import net.minecraft.core.BlockPos;
import net.minecraft.core.SectionPos;
import net.minecraft.server.level.WorldGenRegion;
import net.minecraft.world.level.LevelHeightAccessor;
import net.minecraft.world.level.NoiseColumn;
import net.minecraft.world.level.StructureManager;
import net.minecraft.world.level.biome.BiomeManager;
import net.minecraft.world.level.biome.BiomeSource;
import net.minecraft.world.level.block.Blocks;
import net.minecraft.world.level.block.state.BlockState;
import net.minecraft.world.level.chunk.ChunkAccess;
import net.minecraft.world.level.chunk.ChunkGenerator;
import net.minecraft.world.level.levelgen.Heightmap;
import net.minecraft.world.level.levelgen.RandomState;
import net.minecraft.world.level.levelgen.blending.Blender;

/**
 * Builds the Magicraft dungeon: an infinite field of chapter-themed rooms joined by corridors.
 *
 * <p>All the layout questions — is this cell a room, which chapter is it, where is the doorway —
 * are answered by {@link DungeonGrid}, which is a pure function of the cell coordinate. That is the
 * whole reason this generator needs no state and can run on any worker thread: it never looks at
 * the chunks around it, it recomputes what its neighbours must look like.</p>
 *
 * <p>Terrain is a solid slab from the bottom of the world up to {@link DungeonGrid#FLOOR}, carved
 * out where rooms and corridors go. Everything below the floor is filled with the chapter's own
 * wall block, so a player who digs into a wall finds more wall rather than the void: the dimension
 * has no sky and no falls.</p>
 *
 * <p>Height maps are updated for every block written. Skipping that is the classic way to get
 * monsters and items spawning on phantom surfaces, because the lighting and spawn code trust the
 * heightmap rather than the blocks.</p>
 */
public class DungeonChunkGenerator extends ChunkGenerator {

    public static final MapCodec<DungeonChunkGenerator> CODEC =
            RecordCodecBuilder.mapCodec(instance -> instance.group(
                    BiomeSource.CODEC.fieldOf("biome_source").forGetter(DungeonChunkGenerator::getBiomeSource)
            ).apply(instance, DungeonChunkGenerator::new));

    /** Depth of the solid slab below the first air block of a room. */
    private static final int FILL_DEPTH = 16;

    public DungeonChunkGenerator(BiomeSource biomeSource) {
        super(biomeSource);
    }

    @Override
    protected MapCodec<? extends ChunkGenerator> codec() {
        return CODEC;
    }

    // ------------------------------------------------------------------ terrain

    @Override
    public CompletableFuture<ChunkAccess> fillFromNoise(Blender blender, RandomState randomState,
                                                        StructureManager structures, ChunkAccess chunk) {
        int chunkX = chunk.getPos().x;
        int chunkZ = chunk.getPos().z;
        DungeonGrid.Kind kind = DungeonGrid.kind(chunkX, chunkZ);
        ChapterTheme theme = ChapterTheme.of(DungeonGrid.chapter(chunkX, chunkZ));

        Heightmap surface = chunk.getOrCreateHeightmapUnprimed(Heightmap.Types.WORLD_SURFACE_WG);
        Heightmap floorMap = chunk.getOrCreateHeightmapUnprimed(Heightmap.Types.OCEAN_FLOOR_WG);

        BlockState floorState = theme.floor().defaultBlockState();
        BlockState wallState = theme.wall().defaultBlockState();
        BlockState accentState = theme.accent().defaultBlockState();
        BlockState rockState = theme.ceiling().defaultBlockState();
        BlockState air = Blocks.AIR.defaultBlockState();

        int minY = chunk.getMinY();
        int maxY = chunk.getMaxY();
        int floorY = DungeonGrid.FLOOR;
        int bottom = Math.max(minY, floorY - FILL_DEPTH);

        // The slab: solid rock from the bottom of the world up to the floor level.
        for (int y = bottom; y < floorY; y++) {
            BlockState state = y == floorY - 1 ? floorState : rockState;
            for (int x = 0; x < 16; x++) {
                for (int z = 0; z < 16; z++) {
                    chunk.setBlockState(new BlockPos(x, y, z), state, false);
                    floorMap.update(x, y, z, state);
                    surface.update(x, y, z, state);
                }
            }
        }

        // Whatever is below the fill depth stays air, but the floor of the world must not be a hole
        // to fall through: a bedrock-thin bed keeps the world finite without costing volume.
        if (bottom > minY) {
            for (int x = 0; x < 16; x++) {
                for (int z = 0; z < 16; z++) {
                    chunk.setBlockState(new BlockPos(x, minY, z), Blocks.BEDROCK.defaultBlockState(), false);
                }
            }
        }

        if (kind == DungeonGrid.Kind.CORRIDOR) {
            carveCorridor(chunk, theme, air, floorState, floorY, maxY);
        } else {
            carveRoom(chunk, kind, theme, air, wallState, accentState, floorY, maxY);
        }

        return CompletableFuture.completedFuture(chunk);
    }

    private void carveRoom(ChunkAccess chunk, DungeonGrid.Kind kind, ChapterTheme theme,
                           BlockState air, BlockState wallState, BlockState accentState,
                           int floorY, int maxY) {
        int height = kind == DungeonGrid.Kind.BOSS
                ? DungeonGrid.ROOM_HEIGHT + 3
                : DungeonGrid.ROOM_HEIGHT;
        int top = Math.min(maxY, floorY + height);
        Heightmap surface = chunk.getOrCreateHeightmapUnprimed(Heightmap.Types.WORLD_SURFACE_WG);
        Heightmap floorMap = chunk.getOrCreateHeightmapUnprimed(Heightmap.Types.OCEAN_FLOOR_WG);

        for (int x = 0; x < 16; x++) {
            for (int z = 0; z < 16; z++) {
                boolean wall = DungeonGrid.isRoomWall(x, z);
                boolean doorway = DungeonGrid.inDoorway(x, z);

                // Interior air, or the full corridor height over a doorway so the opening reaches
                // the same height as the corridor it leads into.
                int airTop = doorway ? Math.min(top, floorY + DungeonGrid.CORRIDOR_HEIGHT) : top;
                for (int y = floorY; y < airTop; y++) {
                    setAndMap(chunk, surface, floorMap, x, y, z, air);
                }

                if (wall) {
                    for (int y = floorY; y < top; y++) {
                        setAndMap(chunk, surface, floorMap, x, y, z, wallState);
                    }
                    // A glowing band one block above the floor marks where the wall is and lights
                    // the room without needing torches.
                    if (kind == DungeonGrid.Kind.BOSS) {
                        setAndMap(chunk, surface, floorMap, x, floorY + 1, z, accentState);
                    }
                }

                // Ceiling: closes the room so the dimension reads as an interior.
                setAndMap(chunk, surface, floorMap, x, top, z, theme.ceiling().defaultBlockState());
            }
        }
    }

    private void carveCorridor(ChunkAccess chunk, ChapterTheme theme, BlockState air,
                               BlockState floorState, int floorY, int maxY) {
        int top = Math.min(maxY, floorY + DungeonGrid.CORRIDOR_HEIGHT);
        Heightmap surface = chunk.getOrCreateHeightmapUnprimed(Heightmap.Types.WORLD_SURFACE_WG);
        Heightmap floorMap = chunk.getOrCreateHeightmapUnprimed(Heightmap.Types.OCEAN_FLOOR_WG);

        for (int x = 0; x < 16; x++) {
            for (int z = 0; z < 16; z++) {
                if (!DungeonGrid.corridorStrip(x, z)) {
                    // Solid rock beside the strip, all the way to the corridor ceiling, so the
                    // corridor is a tunnel rather than a slot cut in a floor.
                    for (int y = floorY; y <= top; y++) {
                        setAndMap(chunk, surface, floorMap, x, y, z, theme.wall().defaultBlockState());
                    }
                    continue;
                }
                for (int y = floorY; y < top; y++) {
                    setAndMap(chunk, surface, floorMap, x, y, z, air);
                }
                setAndMap(chunk, surface, floorMap, x, top, z, theme.ceiling().defaultBlockState());
                setAndMap(chunk, surface, floorMap, x, floorY - 1, z, floorState);
            }
        }
    }

    private static void setAndMap(ChunkAccess chunk, Heightmap surface, Heightmap floorMap,
                                  int x, int y, int z, BlockState state) {
        BlockPos pos = new BlockPos(x, y, z);
        chunk.setBlockState(pos, state, false);
        surface.update(x, y, z, state);
        floorMap.update(x, y, z, state);
    }

    @Override
    public void buildSurface(WorldGenRegion region, StructureManager structures,
                             RandomState randomState, ChunkAccess chunk) {
        // The terrain is already exact: no noise, no surface rules to apply.
    }

    @Override
    public void applyCarvers(WorldGenRegion region, long seed, RandomState randomState,
                             BiomeManager biomes, StructureManager structures, ChunkAccess chunk) {
        // No caves: the only cavities are the rooms.
    }

    @Override
    public void spawnOriginalMobs(WorldGenRegion region) {
        // Spawning is driven per-room by the room controller, not by the global biome spawner.
    }

    // ------------------------------------------------------------------ queries

    @Override
    public int getGenDepth() {
        return 384;
    }

    @Override
    public int getSeaLevel() {
        return DungeonGrid.FLOOR;
    }

    @Override
    public int getMinY() {
        return 0;
    }

    @Override
    public int getSpawnHeight(LevelHeightAccessor level) {
        return DungeonGrid.FLOOR + 1;
    }

    @Override
    public int getBaseHeight(int x, int z, Heightmap.Types type, LevelHeightAccessor level,
                             RandomState randomState) {
        return DungeonGrid.FLOOR + 1;
    }

    @Override
    public NoiseColumn getBaseColumn(int x, int z, LevelHeightAccessor level, RandomState randomState) {
        int height = level.getHeight();
        BlockState[] column = new BlockState[height];
        int floorIndex = DungeonGrid.FLOOR - level.getMinY();
        ChapterTheme theme = ChapterTheme.of(DungeonGrid.chapter(
                SectionPos.blockToSectionCoord(x), SectionPos.blockToSectionCoord(z)));
        for (int i = 0; i < height; i++) {
            column[i] = i < floorIndex ? theme.ceiling().defaultBlockState() : Blocks.AIR.defaultBlockState();
        }
        return new NoiseColumn(level.getMinY(), column);
    }

    @Override
    public void addDebugScreenInfo(List<String> lines, RandomState randomState, BlockPos pos) {
        int cx = SectionPos.blockToSectionCoord(pos.getX());
        int cz = SectionPos.blockToSectionCoord(pos.getZ());
        lines.add("Magicraft ring " + DungeonGrid.ring(cx, cz)
                + " room " + DungeonGrid.kind(cx, cz)
                + " theme " + ChapterTheme.of(DungeonGrid.chapter(cx, cz)).label());
    }
}
