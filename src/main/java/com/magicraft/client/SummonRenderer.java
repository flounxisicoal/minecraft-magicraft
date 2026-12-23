package com.magicraft.client;

import com.magicraft.client.model.MagicModels;
import com.magicraft.entity.MagicSummon;
import com.magicraft.model.SummonParts;
import com.mojang.math.Axis;
import com.mojang.blaze3d.vertex.PoseStack;
import com.mojang.blaze3d.vertex.VertexConsumer;
import net.minecraft.client.renderer.MultiBufferSource;
import net.minecraft.client.renderer.entity.EntityRenderer;
import net.minecraft.client.renderer.entity.EntityRendererProvider;
import net.minecraft.client.renderer.texture.OverlayTexture;
import net.minecraft.util.Mth;

/**
 * Draws a summon with the rig its family owns.
 *
 * <p>The silhouette carries the identity: 啵啵 is a bouncing teardrop, 克总之颅 a skull trailing
 * tentacles, 克总之手 a claw rising from the floor, 光之柱 a crystal column, 自行魔导书 an open
 * book, 巨灵 a horned head on fire and 自爆虫巢 a lumpy nest.</p>
 *
 * <p>The colour is painted into each family's atlas rather than multiplied over a white one. Baked
 * colour is what lets bone sit next to rotten flesh and both next to a glowing pore inside a single
 * draw call: one material, one vertex colour, seven palettes.</p>
 */
public class SummonRenderer extends EntityRenderer<MagicSummon, SummonRenderState> {

    /** Every family's rig, indexed by kind - 1. */
    private final MagicModels.SummonModel[] models;

    public SummonRenderer(EntityRendererProvider.Context context) {
        super(context);
        this.models = new MagicModels.SummonModel[SummonParts.RIG_NAMES.length];
        for (int i = 0; i < this.models.length; i++) {
            this.models[i] = new MagicModels.SummonModel(
                    context.bakeLayer(MagicModels.SUMMON_LAYERS[i]),
                    i + 1,
                    SummonParts.forKind(i + 1));
        }
        this.shadowRadius = 0.35f;
        this.shadowStrength = 0.5f;
    }

    @Override
    public SummonRenderState createRenderState() {
        return new SummonRenderState();
    }

    @Override
    public void extractRenderState(MagicSummon entity, SummonRenderState state, float partialTick) {
        super.extractRenderState(entity, state, partialTick);
        state.kind = entity.kind();
        state.power = entity.power();
        // The summon drifts toward its owner or its prey, so its yaw already points that way; the
        // model just has to turn with it or the figure would keep its face fixed while flying away.
        state.bodyYaw = Mth.rotLerp(partialTick, entity.yBodyRotO, entity.yBodyRot);
    }

    @Override
    public void render(SummonRenderState state, PoseStack pose, MultiBufferSource buffers, int packedLight) {
        int kind = Math.max(1, Math.min(this.models.length, state.kind));
        MagicModels.SummonModel model = this.models[kind - 1];

        // 巨灵 is the big one; the small pivots stay under one block so they still fit in a doorway.
        float scale = kind == MagicSummon.KIND_GENIE ? 1.55f : 1.05f;
        scale += Math.min(0.45f, state.power * 0.008f);

        pose.pushPose();
        // Every rig is authored to a different height, so the rest height comes from its own rows.
        // Dividing by the scale undoes the shrink that follows, which puts the lowest box on the
        // ground whatever the family and however strong the spell.
        float rest = SummonParts.restY(kind) / 16.0f;
        pose.translate(0.0f, -rest + 0.05f + Mth.sin(state.ageInTicks * 0.09f) * 0.04f, 0.0f);
        // Vanilla's own convention: entity models look down -Z, so a yaw of 0 has to be turned
        // right round before the figure faces +Z. Using -yaw here would show its back.
        pose.mulPose(Axis.YP.rotationDegrees(180.0f - state.bodyYaw));
        pose.scale(scale, scale, scale);

        model.setupAnim(state);
        VertexConsumer consumer = buffers.getBuffer(model.renderType(MagicModels.SUMMON_TEXTURES[kind - 1]));
        // No tint: the atlas already carries this family's palette, so a hit flash or a damage
        // overlay has to come from somewhere else rather than from recolouring the whole creature.
        model.renderToBuffer(pose, consumer, 0xF000F0, OverlayTexture.NO_OVERLAY, 0xFFFFFFFF);

        pose.popPose();
        super.render(state, pose, buffers, packedLight);
    }
}
