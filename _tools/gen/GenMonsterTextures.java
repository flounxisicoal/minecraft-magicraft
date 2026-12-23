import com.magicraft.model.MonsterParts;
import com.magicraft.model.PartSpec;

import javax.imageio.ImageIO;
import java.awt.image.BufferedImage;
import java.io.File;
import java.util.List;

/**
 * Paints the monster atlases straight from {@link MonsterParts}.
 *
 * <p>Same contract as {@code GenTextures}: the mesh samples exactly the {@code u,v,w,h,d} rows used
 * here, so a face that passes {@link #check} is the face the model will read. The difference is
 * scale: the bolt and the summon are 64x64, but a monster body has 10 to 11 parts with 60-odd
 * faces, and cramming those into 64x64 would leave two pixels per face. These are 128x128.</p>
 *
 * <p>Pixels are near-white with baked light and outline. The renderer multiplies a per-family tint
 * over the result, so hue is decided in one place (the tint table) and the two atlases only carry
 * shape and shading.</p>
 */
public final class GenMonsterTextures {

    private static final int SIZE = 128;

    public static void main(String[] args) throws Exception {
        File out = new File(args.length > 0 ? args[0]
                : "src/main/resources/assets/magicraft/textures/entity");
        if (!out.isDirectory() && !out.mkdirs()) {
            throw new IllegalStateException("cannot create " + out);
        }
        for (MonsterParts.Named body : MonsterParts.ALL) {
            check(body.parts(), SIZE, SIZE, body.file());
            File png = new File(out, "monster_" + body.file() + ".png");
            ImageIO.write(paint(body.parts(), SIZE, SIZE), "PNG", png);
            System.out.println("wrote " + png.getName());
        }
    }

    /**
     * Proves an atlas is sound without launching a game: every face of every box lands inside the
     * image and on pixels no other face claimed. Overlap would mean two parts sharing a stretch of
     * texture, which reads as one of them being painted the wrong colour.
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
            throw new IllegalStateException(label + ": UV islands overlap; fix the MonsterParts rows");
        }
    }

    private static BufferedImage paint(List<PartSpec> parts, int width, int height) {
        BufferedImage image = new BufferedImage(width, height, BufferedImage.TYPE_INT_ARGB);
        for (PartSpec part : parts) {
            face(image, part);
        }
        return image;
    }

    /** Fills every face with its own shading, then outlines it so small faces do not bleed. */
    private static void face(BufferedImage image, PartSpec part) {
        for (int[] rect : part.faces()) {
            int x0 = rect[0];
            int y0 = rect[1];
            int w = rect[2];
            int h = rect[3];
            float shade = rect[4] / 100.0f;
            for (int y = 0; y < h; y++) {
                for (int x = 0; x < w; x++) {
                    float u = (x + 0.5f) / Math.max(1, w);
                    float v = (y + 0.5f) / Math.max(1, h);
                    float dx = (u - 0.5f) * 2.0f;
                    float dy = (v - 0.5f) * 2.0f;
                    float dome = 1.0f - 0.28f * (dx * dx + dy * dy) * 0.5f;
                    int level = Math.max(0, Math.min(255, Math.round(shade * dome * 255.0f)));
                    image.setRGB(x0 + x, y0 + y, argb(level, Math.min(255, level + 6), Math.min(255, level + 14)));
                }
            }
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
