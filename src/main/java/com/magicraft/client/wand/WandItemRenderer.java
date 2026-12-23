package com.magicraft.client.wand;

import com.mojang.blaze3d.vertex.PoseStack;
import com.mojang.blaze3d.vertex.VertexConsumer;
import java.util.List;
import net.minecraft.client.Minecraft;
import net.minecraft.client.renderer.BlockEntityWithoutLevelRenderer;
import net.minecraft.client.renderer.MultiBufferSource;
import net.minecraft.client.renderer.RenderType;
import net.minecraft.client.renderer.block.model.BakedQuad;
import net.minecraft.client.renderer.blockentity.BlockEntityRenderDispatcher;
import net.minecraft.client.renderer.entity.ItemRenderer;
import net.minecraft.client.model.geom.EntityModelSet;
import net.minecraft.client.resources.model.BakedModel;
import net.minecraft.core.Direction;
import net.minecraft.util.RandomSource;
import net.minecraft.world.item.ItemDisplayContext;
import net.minecraft.world.item.ItemStack;

/**
 * Draws a wand held in a hand, and hands every other view straight back to the sprite.
 *
 * <p>This is the custom renderer half of {@link WandItemModel}: that model answers
 * {@code isCustomRenderer()} with true, which is the only way {@code ItemRenderer} will consult a
 * renderer at all, so this class owes the other display contexts the flat drawing they used to get.
 * It pays them back by running the same loop the vanilla item path runs — passes, render types,
 * foil, one bulk quad write per pass — on the model it was handed.</p>
 *
 * <p>The mesh branch deliberately does not re-apply the display transform. By the time
 * {@code renderByItem} is called the pose is already in item space for this context, because the
 * wand model still inherits {@code minecraft:item/generated} and the model's own display block is
 * what produced that pose. Re-applying it here is the classic double-transform that leaves the wand
 * floating past the fingers.</p>
 */
public final class WandItemRenderer extends BlockEntityWithoutLevelRenderer {

    private final EntityModelSet modelSet;

    public WandItemRenderer(BlockEntityRenderDispatcher dispatcher, EntityModelSet modelSet) {
        super(dispatcher, modelSet);
        this.modelSet = modelSet;
    }

    /** Builds the renderer the client extension hands to the item renderer. */
    public static WandItemRenderer create() {
        Minecraft minecraft = Minecraft.getInstance();
        return new WandItemRenderer(
                minecraft.getBlockEntityRenderDispatcher(),
                minecraft.getEntityModels());
    }

    public EntityModelSet modelSet() {
        return this.modelSet;
    }

    @Override
    public void renderByItem(ItemStack stack, ItemDisplayContext context, PoseStack pose,
                             MultiBufferSource buffers, int packedLight, int packedOverlay) {
        if (WandItemModel.wantsMesh(stack, context)) {
            float swing = swingOf();
            pose.pushPose();
            // The display transform for this context has already run, so the pose is in item space;
            // grip() moves the mesh inside that space instead of replacing it.
            WandModels.grip(pose, isLeft(context), isFirstPerson(context), swing);
            WandModels.render(pose, buffers, packedLight, WandItemModel.tintFor(stack), swing,
                    partialTick());
            pose.popPose();
            return;
        }
        drawSprite(stack, context, pose, buffers, packedLight, packedOverlay);
    }

    private static boolean isLeft(ItemDisplayContext context) {
        return context == ItemDisplayContext.FIRST_PERSON_LEFT_HAND
                || context == ItemDisplayContext.THIRD_PERSON_LEFT_HAND;
    }

    private static boolean isFirstPerson(ItemDisplayContext context) {
        return context == ItemDisplayContext.FIRST_PERSON_LEFT_HAND
                || context == ItemDisplayContext.FIRST_PERSON_RIGHT_HAND;
    }

    /**
     * The flat path, copied from {@code ItemRenderer}: every render pass of the model, drawn with
     * foil when the stack has it. The model is the caller's resolved model, so the per-wand
     * {@code custom_model_data} override has already been applied and this draws the right icon.
     */
    private void drawSprite(ItemStack stack, ItemDisplayContext context, PoseStack pose,
                            MultiBufferSource buffers, int packedLight, int packedOverlay) {
        BakedModel model = Minecraft.getInstance().getItemRenderer()
                .getModel(stack, null, null, 0);
        RandomSource random = RandomSource.create(42L);
        for (BakedModel pass : model.getRenderPasses(stack)) {
            for (RenderType type : pass.getRenderTypes(stack)) {
                VertexConsumer consumer = ItemRenderer.getFoilBuffer(
                        buffers, type, true, stack.hasFoil());
                renderQuads(pose, consumer, pass, stack, packedLight, packedOverlay, random);
            }
        }
    }

    private static void renderQuads(PoseStack pose, VertexConsumer consumer, BakedModel model,
                                    ItemStack stack, int packedLight, int packedOverlay,
                                    RandomSource random) {
        List<BakedQuad> quads = model.getQuads(null, null, random);
        PoseStack.Pose last = pose.last();
        for (BakedQuad quad : quads) {
            consumer.putBulkData(last, quad, 1.0f, 1.0f, 1.0f, 1.0f, packedLight, packedOverlay);
        }
    }

    /** Vanilla attack progress, reused as the cast flick. */
    private static float swingOf() {
        Minecraft minecraft = Minecraft.getInstance();
        if (minecraft.player == null) {
            return 0.0f;
        }
        return minecraft.player.getAttackAnim(partialTick());
    }

    private static float partialTick() {
        return Minecraft.getInstance().getDeltaTracker().getGameTimeDeltaPartialTick(false);
    }
}
