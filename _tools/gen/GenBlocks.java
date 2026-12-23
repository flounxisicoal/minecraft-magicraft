import javax.imageio.ImageIO;
import java.awt.image.BufferedImage;
import java.io.File;
import java.util.Random;

/**
 * Paints the rift frame and the portal sheet.
 *
 * <p>Both are procedural on purpose: the frame is a mineral that only exists to be built into an
 * arch, so its texture has to read as "carved stone with something alive in it" at 16 pixels, and
 * hand-drawing that is slower than describing it. The seed is fixed, so a rebuild is a no-op in
 * git rather than a churn of new pixels.</p>
 */
public final class GenBlocks {

    private static final int SIZE = 16;

    public static void main(String[] args) throws Exception {
        File dir = new File(args.length > 0 ? args[0] : "src/main/resources/assets/magicraft/textures/block");
        if (!dir.isDirectory() && !dir.mkdirs()) {
            throw new IllegalStateException("cannot create " + dir);
        }
        BufferedImage frame = frame();
        BufferedImage portal = portal();
        ImageIO.write(frame, "PNG", new File(dir, "rift_frame.png"));
        ImageIO.write(portal, "PNG", new File(dir, "rift_portal.png"));
        System.out.println("wrote rift_frame.png and rift_portal.png to " + dir.getAbsolutePath());
        report("rift_frame", frame, false);
        report("rift_portal", portal, true);
    }

    /**
     * Deepslate-toned stone shot through with crystal veins.
     *
     * <p>The veins are drawn as two wandering walks from edge to edge; drawing them as a walk rather
     * than as scattered sparkles is what makes a 16x16 tile look quarried instead of speckled.</p>
     */
    private static BufferedImage frame() {
        BufferedImage image = new BufferedImage(SIZE, SIZE, BufferedImage.TYPE_INT_ARGB);
        Random random = new Random(0x5EEDL);
        for (int y = 0; y < SIZE; y++) {
            for (int x = 0; x < SIZE; x++) {
                int base = 34 + random.nextInt(14);
                // A faint diagonal grain keeps the flat stone from looking like noise.
                int grain = ((x + y) % 7 == 0) ? -6 : 0;
                image.setRGB(x, y, argb(base + grain, base + grain + 3, base + grain + 7));
            }
        }
        // Outer rim: brighter on top, darker underneath, so the block reads as a cut block.
        for (int i = 0; i < SIZE; i++) {
            image.setRGB(i, 0, argb(66, 62, 82));
            image.setRGB(0, i, argb(58, 55, 74));
            image.setRGB(i, SIZE - 1, argb(20, 20, 28));
            image.setRGB(SIZE - 1, i, argb(24, 24, 32));
        }
        vein(image, random, 0, 11);
        vein(image, random, 15, 3);
        // A crystal cluster at the centre gives every frame block one recognisable feature.
        for (int dy = -1; dy <= 1; dy++) {
            for (int dx = -1; dx <= 1; dx++) {
                if (Math.abs(dx) + Math.abs(dy) > 1) {
                    continue;
                }
                image.setRGB(8 + dx, 8 + dy, argb(126, 92, 186));
            }
        }
        image.setRGB(8, 8, argb(198, 168, 240));
        return image;
    }

    /**
     * Draws one vein: a random walk that prefers to keep going, brightening where it turns.
     *
     * <p>A pure random walk loops back on itself and each segment gets painted twice, which looks
     * like a smudge; keeping a direction for several steps before turning keeps the walk legible.</p>
     */
    private static void vein(BufferedImage image, Random random, int x, int y) {
        int dx = random.nextBoolean() ? 1 : -1;
        int dy = random.nextBoolean() ? 1 : -1;
        int run = 0;
        int length = 14 + random.nextInt(8);
        for (int step = 0; step < length; step++) {
            if (x < 1 || y < 1 || x > SIZE - 2 || y > SIZE - 2) {
                break;
            }
            int brightness = 74 + random.nextInt(26);
            image.setRGB(x, y, argb(brightness + 22, brightness, brightness + 52));
            if (run++ > 2 + random.nextInt(2)) {
                run = 0;
                if (random.nextBoolean()) {
                    dx = -dx;
                } else {
                    dy = -dy;
                }
            }
            x += dx;
            y += dy;
        }
    }

    /**
     * The rift itself: a violet vortex that stays transparent at the edge of the tile.
     *
     * <p>Alpha is part of the picture, not decoration — the block model renders translucent, so a
     * tile that reached full opacity to its border would show its seams against the frame.</p>
     */
    private static BufferedImage portal() {
        BufferedImage image = new BufferedImage(SIZE, SIZE, BufferedImage.TYPE_INT_ARGB);
        double half = (SIZE - 1) / 2.0;
        for (int y = 0; y < SIZE; y++) {
            for (int x = 0; x < SIZE; x++) {
                double dx = (x - half) / half;
                double dy = (y - half) / half;
                double radius = Math.sqrt(dx * dx + dy * dy);
                double angle = Math.atan2(dy, dx);
                // Spiral: the phase advances with angle and with distance, so rings shear into arms.
                double phase = angle * 2.0 + radius * 5.4;
                double arms = 0.5 + 0.5 * Math.sin(phase);
                // Fade out toward the border so neighbouring portal blocks blend into one surface.
                double vignette = Math.max(0.0, 1.0 - Math.pow(radius / 1.02, 3.2));
                double glow = (0.35 + 0.65 * arms) * vignette;
                int alpha = (int) Math.round(70 + 175 * glow);
                int r = (int) Math.round(40 + 120 * glow);
                int g = (int) Math.round(20 + 70 * glow);
                int b = (int) Math.round(70 + 150 * glow);
                image.setRGB(x, y, argbClamped(r, g, b, Math.min(255, alpha)));
            }
        }
        return image;
    }

    private static void report(String label, BufferedImage image, boolean translucent) {
        long opaque = 0;
        long clear = 0;
        double sum = 0;
        for (int y = 0; y < image.getHeight(); y++) {
            for (int x = 0; x < image.getWidth(); x++) {
                int pixel = image.getRGB(x, y);
                int a = (pixel >>> 24) & 0xFF;
                if (a == 0) {
                    clear++;
                } else {
                    opaque++;
                }
                sum += a;
            }
        }
        double meanAlpha = sum / (image.getWidth() * image.getHeight());
        System.out.printf("%s: %dx%d, opaque %d, clear %d, mean alpha %.1f%n",
                label, image.getWidth(), image.getHeight(), opaque, clear, meanAlpha);
        if (opaque == 0) {
            throw new IllegalStateException(label + ": entirely transparent");
        }
        if (!translucent && clear > 0) {
            throw new IllegalStateException(label + ": solid block texture must not have clear pixels");
        }
        if (translucent && meanAlpha < 40) {
            throw new IllegalStateException(label + ": portal is too faint to see (mean alpha "
                    + meanAlpha + ")");
        }
    }

    private static int argb(int r, int g, int b) {
        return argbClamped(r, g, b, 255);
    }

    private static int argbClamped(int r, int g, int b, int a) {
        return (a << 24) | (clamp(r) << 16) | (clamp(g) << 8) | clamp(b);
    }

    private static int clamp(int v) {
        return Math.max(0, Math.min(255, v));
    }
}
