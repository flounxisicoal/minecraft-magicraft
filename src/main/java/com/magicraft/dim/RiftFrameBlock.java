package com.magicraft.dim;

import com.magicraft.registry.MagBlocks;
import com.magicraft.registry.MagRift;
import net.minecraft.core.BlockPos;
import net.minecraft.core.Direction;
import net.minecraft.core.particles.ParticleTypes;
import net.minecraft.sounds.SoundEvents;
import net.minecraft.sounds.SoundSource;
import net.minecraft.util.RandomSource;
import net.minecraft.world.InteractionHand;
import net.minecraft.world.InteractionResult;
import net.minecraft.world.entity.player.Player;
import net.minecraft.world.item.ItemStack;
import net.minecraft.world.item.Items;
import net.minecraft.world.level.Level;
import net.minecraft.world.level.block.Block;
import net.minecraft.world.level.block.SoundType;
import net.minecraft.world.level.block.state.BlockBehaviour;
import net.minecraft.world.level.block.state.BlockState;
import net.minecraft.world.level.material.MapColor;
import net.minecraft.world.phys.BlockHitResult;

/**
 * The rift frame: the mineral block a player builds an arch out of to open the dungeon.
 *
 * <p>It ships as a plain full block of crystal-laced stone. Two details matter. First it reports
 * itself as a portal frame, which is what lets the shared scanner in {@link RiftShape} treat it
 * exactly like obsidian. Second it is the thing a player ignites, so the empty arch sitting in the
 * world does nothing until they spend a spell crystal on it, which keeps the first entry a
 * deliberate act rather than an accident.</p>
 *
 * <p>Lighting works the way a nether portal does — any lit arch completes, whichever block the
 * player touched — because the scan runs from the touched frame block outwards.</p>
 */
public class RiftFrameBlock extends Block {

    /** How many crystals one ignition costs. Enough to matter, not enough to block progress. */
    public static final int IGNITION_COST = 1;

    public RiftFrameBlock(BlockBehaviour.Properties props) {
        super(props);
    }

    public static BlockBehaviour.Properties props() {
        return BlockBehaviour.Properties.of()
                .mapColor(MapColor.DEEPSLATE)
                .strength(5.0f, 12.0f)
                .sound(SoundType.DEEPSLATE_TILES)
                .lightLevel(state -> 5)
                .requiresCorrectToolForDrops();
    }

    /** Vanilla's frame scanner only looks at this hook, so this one line is the whole integration. */
    @Override
    public boolean isPortalFrame(BlockState state, net.minecraft.world.level.BlockGetter level, BlockPos pos) {
        return true;
    }

    /**
     * Ignition. Used by a crystal in the player's hand and returns success only when a portal
     * actually appeared, so an incomplete arch does not silently swallow the crystal.
     */
    @Override
    protected InteractionResult useItemOn(ItemStack stack, BlockState state, Level level,
                                          BlockPos pos, Player player, InteractionHand hand,
                                          BlockHitResult hit) {
        if (!isIgniter(stack)) {
            return InteractionResult.TRY_WITH_EMPTY_HAND;
        }
        if (level.isClientSide()) {
            return InteractionResult.SUCCESS;
        }
        boolean lit = tryIgnite(level, pos);
        if (!lit) {
            return InteractionResult.TRY_WITH_EMPTY_HAND;
        }
        if (!player.getAbilities().instabuild) {
            stack.shrink(IGNITION_COST);
        }
        level.playSound(null, pos, SoundEvents.BEACON_ACTIVATE, SoundSource.BLOCKS, 0.8f, 1.4f);
        return InteractionResult.SUCCESS;
    }

    /** A crystal or a fire charge opens the rift; everything else falls through to normal use. */
    private static boolean isIgniter(ItemStack stack) {
        return stack.is(MagBlocks.SPELL_CRYSTAL.get()) || stack.is(Items.FIRE_CHARGE);
    }

    /**
     * Finds the empty arch around {@code framePos} and fills it with portal blocks.
     *
     * <p>Tried on both horizontal axes because a frame touched on its side wall still has to find
     * the arch that runs perpendicular to it.</p>
     */
    public static boolean tryIgnite(Level level, BlockPos framePos) {
        for (Direction.Axis axis : new Direction.Axis[] {Direction.Axis.X, Direction.Axis.Z}) {
            var candidate = RiftShape.findEmpty(level, framePos, axis);
            if (candidate.isPresent()) {
                candidate.get().createPortalBlocks(level);
                return true;
            }
        }
        return false;
    }

    /** Slow drifting motes from a lit arch, so the frame reads as charged before ignition. */
    @Override
    public void animateTick(BlockState state, Level level, BlockPos pos, RandomSource random) {
        if (random.nextInt(8) != 0) {
            return;
        }
        double x = pos.getX() + 0.5 + (random.nextDouble() - 0.5) * 0.9;
        double y = pos.getY() + 0.5 + (random.nextDouble() - 0.5) * 0.9;
        double z = pos.getZ() + 0.5 + (random.nextDouble() - 0.5) * 0.9;
        level.addParticle(ParticleTypes.END_ROD, x, y, z, 0.0, 0.01, 0.0);
    }

}
