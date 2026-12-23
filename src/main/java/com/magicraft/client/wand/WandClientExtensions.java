package com.magicraft.client.wand;

import com.magicraft.item.WandItem;
import net.minecraft.client.renderer.BlockEntityWithoutLevelRenderer;
import net.minecraft.world.item.ItemStack;
import net.neoforged.neoforge.client.extensions.common.IClientItemExtensions;

/**
 * Tells the rest of the client where a wand's geometry lives.
 *
 * <p>Three answers, and each one is load-bearing. The custom renderer is what draws the mesh; the
 * bobbing flag keeps the wand from swaying like a thrown item while it is held out; and the spread
 * flag stops the item renderer from fanning a stack of wands out across the ground, because a wand
 * is never a stack.</p>
 */
public final class WandClientExtensions implements IClientItemExtensions {

    /** One renderer for the whole item type; the renderer itself is stateless. */
    private static BlockEntityWithoutLevelRenderer renderer;

    public static WandClientExtensions of() {
        return Holder.INSTANCE;
    }

    private WandClientExtensions() {}

    private static final class Holder {
        private static final WandClientExtensions INSTANCE = new WandClientExtensions();
    }

    @Override
    public BlockEntityWithoutLevelRenderer getCustomRenderer() {
        if (renderer == null) {
            org.slf4j.LoggerFactory.getLogger("magicraft-client")
                    .info("magicraft: custom renderer asked for the first time");
            renderer = WandItemRenderer.create();
            org.slf4j.LoggerFactory.getLogger("magicraft-client")
                    .info("magicraft: renderer instance = {} @{}",
                            renderer.getClass().getName(),
                            Integer.toHexString(System.identityHashCode(renderer)));
        }
        return renderer;
    }

    /**
     * Probe only: proves the hand path reached the item branch that draws a stack.
     *
     * <p>{@code ItemInHandRenderer.renderArmWithItem} consults the extensions right before it poses
     * and draws the held item, so one line here separates "the wand never got that far" from "it was
     * drawn and nothing showed". Answering false keeps vanilla's pose.</p>
     */
    @Override
    public boolean applyForgeHandTransform(com.mojang.blaze3d.vertex.PoseStack pose,
                                           net.minecraft.client.player.LocalPlayer player,
                                           net.minecraft.world.entity.HumanoidArm arm,
                                           ItemStack stack, float partialTick, float equipProgress,
                                           float swingProgress) {
        return false;
    }

    @Override
    public boolean shouldBobAsEntity(ItemStack stack) {
        // Only applies to the dropped item entity, which is drawn as a sprite; a still wand lying
        // on the ground is the frame its icon was drawn for.
        return false;
    }

    @Override
    public boolean shouldSpreadAsEntity(ItemStack stack) {
        return stack.getItem() instanceof WandItem && stack.getCount() > 1;
    }
}
