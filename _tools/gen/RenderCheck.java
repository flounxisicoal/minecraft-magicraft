import com.magicraft.client.BoltRenderState;
import com.magicraft.client.SummonRenderState;
import com.magicraft.client.model.MagicModels;
import com.mojang.blaze3d.vertex.PoseStack;
import com.mojang.blaze3d.vertex.VertexConsumer;
import net.minecraft.client.model.geom.ModelPart;
import com.magicraft.model.PartSpec;
import com.magicraft.model.SummonParts;

import java.util.ArrayList;
import java.util.LinkedHashMap;
import java.util.List;
import java.util.Locale;
import java.util.Map;

/**
 * Drives the real client models down the real render path, headless, and measures what they draw.
 *
 * <p>The bake audit proves a mesh is well formed; it says nothing about what the model draws after
 * {@code setupAnim} has run. A screenshot cannot settle that either — the client window is grabbed
 * through PrintWindow, which does not see live OpenGL, and a frame diff over a moving water scene is
 * all noise. This harness instead calls {@code renderToBuffer} with a recording vertex consumer, so
 * the numbers below are the vertices Minecraft would actually push to the buffer.</p>
 */
public final class RenderCheck {

    private static int failures;

    public static void main(String[] args) {
        checkBolt();
        checkSummon();
        if (failures > 0) {
            System.out.println("FAIL: " + failures + " problem(s)");
            System.exit(1);
        }
        System.out.println("PASS: both models draw their parts through the live render path");
    }

    private static void checkBolt() {
        MagicModels.BoltModel model = new MagicModels.BoltModel(MagicModels.boltLayer().bakeRoot());
        // Beam (3) and void (4) are the two styles that deform, so both get measured.
        int[] styles = {0, 3, 4};
        for (int style : styles) {
            BoltRenderState state = new BoltRenderState();
            state.style = style;
            state.damage = 30.0f;
            state.ageInTicks = 40.0f;
            model.setupAnim(state);

            Recording draw = new Recording();
            // Model.renderToBuffer walks the whole tree from the root it was given.
            model.renderToBuffer(new PoseStack(), draw, 0xF000F0, 0);
            // A bolt is a small projectile: it must draw inside a two block box round its origin.
            boolean ok = draw.vertices > 0
                    && draw.span(0) > 0.02f && draw.span(0) < 2.0f
                    && draw.span(1) > 0.02f && draw.span(1) < 2.0f
                    && draw.span(2) > 0.02f && draw.span(2) < 2.0f;
            if (!ok) {
                failures++;
            }
            System.out.println((ok ? "PASS " : "FAIL ") + "magic_bolt draw style " + style
                    + " | vertices " + draw.vertices
                    + " | span x " + fmt(draw.span(0))
                    + " y " + fmt(draw.span(1))
                    + " z " + fmt(draw.span(2)));
        }
    }

    private static void checkSummon() {
        // Every family is measured, not just the first: the rigs are the thing this check exists to
        // prove, and a copy-pasted rig that draws the wrong silhouette would pass a single-family
        // check while looking identical to its neighbour in game.
        Map<Integer, float[]> shapes = new LinkedHashMap<>();
        for (int kind = 1; kind <= SummonParts.RIG_NAMES.length; kind++) {
            List<PartSpec> specs = SummonParts.forKind(kind);
            String name = SummonParts.rigName(kind);
            MagicModels.SummonModel model = new MagicModels.SummonModel(
                    MagicModels.summonLayer(kind).bakeRoot(), kind, specs);

            // Measured in the authored rest pose, before any animation: restY describes those rows,
            // and an idle swing legitimately lifts a hanging tentacle a little higher than its base
            // angle. The animation gets its own check below.
            Recording all = new Recording();
            model.renderToBuffer(new PoseStack(), all, 0xF000F0, 0);
            shapes.put(kind, new float[]{specs.size(), all.span(0), all.span(1), all.span(2),
                    all.minY(), all.vertices});
            System.out.println(String.format(Locale.ROOT,
                    "  %-9s parts %2d | vertices %5d | span x %.3f y %.3f z %.3f | base y %.3f",
                    name, specs.size(), all.vertices,
                    all.span(0), all.span(1), all.span(2), all.minY()));

            // A summon is roughly one to two and a half blocks tall and no wider than a doorway.
            // The base check is the one that matters: a rig authored at a different height has to
            // stand on the ground, and restY is what the renderer uses to put it there. Model space
            // runs downward, so the lowest point is the largest y - an inverted comparison here
            // passes every rig for the wrong reason.
            float rest = SummonParts.restY(kind) / 16.0f;
            boolean sized = all.vertices > 0
                    && all.span(1) > 0.5f && all.span(1) < 2.6f
                    && all.span(0) < 2.2f && all.span(2) < 2.2f;
            boolean grounded = Math.abs(all.maxY() - rest) < 0.02f;
            if (!sized || !grounded) {
                failures++;
            }
            System.out.println((sized && grounded ? "PASS " : "FAIL ") + "magic_summon/" + name
                    + " stands | sized " + sized + " | base " + fmt(all.maxY())
                    + " vs rest " + fmt(rest));

            // Every part's vertices at two ages. A centroid is the wrong probe: a box that spins
            // about its own centre holds its centroid perfectly still, so the door, the horns and
            // the whole of 巨灵 read as welded while they visibly turn. Comparing the vertices
            // catches a rotation, a scale and a slide alike.
            Map<String, float[]> first = centroids(model, kind, 0.0f, 1);
            Map<String, float[]> later = centroids(model, kind, 60.0f, 2);
            int still = 0;
            int moved = 0;
            for (String part : first.keySet()) {
                float[] a = first.get(part);
                float[] b = later.get(part);
                if (b == null) {
                    still++;
                    System.out.println("    still part: " + part);
                    continue;
                }
                // The two recordings agree on vertex count only if the part drew the same box.
                float travel = 0.0f;
                int frames = Math.min((int) a.length, (int) b.length);
                for (int i = 0; i + 2 < frames; i += 3) {
                    travel = Math.max(travel, Math.abs(a[i] - b[i])
                            + Math.abs(a[i + 1] - b[i + 1]) + Math.abs(a[i + 2] - b[i + 2]));
                }
                if (travel > 1.0e-4f) {
                    moved++;
                } else {
                    still++;
                    System.out.println("    still part: " + part);
                }
            }
            boolean animated = still == 0;
            if (!animated) {
                failures++;
            }
            System.out.println((animated ? "PASS " : "FAIL ") + "magic_summon/" + name
                    + " animates | parts " + first.size() + " | moved " + moved + " | still " + still);
        }

        // Distinct silhouettes: two families that draw the same box count and the same box are the
        // bug this whole rewrite exists to fix.
        int duplicates = 0;
        List<Integer> kinds = new ArrayList<>(shapes.keySet());
        for (int i = 0; i < kinds.size(); i++) {
            for (int j = i + 1; j < kinds.size(); j++) {
                float[] a = shapes.get(kinds.get(i));
                float[] b = shapes.get(kinds.get(j));
                boolean same = Math.abs(a[0] - b[0]) < 0.5f
                        && Math.abs(a[1] - b[1]) < 0.02f
                        && Math.abs(a[2] - b[2]) < 0.02f
                        && Math.abs(a[3] - b[3]) < 0.02f;
                if (same) {
                    duplicates++;
                    System.out.println("  duplicate rig: " + SummonParts.rigName(kinds.get(i))
                            + " == " + SummonParts.rigName(kinds.get(j)));
                }
            }
        }
        if (duplicates > 0) {
            failures++;
        }
        System.out.println((duplicates == 0 ? "PASS " : "FAIL ") + "magic_summon rigs are distinct"
                + " | duplicates " + duplicates);
    }

    private static SummonRenderState state(int kind, float age) {
        SummonRenderState state = new SummonRenderState();
        state.kind = kind;
        state.power = 40.0f;
        state.ageInTicks = age;
        state.bodyYaw = 0.0f;
        return state;
    }

    /** Records every vertex one part draws, with the animation applied, in model space. */
    private static Map<String, float[]> centroids(MagicModels.SummonModel model, int kind, float age,
                                                  int tag) {
        model.setupAnim(state(kind, age));

        Map<String, float[]> out = new LinkedHashMap<>();
        for (String name : model.partNames()) {
            ModelPart part = model.part(name);
            if (part == null) {
                continue;
            }
            Recording draw = new Recording();
            // Rendered on its own, so the recording is this part's contribution and nothing else.
            part.render(new PoseStack(), draw, 0xF000F0, 0);
            if (draw.vertices > 0) {
                out.put(name, draw.points());
            }
        }
        return out;
    }

    private static String fmt(float value) {
        return String.format(Locale.ROOT, "%.3f", value);
    }

    /** Records every vertex the model pushes, in model space. */
    static final class Recording implements VertexConsumer {

        int vertices;
        float minX = Float.MAX_VALUE;
        float minY = Float.MAX_VALUE;
        float minZ = Float.MAX_VALUE;
        float maxX = -Float.MAX_VALUE;
        float maxY = -Float.MAX_VALUE;
        float maxZ = -Float.MAX_VALUE;
        double sumX;
        double sumY;
        double sumZ;
        /** Every vertex in order, flattened xyz. Two runs can then be compared point by point. */
        float[] trail = new float[96];
        int trailLength;

        @Override
        public VertexConsumer addVertex(float x, float y, float z) {
            if (this.trailLength + 3 > this.trail.length) {
                float[] grown = new float[this.trail.length * 2];
                System.arraycopy(this.trail, 0, grown, 0, this.trail.length);
                this.trail = grown;
            }
            this.trail[this.trailLength++] = x;
            this.trail[this.trailLength++] = y;
            this.trail[this.trailLength++] = z;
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
            return this;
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

        float maxY() {
            return this.vertices == 0 ? 0.0f : this.maxY;
        }

        float minY() {
            return this.vertices == 0 ? 0.0f : this.minY;
        }

        /** The recorded vertices, flattened xyz, trimmed to what was actually written. */
        float[] points() {
            float[] out = new float[this.trailLength];
            System.arraycopy(this.trail, 0, out, 0, this.trailLength);
            return out;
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

    private RenderCheck() {
    }
}
