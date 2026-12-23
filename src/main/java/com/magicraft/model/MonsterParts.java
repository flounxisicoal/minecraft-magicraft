package com.magicraft.model;

import com.magicraft.mob.Form;
import java.util.List;

/**
 * Body geometry for the monster roster.
 *
 * <p>This is the third set of shapes in the mod, after {@link PartSpec#BOLT} and
 * {@link PartSpec#SUMMON}, and it follows the same contract: a {@code List<PartSpec>} is the only
 * description of a body, the model builder in {@code client.model} turns it into a
 * {@code LayerDefinition}, and {@code _tools/gen} paints a matching atlas from the very same rows.
 * A cube can therefore never be textured by an island that belongs to another part.</p>
 *
 * <p>Magicraft ships 378 monsters, but they share a handful of silhouettes. Three of them cover 128
 * rows: {@link #BIPED} for the humanoid families (枪手, 法师, 狱卒, 筋肉人...), {@link #HOUND} for the
 * six-legged crawlers that fill the early chapters (蜘蛛, 蜈蚣, 骨虫), and {@link #MECH} for the
 * endless-era machines. Bodies are modelled in units of 16 to the block, feet at {@code y=0} and
 * everything above it in negative {@code y} — the convention vanilla models use, where {@code +y}
 * points down.</p>
 *
 * <p>Each body is drawn into a 128x128 atlas; the UV corner of every box is chosen by hand so no two
 * box nets overlap, which {@code GenMonsterTextures} verifies before it writes a pixel.</p>
 */
public final class MonsterParts {

    private MonsterParts() {}

    /**
     * A humanoid: pelvis, chest, head, two arms and two legs, plus a collar seam.
     *
     * <p>The rig is the one thing the roster needs across grades — a 骷髅士兵 and a 约翰·沃森 are the
     * same skeleton at different scales — so the joints are the pivots: shoulders at {@code y=-22},
     * hips at {@code y=-13}, the neck at {@code y=-23}. Arms hang from the shoulder, which is what
     * makes a swing look like an arm rather than a flying slab. The body is 31 units tall, about two
     * blocks, which is the size the renderer then scales to each monster's own height.</p>
     */
    public static final List<PartSpec> BIPED = List.of(
            PartSpec.box("body", 0, 0, 8, 10, 5, -4.0f, -23.0f, -2.5f),
            PartSpec.hinged("head", 30, 0, 8, 8, 8, -4.0f, -8.0f, -4.0f,
                    0.0f, -23.0f, 0.0f, 0.0f, 0.0f, 0.0f),
            PartSpec.hinged("arm_l", 0, 18, 2, 11, 2, -1.0f, 0.0f, -1.0f,
                    -5.0f, -22.0f, 0.0f, 0.0f, 0.0f, 0.08f),
            PartSpec.hinged("arm_r", 10, 18, 2, 11, 2, -1.0f, 0.0f, -1.0f,
                    5.0f, -22.0f, 0.0f, 0.0f, 0.0f, -0.08f),
            PartSpec.hinged("leg_l", 20, 18, 3, 13, 3, -1.5f, 0.0f, -1.5f,
                    -2.0f, -13.0f, 0.0f, 0.0f, 0.0f, 0.0f),
            PartSpec.hinged("leg_r", 34, 18, 3, 13, 3, -1.5f, 0.0f, -1.5f,
                    2.0f, -13.0f, 0.0f, 0.0f, 0.0f, 0.0f),
            PartSpec.box("collar", 48, 18, 9, 2, 6, -4.5f, -25.0f, -3.0f));

    /**
     * A low crawler: shallow body on six legs, a jaw and a stub tail.
     *
     * <p>Six legs rather than eight because this body also stands in for the 蜈蚣 and 骨虫 segment
     * families, which read as a low many-legged silhouette. Legs are hinged where they meet the
     * shell (y=-6), so the gait swings them from the hip; the jaw hinges at the back of the skull so
     * it opens downward-forward, and the tail sways at the rear.</p>
     */
    public static final List<PartSpec> HOUND = List.of(
            PartSpec.box("body", 0, 0, 9, 7, 16, -4.5f, -13.0f, -8.0f),
            PartSpec.hinged("head", 54, 0, 7, 6, 7, -3.5f, -6.0f, -7.0f,
                    0.0f, -12.0f, -8.0f, 0.0f, 0.0f, 0.0f),
            PartSpec.hinged("jaw", 54, 16, 6, 3, 6, -3.0f, 0.0f, -6.0f,
                    0.0f, -13.0f, -8.0f, 0.0f, 0.0f, 0.0f),
            PartSpec.hinged("leg_fl", 0, 28, 2, 6, 2, -1.0f, 0.0f, -1.0f,
                    -4.0f, -6.0f, -6.0f, 0.0f, 0.0f, 0.0f),
            PartSpec.hinged("leg_fr", 10, 28, 2, 6, 2, -1.0f, 0.0f, -1.0f,
                    4.0f, -6.0f, -6.0f, 0.0f, 0.0f, 0.0f),
            PartSpec.hinged("leg_ml", 20, 28, 2, 6, 2, -1.0f, 0.0f, -1.0f,
                    -4.5f, -6.0f, 0.0f, 0.0f, 0.0f, 0.0f),
            PartSpec.hinged("leg_mr", 30, 28, 2, 6, 2, -1.0f, 0.0f, -1.0f,
                    4.5f, -6.0f, 0.0f, 0.0f, 0.0f, 0.0f),
            PartSpec.hinged("leg_bl", 40, 28, 2, 6, 2, -1.0f, 0.0f, -1.0f,
                    -4.0f, -6.0f, 6.0f, 0.0f, 0.0f, 0.0f),
            PartSpec.hinged("leg_br", 50, 28, 2, 6, 2, -1.0f, 0.0f, -1.0f,
                    4.0f, -6.0f, 6.0f, 0.0f, 0.0f, 0.0f),
            PartSpec.hinged("tail", 62, 28, 2, 2, 6, -1.0f, 0.0f, 0.0f,
                    0.0f, -12.0f, 8.0f, 0.0f, 0.0f, 0.0f));

    /**
     * A machine: boxy chassis on two treads, a turret, a cannon barrel and an antenna.
     *
     * <p>Treads are why this is not a wide {@link #BIPED}: the endless-era machines roll, so their
     * animation is a bob and a barrel recoil rather than a leg swing. The barrel is hinged at the
     * turret so it can depress, and the antenna wobbles.</p>
     */
    public static final List<PartSpec> MECH = List.of(
            PartSpec.box("hull", 0, 0, 12, 8, 14, -6.0f, -14.0f, -7.0f),
            PartSpec.hinged("turret", 56, 0, 8, 5, 8, -4.0f, -5.0f, -4.0f,
                    0.0f, -17.0f, 0.0f, 0.0f, 0.0f, 0.0f),
            PartSpec.hinged("barrel", 92, 0, 3, 3, 9, -1.5f, -1.5f, -9.0f,
                    0.0f, -15.5f, -3.0f, 0.0f, 0.0f, 0.0f),
            PartSpec.box("track_l", 0, 28, 4, 6, 14, -7.0f, -6.0f, -7.0f),
            PartSpec.box("track_r", 40, 28, 4, 6, 14, 3.0f, -6.0f, -7.0f),
            PartSpec.hinged("antenna", 84, 20, 1, 6, 1, -0.5f, -6.0f, -0.5f,
                    3.0f, -17.0f, 0.0f, 0.0f, 0.0f, 0.0f));

    /** Bodies that have a rig, in the order {@code _tools/gen} paints them. */
    public static final List<Named> ALL = List.of(
            new Named("biped", BIPED),
            new Named("hound", HOUND),
            new Named("mech", MECH));

    /**
     * Which rig draws a given silhouette.
     *
     * <p>Three rigs cover thirteen forms, so this mapping is where the compromise lives. It is kept
     * here rather than in the renderer because the texture generator needs it too — a form mapped to
     * the hound is painted from the hound's rows, and the two tables must not disagree.</p>
     *
     * <p>The pairings are by proportion, not by taxonomy: a {@code FLYER} is a squat body with
     * limbs sticking out, which the hound's splayed legs read better than a swinging biped's arms;
     * an {@code EYE} and an {@code ORB} both hang from a stalk or float, which the mech's turret-less
     * chassis cannot do, so they take the biped. {@code SLIME} keeps the biped only as a placeholder
     * until it earns a rig of its own.</p>
     */
    public static String rigFor(Form form) {
        return switch (form) {
            case SPIDER, WORM, FLYER -> "hound";
            case MECH, TURRET -> "mech";
            default -> "biped";
        };
    }

    /** One body plus the atlas file it is painted to. */
    public record Named(String file, List<PartSpec> parts) {}
}
