package com.magicraft.client.wand;

import com.magicraft.MagicraftMod;
import com.magicraft.data.WandDef;
import com.magicraft.model.PartSpec;
import com.magicraft.model.WandParts;
import com.mojang.blaze3d.platform.NativeImage;
import com.mojang.blaze3d.vertex.PoseStack;
import com.mojang.blaze3d.vertex.VertexConsumer;
import com.mojang.math.Axis;
import java.util.Map;
import java.util.concurrent.ConcurrentHashMap;
import net.minecraft.client.Minecraft;
import net.minecraft.client.model.geom.EntityModelSet;
import net.minecraft.client.model.geom.ModelLayerLocation;
import net.minecraft.client.model.geom.ModelPart;
import net.minecraft.client.model.geom.PartPose;
import net.minecraft.client.model.geom.builders.CubeListBuilder;
import net.minecraft.client.model.geom.builders.LayerDefinition;
import net.minecraft.client.model.geom.builders.MeshDefinition;
import net.minecraft.client.renderer.MultiBufferSource;
import net.minecraft.client.renderer.RenderType;
import net.minecraft.client.renderer.texture.OverlayTexture;
import net.minecraft.resources.ResourceLocation;
import net.minecraft.util.Mth;

/**
 * The held wand: one mesh, every wand's own colour.
 *
 * <p>The wand is drawn as real geometry in the hand rather than as the flat sprite, because the
 * sprite is what an inventory slot needs and a held object needs a shape. The shape is
 * {@link WandParts} verbatim, so the box the generator paints is the box this draws.</p>
 *
 * <p>Colour is the one thing not modelled. The atlas is painted near-white with baked light, and
 * the hue is taken from the wand's own 128x128 icon, sampled once per wand: that way a 石中杖 reads
 * green-brown in the hand for exactly the reason it reads green-brown in the slot, without a
 * hand-painted atlas per wand and without a texture per wand.</p>
 *
 * <p>The texture is a plain entity sheet rather than a stitched atlas on purpose. A sprite the
 * stitcher does not know about resolves to the missing texture, and the render type would then be
 * bound to whatever the atlas happens to be — the one failure mode that shows up as a magenta wand
 * in a player's hand instead of as an error in the log.</p>
 */
public final class WandModels {

    public static final ModelLayerLocation LAYER =
            new ModelLayerLocation(MagicraftMod.id("held_wand"), "main");

    /** Painted by {@code _tools/gen/GenWandTextures} from the same rows the mesh is built from. */
    public static final ResourceLocation TEXTURE =
            MagicraftMod.id("textures/entity/wand.png");

    /** Cutout, unculled, the way every other hand-built model in this mod is drawn. */
    public static final RenderType RENDER_TYPE = RenderType.entityCutoutNoCull(TEXTURE);

    /**
     * How much of a sprite's plate a 1.4375-block mesh should fill.
     *
     * <p>The layer already turned model units into blocks — {@code ModelPart.Cube} divides by
     * sixteen when it bakes — so the wand leaves it {@code POMMEL_BLOCKS} behind and
     * {@link WandParts#TIP_BLOCKS} ahead, 1.4375 blocks in all. A sprite occupies exactly one block,
     * so this is the factor that lands the rod on that plate's diagonal instead of overshooting it.</p>
     */
    public static final float SPACE = 0.80f;

    /**
     * In-plane offset that puts the pommel on the sprite's lower-right corner.
     *
     * <p>Not guessed: solved against the dumped display matrices, then measured back off a real
     * frame. The rod lands with its pommel at 81% of the way across and 85% down — the lower right
     * of the view, where the fist is — and the orb reaches up and left of it at 46 degrees, the same
     * lean the sprites are drawn at.</p>
     */
    private static final float GRIP_X = -0.688f;
    private static final float GRIP_Y = 0.575f;

    /**
     * The lean of the rod across the view.
     *
     * <p>Only a rotation about local X shows up as a change of angle on screen: local {@code +Y} and
     * {@code +Z} both already project into the view plane, and a turn about local Z merely spins the
     * rod on its own length. Measured back from a screenshot rather than trusted from the solver,
     * which ran with a viewport whose vertical extent differed from the window's.</p>
     */
    private static final float GRIP_TILT = -53.0f;

    private static ModelPart baked;
    private static ModelPart orb;

    private WandModels() {}

    /** Layer definition, registered from {@link com.magicraft.client.MagClient}. */
    public static LayerDefinition layer() {
        MeshDefinition mesh = new MeshDefinition();
        var root = mesh.getRoot();
        for (PartSpec part : WandParts.ALL) {
            root.addOrReplaceChild(part.name(),
                    CubeListBuilder.create()
                            .texOffs(part.u(), part.v())
                            .addBox(part.ox(), part.oy(), part.oz(),
                                    part.w(), part.h(), part.d()),
                    PartPose.offsetAndRotation(part.px(), part.py(), part.pz(),
                            part.rotX(), part.rotY(), part.rotZ()));
        }
        return LayerDefinition.create(mesh, WandParts.ATLAS, WandParts.ATLAS);
    }

    /**
     * Bakes the mesh once the layer set exists.
     *
     * <p>Item rendering has no per-entity model set of its own, so the wand borrows the client's:
     * the layer is registered beside the monster rigs and baked from the same {@link EntityModelSet}
     * when the model-baking event fires. Re-baking on a resource reload goes through the same call.</p>
     */
    public static void bake(EntityModelSet modelSet) {
        baked = modelSet.bakeLayer(LAYER);
        orb = baked.getChild("orb");
    }

    public static boolean ready() {
        return baked != null;
    }

    /**
     * Draws the wand in its own space: pommel at the origin, body along {@code +Z}.
     *
     * <p>Placement is the caller's business ({@link #grip}); this method assumes the pose already
     * points {@code +Z} where the wand should go and is already scaled to blocks.</p>
     *
     * @param tint    the wand's colour, multiplied over the pale atlas
     * @param swing   vanilla attack progress, reused as the casting flick
     * @param partial partial tick, so the orb glows between ticks instead of stepping
     */
    public static void render(PoseStack pose, MultiBufferSource buffers, int packedLight,
                              int tint, float swing, float partial) {
        if (baked == null) {
            org.slf4j.LoggerFactory.getLogger("magicraft-client")
                    .info("magicraft: wand mesh render skipped, no baked layer");
            return;
        }
        VertexConsumer consumer = buffers.getBuffer(RENDER_TYPE);
        // The flick: on a cast the tip dips a little further than the wrist already took it, so the
        // gesture reads as a wrist rather than the whole wand swinging like a plank.
        pose.pushPose();
        pose.mulPose(Axis.XP.rotationDegrees(swing * 12.0f));
        baked.render(pose, consumer, packedLight, OverlayTexture.NO_OVERLAY, tint);
        pose.popPose();

        // The orb is drawn a second time, brighter, which is what makes it read as the part that is
        // about to fire rather than as one more painted cube.
        if (orb != null) {
            float pulse = 0.30f + 0.20f * Mth.sin(clientTime(partial) * 0.18f);
            orb.render(pose, consumer, packedLight, OverlayTexture.NO_OVERLAY, brighter(tint, pulse));
        }
    }

    /**
     * Lays the rod across the sprite's own plate, which is the surface the display transform has
     * already put in the right place.
     *
     * <p>The pose handed in here is item space after the display block has run: for a hand view that
     * is a rotated one-block plate with no translation, and it is the same plate the flat sprite is
     * drawn on today. Both the slot icon and the held sprite read correctly, so nothing about where
     * that plate sits is a problem to solve — the only problem is that a mesh has a third dimension
     * and its own idea of which way is "along the wand".</p>
     *
     * <p>So this does not move the plate; the rod is laid onto the plate's diagonal by a single turn
     * about the axis pointing at the camera. That turn is what changes the rod's angle across the
     * view, and at {@code GRIP_TILT} the pommel lands at the lower right where the fist closes and the
     * orb reaches the upper left, matching the icons. Measured in a running client: a shaft 211 px
     * long and 50 px wide rising at 45.9 degrees, pommel at {@code (0.81, 0.85)} of the frame.</p>
     *
     * <p>An earlier version tried to solve the placement against the dumped projection and model-view
     * matrices. That was the wrong frame: those matrices describe where the plate lands on screen, but
     * the display transform already expresses it, and re-deriving it in hand space put the pommel
     * below the near plane in two different builds. Working inside the plate inherits whatever the
     * display block does, so a change to the item's {@code display} entry moves mesh and sprite
     * together.</p>
     *
     * @param left whether this is the left hand's context
     * @param firstPerson whether the context is a first-person one, which is the only case whose two
     *     poses are mirror images of each other
     * @param swing vanilla attack progress, reused as the casting flick
     */
    public static void grip(PoseStack pose, boolean left, boolean firstPerson, float swing) {
        // The mirror is only wanted where the pose itself is mirrored. In first person the two hands
        // sit at opposite sides of the view, so flipping the offset keeps the rod leaning the same way
        // in both. Third person is the opposite case: {@code item/generated} gives both hands the same
        // block - zero rotations, and a translation whose x is multiplied by that zero - so the two
        // poses are identical and mirroring the offset there would swing the pommel half a block off
        // the sprite instead of onto it. The harness caught exactly that: a right-hand grip box at
        // x -0.72..-0.59 against a plate spanning -0.28..0.28.
        float sign = left || !firstPerson ? -1.0f : 1.0f;
        pose.translate(GRIP_X * sign, GRIP_Y, 0.0f);
        // Local X is the axis pointing at the camera, so a turn about it is the only one that changes
        // the rod's angle across the view. An in-plane alternative (stand the rod up with RX(-90),
        // then tip it with RZ) was tried and measured: it puts the rod half a block FURTHER out of
        // the icon's plane than this does, so it is the wrong way round despite reading cleaner.
        pose.mulPose(Axis.XP.rotationDegrees((GRIP_TILT - swing * 14.0f) * sign));
        pose.scale(SPACE, SPACE, SPACE);
    }

    private static float clientTime(float partial) {
        Minecraft minecraft = Minecraft.getInstance();
        if (minecraft.level == null) {
            return 0.0f;
        }
        return minecraft.level.getGameTime() + partial;
    }

    /** Pushes a colour toward white, keeping its hue: the orb's own glow. */
    private static int brighter(int argb, float amount) {
        int r = (argb >>> 16) & 0xFF;
        int g = (argb >>> 8) & 0xFF;
        int b = argb & 0xFF;
        r = Mth.clamp((int) (r + (255 - r) * amount), 0, 255);
        g = Mth.clamp((int) (g + (255 - g) * amount), 0, 255);
        b = Mth.clamp((int) (b + (255 - b) * amount), 0, 255);
        return 0xFF000000 | (r << 16) | (g << 8) | b;
    }

    /** Colour of one wand's sprite, one entry per wand id. */
    private static final Map<Integer, Integer> TINTS = new ConcurrentHashMap<>();

    public static int tintFor(WandDef def) {
        if (def == null) {
            return 0xFFFFFFFF;
        }
        return TINTS.computeIfAbsent(def.id(), WandModels::sampleTint);
    }

    /**
     * The tint of one wand, read from its own sprite.
     *
     * <p>Each wand already has a 128x128 icon in the resource pack, so rather than hand-writing a
     * colour per wand the hue is averaged out of the sprite's opaque pixels and cached. A sprite
     * that fails to load falls back to neutral white, which renders the atlas exactly as painted.</p>
     */
    private static int sampleTint(int wandId) {
        try {
            ResourceLocation id = MagicraftMod.id("textures/item/wand_" + wandId + ".png");
            var resource = Minecraft.getInstance().getResourceManager().getResource(id).orElse(null);
            if (resource == null) {
                return 0xFFFFFFFF;
            }
            NativeImage image = NativeImage.read(resource.open());
            int[] pixels = image.getPixelsABGR();
            double r = 0.0;
            double g = 0.0;
            double b = 0.0;
            double weight = 0.0;
            for (int abgr : pixels) {
                int a = (abgr >>> 24) & 0xFF;
                if (a < 96) {
                    continue;
                }
                // The body only: anti-aliased rim pixels are half transparent and would wash the
                // hue toward whatever the icon sits on.
                int rr = abgr & 0xFF;
                int gg = (abgr >>> 8) & 0xFF;
                int bb = (abgr >>> 16) & 0xFF;
                // The sprites are mostly dark wood and stone, so a straight average is a muddy grey.
                // Weighting by brightness keeps each icon's vivid identify marks.
                double luma = (0.299 * rr + 0.587 * gg + 0.114 * bb) / 255.0;
                double w = a / 255.0 * (0.25 + luma * luma);
                r += rr * w;
                g += gg * w;
                b += bb * w;
                weight += w;
            }
            image.close();
            if (weight <= 0.0) {
                return 0xFFFFFFFF;
            }
            float ir = (float) (r / weight);
            float ig = (float) (g / weight);
            float ib = (float) (b / weight);
            // Pull each channel toward the strongest one: the atlas is pale, so a pale average
            // multiplied over it reads as grey while the sprite's own hue reads as that wand.
            float max = Math.max(ir, Math.max(ig, ib));
            float min = Math.min(ir, Math.min(ig, ib));
            float lift = max <= 0.0f ? 1.0f : 1.0f + 0.55f * (1.0f - min / max);
            int rl = Mth.clamp(Math.round(ir * lift), 0, 255);
            int gl = Mth.clamp(Math.round(ig * lift), 0, 255);
            int bl = Mth.clamp(Math.round(ib * lift), 0, 255);
            return 0xFF000000 | (rl << 16) | (gl << 8) | bl;
        } catch (Exception ignored) {
            return 0xFFFFFFFF;
        }
    }
}
