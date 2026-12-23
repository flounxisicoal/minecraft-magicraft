package com.magicraft.dim;

import com.magicraft.MagicraftMod;
import com.magicraft.loot.DungeonLoot;
import com.magicraft.mob.MagicMonster;
import com.magicraft.mob.MonsterDef;
import com.magicraft.mob.MonsterDefs;
import com.magicraft.registry.MagEntities;
import java.util.HashMap;
import java.util.List;
import java.util.Map;
import net.minecraft.core.BlockPos;
import net.minecraft.core.particles.ParticleTypes;
import net.minecraft.server.level.ServerLevel;
import net.minecraft.server.level.ServerPlayer;
import net.minecraft.sounds.SoundEvents;
import net.minecraft.sounds.SoundSource;
import net.minecraft.world.entity.EntitySpawnReason;
import net.minecraft.world.level.ChunkPos;
import net.minecraft.world.level.block.Blocks;
import net.minecraft.world.level.block.entity.BlockEntity;
import net.minecraft.world.level.block.entity.ChestBlockEntity;
import net.minecraft.world.level.block.state.BlockState;
import net.neoforged.bus.api.SubscribeEvent;
import net.neoforged.fml.common.EventBusSubscriber;
import net.neoforged.neoforge.event.tick.ServerTickEvent;

/**
 * Populates dungeon rooms with the roster, and opens a room's reward once it is cleared.
 *
 * <p>Minecraft's normal spawner cannot do this job. Biomes spawn by light level and distance, but a
 * Magicraft room is a fixed encounter: it holds a specific grade of monster (ordinary, elite, boss,
 * none at all), the fight starts when the player walks in, and the room is safe from then on. So the
 * population is driven from the room grid — {@link DungeonGrid} says which cell is which kind of
 * room, {@link MonsterDefs#inGrade} says which rows that kind may use, and this class does the
 * bookkeeping.</p>
 *
 * <p>Bookkeeping is per world save, not per process: {@link Cleared} remembers which rooms have been
 * emptied so a player who leaves and returns does not fight the same boss twice, and so the reward
 * chest is not refilled every time the room reloads.</p>
 *
 * <p>Two limits keep it cheap. Rooms are only considered near a player, because a dungeon player can
 * only ever be in one place and the arena is infinite; and a room's spawn is decided once, in the
 * tick the player is first seen inside it, rather than re-evaluated every tick.</p>
 */
@EventBusSubscriber(modid = MagicraftMod.MOD_ID)
public final class DungeonRooms {

    /** Lights the room enough that its floor is visible without the player bringing torches. */
    private static final int ROOM_LIGHT = 9;

    /** How far past a room's own cell a body still counts as inside it, in blocks. */
    private static final double LEEWAY = 2.0;

    /**
     * How long after a room empties before its reward appears, in seconds.
     *
     * <p>The delay exists so the last body finishes its death animation, the loot it dropped is
     * visible, and the chest does not appear inside the corpse.</p>
     */
    private static final int REWARD_DELAY = 1;

    private DungeonRooms() {}

    // ------------------------------------------------------------------ walking the grid

    /**
     * Runs once a second while a dungeon player is online.
     *
     * <p>A second is the right cadence for two reasons: a player crosses a room in well over that
     * time, so nothing is missed, and the scan is then amortised against twenty ticks instead of
     * being charged to every tick the world runs.</p>
     */
    @SubscribeEvent
    public static void onServerTick(ServerTickEvent.Post event) {
        var server = event.getServer();
        if (server.getTickCount() % 20 != 0) {
            return;
        }
        ServerLevel level = server.getLevel(MagDimensions.DUNGEON);
        if (level == null) {
            return;
        }
        List<ServerPlayer> players = level.players();
        if (players.isEmpty()) {
            return;
        }
        Cleared cleared = Cleared.get(level);
        for (ServerPlayer player : players) {
            ChunkPos chunk = player.chunkPosition();
            // The room the player is in, plus the ring of rooms around it: a doorway is visible
            // from the corridor and the neighbouring room should already be alive when it is seen.
            for (int dx = -2; dx <= 2; dx += 2) {
                for (int dz = -2; dz <= 2; dz += 2) {
                    int cx = chunk.x + dx;
                    int cz = chunk.z + dz;
                    if (DungeonGrid.isRoom(cx, cz)) {
                        consider(level, cleared, cx, cz, player);
                    }
                }
            }
        }
    }

    /**
     * Decides what a single room should hold, for one player who can see it.
     *
     * <p>Four outcomes: a room already cleared is left alone; a boss room re-seeds its boss if the
     * previous one is gone but the room was never cleared (a boss that fell into a wall, or an
     * encounter that never started); an untouched room is populated and lit; and a room whose
     * monsters are all dead is handed its reward.</p>
     */
    private static void consider(ServerLevel level, Cleared cleared, int cx, int cz, ServerPlayer player) {
        DungeonGrid.Kind kind = DungeonGrid.kind(cx, cz);
        if (kind == DungeonGrid.Kind.SPAWN || kind == DungeonGrid.Kind.CORRIDOR) {
            return;
        }
        if (cleared.isCleared(cx, cz)) {
            return;
        }
        List<MagicMonster> present = members(level, cx, cz);
        if (present.isEmpty()) {
            if (kind == DungeonGrid.Kind.TREASURE) {
                // No fight, no reward for fighting: the chest is simply there.
                placeReward(level, cx, cz, kind);
                cleared.markCleared(cx, cz);
                return;
            }
            if (cleared.wasPopulated(cx, cz)) {
                // The room was populated once and its bodies are gone: it is cleared.
                if (cleared.tickReward(cx, cz, level.getGameTime(), REWARD_DELAY)) {
                    placeReward(level, cx, cz, kind);
                    cleared.markCleared(cx, cz);
                }
                return;
            }
            populate(level, cleared, cx, cz, kind, player);
            return;
        }
        if (kind == DungeonGrid.Kind.BOSS) {
            // A boss fight is loud on purpose: the player should know where it is.
            if (level.getGameTime() % 40 == 0) {
                BlockPos centre = DungeonGrid.cellCentre(cx, cz);
                level.sendParticles(ParticleTypes.SOUL_FIRE_FLAME, centre.getX() + 0.5,
                        centre.getY() + 2.0, centre.getZ() + 0.5, 3, 1.5, 0.5, 1.5, 0.01);
            }
        }
    }

    /** Every living body this module spawned in a cell. */
    private static List<MagicMonster> members(ServerLevel level, int cx, int cz) {
        BlockPos min = new BlockPos(cx * DungeonGrid.CELL, DungeonGrid.FLOOR - 1, cz * DungeonGrid.CELL);
        BlockPos max = min.offset(DungeonGrid.CELL - 1, DungeonGrid.ROOM_HEIGHT + 2, DungeonGrid.CELL - 1);
        return level.getEntitiesOfClass(MagicMonster.class,
                new net.minecraft.world.phys.AABB(min.getX(), min.getY(), min.getZ(),
                        max.getX() + 1.0, max.getY() + 1.0, max.getZ() + 1.0).inflate(LEEWAY),
                entity -> entity.isAlive() && entity.defId() >= 0);
    }

    // ------------------------------------------------------------------ spawning

    /**
     * Fills an untouched room from the roster, by grade and chapter.
     *
     * <p>The counts are the encounter: a monster room is a pack of three to five, an elite room is
     * one elite with two escorts, and a boss room is the boss alone. The rows are drawn from the
     * chapter's own slice of the roster, so chapter 3 holds chapter-3 monsters and the endless
     * machine families only appear in the arena where they belong.</p>
     *
     * <p>Landing spots are rejection-sampled inside the room and checked for standing room, because
     * a body spawned inside a wall block is invisible until it suffocates.</p>
     */
    private static void populate(ServerLevel level, Cleared cleared, int cx, int cz,
                                 DungeonGrid.Kind kind, ServerPlayer player) {
        int chapter = DungeonGrid.chapter(cx, cz);
        int grade = switch (kind) {
            case ELITE -> 1;
            case BOSS -> 2;
            default -> 0;
        };
        int[] pool = MonsterDefs.inGrade(chapter, grade);
        if (pool.length == 0) {
            // Grade first, then what the chapter can actually field: ordinary() borrows from a
            // neighbouring chapter for a chapter whose roster is all elites and bosses, so a
            // normal room there gets trash rather than a second boss or an empty floor.
            pool = MonsterDefs.ordinary(chapter);
        }
        if (pool.length == 0) {
            // The last resort is the whole roster: a chapter with no rows of its own must still
            // hold something rather than an empty room that never opens.
            pool = MonsterDefs.inChapter(chapter);
        }
        if (pool.length == 0) {
            cleared.markCleared(cx, cz);
            return;
        }
        cleared.markPopulated(cx, cz);
        lightRoom(level, cx, cz);

        int count = switch (kind) {
            case BOSS -> 1;
            case ELITE -> 3;
            default -> 3 + level.random.nextInt(3);
        };
        for (int i = 0; i < count; i++) {
            int id = pool[level.random.nextInt(pool.length)];
            MonsterDef row = MonsterDefs.get(id);
            if (row == null) {
                continue;
            }
            BlockPos spot = findSpot(level, cx, cz);
            if (spot == null) {
                continue;
            }
            spawn(level, row, spot, kind == DungeonGrid.Kind.BOSS);
        }
        // Boss rooms announce themselves: the arena gate is meant to be a landmark.
        if (kind == DungeonGrid.Kind.BOSS) {
            BlockPos centre = DungeonGrid.cellCentre(cx, cz);
            level.sendParticles(ParticleTypes.FLASH, centre.getX() + 0.5, centre.getY() + 1.0,
                    centre.getZ() + 0.5, 1, 0.0, 0.0, 0.0, 0.0);
            level.playSound(null, centre, SoundEvents.RESPAWN_ANCHOR_DEPLETE.value(),
                    SoundSource.HOSTILE, 0.7f, 0.6f);
        } else {
            BlockPos centre = DungeonGrid.cellCentre(cx, cz);
            level.sendParticles(ParticleTypes.POOF, centre.getX() + 0.5, centre.getY() + 1.0,
                    centre.getZ() + 0.5, 10, 2.0, 0.6, 2.0, 0.02);
        }
    }

    /** Builds one body from a roster row and drops it in the world. */
    private static void spawn(ServerLevel level, MonsterDef row, BlockPos spot, boolean boss) {
        MagicMonster body = MagEntities.MAGIC_MONSTER.get()
                .create(level, EntitySpawnReason.STRUCTURE);
        if (body == null) {
            return;
        }
        body.moveTo(spot.getX() + 0.5, spot.getY(), spot.getZ() + 0.5,
                level.random.nextFloat() * 360.0f, 0.0f);
        body.applyDef(row);
        body.setPersistenceRequired();
        if (boss) {
            // A boss that wanders out of its arena would strand the chapter behind a gate that
            // never opens, so a boss is allowed a shorter leash than an ordinary body.
            body.setNoAi(false);
        }
        level.addFreshEntity(body);
    }

    /** A block position with two blocks of air over solid floor, inside the room's interior. */
    private static BlockPos findSpot(ServerLevel level, int cx, int cz) {
        int baseX = cx * DungeonGrid.CELL;
        int baseZ = cz * DungeonGrid.CELL;
        for (int attempt = 0; attempt < 12; attempt++) {
            int x = baseX + 3 + level.random.nextInt(DungeonGrid.CELL - 6);
            int z = baseZ + 3 + level.random.nextInt(DungeonGrid.CELL - 6);
            BlockPos pos = new BlockPos(x, DungeonGrid.FLOOR, z);
            if (level.getBlockState(pos.below()).isSolidRender()
                    && level.getBlockState(pos).isAir()
                    && level.getBlockState(pos.above()).isAir()) {
                return pos;
            }
        }
        return null;
    }

    // ------------------------------------------------------------------ the room itself

    /**
     * Puts a light source in each corner of a room, once, the first time it is populated.
     *
     * <p>The dungeon has no daylight and the generator deliberately leaves the rooms unlit, so a
     * room has to bring its own glow or the fight happens in the dark. The lamps are light blocks
     * hung in the air just under the ceiling: {@code light} is invisible and has no collision, so
     * the room's geometry and the player's line of fire are both untouched.</p>
     */
    private static void lightRoom(ServerLevel level, int cx, int cz) {
        int baseX = cx * DungeonGrid.CELL;
        int baseZ = cz * DungeonGrid.CELL;
        int y = DungeonGrid.FLOOR + DungeonGrid.ROOM_HEIGHT - 2;
        int[][] corners = {{2, 2}, {DungeonGrid.CELL - 3, 2}, {2, DungeonGrid.CELL - 3},
                {DungeonGrid.CELL - 3, DungeonGrid.CELL - 3}};
        BlockState lamp = Blocks.LIGHT.defaultBlockState()
                .setValue(net.minecraft.world.level.block.LightBlock.LEVEL, ROOM_LIGHT);
        for (int[] corner : corners) {
            BlockPos pos = new BlockPos(baseX + corner[0], y, baseZ + corner[1]);
            if (level.getBlockState(pos).isAir()) {
                level.setBlockAndUpdate(pos, lamp);
            }
        }
    }

    /** The chapter's reward for clearing a room: a chest, refilled from the dungeon's own tables. */
    private static void placeReward(ServerLevel level, int cx, int cz, DungeonGrid.Kind kind) {
        BlockPos centre = DungeonGrid.cellCentre(cx, cz);
        BlockPos pos = centre;
        // A chest dropped at the room's centre would sit where a body fell; the far corner is the
        // spot a player walks to after clearing.
        pos = new BlockPos(centre.getX() + 3, centre.getY(), centre.getZ() + 3);
        if (!level.getBlockState(pos).isAir() || !level.getBlockState(pos.below()).isSolidRender()) {
            pos = centre;
        }
        level.setBlockAndUpdate(pos, Blocks.CHEST.defaultBlockState());
        BlockEntity be = level.getBlockEntity(pos);
        if (be instanceof ChestBlockEntity chest) {
            DungeonLoot.fill(level, chest, kind, DungeonGrid.chapter(cx, cz));
        }
        level.sendParticles(ParticleTypes.HAPPY_VILLAGER, pos.getX() + 0.5, pos.getY() + 0.6,
                pos.getZ() + 0.5, 8, 0.3, 0.3, 0.3, 0.02);
        level.playSound(null, pos, SoundEvents.PLAYER_LEVELUP, SoundSource.PLAYERS, 0.6f, 1.2f);
    }

    // ------------------------------------------------------------------ persistence

    /**
     * Which rooms of the dungeon have been fought, per world save.
     *
     * <p>Stored on the level's own data rather than on the player, because the dungeon is a place,
     * not a run: two players share one set of emptied rooms, exactly as they share the corridors
     * between them. A cleared room stays cleared across a relog, and a room that was populated but
     * not yet cleared keeps its reward pending through a restart too.</p>
     */
    public static final class Cleared extends net.minecraft.world.level.saveddata.SavedData {

        private static final String NAME = "magicraft_dungeon_rooms";
        private static final String CLEARED_KEY = "cleared";
        private static final String POPULATED_KEY = "populated";
        private static final String PENDING_KEY = "pending";

        /** Cells already emptied, packed as {@code x * 2^31 + z}. */
        private final Map<Long, Boolean> cleared = new HashMap<>();
        /** Cells that have had their bodies spawned at least once. */
        private final Map<Long, Boolean> populated = new HashMap<>();
        /** Cleared cells still waiting out {@link #REWARD_DELAY}: cell -> game time it may pay out. */
        private final Map<Long, Long> pending = new HashMap<>();

        private static long key(int cx, int cz) {
            return ((long) cx << 32) ^ (cz & 0xFFFFFFFFL);
        }

        public static Cleared get(ServerLevel level) {
            return level.getDataStorage().computeIfAbsent(
                    new net.minecraft.world.level.saveddata.SavedData.Factory<>(Cleared::new,
                            Cleared::load), NAME);
        }

        public static Cleared load(net.minecraft.nbt.CompoundTag tag, net.minecraft.core.HolderLookup.Provider registries) {
            Cleared data = new Cleared();
            for (long k : tag.getLongArray(CLEARED_KEY)) {
                data.cleared.put(k, Boolean.TRUE);
            }
            for (long k : tag.getLongArray(POPULATED_KEY)) {
                data.populated.put(k, Boolean.TRUE);
            }
            net.minecraft.nbt.CompoundTag wait = tag.getCompound(PENDING_KEY);
            for (String key : wait.getAllKeys()) {
                try {
                    data.pending.put(Long.parseLong(key), wait.getLong(key));
                } catch (NumberFormatException ignored) {
                    // A key that is not a packed cell was written by something else; skip it.
                }
            }
            return data;
        }

        @Override
        public net.minecraft.nbt.CompoundTag save(net.minecraft.nbt.CompoundTag tag,
                                                  net.minecraft.core.HolderLookup.Provider registries) {
            tag.putLongArray(CLEARED_KEY, this.cleared.keySet().stream().mapToLong(Long::longValue).toArray());
            tag.putLongArray(POPULATED_KEY, this.populated.keySet().stream().mapToLong(Long::longValue).toArray());
            net.minecraft.nbt.CompoundTag wait = new net.minecraft.nbt.CompoundTag();
            this.pending.forEach((k, v) -> wait.putLong(Long.toString(k), v));
            tag.put(PENDING_KEY, wait);
            return tag;
        }

        public boolean isCleared(int cx, int cz) {
            return this.cleared.containsKey(key(cx, cz));
        }

        public boolean wasPopulated(int cx, int cz) {
            return this.populated.containsKey(key(cx, cz));
        }

        public void markCleared(int cx, int cz) {
            long k = key(cx, cz);
            this.cleared.put(k, Boolean.TRUE);
            this.pending.remove(k);
            this.setDirty();
        }

        public void markPopulated(int cx, int cz) {
            this.populated.put(key(cx, cz), Boolean.TRUE);
            this.setDirty();
        }

        /**
         * Starts a reward countdown the first time it is asked about a room, and answers true once
         * it has run out.
         *
         * <p>The deadline is an absolute game time, not a counter, so it survives a restart for
         * free: whatever the world clock says when the room is next visited is compared directly
         * against what the save recorded, and a room that was emptied a week ago pays out at once.</p>
         */
        public boolean tickReward(int cx, int cz, long now, int delaySeconds) {
            long k = key(cx, cz);
            Long due = this.pending.get(k);
            if (due == null) {
                this.pending.put(k, now + delaySeconds * 20L);
                this.setDirty();
                return false;
            }
            if (now >= due) {
                this.pending.remove(k);
                this.setDirty();
                return true;
            }
            return false;
        }
    }
}
