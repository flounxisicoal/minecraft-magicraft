package com.magicraft.registry;

import com.magicraft.MagicraftMod;
import com.magicraft.dim.RiftFrameBlock;
import com.magicraft.dim.RiftPortalBlock;
import net.minecraft.core.registries.Registries;
import net.minecraft.resources.ResourceKey;
import net.minecraft.world.item.BlockItem;
import net.minecraft.world.item.Item;
import net.neoforged.neoforge.registries.DeferredBlock;
import net.neoforged.neoforge.registries.DeferredItem;
import net.neoforged.neoforge.registries.DeferredRegister;

/**
 * The rift: the mineral block that opens the dungeon, and the portal sheet it holds.
 *
 * <p>These live in their own register rather than in {@link MagBlocks} because they are copy
 * properties of the dimension rather than of the spell economy — the frame is the only block in the
 * mod whose usefulness is "build an arch out of it".</p>
 */
public final class MagRift {

    public static final DeferredRegister.Blocks BLOCKS =
            DeferredRegister.createBlocks(MagicraftMod.MOD_ID);
    public static final DeferredRegister.Items ITEMS =
            DeferredRegister.createItems(MagicraftMod.MOD_ID);

    /**
     * The frame mineral. Deliberately cheap to make but not findable as ore: it is crafted, so
     * opening the dungeon is a project rather than a lucky strike.
     */
    public static final DeferredBlock<RiftFrameBlock> RIFT_FRAME =
            BLOCKS.registerBlock("rift_frame", RiftFrameBlock::new, RiftFrameBlock.props());

    /** The portal sheet itself. Never obtained, never placed by a player. */
    public static final DeferredBlock<RiftPortalBlock> RIFT_PORTAL =
            BLOCKS.registerBlock("rift_portal", RiftPortalBlock::new, RiftPortalBlock.props());

    public static final DeferredItem<BlockItem> RIFT_FRAME_ITEM =
            ITEMS.registerSimpleBlockItem("rift_frame", RIFT_FRAME);

    private MagRift() {}

    /** Properties for the frame's item form, matching the block's own registry key. */
    public static Item.Properties itemProps(String name) {
        return new Item.Properties().setId(ResourceKey.create(Registries.ITEM, MagicraftMod.id(name)));
    }
}
