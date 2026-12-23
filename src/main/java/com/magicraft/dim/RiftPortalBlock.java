package com.magicraft.dim;

import com.mojang.serialization.MapCodec;
import net.minecraft.core.BlockPos;
import net.minecraft.core.Direction;
import net.minecraft.core.particles.ParticleTypes;
import net.minecraft.resources.ResourceKey;
import net.minecraft.server.level.ServerLevel;
import net.minecraft.sounds.SoundEvents;
import net.minecraft.sounds.SoundSource;
import net.minecraft.util.RandomSource;
import net.minecraft.world.entity.Entity;
import net.minecraft.world.entity.Relative;
import net.minecraft.world.level.BlockGetter;
import net.minecraft.world.level.Level;
import net.minecraft.world.level.LevelReader;
import net.minecraft.world.level.ScheduledTickAccess;
import net.minecraft.world.level.block.Block;
import net.minecraft.world.level.block.Blocks;
import net.minecraft.world.level.block.Portal;
import net.minecraft.world.level.block.state.BlockBehaviour;
import net.minecraft.world.level.block.state.BlockState;
import net.minecraft.world.level.block.state.StateDefinition;
import net.minecraft.world.level.block.state.properties.BlockStateProperties;
import net.minecraft.world.level.block.state.properties.EnumProperty;
import net.minecraft.world.level.material.MapColor;
import net.minecraft.world.level.portal.TeleportTransition;
import net.minecraft.world.phys.Vec3;
import net.minecraft.world.phys.shapes.CollisionContext;
import net.minecraft.world.phys.shapes.VoxelShape;
import org.jetbrains.annotations.Nullable;

import java.util.Set;

/**
 * The rift: the doorway into the dungeon dimension, and the only way back out of it.
 *
 * <p>It is a real {@link Portal}, which is why the frame detection, the ignition and the
 * teleport all route through {@link RiftShape}, the frame scanner we own: vanilla's scanner fills
 * an empty arch with {@code minecraft:nether_portal} hard-coded, so it cannot serve a second
 * portal type. The enter/exit contract is still the vanilla one.</p>
 *
 * <p>Unlike the nether portal this one is a fixed-size arch: a 2x3 rift is the smallest that fits a
 * player, and the shape code allows up to 21x21, so we allow the full range rather than policing
 * players who want a grander gate.</p>
 */
public class RiftPortalBlock extends Block implements Portal {

    public static final MapCodec<RiftPortalBlock> CODEC = simpleCodec(RiftPortalBlock::new);
    public static final EnumProperty<Direction.Axis> AXIS = BlockStateProperties.HORIZONTAL_AXIS;

    private static final VoxelShape X_SHAPE = Block.box(0.0, 0.0, 6.0, 16.0, 16.0, 10.0);
    private static final VoxelShape Z_SHAPE = Block.box(6.0, 0.0, 0.0, 10.0, 16.0, 16.0);

    public RiftPortalBlock(BlockBehaviour.Properties props) {
        super(props);
        this.registerDefaultState(this.stateDefinition.any().setValue(AXIS, Direction.Axis.X));
    }

    /** Properties shared by the block and its item form. */
    public static BlockBehaviour.Properties props() {
        return BlockBehaviour.Properties.of()
                .mapColor(MapColor.COLOR_PURPLE)
                .strength(-1.0f, 3_600_000.0f)
                .noCollission()
                .noOcclusion()
                .lightLevel(state -> 11)
                .randomTicks();
    }

    @Override
    protected MapCodec<? extends RiftPortalBlock> codec() {
        return CODEC;
    }

    @Override
    protected void createBlockStateDefinition(StateDefinition.Builder<Block, BlockState> builder) {
        builder.add(AXIS);
    }

    @Override
    protected VoxelShape getShape(BlockState state, BlockGetter level, BlockPos pos, CollisionContext ctx) {
        return state.getValue(AXIS) == Direction.Axis.Z ? Z_SHAPE : X_SHAPE;
    }

    /**
     * The rift collapses when its frame is broken.
     *
     * <p>{@link RiftShape#findAny} is asked about the whole column, so breaking one frame
     * block anywhere around a portal removes every block of it instead of leaving a floating sheet
     * of portal that still teleports.</p>
     */
    @Override
    protected BlockState updateShape(BlockState state, LevelReader level, ScheduledTickAccess ticks,
                                     BlockPos pos, Direction direction, BlockPos neighbourPos,
                                     BlockState neighbourState, RandomSource random) {
        Direction.Axis axis = state.getValue(AXIS);
        boolean crossed = direction.getAxis() != axis && direction.getAxis().isHorizontal();
        if (!crossed && !neighbourState.is(this)
                && !RiftShape.findAny(level, pos, axis).isComplete()) {
            return Blocks.AIR.defaultBlockState();
        }
        return super.updateShape(state, level, ticks, pos, direction, neighbourPos, neighbourState, random);
    }

    @Override
    protected void entityInside(BlockState state, Level level, BlockPos pos, Entity entity) {
        if (entity.canUsePortal(false)) {
            entity.setAsInsidePortal(this, pos);
        }
    }

    /** Two seconds in the rift: long enough to read as a transition, short enough not to annoy. */
    @Override
    public int getPortalTransitionTime(ServerLevel level, Entity entity) {
        return 40;
    }

    @Override
    public void animateTick(BlockState state, Level level, BlockPos pos, RandomSource random) {
        for (int i = 0; i < 2; i++) {
            double x = pos.getX() + random.nextDouble();
            double y = pos.getY() + random.nextDouble();
            double z = pos.getZ() + random.nextDouble();
            level.addParticle(ParticleTypes.PORTAL, x, y, z,
                    (random.nextDouble() - 0.5) * 0.6, (random.nextDouble() - 0.5) * 0.6,
                    (random.nextDouble() - 0.5) * 0.6);
        }
    }

    @Nullable
    @Override
    public TeleportTransition getPortalDestination(ServerLevel level, Entity entity, BlockPos enteredAt) {
        boolean goingHome = level.dimension() == MagDimensions.DUNGEON;
        ResourceKey<Level> targetKey = goingHome ? Level.OVERWORLD : MagDimensions.DUNGEON;
        ServerLevel target = level.getServer().getLevel(targetKey);
        if (target == null) {
            return null;
        }

        BlockPos destination = goingHome
                ? RiftLink.findOrCreateRift(target, entity.blockPosition())
                : RiftLink.findOrCreateLanding(target, entity.blockPosition());

        if (destination == null) {
            return null;
        }

        level.playSound(null, enteredAt, SoundEvents.PORTAL_TRAVEL, SoundSource.BLOCKS, 0.25f, 1.0f);
        target.playSound(null, destination, SoundEvents.PORTAL_TRIGGER, SoundSource.BLOCKS, 0.5f, 1.0f);

        Vec3 spot = Vec3.atBottomCenterOf(destination);
        return new TeleportTransition(target, spot, Vec3.ZERO, entity.getYRot(), entity.getXRot(),
                Set.of(Relative.X_ROT), TeleportTransition.PLAY_PORTAL_SOUND);
    }

    @Override
    public Portal.Transition getLocalTransition() {
        return Portal.Transition.CONFUSION;
    }
}
