package com.magicraft.dim;

import com.magicraft.registry.MagRift;
import net.minecraft.core.BlockPos;
import net.minecraft.core.Direction;
import net.minecraft.tags.BlockTags;
import net.minecraft.util.Mth;
import net.minecraft.world.level.BlockGetter;
import net.minecraft.world.level.LevelAccessor;
import net.minecraft.world.level.block.Block;
import net.minecraft.world.level.block.state.BlockState;
import org.jetbrains.annotations.Nullable;

import java.util.Optional;
import java.util.function.Predicate;

/**
 * Frame detection for the rift, because vanilla's {@link net.minecraft.world.level.portal.PortalShape}
 * cannot be reused.
 *
 * <p>That class is not parameterised by block: it recognises an empty frame but then fills it with
 * {@code minecraft:nether_portal} and counts existing {@code minecraft:nether_portal} blocks when it
 * decides whether a shape is complete. Pointing a diamond frame at it would therefore open a nether
 * portal inside the arch. This is the same algorithm with the portal and frame blocks swapped, and
 * with the frame predicate narrowed from "any block that says it is a frame" to the rift mineral
 * itself — so an obsidian arch next to a rift frame cannot be claimed by the wrong portal.</p>
 *
 * <p>The walk order matters and is copied deliberately: measure down to the floor first, then walk
 * right until a frame block, then up the left column until the frame stops. Doing it in any other
 * order turns an L-shaped stone wall into a phantom portal.</p>
 */
public final class RiftShape {

    /** Vanilla's limits: smallest arch a player fits through, largest the classic search allows. */
    public static final int MIN_WIDTH = 2;
    public static final int MAX_WIDTH = 21;
    public static final int MIN_HEIGHT = 3;
    public static final int MAX_HEIGHT = 21;

    // Deliberately not cached in static fields: this class is first touched from a block hook, but
    // it can also be loaded by the resource reload or by creative-tab code before the item
    // registry has frozen, and resolving a DeferredBlock there throws instead of answering.
    private static Block frame() {
        return MagRift.RIFT_FRAME.get();
    }

    private static Block portal() {
        return MagRift.RIFT_PORTAL.get();
    }

    private final Direction.Axis axis;
    private final Direction rightDir;
    private final BlockPos bottomLeft;
    private final int width;
    private final int height;
    private final int existingBlocks;

    private RiftShape(Direction.Axis axis, Direction rightDir, BlockPos bottomLeft,
                      int width, int height, int existingBlocks) {
        this.axis = axis;
        this.rightDir = rightDir;
        this.bottomLeft = bottomLeft;
        this.width = width;
        this.height = height;
        this.existingBlocks = existingBlocks;
    }

    /** An opening of exactly the given bounds, with no frame walked: used by the exit builder. */
    public static RiftShape of(Direction.Axis axis, BlockPos bottomLeft, int width, int height) {
        return new RiftShape(axis, axis == Direction.Axis.X ? Direction.WEST : Direction.SOUTH,
                bottomLeft, width, height, 0);
    }

    /**
     * The first complete, still-empty shape straddling {@code pos}, trying the given axis first.
     *
     * <p>Both axes are tried because the player right-clicks a frame block, not the opening, and the
     * block they clicked is orthogonal to the arch's axis about half the time.</p>
     */
    public static Optional<RiftShape> findEmpty(BlockGetter level, BlockPos pos, Direction.Axis axis) {
        Predicate<RiftShape> empty = shape -> shape.isValid() && shape.existingBlocks == 0;
        Optional<RiftShape> found = Optional.of(findAny(level, pos, axis)).filter(empty);
        if (found.isPresent()) {
            return found;
        }
        Direction.Axis other = axis == Direction.Axis.X ? Direction.Axis.Z : Direction.Axis.X;
        return Optional.of(findAny(level, pos, other)).filter(empty);
    }

    /** The shape the portal block at {@code pos} belongs to, complete or not. */
    public static RiftShape findAny(BlockGetter level, BlockPos pos, Direction.Axis axis) {
        Direction right = axis == Direction.Axis.X ? Direction.WEST : Direction.SOUTH;
        BlockPos corner = bottomLeft(level, right, pos);
        if (corner == null) {
            return new RiftShape(axis, right, pos, 0, 0, 0);
        }
        int width = width(level, corner, right);
        if (width == 0) {
            return new RiftShape(axis, right, corner, 0, 0, 0);
        }
        int[] measured = new int[1];
        int height = height(level, corner, right, width, measured);
        return new RiftShape(axis, right, corner, width, height, measured[0]);
    }

    @Nullable
    private static BlockPos bottomLeft(BlockGetter level, Direction right, BlockPos pos) {
        int floor = Math.max(level.getMinY(), pos.getY() - MAX_HEIGHT);
        BlockPos cursor = pos;
        while (cursor.getY() > floor && isEmpty(level.getBlockState(cursor.below()))) {
            cursor = cursor.below();
        }
        Direction left = right.getOpposite();
        int distance = edgeDistance(level, cursor, left) - 1;
        return distance < 0 ? null : cursor.relative(left, distance);
    }

    private static int width(BlockGetter level, BlockPos bottomLeft, Direction right) {
        int measured = edgeDistance(level, bottomLeft, right);
        return measured >= MIN_WIDTH && measured <= MAX_WIDTH ? measured : 0;
    }

    /**
     * Steps along {@code dir} while the column above the floor stays open and framed underneath.
     *
     * <p>Returns 0 when the walk hits something that is neither air nor frame — that is the
     * signature of a mistyped frame, and answering 0 keeps it from being half-opened.</p>
     */
    private static int edgeDistance(BlockGetter level, BlockPos from, Direction dir) {
        BlockPos.MutableBlockPos cursor = new BlockPos.MutableBlockPos();
        for (int i = 0; i <= MAX_WIDTH; i++) {
            cursor.set(from).move(dir, i);
            BlockState state = level.getBlockState(cursor);
            if (!isEmpty(state)) {
                if (state.is(frame())) {
                    return i;
                }
                break;
            }
            if (!level.getBlockState(cursor.move(Direction.DOWN)).is(frame())) {
                break;
            }
        }
        return 0;
    }

    private static int height(BlockGetter level, BlockPos bottomLeft, Direction right, int width, int[] existing) {
        int measured = topDistance(level, bottomLeft, right, width, existing);
        if (measured < MIN_HEIGHT || measured > MAX_HEIGHT) {
            return 0;
        }
        return hasTopFrame(level, bottomLeft, right, width, measured) ? measured : 0;
    }

    private static boolean hasTopFrame(BlockGetter level, BlockPos bottomLeft, Direction right,
                                       int width, int height) {
        BlockPos.MutableBlockPos cursor = new BlockPos.MutableBlockPos();
        for (int i = 0; i < width; i++) {
            cursor.set(bottomLeft).move(Direction.UP, height).move(right, i);
            if (!level.getBlockState(cursor).is(frame())) {
                return false;
            }
        }
        return true;
    }

    /** Walks up until a side frame block stops it, counting the portal blocks already inside. */
    private static int topDistance(BlockGetter level, BlockPos bottomLeft, Direction right,
                                   int width, int[] existing) {
        BlockPos.MutableBlockPos cursor = new BlockPos.MutableBlockPos();
        for (int y = 0; y < MAX_HEIGHT; y++) {
            cursor.set(bottomLeft).move(Direction.UP, y).move(right, -1);
            if (!level.getBlockState(cursor).is(frame())) {
                return y;
            }
            cursor.set(bottomLeft).move(Direction.UP, y).move(right, width);
            if (!level.getBlockState(cursor).is(frame())) {
                return y;
            }
            for (int x = 0; x < width; x++) {
                cursor.set(bottomLeft).move(Direction.UP, y).move(right, x);
                BlockState state = level.getBlockState(cursor);
                if (!isEmpty(state)) {
                    return y;
                }
                if (state.is(portal())) {
                    existing[0]++;
                }
            }
        }
        return MAX_HEIGHT;
    }

    private static boolean isEmpty(BlockState state) {
        return state.isAir() || state.is(BlockTags.FIRE) || state.is(portal());
    }

    public boolean isValid() {
        return this.width >= MIN_WIDTH && this.width <= MAX_WIDTH
                && this.height >= MIN_HEIGHT && this.height <= MAX_HEIGHT;
    }

    /** True when every interior block is already a portal block: the arch is open. */
    public boolean isComplete() {
        return this.isValid() && this.existingBlocks == this.width * this.height;
    }

    /** Fills the interior with portal blocks of this shape's axis. */
    public void createPortalBlocks(LevelAccessor level) {
        BlockState portal = portal().defaultBlockState().setValue(RiftPortalBlock.AXIS, this.axis);
        BlockPos.betweenClosed(this.bottomLeft,
                        this.bottomLeft.relative(Direction.UP, this.height - 1).relative(this.rightDir, this.width - 1))
                .forEach(pos -> level.setBlock(pos, portal, 18));
    }

    public Direction.Axis axis() {
        return this.axis;
    }

    public Direction rightDir() {
        return this.rightDir;
    }

    public BlockPos bottomLeft() {
        return this.bottomLeft;
    }

    public int width() {
        return this.width;
    }

    public int height() {
        return this.height;
    }

    /**
     * The block that a teleport into this shape should land on: the middle of the floor opening,
     * dropped to the bottom row so the passenger arrives standing rather than falling.
     */
    public BlockPos entryPos() {
        return this.bottomLeft.offset(Mth.floor(this.width / 2.0), 0, 0)
                .relative(this.rightDir, 0);
    }
}
