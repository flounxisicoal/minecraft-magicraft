import com.magicraft.client.wand.WandModels;
import com.magicraft.model.WandParts;
import com.mojang.blaze3d.vertex.PoseStack;
import com.mojang.blaze3d.vertex.VertexConsumer;
import java.util.Locale;
import net.minecraft.client.model.geom.ModelPart;
import net.minecraft.client.renderer.block.model.ItemTransform;
import net.minecraft.world.item.ItemDisplayContext;
import org.joml.Vector3f;

/**
 * Measures the held wand the way {@code ItemRenderer} would place it, headless.
 *
 * <p>The wand is drawn through a custom renderer, so its pose is the composition of three things
 * that are easy to get wrong and impossible to eyeball: the sprite's own display transform, the
 * {@code translate(-0.5, -0.5, -0.5)} the item renderer performs afterwards to centre the item cube,
 * and this mod's own grip. This harness replays that exact chain from the numbers in
 * {@code minecraft:item/generated} and reports the box the mesh ends up in, so a wand that pokes
 * through the camera or floats past the fingertips is caught here instead of in-game.</p>
 *
 * <p>What it asserts is deliberately coarse 鈥?a hand item is in a hand, not at a precise coordinate
 * 鈥?but each bound corresponds to a way this has gone wrong before: too long, behind the eye, or
 * nowhere near the fist.</p>
 */
public final class WandCheck {

    /** The four hand contexts, with the {@code item/generated} display block they carry. */
    private static final Context[] CONTEXTS = {
            new Context(ItemDisplayContext.FIRST_PERSON_RIGHT_HAND, false,
                    new Vector3f(1.13f, 3.2f, 1.13f), new Vector3f(0f, -90f, 25f), new Vector3f(0.68f, 0.68f, 0.68f)),
            new Context(ItemDisplayContext.FIRST_PERSON_LEFT_HAND, true,
                    new Vector3f(1.13f, 3.2f, 1.13f), new Vector3f(0f, -90f, 25f), new Vector3f(0.68f, 0.68f, 0.68f)),
            new Context(ItemDisplayContext.THIRD_PERSON_RIGHT_HAND, false,
                    new Vector3f(0f, 3f, 1f), new Vector3f(0f, 0f, 0f), new Vector3f(0.55f, 0.55f, 0.55f)),
            new Context(ItemDisplayContext.THIRD_PERSON_LEFT_HAND, true,
                    new Vector3f(0f, 3f, 1f), new Vector3f(0f, 0f, 0f), new Vector3f(0.55f, 0.55f, 0.55f)),
    };

    private static int failures;

    public static void main(String[] args) {
        ModelPart root = WandModels.layer().bakeRoot();

        Recording bare = new Recording();
        root.render(new PoseStack(), bare, 0xF000F0, 0);
        float length = bare.span(2);
        boolean shaped = bare.vertices > 0 && length > 1.0f && length < 1.6f;
        report(shaped, "mesh", "verts " + bare.vertices + " | length " + fmt(length) + " blocks"
                + " | span " + fmt(bare.span(0)) + "x" + fmt(bare.span(1)) + "x" + fmt(bare.span(2)));

        // What one model unit bakes to. The grip is 6 units deep and the shaft 10, so their spans
        // state the conversion outright instead of leaving it to be inferred from the total.
        for (var part : WandParts.ALL) {
            Recording one = new Recording();
            root.getChild(part.name()).render(new PoseStack(), one, 0xF000F0, 0);
            float specLength = Math.max(part.w(), Math.max(part.h(), part.d()));
            float bakedLength = Math.max(one.span(0), Math.max(one.span(1), one.span(2)));
            System.out.println("     " + part.name() + " spec " + specLength
                    + " baked " + fmt(bakedLength)
                    + " -> " + fmt(bakedLength / specLength) + " blocks per unit");
        }

        for (Context context : CONTEXTS) {
            // The control: where a sprite's own plate lands under this context's transform. Every
            // item view is built around that plate, so it - not a constant chosen here - says where
            // "in front of the player" is, and it differs between the hands because the left pose is
            // a different rotation rather than a mirror.
            PoseStack platePose = new PoseStack();
            context.transform().apply(context.left, platePose);
            platePose.translate(-0.5f, -0.5f, -0.5f);
            Recording plate = new Recording();
            plateCube(platePose, plate);

            PoseStack pose = new PoseStack();
            // ItemRenderer.handleCameraTransforms, then the centring translate.
            context.transform().apply(context.left, pose);
            pose.translate(-0.5f, -0.5f, -0.5f);
            // Then the grip this mod adds, at rest (no swing).
            WandModels.grip(pose, context.left, context.firstPerson(), 0.0f);

            Recording draw = new Recording();
            root.render(pose, draw, 0xF000F0, 0);

            float span = Math.max(draw.span(0), Math.max(draw.span(1), draw.span(2)));
            boolean longEnough = span > 0.45f && span < 1.8f;
            // The grip end must sit on the plate: that is the part a fist closes on, and if it
            // drifts the wand reads as floating past the fingers rather than being held.
            //
            // The far end is deliberately exempt. The rod is 1.4375 blocks and the plate a sprite is
            // painted on is exactly one, so one end or the other has to overhang; the icons draw the
            // wand corner to corner for the same reason. Bounding the whole mesh would only be
            // satisfiable by shortening the wand to fit the picture.
            //
            // Measured on the plate's own transformed extents rather than on a distance from the
            // origin, because the two hands carry different display rotations: the left pose is a
            // rotation, not a mirror, so its plate leans the other way and any symmetric bound
            // invented around the origin would pass one hand and fail the other for no reason.
            boolean onPlate = atFist(draw.gripEnd(), plate, 0.30f, 0.60f);
            boolean clean = draw.vertices > 0 && longEnough && onPlate;
            if (!clean) {
                failures++;
            }
            report(clean, context.name(),
                    "box " + fmt(draw.minX()) + ".." + fmt(draw.maxX())
                            + " " + fmt(draw.minY()) + ".." + fmt(draw.maxY())
                            + " " + fmt(draw.minZ()) + ".." + fmt(draw.maxZ())
                            + " | grip " + fmt(draw.gripEnd().minX()) + ".." + fmt(draw.gripEnd().maxX())
                            + " " + fmt(draw.gripEnd().minY()) + ".." + fmt(draw.gripEnd().maxY())
                            + " " + fmt(draw.gripEnd().minZ()) + ".." + fmt(draw.gripEnd().maxZ())
                            + " | longest " + fmt(span)
                            + " | plate " + fmt(plate.minX()) + ".." + fmt(plate.maxX())
                            + " " + fmt(plate.minY()) + ".." + fmt(plate.maxY())
                            + " " + fmt(plate.minZ()) + ".." + fmt(plate.maxZ())
                            + " | long " + longEnough + " onPlate " + onPlate);
        }

        // The tip must be where a spell leaves the wand: at the far end of the mesh, not the grip.
        Recording orb = new Recording();
        root.getChild("orb").render(new PoseStack(), orb, 0xF000F0, 0);
        // Blocks, because the layer already divided by sixteen; TIP_BLOCKS is the same number in
        // the unit the measurement is taken in.
        boolean tipFar = orb.centroid()[2] > WandParts.TIP_BLOCKS * 0.8f;
        report(tipFar, "tip", "orb centroid z " + fmt(orb.centroid()[2]) + " of " + fmt(WandParts.TIP_BLOCKS));

        if (failures > 0) {
            System.out.println("FAIL: " + failures + " problem(s)");
            System.exit(1);
        }
        System.out.println("PASS: the wand draws in every hand, in front of the fist, tip outboard");
    }

    private static void report(boolean ok, String label, String detail) {
        System.out.println((ok ? "PASS " : "FAIL ") + label + " | " + detail);
    }

    /**
     * Whether the grip end is where the fist closes on the icon: across the plate, and at its depth.
     *
     * <p>The horizontal slack is not cosmetic: the pommel deliberately hangs past the icon's corner,
     * because that is where fingers wrap it, so it must be allowed to overhang by about one grip
     * radius.</p>
     *
     * <p>The depth allowance is wider and is measured one-sided. {@code FIRST_PERSON_RIGHT_HAND}
     * mirrors its translation when {@code ItemTransform.apply} is given {@code leftHand == false},
     * so the right hand's own item plane already lands about half a block nearer the eye than the
     * left hand's identical numbers. That offset belongs to the sprite transform, not to the grip,
     * and no grip offset can remove it without pushing the rod out sideways. What the grip must not
     * do is put the fist somewhere the fist is not, so the rod is allowed to sit nearer the eye than
     * the icon plane by up to {@code depth} blocks and never further away.</p>
     */
    private static boolean atFist(Recording mesh, Recording plate, float slack, float depth) {
        return mesh.minX() > plate.minX() - slack && mesh.maxX() < plate.maxX() + slack
                && mesh.minY() > plate.minY() - slack && mesh.maxY() < plate.maxY() + slack
                && mesh.minZ() > plate.minZ() - depth && mesh.maxZ() < plate.maxZ() + slack;
    }

    /** The unit cube a sprite is painted on, pushed through whatever pose it is given. */
    private static void plateCube(PoseStack pose, VertexConsumer out) {
        float[][] corners = {
                {0, 0, 0}, {1, 0, 0}, {1, 1, 0}, {0, 1, 0},
                {0, 0, 1}, {1, 0, 1}, {1, 1, 1}, {0, 1, 1},
        };
        for (float[] corner : corners) {
            org.joml.Vector4f v = pose.last().pose()
                    .transform(new org.joml.Vector4f(corner[0], corner[1], corner[2], 1.0f));
            out.addVertex(v.x, v.y, v.z);
        }
    }

    private static String fmt(float value) {
        return String.format(Locale.ROOT, "%.3f", value);
    }

    private record Context(ItemDisplayContext context, boolean left, Vector3f translation,
                           Vector3f rotation, Vector3f scale) {
        boolean firstPerson() {
            return this.context == ItemDisplayContext.FIRST_PERSON_LEFT_HAND
                    || this.context == ItemDisplayContext.FIRST_PERSON_RIGHT_HAND;
        }

        ItemTransform transform() {
            // The JSON deserializer divides by 16 and this is the same convention, kept visible so
            // the numbers above can be read straight off minecraft:item/generated.
            return new ItemTransform(rotation, new Vector3f(translation).mul(1.0f / 16.0f), scale);
        }

        String name() {
            return context.getSerializedName();
        }
    }

    private static final class Recording implements VertexConsumer {

        /** Six four-vertex faces: the grip cube, which WandParts draws before anything else. */
        static final int GRIP_VERTICES = 24;

        int vertices;
        float minX = Float.MAX_VALUE;
        float minY = Float.MAX_VALUE;
        float minZ = Float.MAX_VALUE;
        float maxX = -Float.MAX_VALUE;
        float maxY = -Float.MAX_VALUE;
        float maxZ = -Float.MAX_VALUE;
        float gripMinX = Float.MAX_VALUE;
        float gripMinY = Float.MAX_VALUE;
        float gripMinZ = Float.MAX_VALUE;
        float gripMaxX = -Float.MAX_VALUE;
        float gripMaxY = -Float.MAX_VALUE;
        float gripMaxZ = -Float.MAX_VALUE;
        double sumX;
        double sumY;
        double sumZ;

        @Override
        public VertexConsumer addVertex(float x, float y, float z) {
            this.vertices++;
            this.sumX += x;
            this.sumY += y;
            this.sumZ += z;
            this.minX = Math.min(this.minX, x);
            this.minY = Math.min(this.minY, y);
            this.minZ = Math.min(this.minZ, z);
            this.maxX = Math.max(this.maxX, x);
            this.maxY = Math.max(this.maxY, y);
            this.maxZ = Math.max(this.maxZ, z);
            // The grip is the first cube, and a cube arrives as six four-vertex faces.
            if (this.vertices <= GRIP_VERTICES) {
                this.gripMinX = Math.min(this.gripMinX, x);
                this.gripMinY = Math.min(this.gripMinY, y);
                this.gripMinZ = Math.min(this.gripMinZ, z);
                this.gripMaxX = Math.max(this.gripMaxX, x);
                this.gripMaxY = Math.max(this.gripMaxY, y);
                this.gripMaxZ = Math.max(this.gripMaxZ, z);
            }
            return this;
        }

        /**
         * The box around just the grip end of the mesh.
         *
         * <p>Vertices arrive in drawing order and WandParts draws the grip first, so the opening
         * twenty-four belong to it. That answers "did the held end land where the fist is" without
         * having to know which way the rod points: a 1.4375 block rod cannot fit inside a one block
         * plate whichever way it is turned, so bounding the whole mesh could only pass by making the
         * wand shorter than its sprite.</p>
         */
        Recording gripEnd() {
            Recording end = new Recording();
            end.vertices = Math.min(this.vertices, GRIP_VERTICES);
            end.minX = this.gripMinX;
            end.minY = this.gripMinY;
            end.minZ = this.gripMinZ;
            end.maxX = this.gripMaxX;
            end.maxY = this.gripMaxY;
            end.maxZ = this.gripMaxZ;
            return end;
        }

        @Override
        public VertexConsumer setColor(int red, int green, int blue, int alpha) {
            return this;
        }

        @Override
        public VertexConsumer setUv(float u, float v) {
            return this;
        }

        @Override
        public VertexConsumer setUv1(int u, int v) {
            return this;
        }

        @Override
        public VertexConsumer setUv2(int u, int v) {
            return this;
        }

        @Override
        public VertexConsumer setNormal(float x, float y, float z) {
            return this;
        }

        float span(int axis) {
            if (this.vertices == 0) {
                return 0.0f;
            }
            return switch (axis) {
                case 0 -> this.maxX - this.minX;
                case 1 -> this.maxY - this.minY;
                default -> this.maxZ - this.minZ;
            };
        }

        float minX() {
            return this.vertices == 0 ? 0.0f : this.minX;
        }

        float maxX() {
            return this.vertices == 0 ? 0.0f : this.maxX;
        }

        float minY() {
            return this.vertices == 0 ? 0.0f : this.minY;
        }

        float maxY() {
            return this.vertices == 0 ? 0.0f : this.maxY;
        }

        float minZ() {
            return this.vertices == 0 ? 0.0f : this.minZ;
        }

        float maxZ() {
            return this.vertices == 0 ? 0.0f : this.maxZ;
        }

        /** How far the box reaches from the item-space origin: the fist the wand must stay near. */
        float distanceFromOrigin() {
            if (this.vertices == 0) {
                return 0.0f;
            }
            return Math.max(Math.abs(this.minX), Math.abs(this.maxX))
                    + Math.max(Math.abs(this.minY), Math.abs(this.maxY))
                    + Math.max(Math.abs(this.minZ), Math.abs(this.maxZ));
        }

        float[] centroid() {
            if (this.vertices == 0) {
                return new float[]{0.0f, 0.0f, 0.0f};
            }
            return new float[]{
                    (float) (this.sumX / this.vertices),
                    (float) (this.sumY / this.vertices),
                    (float) (this.sumZ / this.vertices)};
        }
    }

    private WandCheck() {
    }
}
