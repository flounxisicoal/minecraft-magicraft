import com.magicraft.model.PartSpec;
import com.magicraft.model.WandParts;

import javax.imageio.ImageIO;
import java.awt.image.BufferedImage;
import java.io.File;
import java.util.List;

/**
 * Paints the held-wand atlas straight from {@link WandParts}.
 *
 * <p>Same contract as {@code GenMonsterTextures}: the mesh builder samples exactly the
 * {@code u,v,w,h,d} rows read here, so a face that passes {@link #check} is the face the model will
 * read. An atlas of 64x64 is enough because a wand is five boxes; the largest net is the shaft's
 * 24x12 slab.</p>
 *
 * <p>Unlike the monsters, this atlas is not tinted per family by a table: the hue comes from the
 * wand's own 128x128 icon at runtime (see {@code WandModels.tintFor}). So every pixel here is
 * neutral — shape, baked light and a per-part brightness that separates leather from wood from
 * metal — and the colour is multiplied over it. Painting the grip brown would make a blue wand's
 * grip brown too.</p>
 */
public final class GenWandTextures {

    private static final int SIZE = WandParts.ATLAS;

    public static void main(String[] args) throws Exception {
        File out = new File(args.length > 0 ? args[0]
                : "src/main/resources/assets/magicraft/textures/entity");
        if (!out.isDirectory() && !out.mkdirs()) {
            throw new IllegalStateException("cannot create " + out);
        }
        check(WandParts.ALL, SIZE, SIZE, "wand");
        File png = new File(out, "wand.png");
        ImageIO.write(paint(WandParts.ALL, SIZE, SIZE), "PNG", png);
        System.out.println("wrote " + png.getName());
    }

    /**
     * Proves the atlas is sound without launching a game: every face lands inside the image and on
     * pixels no other face claimed. Overlap would mean two parts sharing a stretch of texture.
     */
    private static void check(List<PartSpec> parts, int width, int height, String label) {
        int[] owner = new int[width * height];
        java.util.Arrays.fill(owner, -1);
        int faces = 0;
        int clashes = 0;
        for (int index = 0; index < parts.size(); index++) {
            PartSpec part = parts.get(index);
            for (int[] rect : part.faces()) {
                faces++;
                for (int y = rect[1]; y < rect[1] + rect[3]; y++) {
                    for (int x = rect[0]; x < rect[0] + rect[2]; x++) {
                        if (x < 0 || y < 0 || x >= width || y >= height) {
                            throw new IllegalStateException(label + ": " + part.name()
                                    + " face escapes the " + width + "x" + height + " atlas at " + x + "," + y);
                        }
                        if (owner[y * width + x] >= 0) {
                            clashes++;
                        }
                        owner[y * width + x] = index;
                    }
                }
            }
        }
        System.out.println(label + ": " + parts.size() + " parts, " + faces + " faces, "
                + clashes + " overlapping pixels, atlas " + width + "x" + height);
        if (clashes > 0) {
            throw new IllegalStateException(label + ": UV islands overlap; fix the WandParts rows");
        }
    }

    private static BufferedImage paint(List<PartSpec> parts, int width, int height) {
        BufferedImage image = new BufferedImage(width, height, BufferedImage.TYPE_INT_ARGB);
        for (PartSpec part : parts) {
            face(image, part);
        }
        return image;
    }

    /**
     * How much light each part carries before the wand's own colour is multiplied over it.
     *
     * <p>Read as materials: the pommel wrap is dark leather, the shaft pale wood, the collar and the
     * crown cooler metal, and the orb sits at full brightness so the renderer's second, brighter
     * pass over it reads as a charge instead of as a repaint.</p>
     */
    private static float base(String part) {
        return switch (part) {
            case "grip" -> 0.60f;
            case "shaft" -> 0.86f;
            case "guard" -> 0.72f;
            case "head" -> 0.94f;
            case "orb" -> 1.00f;
            default -> 0.80f;
        };
    }

    /** Fills every face with its own shading, then outlines it so small faces do not bleed. */
    private static void face(BufferedImage image, PartSpec part) {
        float base = base(part.name());
        for (int[] rect : part.faces()) {
            int x0 = rect[0];
            int y0 = rect[1];
            int w = rect[2];
            int h = rect[3];
            float shade = rect[4] / 100.0f * base;
            for (int y = 0; y < h; y++) {
                for (int x = 0; x < w; x++) {
                    float u = (x + 0.5f) / Math.max(1, w);
                    float v = (y + 0.5f) / Math.max(1, h);
                    float dx = (u - 0.5f) * 2.0f;
                    float dy = (v - 0.5f) * 2.0f;
                    // A shallow dome across the face: enough for a cylinder to look round in the
                    // light without turning a two-pixel slab into noise.
                    float dome = 1.0f - 0.30f * (dx * dx + dy * dy) * 0.5f;
                    int level = clamp(Math.round(shade * dome * 255.0f));
                    // A touch of blue in the highlight, which is what makes stone read as stone
                    // rather than as grey plastic once the wand colour is multiplied over it.
                    image.setRGB(x0 + x, y0 + y,
                            argb(level, clamp(level + 5), clamp(level + 13)));
                }
            }
            outline(image, x0, y0, w, h);
        }
    }

    private static void outline(BufferedImage image, int x0, int y0, int w, int h) {
        int edge = argb(70, 70, 82);
        for (int x = 0; x < w; x++) {
            image.setRGB(x0 + x, y0, blend(image.getRGB(x0 + x, y0), edge));
            image.setRGB(x0 + x, y0 + h - 1, blend(image.getRGB(x0 + x, y0 + h - 1), edge));
        }
        for (int y = 0; y < h; y++) {
            image.setRGB(x0, y0 + y, blend(image.getRGB(x0, y0 + y), edge));
            image.setRGB(x0 + w - 1, y0 + y, blend(image.getRGB(x0 + w - 1, y0 + y), edge));
        }
    }

    private static int clamp(int value) {
        return Math.max(0, Math.min(255, value));
    }

    private static int argb(int r, int g, int b) {
        return 0xFF000000 | (r << 16) | (g << 8) | b;
    }

    private static int blend(int base, int overlay) {
        int br = (base >> 16) & 0xFF;
        int bg = (base >> 8) & 0xFF;
        int bb = base & 0xFF;
        int or = (overlay >> 16) & 0xFF;
        int og = (overlay >> 8) & 0xFF;
        int ob = overlay & 0xFF;
        return argb((br + or) / 2, (bg + og) / 2, (bb + ob) / 2);
    }
}
