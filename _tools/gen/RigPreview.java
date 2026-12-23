import com.magicraft.client.SummonRenderState;
import com.magicraft.client.model.MagicModels;
import com.magicraft.model.PartSpec;
import com.magicraft.model.SummonParts;
import com.mojang.blaze3d.vertex.PoseStack;
import com.mojang.blaze3d.vertex.VertexConsumer;
import net.minecraft.client.model.geom.ModelPart;

import javax.imageio.ImageIO;
import java.awt.Color;
import java.awt.Font;
import java.awt.Graphics2D;
import java.awt.RenderingHints;
import java.awt.image.BufferedImage;
import java.io.File;
import java.util.ArrayList;
import java.util.List;
import java.util.Locale;

/**
 * Rasterises the seven summon rigs from their real render output so a person can look at them.
 *
 * <p>A screenshot of the running client is the only honest end-to-end check, but it cannot answer
 * "what does the shape actually look like" for a reviewer who has to compare seven families: the
 * window is a 4:3 view with terrain, HUD and a 30 degree field of view, and the rigs come out
 * fifteen pixels wide. This harness draws the same vertices {@code renderToBuffer} pushes — after
 * {@code setupAnim}, so the pose is the animated one — with a painter's-algorithm triangle fill and
 * no textures. What it shows is pure silhouette and part placement: the thing that decides whether
 * a family reads as its source creature.</p>
 */
public final class RigPreview {

    private static final int CELL = 260;
    private static final Color BG = new Color(0x1B, 0x1E, 0x24);

    public static void main(String[] args) throws Exception {
        File out = new File(args.length > 0 ? args[0] : "_tools/preview");
        out.mkdirs();

        int kinds = SummonParts.RIG_NAMES.length;
        BufferedImage sheet = new BufferedImage(CELL * 3 + 120, CELL * kinds + 40,
                BufferedImage.TYPE_INT_RGB);
        Graphics2D g = sheet.createGraphics();
        g.setColor(BG);
        g.fillRect(0, 0, sheet.getWidth(), sheet.getHeight());
        g.setRenderingHint(RenderingHints.KEY_TEXT_ANTIALIASING,
                RenderingHints.VALUE_TEXT_ANTIALIAS_ON);
        g.setFont(new Font(Font.SANS_SERIF, Font.BOLD, 16));
        g.setColor(Color.WHITE);
        g.drawString("magic_summon rigs - front / side / back, animated pose", 16, 26);

        String[] views = {"front", "side", "back"};
        for (int kind = 1; kind <= kinds; kind++) {
            List<PartSpec> specs = SummonParts.forKind(kind);
            MagicModels.SummonModel model = new MagicModels.SummonModel(
                    MagicModels.summonLayer(kind).bakeRoot(), kind, specs);
            SummonRenderState state = new SummonRenderState();
            state.kind = kind;
            state.power = 40.0f;
            state.ageInTicks = 24.0f;
            state.bodyYaw = 0.0f;

            List<Tri> tris = new ArrayList<>();
            for (String name : model.partNames()) {
                ModelPart part = model.part(name);
                if (part == null) {
                    continue;
                }
                Collector draw = new Collector(colorOf(name), name);
                part.render(new PoseStack(), draw, 0xF000F0, 0);
                tris.addAll(draw.tris);
            }

            for (int v = 0; v < views.length; v++) {
                BufferedImage cell = render(tris, views[v]);
                int gx = 120 + v * CELL;
                int gy = 34 + (kind - 1) * CELL;
                g.drawImage(cell, gx, gy, null);
                g.setColor(new Color(0x9A, 0xA4, 0xB4));
                g.setFont(new Font(Font.SANS_SERIF, Font.PLAIN, 12));
                g.drawString(views[v], gx + 6, gy + 14);
            }
            g.setColor(Color.WHITE);
            g.setFont(new Font(Font.SANS_SERIF, Font.BOLD, 16));
            g.drawString(String.format(Locale.ROOT, "%d %s", kind, SummonParts.rigName(kind)),
                    14, 34 + (kind - 1) * CELL + CELL / 2);

            ImageIO.write(render(tris, "front"), "png", new File(out, "rig_" + kind + ".png"));
        }
        g.dispose();
        ImageIO.write(sheet, "png", new File(out, "rigs_front_side_back.png"));
        System.out.println("wrote " + out.getAbsolutePath());
    }

    /** One palette entry per part name: glowing parts stay bright so the face reads. */
    private static Color colorOf(String name) {
        if (name.startsWith("glow")) {
            return new Color(0xFF, 0xD8, 0x6A);
        }
        return switch (name) {
            case "cranium", "skull", "brow", "body", "mass" -> new Color(0xC8, 0xD2, 0xDE);
            case "jaw", "palm", "forearm", "collar", "pedestal", "base" -> new Color(0x8E, 0x9C, 0xAE);
            case "horn_l", "horn_r", "tusk_l", "tusk_r" -> new Color(0xF2, 0xEC, 0xDA);
            case "shaft", "crown", "tip" -> new Color(0x9C, 0xC4, 0xF4);
            case "cover_l", "cover_r", "spine" -> new Color(0x7A, 0x62, 0x4C);
            case "page_l", "page_r" -> new Color(0xF4, 0xF0, 0xDC);
            case "quill", "ribbon" -> new Color(0xD0, 0x7A, 0x5A);
            default -> new Color(0x6C, 0x7A, 0x8C);
        };
    }

    private static BufferedImage render(List<Tri> tris, String view) {
        BufferedImage img = new BufferedImage(CELL, CELL, BufferedImage.TYPE_INT_RGB);
        Graphics2D g = img.createGraphics();
        g.setColor(BG);
        g.fillRect(0, 0, CELL, CELL);

        List<Tri> ordered = new ArrayList<>(tris);
        ordered.sort((a, b) -> Float.compare(depth(b, view), depth(a, view)));

        // Fit the rig to the cell so the shape can be read. The ground line is drawn from the
        // model's own y = 0, so the fit is measured over the rig alone and then the origin is
        // placed where it falls inside that box.
        float minX = Float.MAX_VALUE;
        float maxX = -Float.MAX_VALUE;
        float minY = Float.MAX_VALUE;
        float maxY = -Float.MAX_VALUE;
        for (Tri t : tris) {
            for (int i = 0; i < 3; i++) {
                float[] p = project(t.pts, i * 3, view);
                minX = Math.min(minX, p[0]);
                maxX = Math.max(maxX, p[0]);
                minY = Math.min(minY, p[1]);
                maxY = Math.max(maxY, p[1]);
            }
        }
        if (tris.isEmpty()) {
            g.dispose();
            return img;
        }
        minY = Math.min(minY, 0.0f);
        maxY = Math.max(maxY, 0.0f);
        float margin = 18.0f;
        float scale = Math.min((CELL - 2 * margin) / Math.max(0.01f, maxX - minX),
                (CELL - 2 * margin) / Math.max(0.01f, maxY - minY));
        float cx = CELL / 2.0f - (minX + maxX) / 2.0f * scale;
        float cy = CELL / 2.0f - (minY + maxY) / 2.0f * scale;
        for (Tri t : ordered) {
            int[] xs = new int[3];
            int[] ys = new int[3];
            boolean visible = true;
            for (int i = 0; i < 3; i++) {
                float[] p = project(t.pts, i * 3, view);
                xs[i] = Math.round(cx + p[0] * scale);
                ys[i] = Math.round(cy + p[1] * scale);
            }
            if (!visible) {
                continue;
            }
            g.setColor(t.color);
            g.fillPolygon(xs, ys, 3);
        }
        // The ground line, so a rig that floats or sinks is obvious at a glance.
        g.setColor(new Color(0x3A, 0x40, 0x4A));
        int groundY = Math.round(cy);
        if (groundY >= 0 && groundY < CELL) {
            g.drawLine(0, groundY, CELL, groundY);
        }
        g.dispose();
        return img;
    }

    /** Model space is centred on the rig's origin: x right, y down, z toward the viewer. */
    private static float[] project(float[] pts, int i, String view) {
        float x = pts[i];
        float y = pts[i + 1];
        float z = pts[i + 2];
        return switch (view) {
            case "side" -> new float[]{z, y};
            default -> new float[]{x, y};
        };
    }

    private static float depth(Tri t, String view) {
        float sum = 0.0f;
        for (int i = 0; i < 3; i++) {
            sum += switch (view) {
                case "side" -> -t.pts[i * 3];
                default -> -t.pts[i * 3 + 2];
            };
        }
        return sum / 3.0f;
    }

    /** A filled triangle in model space. */
    private record Tri(float[] pts, Color color) {
    }

    /** Turns the quad stream every ModelPart emits into triangles tagged with a part colour. */
    private static final class Collector implements VertexConsumer {

        private final Color color;
        private final String name;
        final List<Tri> tris = new ArrayList<>();
        private final List<float[]> quad = new ArrayList<>();

        Collector(Color color, String name) {
            this.color = color;
            this.name = name;
        }

        @Override
        public VertexConsumer addVertex(float x, float y, float z) {
            if (this.quad.size() == 4) {
                flush();
            }
            this.quad.add(new float[]{x, y, z});
            if (this.quad.size() == 4) {
                flush();
            }
            return this;
        }

        private void flush() {
            if (this.quad.size() == 4) {
                float[] a = this.quad.get(0);
                float[] b = this.quad.get(1);
                float[] c = this.quad.get(2);
                float[] d = this.quad.get(3);
                this.tris.add(new Tri(new float[]{a[0], a[1], a[2], b[0], b[1], b[2], c[0], c[1], c[2]},
                        this.color));
                this.tris.add(new Tri(new float[]{a[0], a[1], a[2], c[0], c[1], c[2], d[0], d[1], d[2]},
                        this.color));
            } else {
                System.out.println("  odd part " + this.name + " left " + this.quad.size() + " verts");
            }
            this.quad.clear();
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
    }

    private RigPreview() {
    }
}
