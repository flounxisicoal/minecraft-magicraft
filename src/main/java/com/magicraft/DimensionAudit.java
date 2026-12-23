package com.magicraft;

import com.magicraft.dim.ChapterTheme;
import com.magicraft.dim.DungeonGrid;
import com.magicraft.dim.MagDimensions;
import com.magicraft.dim.RiftShape;
import com.magicraft.registry.MagRift;
import net.minecraft.core.BlockPos;
import net.minecraft.core.Direction;
import net.minecraft.server.MinecraftServer;
import net.minecraft.server.level.ServerLevel;
import net.minecraft.world.level.block.Block;
import net.minecraft.world.level.block.Blocks;
import net.minecraft.world.level.block.state.BlockState;

import java.util.ArrayDeque;
import java.util.Deque;
import java.util.HashSet;
import java.util.List;
import java.util.Set;
import java.util.TreeSet;

/**
 * Builds the dungeon for real and reads it back, as part of the server audit run.
 *
 * <p>The dimension is the one part of this port that cannot be judged by inspecting data files: a
 * chunk generator either produces floor you can stand on or it does not, and the only way to know is
 * to generate the chunks and look at the blocks. This class forces a square of chunks around the
 * entrance — spawn room, its corridors and the neighbours — then asserts what the rest of the design
 * assumes.</p>
 *
 * <p>Each check earns its keep:</p>
 * <ul>
 *   <li><b>Floor and head room</b> — a generator that forgot the air slice still produces a floor
 *       and would pass a weaker test, but nobody could walk on it.</li>
 *   <li><b>Walls and doorways</b> — walls solid, doorways open, at the local columns
 *       {@link DungeonGrid} predicts. This is the contract between the generator and the layout.</li>
 *   <li><b>Connectivity</b> — a flood fill from the spawn room reaches every room in the sample.
 *       Catches the subtle case where each piece is right but doorways do not line up between a room
 *       and its corridor.</li>
 *   <li><b>Theme</b> — the floor block is the one the room's chapter declares, so the chapter
 *       mapping is applied rather than merely computed.</li>
 *   <li><b>Rift</b> — an arch is found, lit through the shipped ignition code, and collapses when a
 *       frame block is broken. That is the first-entry loop minus the player.</li>
 * </ul>
 */
final class DimensionAudit {

    /** Radius in chunks of the sampled area: four chunks covers the spawn cell and all neighbours. */
    private static final int RADIUS = 4;

    private DimensionAudit() {}

    static void append(MinecraftServer server, List<String> lines) {
        lines.add("== 维度 ==");
        ServerLevel dungeon = server.getLevel(MagDimensions.DUNGEON);
        if (dungeon == null) {
            lines.add("维度 结论: FAIL 维度 magicraft:dungeon 未注册");
            return;
        }
        lines.add("维度 id: " + dungeon.dimension().location()
                + " | 高度 " + dungeon.getMinY() + ".." + dungeon.getMaxY()
                + " | 海平面 " + dungeon.getSeaLevel());

        // Heal the spawn room *before* measuring. An interrupted audit run leaves an arch behind,
        // and a leftover arch standing on the spawn room's centre column would fail the head-room
        // and floor checks on the next run — a failure that looks like a generator bug but is
        // really residue from the previous audit. Healing first keeps the audit idempotent, which
        // is the only way its output can be compared across runs.
        resetSpawnRoom(dungeon);

        int fail = 0;
        fail += checkFloorAndHeadroom(dungeon, lines);
        fail += checkWallsAndDoorways(dungeon, lines);
        fail += checkConnectivity(dungeon, lines);
        fail += checkTheme(dungeon, lines);
        fail += checkRift(dungeon, lines);

        lines.add("维度 结论: " + (fail == 0 ? "全部通过" : "FAIL " + fail + " 项"));
    }

    // ------------------------------------------------------------------ checks

    /** Every sampled room is walkable: solid floor under the centre, air at and above it. */
    private static int checkFloorAndHeadroom(ServerLevel level, List<String> lines) {
        int fail = 0;
        int rooms = 0;
        for (int cx = -RADIUS; cx <= RADIUS; cx++) {
            for (int cz = -RADIUS; cz <= RADIUS; cz++) {
                if (!DungeonGrid.isRoom(cx, cz)) {
                    continue;
                }
                rooms++;
                BlockPos centre = DungeonGrid.cellCentre(cx, cz);
                level.getChunk(centre.getX() >> 4, centre.getZ() >> 4);
                boolean floorOk = !level.getBlockState(centre.below()).isAir();
                boolean headOk = level.getBlockState(centre).isAir()
                        && level.getBlockState(centre.above()).isAir();
                if (!floorOk || !headOk) {
                    fail++;
                    lines.add(String.format("维度 FAIL 房间(%d,%d) 地板%s 净高%s", cx, cz,
                            floorOk ? "实心" : "悬空", headOk ? "两格空" : "不足"));
                }
            }
        }
        lines.add("维度 采样房间 " + rooms + " 个，地面与净高 "
                + (fail == 0 ? "全部通过" : fail + " 处异常"));
        return fail;
    }

    /**
     * Walls are solid where {@link DungeonGrid#isRoomWall} says so, and open at every doorway.
     *
     * <p>Checked at {@code FLOOR + 1}, one block above the floor: the bottom block of a wall column
     * is the floor itself, so testing at floor height would call every wall a hole.</p>
     */
    private static int checkWallsAndDoorways(ServerLevel level, List<String> lines) {
        int fail = 0;
        int walls = 0;
        int doors = 0;
        for (int cx = -RADIUS; cx <= RADIUS && fail <= 8; cx++) {
            for (int cz = -RADIUS; cz <= RADIUS && fail <= 8; cz++) {
                if (!DungeonGrid.isRoom(cx, cz)) {
                    continue;
                }
                int baseX = cx * DungeonGrid.CELL;
                int baseZ = cz * DungeonGrid.CELL;
                for (int lx = 0; lx < DungeonGrid.CELL; lx++) {
                    for (int lz = 0; lz < DungeonGrid.CELL; lz++) {
                        boolean wall = DungeonGrid.isRoomWall(lx, lz);
                        boolean door = DungeonGrid.inDoorway(lx, lz);
                        if (!wall && !door) {
                            continue;
                        }
                        BlockPos pos = new BlockPos(baseX + lx, DungeonGrid.FLOOR + 1, baseZ + lz);
                        boolean solid = !level.getBlockState(pos).isAir();
                        if (wall) {
                            walls++;
                            if (!solid) {
                                fail++;
                                lines.add("维度 FAIL 墙有缺口 " + pos.toShortString());
                            }
                        } else {
                            doors++;
                            if (solid) {
                                fail++;
                                lines.add("维度 FAIL 门被堵 " + pos.toShortString());
                            }
                        }
                    }
                }
            }
        }
        if (fail > 8) {
            lines.add("维度 … 墙体检出问题过多，已提前停止");
        }
        lines.add("维度 墙体 " + walls + " 块 / 门洞 " + doors + " 块，"
                + (fail == 0 ? "全部符合布局" : fail + " 处不符"));
        return fail;
    }

    /**
     * Flood-fills the walkable floor of the sampled square from the spawn room.
     *
     * <p>Four horizontal neighbours only, each needing a solid block below and two of air: a path
     * that needs a jump is not a path for this test's purpose, because a room reachable only by
     * climbing is a room the AI will never walk to.</p>
     */
    private static int checkConnectivity(ServerLevel level, List<String> lines) {
        int span = DungeonGrid.CELL;
        int min = -RADIUS * span;
        int max = (RADIUS + 1) * span;
        BlockPos start = DungeonGrid.cellCentre(0, 0);

        Set<Long> seen = new HashSet<>();
        Deque<BlockPos> queue = new ArrayDeque<>();
        seen.add(start.asLong());
        queue.add(start);

        while (!queue.isEmpty()) {
            BlockPos at = queue.poll();
            for (Direction dir : Direction.Plane.HORIZONTAL) {
                BlockPos next = at.relative(dir);
                if (next.getX() < min || next.getX() > max || next.getZ() < min || next.getZ() > max) {
                    continue;
                }
                if (seen.contains(next.asLong()) || !walkable(level, next)) {
                    continue;
                }
                seen.add(next.asLong());
                queue.add(next);
            }
        }

        int fail = 0;
        int reached = 0;
        TreeSet<String> missing = new TreeSet<>();
        for (int cx = -RADIUS; cx <= RADIUS; cx++) {
            for (int cz = -RADIUS; cz <= RADIUS; cz++) {
                if (!DungeonGrid.isRoom(cx, cz)) {
                    continue;
                }
                BlockPos centre = DungeonGrid.cellCentre(cx, cz);
                if (seen.contains(centre.asLong())) {
                    reached++;
                } else {
                    fail++;
                    missing.add("(" + cx + "," + cz + ")");
                }
            }
        }
        lines.add("维度 连通性: 可达房间 " + reached + " 个，不可达 " + fail + " 个"
                + "（遍历格数 " + seen.size() + "）");
        if (!missing.isEmpty()) {
            lines.add("维度 FAIL 不可达房间: " + String.join(" ", missing));
        }
        return fail;
    }

    private static boolean walkable(ServerLevel level, BlockPos pos) {
        return !level.getBlockState(pos.below()).isAir()
                && level.getBlockState(pos).isAir()
                && level.getBlockState(pos.above()).isAir();
    }

    /** The floor block of each sampled room is the block its chapter declares. */
    private static int checkTheme(ServerLevel level, List<String> lines) {
        int fail = 0;
        TreeSet<String> seen = new TreeSet<>();
        for (int cx = -RADIUS; cx <= RADIUS; cx++) {
            for (int cz = -RADIUS; cz <= RADIUS; cz++) {
                if (!DungeonGrid.isRoom(cx, cz)) {
                    continue;
                }
                BlockPos centre = DungeonGrid.cellCentre(cx, cz);
                int chapter = DungeonGrid.chapter(cx, cz);
                Block expected = ChapterTheme.of(chapter).floor();
                Block actual = level.getBlockState(centre.below()).getBlock();
                seen.add("ch" + chapter + "=" + idOf(actual));
                if (actual != expected) {
                    fail++;
                    lines.add(String.format("维度 FAIL 房间(%d,%d) 地板 %s，应为 %s", cx, cz,
                            idOf(actual), idOf(expected)));
                }
            }
        }
        lines.add("维度 章节主题: " + String.join(", ", seen));
        return fail;
    }

    /** The registry path of a block, e.g. {@code stone}; {@code getName()} is a display component. */
    private static String idOf(Block block) {
        return net.minecraft.core.registries.BuiltInRegistries.BLOCK.getKey(block).getPath();
    }

    /**
     * The first-entry loop end to end: build an arch, light it through the shipped scan, count the
     * sheet, then break a frame block and confirm the sheet collapses.
     */
    private static int checkRift(ServerLevel level, List<String> lines) {
        int fail = 0;
        BlockPos base = testSite();
        // Start from a clean volume: an interrupted earlier run may have left frame blocks behind.
        for (int x = -2; x <= 5; x++) {
            for (int y = 0; y <= 7; y++) {
                for (int z = -1; z <= 1; z++) {
                    level.setBlock(base.offset(x, y, z), Blocks.AIR.defaultBlockState(), 3);
                }
            }
        }
        buildArch(level, base);

        boolean lit = false;
        for (Direction.Axis axis : new Direction.Axis[] {Direction.Axis.Z, Direction.Axis.X}) {
            var found = RiftShape.findEmpty(level, base.offset(1, 2, 0), axis);
            if (found.isPresent()) {
                found.get().createPortalBlocks(level);
                lit = true;
                break;
            }
        }
        if (!lit) {
            fail++;
            lines.add("维度 FAIL 拱门无法点燃（框架扫描未识别）");
            clearArch(level, base);
            return fail;
        }

        int filled = countPortal(level, base);
        if (filled != 6) {
            fail++;
            lines.add("维度 FAIL 点燃后门内块数 " + filled + "，应为 6");
        }

        // A complete arch must stay standing when a neighbour changes but the frame is intact.
        level.setBlock(base.offset(1, 2, 0).east(6), Blocks.STONE.defaultBlockState(), 3);
        int stillThere = countPortal(level, base);
        if (stillThere != filled) {
            fail++;
            lines.add("维度 FAIL 无关方块变化导致门体消失（" + filled + " → " + stillThere + "）");
        }

        // Breaking the lintel collapses the sheet: this is the updateShape contract.
        level.destroyBlock(base.offset(1, 4, 0), false);
        int afterBreak = countPortal(level, base);
        if (afterBreak != 0) {
            fail++;
            lines.add("维度 FAIL 破坏框石后仍有 " + afterBreak + " 块门体残留");
        }

        lines.add("维度 传送门: 点燃 " + filled + " 块，无关变化后 " + stillThere
                + " 块，破坏框后 " + afterBreak + " 块" + (fail == 0 ? "，符合预期" : ""));
        clearArch(level, base);
        return fail;
    }

    /** A 4x5 frame of rift blocks with an untouched 2x3 opening, standing on the room floor. */
    private static void buildArch(ServerLevel level, BlockPos base) {
        BlockState frame = MagRift.RIFT_FRAME.get().defaultBlockState();
        for (int x = 0; x <= 3; x++) {
            for (int y = 0; y <= 4; y++) {
                boolean edge = x == 0 || x == 3 || y == 0 || y == 4;
                level.setBlock(base.offset(x, y, 0), edge ? frame : Blocks.AIR.defaultBlockState(), 3);
            }
        }
        // Floor under the opening so the arch is not floating over a void.
        for (int x = 0; x <= 3; x++) {
            level.setBlock(base.offset(x, -1, 0), Blocks.STONE.defaultBlockState(), 3);
        }
    }

    private static int countPortal(ServerLevel level, BlockPos base) {
        int count = 0;
        for (int x = 1; x <= 2; x++) {
            for (int y = 1; y <= 3; y++) {
                if (level.getBlockState(base.offset(x, y, 0)).is(MagRift.RIFT_PORTAL.get())) {
                    count++;
                }
            }
        }
        return count;
    }

    /** Removes the test arch so repeated audit runs in the same world stay idempotent. */
    private static void clearArch(ServerLevel level, BlockPos base) {
        clearTestSite(level);
    }

    /**
     * Where the rift test arch is built: a fixed spot in the spawn room.
     *
     * <p>Placed off-centre on purpose. The arch is four blocks wide, and an arch straddling the
     * room centre would put a frame block in the very column the head-room check samples — the
     * audit would then fail the generator for a block the audit itself placed.</p>
     */
    private static BlockPos testSite() {
        return DungeonGrid.cellCentre(0, 0).offset(-5, 0, -4);
    }

    /**
     * Blanks a generous box around the test site.
     *
     * <p>Only {@code magicraft} blocks and the pad are cleared, not the room: this must leave the
     * generator's own floor, walls and ceiling untouched, otherwise the next check would be
     * measuring a hole the audit itself dug.</p>
     */
    private static void clearTestSite(ServerLevel level) {
        BlockPos base = testSite();
        removeRiftBlocks(level, base, -2, 5, 0, 7, -1, 1);
        // The stone pad the arch sits on goes back to the chapter's own floor block, so the spawn
        // room ends up exactly as the generator left it rather than with a patch of vanilla stone.
        BlockState floorBlock = ChapterTheme.of(DungeonGrid.chapter(0, 0)).floor().defaultBlockState();
        for (int x = -2; x <= 5; x++) {
            for (int z = -1; z <= 1; z++) {
                BlockPos pad = base.offset(x, -1, z);
                if (level.getBlockState(pad).is(Blocks.STONE)) {
                    level.setBlock(pad, floorBlock, 3);
                }
            }
        }
    }

    /**
     * Returns the spawn room to the state the generator would produce: no rift blocks anywhere, and
     * a floor block under every column.
     *
     * <p>Restoring the floor is what makes this heal rather than merely demolish. A previous audit
     * version placed its arch across the room centre and then removed the pad underneath, leaving a
     * one-block hole that the next run would blame on the generator.</p>
     */
    private static void resetSpawnRoom(ServerLevel level) {
        BlockPos origin = DungeonGrid.cellCentre(0, 0)
                .offset(-DungeonGrid.CELL / 2, 0, -DungeonGrid.CELL / 2);
        removeRiftBlocks(level, origin, 0, DungeonGrid.CELL - 1, -2, 9, 0, DungeonGrid.CELL - 1);

        BlockState floorBlock = ChapterTheme.of(DungeonGrid.chapter(0, 0)).floor().defaultBlockState();
        for (int x = 0; x < DungeonGrid.CELL; x++) {
            for (int z = 0; z < DungeonGrid.CELL; z++) {
                BlockPos floor = origin.offset(x, -1, z);
                if (level.getBlockState(floor).isAir()) {
                    level.setBlock(floor, floorBlock, 3);
                }
            }
        }
    }

    /** Deletes rift frame and portal blocks inside an inclusive offset box around {@code base}. */
    private static void removeRiftBlocks(ServerLevel level, BlockPos base,
                                         int fromX, int toX, int fromY, int toY,
                                         int fromZ, int toZ) {
        for (int x = fromX; x <= toX; x++) {
            for (int y = fromY; y <= toY; y++) {
                for (int z = fromZ; z <= toZ; z++) {
                    BlockPos pos = base.offset(x, y, z);
                    BlockState state = level.getBlockState(pos);
                    if (state.is(MagRift.RIFT_FRAME.get()) || state.is(MagRift.RIFT_PORTAL.get())) {
                        level.setBlock(pos, Blocks.AIR.defaultBlockState(), 3);
                    }
                }
            }
        }
    }
}
