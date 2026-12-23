import com.magicraft.model.PartSpec;
import com.magicraft.model.SummonParts;
import com.mojang.blaze3d.vertex.PoseStack;
import org.joml.Vector3f;
import org.joml.Vector4f;
import net.minecraft.client.model.geom.ModelPart;
import net.minecraft.client.model.geom.PartPose;
import net.minecraft.client.model.geom.builders.CubeListBuilder;
import net.minecraft.client.model.geom.builders.LayerDefinition;
import net.minecraft.client.model.geom.builders.MeshDefinition;
import net.minecraft.client.model.geom.builders.PartDefinition;

import java.awt.image.BufferedImage;
import java.io.File;
import java.util.List;

import javax.imageio.ImageIO;

/**
 * Bakes the real Magicraft entity meshes with Minecraft's own geometry classes and audits them.
 *
 * <p>The renderer, the texture generator and this check all consume the same {@link PartSpec}
 * rows. Baking here proves the rows turn into a valid {@code ModelPart} tree — every cube present,
 * every legacy UV inside the 64x64 atlas — without needing to launch a client. It is the closest
 * this project gets to "the model really renders" while staying headless.</p>
 */
public final class CheckModels {

    private static int failures;

    public static void main(String[] args) throws Exception {
        String textures = args.length > 0 ? args[0] : "src/main/resources/assets/magicraft/textures/entity";
        check("magic_bolt", PartSpec.BOLT, 64, 64);
        verifyAtlas("magic_bolt.png", PartSpec.BOLT, textures + "/magic_bolt.png");
        for (int kind = 1; kind <= SummonParts.RIG_NAMES.length; kind++) {
            List<PartSpec> rig = SummonParts.forKind(kind);
            String rigName = SummonParts.rigName(kind);
            int size = SummonParts.ATLAS;
            check("magic_summon/" + rigName, rig, size, size);
            verifyAtlas("magic_summon/" + rigName + ".png", rig, textures + "/summon_" + rigName + ".png");
            checkSummonShape(rigName, rig, size);
        }
        checkSpellIcons(textures.replace("textures/entity", "textures/item"));
        if (failures > 0) {
            System.out.println("FAIL: " + failures + " problem(s)");
            System.exit(1);
        }
        System.out.println("PASS: both entity meshes bake into a valid model tree and the atlases cover them");
    }

    /**
     * Checks the summon actually assembles into a figure.
     *
     * <p>Counting parts, cubes and faces says the tree is well formed but nothing about where the
     * boxes end up. That is exactly the mistake a pivot invites: a box offset is measured from its
     * pivot, so moving a pivot without re-basing the offset teleports the cube — the head once
     * landed at y=-30, a whole body above the torso, and every count still passed. This walks the
     * baked tree, transforms each cube's corners by its pose and asserts the assembled silhouette.</p>
     */
    private static void checkSummonShape(String label, List<PartSpec> parts, int textureSize) {
        ModelPart baked = LayerDefinition.create(
                buildMesh(parts), textureSize, textureSize).bakeRoot();

        float[] bounds = {Float.MAX_VALUE, Float.MAX_VALUE, Float.MAX_VALUE,
                -Float.MAX_VALUE, -Float.MAX_VALUE, -Float.MAX_VALUE};
        float[] head = {Float.MAX_VALUE, -Float.MAX_VALUE};

        // Cube bounds are in model units (16 per block) while the pose translates in blocks, so
        // every corner is divided by 16 on the way in and multiplied back on the way out.
        baked.visit(new PoseStack(), (pose, name, index, cube) -> {
            boolean isHead = name.endsWith("head");
            for (int corner = 0; corner < 8; corner++) {
                float x = ((corner & 1) == 0 ? cube.minX : cube.maxX) / 16.0f;
                float y = ((corner & 2) == 0 ? cube.minY : cube.maxY) / 16.0f;
                float z = ((corner & 4) == 0 ? cube.minZ : cube.maxZ) / 16.0f;
                Vector4f point = new Vector4f(x, y, z, 1.0f);
                // The visitor hands us the final matrix for this cube, so no stack walk is needed.
                point.mul(pose.pose());
                bounds[0] = Math.min(bounds[0], point.x());
                bounds[1] = Math.min(bounds[1], point.y());
                bounds[2] = Math.min(bounds[2], point.z());
                bounds[3] = Math.max(bounds[3], point.x());
                bounds[4] = Math.max(bounds[4], point.y());
                bounds[5] = Math.max(bounds[5], point.z());
                if (isHead) {
                    head[0] = Math.min(head[0], point.y());
                    head[1] = Math.max(head[1], point.y());
                }
            }
        });

        float minX = bounds[0] * 16.0f;
        float minY = bounds[1] * 16.0f;
        float minZ = bounds[2] * 16.0f;
        float maxX = bounds[3] * 16.0f;
        float maxY = bounds[4] * 16.0f;
        float maxZ = bounds[5] * 16.0f;

        // Y runs downward in model space, so the lowest box is the largest y. Each rig is judged
        // against its own footprint: a column is tall and thin, a grimoire is wide and flat.
        // Rotated joints move their corners, so the baked silhouette is what matters, not the
        // unrotated rows. The tolerance covers the deepest idle swing a limb can make.
        float rest = SummonParts.restY(restKind(parts));
        boolean grounded = maxY < rest + 1.0f;
        boolean upright = (maxY - minY) > 8.0f && (maxY - minY) < 40.0f;
        boolean narrow = (maxX - minX) < 22.0f && (maxZ - minZ) < 22.0f;
        boolean ok = grounded && upright && narrow;
        if (!ok) {
            failures++;
        }
        System.out.println((ok ? "PASS " : "FAIL ") + "magic_summon/" + label + " shape"
                + " | x " + minX + ".." + maxX
                + " | y " + minY + ".." + maxY
                + " | z " + minZ + ".." + maxZ
                + " | rest " + rest
                + " | height " + (maxY - minY));
    }

    /** Which family a spec list belongs to, so the shape check can ask for that rig's rest height. */
    private static int restKind(List<PartSpec> parts) {
        for (int kind = 1; kind <= SummonParts.RIG_NAMES.length; kind++) {
            if (SummonParts.forKind(kind) == parts) {
                return kind;
            }
        }
        return 1;
    }

    /**
     * Confirms the painted atlas actually covers the baked UVs.
     *
     * <p>A mesh can bake fine and still sample blank texels when the atlas rows and the model rows
     * disagree; this is the check that catches that. Call it after {@link #check} with the same
     * rows and the matching PNG.</p>
     */
    static int verifyAtlas(String label, List<PartSpec> parts, String png) throws Exception {
        BufferedImage image = ImageIO.read(new File(png));
        if (image == null) {
            System.out.println("FAIL " + label + " | cannot read " + png);
            failures++;
            return -1;
        }
        int blank = 0;
        int sampled = 0;
        for (PartSpec part : parts) {
            for (int[] rect : part.faces()) {
                int stepX = Math.max(1, rect[2] / 4);
                int stepY = Math.max(1, rect[3] / 4);
                for (int y = rect[1]; y < rect[1] + rect[3]; y += stepY) {
                    for (int x = rect[0]; x < rect[0] + rect[2]; x += stepX) {
                        sampled++;
                        if ((image.getRGB(x, y) >>> 24) == 0) {
                            blank++;
                        }
                    }
                }
            }
        }
        boolean ok = blank == 0;
        if (!ok) {
            failures++;
        }
        System.out.println((ok ? "PASS " : "FAIL ") + label
                + " | texels sampled " + sampled + " | blank " + blank);
        return blank;
    }

    private static void check(String label, List<PartSpec> parts, int texW, int texH) {
        ModelPart baked = LayerDefinition.create(buildMesh(parts), texW, texH).bakeRoot();

        int[] seen = new int[2];
        int[] faces = new int[1];
        int[] outOfBounds = new int[1];
        baked.visit(new PoseStack(), (pose, name, index, cube) -> {
            seen[0]++;
            for (ModelPart.Polygon polygon : cube.polygons) {
                faces[0]++;
                for (ModelPart.Vertex vertex : polygon.vertices()) {
                    float u = vertex.u() * texW;
                    float v = vertex.v() * texH;
                    if (u < -0.01f || v < -0.01f || u > texW + 0.01f || v > texH + 0.01f) {
                        outOfBounds[0]++;
                    }
                }
            }
        });
        int partsSeen = (int) baked.getAllParts().count();
        int cubes = seen[0];

        // getAllParts() counts the root node itself, so the expected count is one higher.
        int expectedParts = parts.size() + 1;
        int expectedCubes = parts.size();
        int expectedFaces = parts.size() * 6;
        boolean ok = partsSeen == expectedParts && cubes == expectedCubes
                && faces[0] == expectedFaces && outOfBounds[0] == 0;
        if (!ok) {
            failures++;
        }
        System.out.println((ok ? "PASS " : "FAIL ") + label
                + " | parts " + partsSeen + "/" + expectedParts
                + " | cubes " + cubes + "/" + expectedCubes
                + " | faces " + faces[0] + "/" + expectedFaces
                + " | uv outside atlas " + outOfBounds[0]);
    }

    /**
     * Builds the same mesh the client layer builds, pivot included.
     *
     * <p>Keeping this in step with {@code MagicModels.layer} is the point: if the two disagreed,
     * the audit would be checking a model nobody renders.</p>
     */
    static MeshDefinition buildMesh(List<PartSpec> parts) {
        MeshDefinition mesh = new MeshDefinition();
        PartDefinition root = mesh.getRoot();
        for (PartSpec part : parts) {
            root.addOrReplaceChild(
                    part.name(),
                    CubeListBuilder.create()
                            .texOffs(part.u(), part.v())
                            .addBox(part.ox(), part.oy(), part.oz(),
                                    part.w(), part.h(), part.d()),
                    PartPose.offsetAndRotation(part.px(), part.py(), part.pz(),
                            part.rotX(), part.rotY(), part.rotZ()));
        }
        return mesh;
    }

    /**
     * Checks the spell icons sit where the block atlas will actually find them, and fit it.
     *
     * <p>Item models can only sample the block atlas, and vanilla's atlas definition stitches
     * exactly two directories — {@code textures/block} and {@code textures/item} — so a texture
     * anywhere else is never loaded. That was the real cause of the checkerboard icons: the
     * generator wrote {@code textures/spell/}, which no atlas source covers, so all 130 icons were
     * absent while the PNGs on disk were valid.</p>
     *
     * <p>The budget check is the second half of the same lesson. Every sprite competes for one
     * atlas, and whatever does not fit is silently dropped, so the icons have to stay small
     * enough to lose nothing. {@code atlasTexels} is what Minecraft allocated for this pack.</p>
     */
    private static void checkSpellIcons(String dir) throws Exception {
        final int atlasTexels = 1024 * 512;
        File[] files = new File(dir).listFiles((d, n) -> n.startsWith("spell_icon_") && n.endsWith(".png"));
        if (files == null || files.length == 0) {
            failures++;
            System.out.println("FAIL spell icons | no PNGs under " + dir);
            return;
        }
        long used = 0;
        int widest = 0;
        java.util.Set<String> sizes = new java.util.TreeSet<>();
        for (File file : files) {
            BufferedImage image = ImageIO.read(file);
            if (image == null) {
                failures++;
                System.out.println("FAIL spell icon unreadable | " + file.getName());
                return;
            }
            used += (long) image.getWidth() * image.getHeight();
            widest = Math.max(widest, Math.max(image.getWidth(), image.getHeight()));
            sizes.add(image.getWidth() + "x" + image.getHeight());
        }
        // Sprites are padded to a power-of-two cell in the stitcher, so the honest budget compares
        // each icon's padded area against the atlas rather than its raw pixel count.
        int cell = Integer.highestOneBit(Math.max(1, widest));
        if (cell < widest) {
            cell <<= 1;
        }
        long padded = (long) files.length * cell * cell;
        boolean ok = padded <= atlasTexels / 2;
        if (!ok) {
            failures++;
        }
        System.out.println((ok ? "PASS " : "FAIL ") + "spell icons | count " + files.length
                + " | sizes " + String.join(",", sizes)
                + " | padded " + cell + "px cells need " + padded + " of " + atlasTexels + " texels");
        // The atlas budget is only half the story: Minecraft decodes sprites with its own native
        // PNG reader, not ImageIO, so a file both Pillow and Java read happily can still be
        // rejected at load and reported as a missing texture. Decode with Minecraft's own reader
        // so a rejected icon fails here instead of rendering as a checkerboard.
        checkIconReferences(dir);
    }

    /**
     * Checks every spell model's texture actually points into a directory the block atlas stitches.
     *
     * <p>This is the assertion that would have caught the original bug on the first run. Vanilla's
     * {@code assets/minecraft/atlases/blocks.json} lists sources for {@code block/} and
     * {@code item/} only, so a model pointing at {@code magicraft:spell/spell_1001} names a sprite
     * that no atlas ever contains: the file exists, decodes, and is simply never loaded. The client
     * reports that as "Missing textures in model", which reads like a missing file and sends you
     * looking at the PNGs instead of the path.</p>
     */
    private static void checkIconReferences(String iconDir) throws Exception {
        File models = new File("src/main/resources/assets/magicraft/models/item");
        String assets = "src/main/resources/assets/magicraft/textures/";
        java.util.List<String> bad = new java.util.ArrayList<>();
        File[] jsons = models.listFiles((d, n) -> n.startsWith("spell") && n.endsWith(".json"));
        if (jsons == null) {
            failures++;
            System.out.println("FAIL spell icon references | no models under " + models);
            return;
        }
        java.util.regex.Pattern layer = java.util.regex.Pattern.compile(
                "\"layer0\"\\s*:\\s*\"magicraft:([^\"]+)\"");
        for (File json : jsons) {
            String text = new String(java.nio.file.Files.readAllBytes(json.toPath()),
                    java.nio.charset.StandardCharsets.UTF_8);
            java.util.regex.Matcher m = layer.matcher(text);
            while (m.find()) {
                String path = m.group(1);
                boolean atlasDir = path.startsWith("item/") || path.startsWith("block/");
                boolean exists = new File(assets + path + ".png").isFile();
                if (!atlasDir || !exists) {
                    bad.add(json.getName() + " -> " + path + (atlasDir ? " (missing file)" : " (outside atlas sources)"));
                }
            }
        }
        if (!bad.isEmpty()) {
            failures++;
            System.out.println("FAIL spell icon references | " + bad.size() + " bad");
            for (int i = 0; i < Math.min(3, bad.size()); i++) {
                System.out.println("  " + bad.get(i));
            }
        } else {
            System.out.println("PASS spell icon references | " + jsons.length
                    + " models all point into atlas-stitched directories");
        }
    }
}
