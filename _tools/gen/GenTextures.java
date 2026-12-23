import com.magicraft.model.PartSpec;
import com.magicraft.model.SummonParts;

import javax.imageio.ImageIO;
import java.awt.image.BufferedImage;
import java.io.File;
import java.util.List;
import java.util.Locale;

/**
 * Paints the entity atlases for the Magicraft bolt and the seven summon rigs straight from PartSpec.
 *
 * <p>Run this whenever a PartSpec or SummonParts row changes; it is the other half of the same
 * contract. The bolt stays near-white because its renderer multiplies the spell's own element tint
 * over it. The summons do not: each family gets a real palette painted in, so bone can sit beside
 * glowing pores in one draw call.</p>
 */
public final class GenTextures {

    /**
     * One summon palette: what a plain box looks like, and what a part named {@code glow_*} looks
     * like. Both are given as three levels (dark, mid, light) so the shading ramp has somewhere to
     * go; the painter picks between them per pixel.
     */
    private record Palette(int dark, int mid, int light, int glowDark, int glowLight) {
        static Palette of(int dark, int mid, int light, int glowDark, int glowLight) {
            return new Palette(dark, mid, light, glowDark, glowLight);
        }
    }

    /**
     * Palette per family, in kind order, sampled from the source game's own spell icons so the
     * figure on the ground reads as the picture in the wand panel.
     *
     * <p>The icons share one rule: a saturated flat mid tone under a pure-black outline, with no
     * gradient anywhere. These ramps keep that: the dark stop is only a shade under the mid so a
     * shaded side still reads as the same colour, and the light stop is the flat top tone.</p>
     */
    private static final Palette[] SUMMON_PALETTES = {
            // Every stop below is sampled from the source sprite itself (see _tools/orig_composite.py,
            // which prints the palette weighted by layer area), not eyeballed from an icon.
            // 啵啵: #3078C0 body under a black outline, #3090D8 sheen, #C0D8D8 specular highlight.
            Palette.of(0x205C9C, 0x3078C0, 0x3090D8, 0x102040, 0xC0D8D8),
            // 克总之颅: bone #D8D8D8 with #786060 shading and a black rim — not the blue-grey it was.
            Palette.of(0x584848, 0xD8D8D8, 0xF0E8E0, 0x181010, 0xB8E8F0),
            // 克总之手: the source frames are #F0F0F0 bone lit pink; the hand is the one family with
            // no flat colour of its own, so it keeps the pale bone and takes the tentacle's shade.
            Palette.of(0x706070, 0xD8C8C8, 0xF0E8E8, 0x281018, 0xFF8CA8),
            // 光之柱: the sprite is a pure-white mask, so the colour is the spell's own pale cyan.
            Palette.of(0x5078A8, 0x9CC8E8, 0xE8F4FF, 0x203848, 0xFFFFFF),
            // 自行魔导书: #783048 deep wine leather over parchment, warm seal.
            Palette.of(0x481828, 0x783048, 0xC06048, 0x301008, 0xF0D8A0),
            // 巨灵: the same #783048/#481848 wine hide the book uses, with #C06048 flame.
            Palette.of(0x38102C, 0x783048, 0xC06048, 0x140008, 0xFFB070),
            // 自爆虫巢: #A84860/#C06078 rose-red lobes, not the pure red it was painted.
            Palette.of(0x58182C, 0xA84860, 0xC06078, 0x200008, 0xFFC89C),
    };

    public static void main(String[] args) throws Exception {
        File out = new File(args.length > 0 ? args[0] : "src/main/resources/assets/magicraft/textures/entity");
        if (!out.isDirectory() && !out.mkdirs()) {
            throw new IllegalStateException("cannot create " + out);
        }
        ImageIO.write(paintBolt(PartSpec.BOLT, 64, 64), "PNG", new File(out, "magic_bolt.png"));
        check(PartSpec.BOLT, 64, 64, "bolt");

        for (int kind = 1; kind <= SummonParts.RIG_NAMES.length; kind++) {
            List<PartSpec> rig = SummonParts.forKind(kind);
            String name = "summon_" + SummonParts.rigName(kind) + ".png";
            ImageIO.write(paintSummon(rig, SummonParts.ATLAS, kind - 1), "PNG", new File(out, name));
            check(rig, SummonParts.ATLAS, SummonParts.ATLAS, SummonParts.rigName(kind));
        }
        System.out.println("wrote magic_bolt.png and " + SummonParts.RIG_NAMES.length
                + " summon atlases to " + out.getAbsolutePath());
    }

    /**
     * Proves an atlas is sound without launching a game: every face of every box must land inside
     * the image and on pixels no other face claimed.
     *
     * <p>The mesh reads the same {@code u,v,w,h,d} numbers through the vanilla box-net layout, so a
     * face that passes here is the face the model will sample.</p>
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
        System.out.println(String.format(Locale.ROOT,
                "%-9s %2d parts, %3d faces, %d overlapping pixels, atlas %dx%d",
                label, parts.size(), faces, clashes, width, height));
        if (clashes > 0) {
            throw new IllegalStateException(label + ": UV islands overlap; fix the PartSpec rows");
        }
    }

    /** The bolt: near-white with baked shading, because its own renderer supplies the element hue. */
    private static BufferedImage paintBolt(List<PartSpec> parts, int width, int height) {
        BufferedImage image = new BufferedImage(width, height, BufferedImage.TYPE_INT_ARGB);
        for (PartSpec part : parts) {
            face(image, part, Palette.of(0x606070, 0xB0B0C0, 0xF0F4FF, 0x8080A0, 0xFFFFFF), false);
        }
        return image;
    }

    private static BufferedImage paintSummon(List<PartSpec> parts, int size, int paletteIndex) {
        BufferedImage image = new BufferedImage(size, size, BufferedImage.TYPE_INT_ARGB);
        Palette palette = SUMMON_PALETTES[Math.max(0, Math.min(SUMMON_PALETTES.length - 1, paletteIndex))];
        for (PartSpec part : parts) {
            face(image, part, palette, part.name().startsWith("glow_"));
        }
        return image;
    }

    /**
     * Fills every face of one box in the source game's own pixel idiom: flat saturated colour, a
     * sparse two-tone speckle instead of a smooth gradient, and a hard black outline.
     *
     * <p>The outline is what makes the figures match the spell art. A gradient reads as a modern
     * shaded sphere; a black rim with flat fill inside it reads as the hand-painted icon the player
     * picked the spell from, at any size the rig happens to be drawn.</p>
     */
    private static void face(BufferedImage image, PartSpec part, Palette palette, boolean glow) {
        int[][] faces = part.faces();
        for (int index = 0; index < faces.length; index++) {
            int[] rect = faces[index];
            int x0 = rect[0];
            int y0 = rect[1];
            int w = rect[2];
            int h = rect[3];
            // The face's own shade says how much light a side of the box catches; the palette says
            // what colour that light lands on.
            float shade = rect[4] / 100.0f;
            // Opaque alpha matters: the palette stops are plain 0xRRGGBB, and writing one straight
            // into an ARGB raster would make every pixel fully transparent.
            int base = OPAQUE | (glow ? palette.glowLight() : tone(palette, shade));
            // The dark stop is for large surfaces only. A face four or five pixels wide becomes a
            // black chip once a two-pixel rim is drawn inside it, so small boxes get the mid tone as
            // their shadow instead and keep the family's colour at any size.
            boolean roomy = w >= 6 && h >= 6;
            int dark = OPAQUE | (glow ? palette.glowDark() : roomy ? palette.dark() : palette.mid());
            int light = OPAQUE | (glow ? 0xFFFFFF : palette.light());
            for (int y = 0; y < h; y++) {
                for (int x = 0; x < w; x++) {
                    // Deterministic speckle: the same pixel gets the same tone on every run, so the
                    // atlas is reproducible and a re-generation never shuffles the texture.
                    int hash = (x * 73856093) ^ (y * 19349663) ^ (index * 83492791);
                    int roll = (hash >>> 8) % 12;
                    int rgb = roll == 0 ? light : roll == 1 ? dark : base;
                    // One-pixel bevel, but only on faces tall enough to afford losing two rows:
                    // on a four-pixel face a bevel would replace half the fill and turn the box
                    // into a black chip.
                    if (h >= 6) {
                        if (y == 0) {
                            rgb = light;
                        } else if (y == h - 1) {
                            rgb = dark;
                        }
                    }
                    image.setRGB(x0 + x, y0 + y, rgb);
                }
            }
            // Hard black rim, but only where it can stay a rim. Each face is its own island on the
            // atlas, so a rim costs the whole border of that face: on a five-pixel box that is over
            // half the pixels and the part would read as a black chip instead of coloured flesh.
            // The rule is therefore area-based, not size-based.
            if (2 * (w + h) - 4 <= 0.5f * w * h) {
                for (int x = 0; x < w; x++) {
                    image.setRGB(x0 + x, y0, OUTLINE);
                    image.setRGB(x0 + x, y0 + h - 1, OUTLINE);
                }
                for (int y = 1; y < h - 1; y++) {
                    image.setRGB(x0, y0 + y, OUTLINE);
                    image.setRGB(x0 + w - 1, y0 + y, OUTLINE);
                }
            }
        }
    }

    /** The source art's outline: not a dark shade of the family colour, plain black. */
    private static final int OUTLINE = 0xFF000000;

    /** Alpha byte every painted pixel carries. */
    private static final int OPAQUE = 0xFF000000;

    /**
     * Picks the flat fill tone for a face, stepping between the palette's three stops.
     *
     * <p>The mid stop has to win, because it is the colour the player named the spell after: the
     * source icons are one dominant flat tone with a shaded edge, not half dark and half light.
     * Only the two faces that turn fully away from the light drop to the dark stop.</p>
     */
    private static int tone(Palette palette, float shade) {
        if (shade < 0.70f) {
            return palette.dark();
        }
        if (shade > 1.02f) {
            return palette.light();
        }
        return palette.mid();
    }

    /**
     * Maps a light level onto a two-stop ramp.
     *
     * <p>The top of the ramp is brighter than the palette's "light" stop on purpose: a face that
     * catches full light should read as the highlight, not as the mid tone.</p>
     */
    private static int ramp(float light, int dark, int lightColor) {
        float t = Math.max(0.0f, Math.min(1.0f, light));
        int r = lerp((dark >> 16) & 0xFF, (lightColor >> 16) & 0xFF, t);
        int g = lerp((dark >> 8) & 0xFF, (lightColor >> 8) & 0xFF, t);
        int b = lerp(dark & 0xFF, lightColor & 0xFF, t);
        return 0xFF000000 | (r << 16) | (g << 8) | b;
    }

    private static int lerp(int a, int b, float t) {
        return Math.max(0, Math.min(255, Math.round(a + (b - a) * t)));
    }

    /** Mixes an existing pixel half-way toward the outline colour. */
    private static int blend(int base, int overlay) {
        int br = (base >> 16) & 0xFF;
        int bg = (base >> 8) & 0xFF;
        int bb = base & 0xFF;
        int or = (overlay >> 16) & 0xFF;
        int og = (overlay >> 8) & 0xFF;
        int ob = overlay & 0xFF;
        return 0xFF000000 | (((br + or) / 2) << 16) | (((bg + og) / 2) << 8) | ((bb + ob) / 2);
    }
}
