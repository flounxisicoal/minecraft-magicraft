package com.magicraft.dim;

import java.util.List;
import net.minecraft.world.level.block.Block;
import net.minecraft.world.level.block.Blocks;

/**
 * Visual identity of one chapter, taken from the room themes the game uses per chapter.
 *
 * <p>Magicraft tints each chapter's rooms with its own palette (chapter 1 stone, chapter 2 cliff,
 * chapter 3 water, chapter 4 shop/ember, chapter 5 boss-arena crimson, then endless). Reproducing
 * that mapping in blocks is what makes a ring legible: a player who has walked far enough to see
 * different walls knows they have changed chapter without reading a counter.</p>
 *
 * <p>Accents are the mod's own crystal blocks, so every chapter also glows: the dungeon is lit by
 * the thing the player came to harvest, not by torches they would have to bring.</p>
 */
public record ChapterTheme(int chapter, String label,
                           Block floor, Block wall, Block accent, Block ceiling) {

    /** The six chapter palettes, in order. Index 0 is chapter 1. */
    public static final List<ChapterTheme> THEMES = List.of(
            new ChapterTheme(1, "stone",
                    Blocks.STONE_BRICKS, Blocks.MOSSY_STONE_BRICKS,
                    Blocks.AMETHYST_BLOCK, Blocks.DEEPSLATE_TILES),
            new ChapterTheme(2, "cliff",
                    Blocks.TUFF, Blocks.POLISHED_TUFF,
                    Blocks.AMETHYST_BLOCK, Blocks.TUFF_BRICKS),
            new ChapterTheme(3, "water",
                    Blocks.PRISMARINE_BRICKS, Blocks.DARK_PRISMARINE,
                    Blocks.AMETHYST_BLOCK, Blocks.PRISMARINE),
            new ChapterTheme(4, "ember",
                    Blocks.POLISHED_BLACKSTONE_BRICKS, Blocks.POLISHED_BLACKSTONE,
                    Blocks.AMETHYST_BLOCK, Blocks.BLACKSTONE),
            new ChapterTheme(5, "crimson",
                    Blocks.NETHER_BRICKS, Blocks.RED_NETHER_BRICKS,
                    Blocks.AMETHYST_BLOCK, Blocks.NETHER_BRICKS),
            new ChapterTheme(6, "endless",
                    Blocks.END_STONE_BRICKS, Blocks.PURPUR_BLOCK,
                    Blocks.AMETHYST_BLOCK, Blocks.PURPUR_PILLAR));

    private static final ChapterTheme FALLBACK = THEMES.get(0);

    /** Palette for a chapter number, clamped into the table. */
    public static ChapterTheme of(int chapter) {
        if (chapter <= 0) {
            return FALLBACK;
        }
        int index = Math.min(THEMES.size() - 1, chapter - 1);
        return THEMES.get(index);
    }
}
