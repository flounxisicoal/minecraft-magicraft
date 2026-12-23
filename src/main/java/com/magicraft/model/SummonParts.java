package com.magicraft.model;

import java.util.ArrayList;
import java.util.List;

/**
 * The seven summon rigs, one silhouette per family.
 *
 * <p>These used to be a single robed figure recoloured seven ways, which told the player "a summon
 * is here" but not which one. Each family now has its own parts, matching what the spell art in the
 * source game shows: 啵啵 is a bouncing teardrop, 克总之颅 a skull trailing tentacles, 克总之手 a
 * bony claw reaching up, 光之柱 a crystal column, 自行魔导书 an open book, 巨灵 a horned beast head
 * on fire, 自爆虫巢 an irregular fleshy nest.</p>
 *
 * <p>UV islands are allocated by a shelf packer instead of being typed by hand: sixty-odd boxes is
 * past the point where hand-placed coordinates stay trustworthy, and one overlapping island shows up
 * as a cube wearing another part's face. The packer reserves exactly the net a box needs
 * ({@link PartSpec#netWidth()} by {@link PartSpec#netHeight()}), so the painter in {@code _tools/gen}
 * and the mesh here can never disagree.</p>
 *
 * <p>Each rig gets its own atlas. Seven silhouettes with a dozen-odd boxes each do not share 128
 * pixels of texture without fighting over islands, and a per-rig sheet means a creature can be
 * repainted without touching its neighbours.</p>
 */
public final class SummonParts {

    /** Edge of each rig's own atlas. */
    public static final int ATLAS = 128;

    /** File stem of each rig's texture, in kind order. */
    public static final String[] RIG_NAMES = {
            "pop", "skull", "hand", "light", "grimoire", "genie", "hive",
    };

    private SummonParts() {}

    /**
     * 啵啵: a squat ball of goo, wider than it is tall, with two flippers.
     *
     * <p>The source art is very nearly a circle with a domed top — no spike, no tail. A pointed tip
     * turns it into a teardrop and is what made the first pass read as a different creature, so the
     * crown is flat and the body is the widest box in the rig.</p>
     */
    public static final List<PartSpec> POP = new Builder()
            .box("body", 14, 9, 14, -7.0f, -10.0f, -7.0f)
            .box("crown", 13, 3, 13, -6.5f, -13.0f, -6.5f)
            .box("tip", 12, 2, 12, -6.0f, -15.0f, -6.0f)
            .box("base", 11, 2, 11, -5.5f, -2.0f, -5.5f)
            .box("glow_eye_l", 3, 3, 2, -4.5f, -9.0f, -8.0f)
            .box("glow_eye_r", 3, 3, 2, 1.5f, -9.0f, -8.0f)
            .box("glow_mouth", 5, 2, 2, -2.5f, -6.0f, -8.0f)
            .build();

    /**
     * 克总之颅: a heavy cranium with a hinged jaw and six tentacle segments trailing down the front.
     *
     * <p>The segments are flat siblings rather than a chain — a layer definition hangs every part off
     * the root — so the curve comes from giving each segment its own base angle.</p>
     */
    public static final List<PartSpec> SKULL = new Builder()
            // The source silhouette runs 53% wide at the crown, 100% across the cheekbones and 51%
            // at the chin: a dome on a wide skull that tapers into a narrow face. Building it as one
            // slab plus a wider jaw inverts that, so the dome and the cheekbones are separate boxes.
            .box("dome", 13, 4, 10, -6.5f, -19.0f, -5.0f)
            .box("cranium", 21, 10, 15, -10.5f, -17.0f, -7.5f)
            .box("brow", 21, 2, 3, -10.5f, -14.0f, -10.5f)
            .hinge("jaw", 11, 5, 10, -5.5f, -7.0f, -5.0f, 0.0f, -7.0f, 0.0f, 0.0f, 0.0f, 0.0f)
            .box("glow_eye_l", 5, 3, 2, -8.0f, -13.0f, -9.5f)
            .box("glow_eye_r", 5, 3, 2, 3.0f, -13.0f, -9.5f)
            // The source sprite carries no long tentacles at all — it is a single head 205 wide by
            // 204 tall — so the trailing segments stay short enough to read as a neck, not a skirt.
            .hinge("tent_l", 3, 4, 3, -5.0f, -2.0f, 1.0f, -5.0f, -2.0f, 1.0f, 0.15f, 0.0f, 0.12f)
            .hinge("tent_r", 3, 4, 3, 2.0f, -2.0f, 1.0f, 2.0f, -2.0f, 1.0f, 0.15f, 0.0f, -0.12f)
            .hinge("tent_c", 3, 3, 3, -1.5f, -2.5f, 2.5f, -1.5f, -2.5f, 2.5f, 0.25f, 0.0f, 0.0f)
            .build();

    /**
     * 克总之手: a forearm rising from the floor, palm up, four fingers and a thumb splayed wide.
     *
     * <p>The source art reads as a broad claw, not a tall spike: the fingers open sideways from the
     * palm far more than they reach upward. Splaying on {@code rotZ} rather than {@code rotX} is what
     * puts that spread into the silhouette the player sees head-on.</p>
     */
    public static final List<PartSpec> HAND = new Builder()
            .box("forearm", 6, 6, 6, -3.0f, -6.0f, -3.0f)
            .box("palm", 11, 4, 8, -5.5f, -10.0f, -4.0f)
            .hinge("glow_core", 4, 2, 4, -2.0f, -10.0f, -2.0f, 0.0f, -10.0f, 0.0f, 0.0f, 0.0f, 0.0f)
            .hinge("finger_a_a", 2, 5, 2, -6.0f, -15.0f, -1.0f, -5.0f, -10.0f, 0.0f, 0.0f, 0.0f, 0.70f)
            .hinge("finger_a_b", 2, 4, 2, -9.0f, -18.0f, -1.0f, -7.5f, -15.0f, 0.0f, 0.0f, 0.0f, 1.05f)
            .hinge("finger_b_a", 2, 5, 2, -3.0f, -15.0f, -1.0f, -2.0f, -10.0f, 0.0f, 0.0f, 0.0f, 0.24f)
            .hinge("finger_b_b", 2, 4, 2, -4.0f, -18.5f, -1.0f, -3.0f, -15.0f, 0.0f, 0.0f, 0.0f, 0.40f)
            .hinge("finger_c_a", 2, 5, 2, 0.5f, -15.0f, -1.0f, 1.5f, -10.0f, 0.0f, 0.0f, 0.0f, -0.24f)
            .hinge("finger_c_b", 2, 4, 2, 1.5f, -18.5f, -1.0f, 2.5f, -15.0f, 0.0f, 0.0f, 0.0f, -0.40f)
            .hinge("finger_d_a", 2, 5, 2, 3.5f, -15.0f, -1.0f, 4.5f, -10.0f, 0.0f, 0.0f, 0.0f, -0.70f)
            .hinge("finger_d_b", 2, 4, 2, 6.5f, -18.0f, -1.0f, 5.0f, -15.0f, 0.0f, 0.0f, 0.0f, -1.05f)
            .hinge("thumb_a", 2, 4, 2, -8.0f, -12.0f, 1.0f, -5.5f, -9.0f, 1.5f, -0.40f, 0.0f, 0.85f)
            .hinge("thumb_b", 2, 3, 2, -10.5f, -14.0f, 1.5f, -8.0f, -12.0f, 2.0f, -0.50f, 0.0f, 1.10f)
            .build();

    /**
     * 光之柱: a crystal column on a stepped base, four fins, a floating ring and a bright tip.
     *
     * <p>The four fins are one box shape repeated: each sits at the same radius and is turned a
     * quarter turn further round the shaft, so one row type gives a cross section.</p>
     */
    public static final List<PartSpec> LIGHT = new Builder()
            // Source proportions are 0.30 wide-over-tall — a thin column, not a spire on a plinth. The
            // banded width profile is flat from the crown down (100%, 84% through the middle, 94%
            // at the foot), so the rig keeps one narrow width top to bottom and lets the ring hug
            // the shaft instead of haloing out to twice the width.
            .box("foot", 10, 3, 10, -5.0f, -3.0f, -5.0f)
            .box("shaft", 6, 26, 6, -3.0f, -29.0f, -3.0f)
            .box("crown", 8, 4, 8, -4.0f, -33.0f, -4.0f)
            .box("glow_tip", 4, 4, 4, -2.0f, -37.0f, -2.0f)
            .hinge("glow_ring", 11, 2, 11, -5.5f, -21.0f, -5.5f, 0.0f, -21.0f, 0.0f, 0.0f, 0.0f, 0.0f)
            .build();

    /** 自行魔导书: an open book held together by a spine, with a quill standing in it. */
    public static final List<PartSpec> GRIMOIRE = new Builder()
            // Source silhouette is 0.91 wide-over-tall and stays 96-100% wide down to 40% of its
            // height: the cover is effectively a filled square with a rounded bottom, not two thin
            // pages flanking a spine. The cover therefore closes up and thickens, and the quill is
            // a short feather laid across the open pages instead of a staff poking out of the top.
            // The cover stands up like a propped-open tome, so its page height is the box's h, not its
            // depth: a cover 3 units tall and 12 deep drew a pancake, not a book.
            .box("spine", 3, 17, 4, -1.5f, -18.0f, -2.0f)
            .hinge("cover_l", 7, 17, 3, -8.0f, -18.0f, -1.5f, -1.5f, -18.0f, -1.5f, 0.0f, 0.0f, 0.10f)
            .hinge("cover_r", 7, 17, 3, 1.5f, -18.0f, -1.5f, 1.5f, -18.0f, -1.5f, 0.0f, 0.0f, -0.10f)
            .hinge("page_l", 6, 15, 2, -7.0f, -17.0f, -1.0f, -1.5f, -17.0f, -1.0f, 0.0f, 0.0f, 0.10f)
            .hinge("page_r", 6, 15, 2, 1.5f, -17.0f, -1.0f, 1.5f, -17.0f, -1.0f, 0.0f, 0.0f, -0.10f)
            .hinge("glow_seal", 5, 6, 3, -2.5f, -13.0f, -1.5f, 0.0f, -13.0f, -1.5f,
                    0.0f, 0.0f, 0.0f)
            // A feather laid across the open pages, which is where the source art's notch sits.
            .hinge("quill", 2, 8, 2, 2.0f, -21.0f, 0.0f, 2.0f, -14.0f, 0.0f, 0.0f, 0.0f, -0.35f)
            .box("glow_nib", 2, 2, 2, 3.0f, -16.0f, 0.0f)
            .hinge("ribbon", 2, 7, 1, 4.0f, -17.0f, 2.0f, 4.0f, -17.0f, 2.5f, 0.0f, 0.0f, 0.30f)
            .build();

    /**
     * 巨灵: a horned beast's head on a collar, crowned with three stacked flames.
     *
     * <p>The source art is a wide, squat head — almost as broad as it is tall — with the flames
     * riding just above the crown. A tall narrow skull with a flame column would read as a torch.</p>
     */
    public static final List<PartSpec> GENIE = new Builder()
            // Source profile is 96-100% wide across its whole top half and only then steps in to
            // 82%: the head is a broad blunt slab, and any tapering above it breaks the read. The
            // flame stack is therefore one wide low flame rather than a narrowing three-step cone.
            .box("collar", 18, 3, 16, -9.0f, -4.0f, -8.0f)
            .box("skull", 18, 8, 15, -9.0f, -13.0f, -7.5f)
            .box("brow", 18, 2, 4, -9.0f, -12.0f, -10.0f)
            .box("crest", 16, 2, 13, -8.0f, -15.0f, -6.5f)
            .hinge("jaw", 13, 4, 11, -6.5f, -4.0f, -5.5f, 0.0f, -4.0f, 0.0f, 0.0f, 0.0f, 0.0f)
            .box("glow_eye_l", 4, 4, 2, -6.0f, -11.0f, -10.0f)
            .box("glow_eye_r", 4, 4, 2, 2.0f, -11.0f, -10.0f)
            .hinge("horn_l", 3, 5, 3, -9.5f, -17.0f, -1.0f, -7.5f, -14.0f, 0.0f, -0.3f, 0.0f, 0.5f)
            .hinge("horn_r", 3, 5, 3, 6.5f, -17.0f, -1.0f, 7.5f, -14.0f, 0.0f, -0.3f, 0.0f, -0.5f)
            .hinge("tusk_l", 2, 6, 2, -5.0f, -6.0f, -6.0f, -5.0f, -4.0f, -6.0f, 0.35f, 0.0f, 0.15f)
            .hinge("tusk_r", 2, 6, 2, 3.0f, -6.0f, -6.0f, 3.0f, -4.0f, -6.0f, 0.35f, 0.0f, -0.15f)
            .hinge("glow_flame_a", 12, 4, 11, -6.0f, -19.0f, -5.5f, 0.0f, -15.0f, 0.0f,
                    0.0f, 0.0f, 0.0f)
            .hinge("glow_flame_b", 9, 3, 8, -4.5f, -21.0f, -4.0f, 0.0f, -18.0f, 0.0f,
                    0.0f, 0.0f, 0.0f)
            .build();

    /** 自爆虫巢: a lumpy red mass with four lobes, glowing pores and two hanging tendrils. */
    public static final List<PartSpec> HIVE = new Builder()
            // Source profile climbs from 60% at the crown to its widest at mid height and only eases
            // to 73% at the base — a rounded mass, never a box on legs. The bottom lobes exist to
            // keep that width down to the floor, which is why they sit low and wide.
            // The mass is taller than it is wide: the source is 0.87 wide-over-tall, and a squat cube
            // read as a chest rather than a nest.
            .box("mass", 14, 18, 14, -7.0f, -20.0f, -7.0f)
            .hinge("cap", 11, 3, 11, -5.5f, -23.0f, -5.5f, 0.0f, -20.0f, 0.0f, 0.0f, 0.0f, 0.0f)
            .hinge("lobe_a", 5, 8, 5, -9.0f, -17.0f, -2.5f, -7.0f, -17.0f, 0.0f, 0.0f, 0.0f, 0.18f)
            .hinge("lobe_b", 5, 8, 5, 4.0f, -17.0f, -2.5f, 7.0f, -17.0f, 0.0f, 0.0f, 0.0f, -0.18f)
            .hinge("lobe_c", 5, 8, 5, -6.0f, -10.0f, 2.0f, -5.0f, -10.0f, 2.5f, 0.10f, 0.0f, 0.18f)
            .hinge("lobe_d", 5, 8, 5, 1.0f, -10.0f, 2.0f, 2.0f, -10.0f, 2.5f, 0.10f, 0.0f, -0.18f)
            .box("glow_pore_a", 3, 3, 2, -4.0f, -16.0f, -8.0f)
            .box("glow_pore_b", 2, 2, 2, 2.0f, -11.0f, -8.0f)
            .box("glow_pore_c", 3, 3, 2, -1.0f, -20.0f, -8.0f)
            // Tendrils stop level with the mass. Hanging below it made the bottom sixth of the
            // silhouette two hair-thin strands, and the source keeps 73% of its width down there.
            .hinge("tendril_l", 2, 5, 2, -5.0f, -7.0f, -5.0f, -4.0f, -7.0f, -4.0f, 0.30f, 0.0f, 0.0f)
            .hinge("tendril_r", 2, 5, 2, 3.0f, -7.0f, -5.0f, 4.0f, -7.0f, -4.0f, 0.30f, 0.0f, 0.0f)
            .build();

    /** The rig for a family id, clamped to the seven that exist. */
    public static List<PartSpec> forKind(int kind) {
        return switch (Math.max(1, Math.min(7, kind))) {
            case 1 -> POP;
            case 2 -> SKULL;
            case 3 -> HAND;
            case 4 -> LIGHT;
            case 5 -> GRIMOIRE;
            case 6 -> GENIE;
            default -> HIVE;
        };
    }

    /** File stem of a family's texture, matching {@link #RIG_NAMES}. */
    public static String rigName(int kind) {
        return RIG_NAMES[Math.max(1, Math.min(7, kind)) - 1];
    }

    /**
     * Model-space y of the rig's lowest point, in model units. Y grows downward in this space, so
     * this is the largest bottom edge of any box.
     *
     * <p>Rig bottoms differ by design — a column stands on the floor, a grimoire hangs in the air —
     * so the renderer lifts every family by its own value to put it on the ground, and the offline
     * check re-derives it from the same rows so the two cannot drift.</p>
     *
     * <p>The pivot rotations are not decoration: a tentacle tilted forward swings its lower end
     * well below where the flat row would put it. Each box's eight corners are therefore taken
     * through its own pivot rotation before the minimum is read, which is the same transform the
     * baked {@code ModelPart} applies.</p>
     */
    public static float restY(int kind) {
        float bottom = -Float.MAX_VALUE;
        for (PartSpec part : forKind(kind)) {
            // Box offsets are relative to the pivot, so the pivot has to be added back in after the
            // rotation. The rotation is about the pivot, in the order vanilla applies it: X, then Y,
            // then Z.
            float w = part.w();
            float h = part.h();
            float d = part.d();
            for (int corner = 0; corner < 8; corner++) {
                // Corners are in model units, like every other number in a PartSpec row.
                float x = (corner & 1) == 0 ? part.ox() : part.ox() + w;
                float y = (corner & 2) == 0 ? part.oy() : part.oy() + h;
                float z = (corner & 4) == 0 ? part.oz() : part.oz() + d;
                float[] rotated = rotate(x, y, z, part.rotX(), part.rotY(), part.rotZ());
                bottom = Math.max(bottom, part.py() + rotated[1]);
            }
        }
        return bottom;
    }

    /**
     * Rotates one point about the origin by vanilla's {@code PartPose} order: X, then Y, then Z.
     *
     * <p>{@code ModelPart} composes its pose as {@code translate * Z * Y * X}, so a corner is turned
     * about X first. Doing it in the other order leans a rig the wrong way and the ground check
     * starts measuring a shape the game never draws.</p>
     */
    private static float[] rotate(float x, float y, float z, float rotX, float rotY, float rotZ) {
        float cosX = (float) Math.cos(rotX);
        float sinX = (float) Math.sin(rotX);
        float y1 = y * cosX - z * sinX;
        float z1 = y * sinX + z * cosX;

        float cosY = (float) Math.cos(rotY);
        float sinY = (float) Math.sin(rotY);
        float x2 = x * cosY + z1 * sinY;
        float z2 = -x * sinY + z1 * cosY;

        float cosZ = (float) Math.cos(rotZ);
        float sinZ = (float) Math.sin(rotZ);
        float x3 = x2 * cosZ - y1 * sinZ;
        float y3 = x2 * sinZ + y1 * cosZ;
        return new float[]{x3, y3, z2};
    }

    /** Names of every part of a rig, in the order the builder added them. */
    public static List<String> names(List<PartSpec> parts) {
        List<String> out = new ArrayList<>(parts.size());
        for (PartSpec part : parts) {
            out.add(part.name());
        }
        return out;
    }

    /**
     * Collects boxes and hands each one a free island of the shared atlas.
     *
     * <p>A shelf packer: boxes are laid left to right along a shelf as tall as the tallest net on
     * it, and a row is only closed when the next net would not fit. That is enough for one build
     * pass over seven rigs and keeps the output deterministic.</p>
     */
    public static final class Builder {

        private final List<PartSpec> parts = new ArrayList<>();
        private int cursorX;
        private int cursorY;
        private int shelf;

        /** A box that spins about its own centre. */
        public Builder box(String name, int w, int h, int d, float ox, float oy, float oz) {
            return hinge(name, w, h, d, ox, oy, oz,
                    ox + w * 0.5f, oy + h * 0.5f, oz + d * 0.5f, 0.0f, 0.0f, 0.0f);
        }

        /**
         * A box hinged at {@code pivot}: the joint a limb or tentacle swings about.
         *
         * <p>Both the box and the pivot are given in absolute model space, which is how the rigs
         * stay readable — a tentacle is placed where it hangs. Vanilla offsets a cube from its
         * part's pivot, so the offset is rebased here and the rows never have to be double-counted.
         * </p>
         */
        public Builder hinge(String name, int w, int h, int d,
                             float ox, float oy, float oz,
                             float px, float py, float pz,
                             float rotX, float rotY, float rotZ) {
            ox -= px;
            oy -= py;
            oz -= pz;
            int netW = 2 * (w + d);
            int netH = h + d;
            if (this.cursorX + netW > ATLAS) {
                this.cursorX = 0;
                this.cursorY += this.shelf;
                this.shelf = 0;
            }
            if (this.cursorY + netH > ATLAS) {
                throw new IllegalStateException("summon atlas " + ATLAS + " is full at " + name);
            }
            int u = this.cursorX;
            int v = this.cursorY;
            this.cursorX += netW;
            this.shelf = Math.max(this.shelf, netH);
            this.parts.add(new PartSpec(name, u, v, w, h, d, ox, oy, oz, px, py, pz,
                    rotX, rotY, rotZ));
            return this;
        }

        public List<PartSpec> build() {
            return List.copyOf(this.parts);
        }
    }
}
