package com.magicraft.registry;

import com.magicraft.MagicraftMod;
import net.minecraft.core.registries.Registries;
import net.minecraft.resources.ResourceKey;
import net.minecraft.util.valueproviders.UniformInt;
import net.minecraft.world.item.BlockItem;
import net.minecraft.world.item.Item;
import net.minecraft.world.level.block.Block;
import net.minecraft.world.level.block.DropExperienceBlock;
import net.minecraft.world.level.block.SoundType;
import net.minecraft.world.level.block.state.BlockBehaviour;
import net.minecraft.world.level.material.MapColor;
import net.neoforged.neoforge.registries.DeferredBlock;
import net.neoforged.neoforge.registries.DeferredItem;
import net.neoforged.neoforge.registries.DeferredRegister;

/**
 * Blocks and items for the survival half of the port: the ore that seeds the whole economy and a
 * compact storage block for mana crystals.
 *
 * <p>Mana crystals gate every cast, so this ore is the one world-gen feature the port adds. Stone
 * and deepslate variants mirror the vanilla ore layout, which lets one placed feature target both
 * stone and deepslate replaceables.</p>
 *
 * <p>{@code registerBlock} stamps the registry key onto the properties itself, so the properties
 * handed in must not carry an id of their own.</p>
 */
public final class MagBlocks {

    public static final DeferredRegister.Blocks BLOCKS = DeferredRegister.createBlocks(MagicraftMod.MOD_ID);
    public static final DeferredRegister.Items ITEMS = DeferredRegister.createItems(MagicraftMod.MOD_ID);

    /** Drops 1-3 mana crystals; iron tier keeps the first pickaxe enough to start progressing. */
    public static final DeferredBlock<DropExperienceBlock> SPELL_CRYSTAL_ORE =
            BLOCKS.registerBlock("spell_crystal_ore",
                    props -> new DropExperienceBlock(UniformInt.of(1, 3), props),
                    ore(MapColor.STONE, 3.0f));

    public static final DeferredBlock<DropExperienceBlock> DEEPSLATE_SPELL_CRYSTAL_ORE =
            BLOCKS.registerBlock("deepslate_spell_crystal_ore",
                    props -> new DropExperienceBlock(UniformInt.of(1, 3), props),
                    ore(MapColor.DEEPSLATE, 4.5f));

    /** Nine mana crystals packed together: storage, a building block, and a crafting shortcut. */
    public static final DeferredBlock<Block> SPELL_CRYSTAL_BLOCK =
            BLOCKS.registerBlock("spell_crystal_block", Block::new,
                    BlockBehaviour.Properties.of()
                            .mapColor(MapColor.COLOR_CYAN)
                            .strength(3.0f, 3.0f)
                            .sound(SoundType.AMETHYST)
                            .lightLevel(state -> 7));

    /** The mana crystal itself, dropped by the ore. */
    public static final DeferredItem<Item> SPELL_CRYSTAL =
            ITEMS.registerSimpleItem("spell_crystal", new Item.Properties());

    /** Dust left behind when a crystal is broken down; the cheap half of every recipe. */
    public static final DeferredItem<Item> SPELL_ESSENCE =
            ITEMS.registerSimpleItem("spell_essence", new Item.Properties());

    public static final DeferredItem<BlockItem> SPELL_CRYSTAL_ORE_ITEM =
            ITEMS.registerSimpleBlockItem("spell_crystal_ore", SPELL_CRYSTAL_ORE);

    public static final DeferredItem<BlockItem> DEEPSLATE_SPELL_CRYSTAL_ORE_ITEM =
            ITEMS.registerSimpleBlockItem("deepslate_spell_crystal_ore", DEEPSLATE_SPELL_CRYSTAL_ORE);

    public static final DeferredItem<BlockItem> SPELL_CRYSTAL_BLOCK_ITEM =
            ITEMS.registerSimpleBlockItem("spell_crystal_block", SPELL_CRYSTAL_BLOCK);

    private static BlockBehaviour.Properties ore(MapColor color, float hardness) {
        return BlockBehaviour.Properties.of()
                .mapColor(color)
                .strength(hardness, 3.0f)
                .sound(SoundType.STONE)
                .requiresCorrectToolForDrops();
    }

    private MagBlocks() {}

    /** Creates the item form for a block registered above, so both registers stay in step. */
    public static Item.Properties itemProps(String name) {
        return new Item.Properties().setId(ResourceKey.create(Registries.ITEM, MagicraftMod.id(name)));
    }
}
