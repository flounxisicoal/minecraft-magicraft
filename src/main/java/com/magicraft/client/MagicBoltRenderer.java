package com.magicraft.client;

import com.magicraft.client.model.MagicModels;
import com.magicraft.entity.MagicBolt;
import com.mojang.blaze3d.vertex.PoseStack;
import com.mojang.blaze3d.vertex.VertexConsumer;
import com.mojang.math.Axis;
import net.minecraft.client.renderer.MultiBufferSource;
import net.minecraft.client.renderer.entity.EntityRenderer;
import net.minecraft.client.renderer.entity.EntityRendererProvider;
import net.minecraft.client.renderer.texture.OverlayTexture;
import org.joml.Vector3f;

/**
 * Draws every Magicraft projectile as a solid crystal model.
 *
 * <p>The bolt used to be a camera-facing glow quad, which was cheap but flat: from the side a
 * fireball and an ice shard looked identical. The model below spins real geometry around a hot
 * core, so the projectile has a silhouette and reads correctly while it tumbles. The style index
 * carried on the entity still picks the tint, so bolts, orbs, lasers and spinning blades stay
 * distinguishable without one texture per spell.</p>
 */
public class MagicBoltRenderer extends EntityRenderer<MagicBolt, BoltRenderState> {

    private static final int[] TINTS = {
            0x7FD8FF, // bolt / dash / shotgun
            0xFFC24D, // rollball / meteor / star
            0xFF8CE0, // butterfly / rainbow / wisp
            0x9CFFE8, // laser / disintegrate / serpent
            0x8A5BFF, // black hole / nova / aura / mist
            0xFFF3B0, // boomerang / harpoon / blade
    };

    private final MagicModels.BoltModel model;

    public MagicBoltRenderer(EntityRendererProvider.Context context) {
        super(context);
        this.model = new MagicModels.BoltModel(context.bakeLayer(MagicModels.BOLT_LAYER));
        this.shadowRadius = 0.0f;
        this.shadowStrength = 0.0f;
    }

    @Override
    public BoltRenderState createRenderState() {
        return new BoltRenderState();
    }

    @Override
    public void extractRenderState(MagicBolt entity, BoltRenderState state, float partialTick) {
        super.extractRenderState(entity, state, partialTick);
        state.style = entity.style();
        state.damage = entity.damage();
        Vector3f heading = state.heading;
        var motion = entity.getDeltaMovement();
        if (motion.lengthSqr() > 1.0e-6) {
            heading.set((float) motion.x, (float) motion.y, (float) motion.z).normalize();
        } else {
            heading.set(0.0f, 0.0f, 1.0f);
        }
    }

    @Override
    public void render(BoltRenderState state, PoseStack pose, MultiBufferSource buffers, int packedLight) {
        int style = Math.max(0, Math.min(TINTS.length - 1, state.style));
        int rgb = TINTS[style];
        float red = ((rgb >> 16) & 0xFF) / 255.0f;
        float green = ((rgb >> 8) & 0xFF) / 255.0f;
        float blue = (rgb & 0xFF) / 255.0f;

        float scale = 0.55f + Math.min(0.85f, state.damage * 0.018f);
        if (style == 4) {
            // Void styles billow outward.
            scale *= 1.35f;
        }

        pose.pushPose();

        // Point the model down the flight path. The mesh's forward axis is +Z, so this is the
        // standard look-at decomposition; a still bolt keeps the default heading.
        double yaw = Math.toDegrees(Math.atan2(state.heading.x, state.heading.z));
        double pitch = Math.toDegrees(Math.asin(-state.heading.y));
        pose.mulPose(Axis.YP.rotationDegrees((float) yaw));
        pose.mulPose(Axis.XP.rotationDegrees((float) pitch));
        pose.scale(scale, scale, scale);

        this.model.setupAnim(state);
        VertexConsumer consumer = buffers.getBuffer(this.model.renderType(MagicModels.BOLT_TEXTURE));
        this.model.renderToBuffer(pose, consumer, 0xF000F0, OverlayTexture.NO_OVERLAY, tint(red, green, blue));

        pose.popPose();
    }

    /** Packs the style tint into the ARGB colour the model renderer expects. */
    private static int tint(float red, float green, float blue) {
        int r = Math.round(red * 255.0f);
        int g = Math.round(green * 255.0f);
        int b = Math.round(blue * 255.0f);
        return 0xFF000000 | (r << 16) | (g << 8) | b;
    }
}
