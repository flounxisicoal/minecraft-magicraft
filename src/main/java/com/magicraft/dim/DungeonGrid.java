package com.magicraft.dim;

/**
 * The dungeon's layout contract: where walls go, which cell is which room, and how chapters are
 * ordered along the rings.
 *
 * <p>Everything here is a pure function of a cell coordinate. That matters because two very
 * different pieces of code must agree on the answer without ever talking to each other: the chunk
 * generator, which builds one 16x16 cell at a time, and the server-side room controller, which
 * later decides where to put the gates and the monsters. The generator cannot look at its
 * neighbours (it may run on a worker thread with unloaded chunks around it), so the layout is
 * defined as parity arithmetic rather than a map.</p>
 *
 * <p>Because a cell is exactly one chunk, cell coordinates and chunk coordinates are the same
 * thing, and a chunk can always be built from its own coordinate alone.</p>
 *
 * <p>The grid: even/even cells are rooms, every other cell is a crossing corridor. Every room
 * therefore touches four corridors and the whole floor is connected, which lets a player travel in
 * any direction while the ring index still says how far from the entrance they are.</p>
 */
public final class DungeonGrid {

    /** Side of one cell in blocks. Matches the chunk size on purpose. */
    public static final int CELL = 16;

    /** Y of the topmost solid block of a room floor. */
    public static final int FLOOR = 64;

    /** Interior height of a room, measured from the first air block above the floor. */
    public static final int ROOM_HEIGHT = 7;

    /** Interior height of a corridor: lower, so rooms read as larger spaces. */
    public static final int CORRIDOR_HEIGHT = 4;

    /** Half-width of the walkable strip through a corridor cell. */
    public static final int CORRIDOR_HALF = 2;

    /** Width of the doorway cut into each room wall. */
    public static final int DOOR_WIDTH = 3;

    /** Rings past this one are endless-arena rooms instead of chapters. */
    public static final int LAST_CHAPTER = 6;

    /** What a cell holds. Decided by {@link #kind(int, int)}. */
    public enum Kind {
        /** The ferry platform the portal drops the player onto. */
        SPAWN,
        /** A room with ordinary monsters, cleared to open its gates. */
        MONSTER,
        /** A room with one elite and its escort. */
        ELITE,
        /** The chapter's gate keeper; its death is what advances the chapter. */
        BOSS,
        /** A dead end holding a chest instead of a fight. */
        TREASURE,
        /** A corridor crossing; never gated. */
        CORRIDOR
    }

    private DungeonGrid() {}

    /** A cell is a room exactly when both coordinates are even. */
    public static boolean isRoom(int cx, int cz) {
        return Math.floorMod(cx, 2) == 0 && Math.floorMod(cz, 2) == 0;
    }

    /**
     * Ring index of a room cell: 0 at the entrance, 1 for the first chapter, and so on.
     *
     * <p>Measured in rooms rather than blocks so that the number matches what the player feels:
     * one ring is one lap of rooms around the centre.</p>
     */
    public static int ring(int cx, int cz) {
        return Math.max(Math.abs(cx / 2), Math.abs(cz / 2));
    }

    /** Chapter a room belongs to, clamped so late rings read as the final chapter. */
    public static int chapter(int cx, int cz) {
        return Math.min(LAST_CHAPTER, Math.max(1, ring(cx, cz)));
    }

    /**
     * What this cell holds.
     *
     * <p>The boss of each ring sits on the ring's north-west diagonal, which keeps one boss per lap
     * and puts them on a straight path from the entrance so a player walking north-west makes
     * progress instead of wandering. Treasure rooms take the opposite diagonal, so a lap always
     * offers the choice of a fight or a reward.</p>
     */
    public static Kind kind(int cx, int cz) {
        if (!isRoom(cx, cz)) {
            return Kind.CORRIDOR;
        }
        int rx = cx / 2;
        int rz = cz / 2;
        int ring = Math.max(Math.abs(rx), Math.abs(rz));
        if (ring == 0) {
            return Kind.SPAWN;
        }
        // One boss and one treasure per ring, on opposing corners of the ring.
        if (rx == -ring && rz == -ring) {
            return Kind.BOSS;
        }
        if (rx == ring && rz == ring) {
            return Kind.TREASURE;
        }
        // Elites guard the two remaining corners of the ring.
        if ((rx == -ring && rz == ring) || (rx == ring && rz == -ring)) {
            return Kind.ELITE;
        }
        return Kind.MONSTER;
    }

    /**
     * Whether a corridor cell carries a walkable strip along the given local coordinate.
     *
     * <p>A corridor is a plus sign centred in its cell: both strips run the full length, so the
     * four crossings around every room meet in the middle and no combination of neighbours can
     * leave a corridor dead.</p>
     */
    public static boolean corridorStrip(int localX, int localZ) {
        int half = CELL / 2;
        return Math.abs(localX - half) <= CORRIDOR_HALF || Math.abs(localZ - half) <= CORRIDOR_HALF;
    }

    /** Whether a local column of a room cell is inside one of its four doorways. */
    public static boolean inDoorway(int localX, int localZ) {
        int half = CELL / 2;
        int lo = half - DOOR_WIDTH / 2;
        int hi = lo + DOOR_WIDTH - 1;
        boolean onXEdge = localX <= 0 || localX >= CELL - 1;
        boolean onZEdge = localZ <= 0 || localZ >= CELL - 1;
        if (onXEdge) {
            return localZ >= lo && localZ <= hi;
        }
        if (onZEdge) {
            return localX >= lo && localX <= hi;
        }
        return false;
    }

    /** Whether a local column of a room cell is an outer wall that is not a doorway. */
    public static boolean isRoomWall(int localX, int localZ) {
        boolean onEdge = localX <= 0 || localX >= CELL - 1 || localZ <= 0 || localZ >= CELL - 1;
        return onEdge && !inDoorway(localX, localZ);
    }

    /**
     * World-space centre of a cell, at the height a standing player's feet occupy.
     *
     * <p>That is {@link #FLOOR} itself, not {@code FLOOR + 1}: the generator puts the floor block at
     * {@code FLOOR - 1} and the first air block at {@code FLOOR}, so {@code FLOOR} is where feet go.
     * Getting this wrong by one is invisible in the layout code and fatal in the world — every
     * teleport lands inside a floor block.</p>
     */
    public static net.minecraft.core.BlockPos cellCentre(int cx, int cz) {
        return new net.minecraft.core.BlockPos(cx * CELL + CELL / 2, FLOOR, cz * CELL + CELL / 2);
    }
}
