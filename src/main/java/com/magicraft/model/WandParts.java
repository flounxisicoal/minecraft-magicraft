package com.magicraft.model;

import java.util.List;

/**
 * Body geometry for a wand, shared by the hand renderer and the atlas painter.
 *
 * <p>This is the fourth set of shapes in the mod, after {@link PartSpec#BOLT},
 * {@link PartSpec#SUMMON} and {@code MonsterParts}, and it keeps the same contract: this list is the
 * only description of the object, the code in {@code client.wand} turns it into a
 * {@code LayerDefinition}, and {@code _tools/gen/GenWandTextures} paints the matching atlas from the
 * very same rows. A cube can therefore never be textured by an island that belongs to another part.</p>
 *
 * <p>The convention differs from the mobs on purpose. A wand lies along {@code +Z} — pommel at the
 * origin, tip at {@link #TIP_Z} — because it is held out in front of the hand rather than standing on
 * the ground, and because every wand sprite in the mod is drawn diagonally with the tip up and to the
 * right, which is a rotation of exactly this axis. Nothing here is symmetric about {@code y=0}: the
 * grip hangs below the shaft the way a fist wraps it.</p>
 *
 * <p>The numbers are read off the sprites. The 150 wand icons are all one silhouette family — a
 * dark handle, a small guard, a long shaft and an ornate head — so one mesh plus 150 colourways
 * gives the held model the same shape language as the inventory icon.</p>
 */
public final class WandParts {

    private WandParts() {}

    /** Side of the square atlas {@code GenWandTextures} paints. */
    public static final int ATLAS = 64;

    // The five boxes of a wand. UV corners are hand-placed so no two nets overlap; the generator
    // verifies that before it writes a pixel. Sizes are in model units, 16 to the block.
    //
    //   grip   6x3x6   pommel wrapping, centred on the origin and slightly under the shaft
    //   shaft  3x3x10  the longerons between grip and guard
    //   guard  4x4x1   the collar a hand rests against
    //   head   5x5x3   the crown the orb sits in
    //   orb    3x3x3   the part that glows
    //
    // Every pivot sits at the wand's root rather than at the box's own centre, which is what makes
    // the offsets above absolute positions in wand space. A centred pivot would translate each cube
    // by its own centre and then draw it from its offset again, doubling every part's distance from
    // the fist; the monster rigs want that doubling (a leg orbits its hip) but a wand is one
    // straight object, so all five parts hang off the same point.
    public static final PartSpec GRIP =
            PartSpec.hinged("grip", 0, 0, 3, 3, 6, -1.5f, -1.5f, -3.0f,
                    0.0f, 0.0f, 0.0f, 0.0f, 0.0f, 0.0f);
    public static final PartSpec SHAFT =
            PartSpec.hinged("shaft", 0, 12, 2, 2, 10, -1.0f, -1.0f, 3.0f,
                    0.0f, 0.0f, 0.0f, 0.0f, 0.0f, 0.0f);
    public static final PartSpec GUARD =
            PartSpec.hinged("guard", 0, 28, 4, 4, 1, -2.0f, -2.0f, 13.0f,
                    0.0f, 0.0f, 0.0f, 0.0f, 0.0f, 0.0f);
    public static final PartSpec HEAD =
            PartSpec.hinged("head", 0, 36, 5, 5, 3, -2.5f, -2.5f, 14.0f,
                    0.0f, 0.0f, 0.0f, 0.0f, 0.0f, 0.0f);
    public static final PartSpec ORB =
            PartSpec.hinged("orb", 18, 36, 3, 3, 3, -1.5f, -1.5f, 17.0f,
                    0.0f, 0.0f, 0.0f, 0.0f, 0.0f, 0.0f);

    /** The whole wand, in the order the generator paints it. */
    public static final List<PartSpec> ALL = List.of(GRIP, SHAFT, GUARD, HEAD, ORB);

    /** Model units along {@code +Z} where the orb ends: where a spell leaves the wand. */
    public static final float TIP_Z = 20.0f;

    /** Model units per block, the vanilla modelling scale. */
    public static final float UNITS_PER_BLOCK = 16.0f;

    /** Tip offset in blocks, for callers that only want the distance. */
    public static final float TIP_BLOCKS = TIP_Z / UNITS_PER_BLOCK;

    /** Where the pommel reaches behind the fist, in blocks. The only part behind the origin. */
    public static final float POMMEL_BLOCKS = 3.0f / UNITS_PER_BLOCK;
}
