package com.magicraft.client.wand;

import com.magicraft.data.WandDef;
import com.magicraft.item.WandItem;
import java.util.List;
import net.minecraft.client.multiplayer.ClientLevel;
import net.minecraft.client.renderer.block.model.BakedOverrides;
import net.minecraft.client.renderer.block.model.BakedQuad;
import net.minecraft.client.renderer.block.model.ItemTransforms;
import net.minecraft.client.renderer.texture.TextureAtlasSprite;
import net.minecraft.client.resources.model.BakedModel;
import net.minecraft.core.Direction;
import net.minecraft.util.RandomSource;
import net.minecraft.world.entity.LivingEntity;
import net.minecraft.world.item.ItemDisplayContext;
import net.minecraft.world.item.ItemStack;
import net.minecraft.world.level.block.state.BlockState;
import net.neoforged.neoforge.client.model.BakedModelWrapper;

/**
 * The baked wand model, wearing the one flag that sends a hand view to the mesh.
 *
 * <p>{@code ItemRenderer} chooses between flat quads and a custom renderer by asking the model, not
 * by reading the item's JSON: {@code if (!model.isCustomRenderer()) …quads… else
 * extensions.getCustomRenderer().renderByItem(...)}. There is no way to put that choice in the wand
 * model's JSON either — a {@code builtin/entity} parent bakes to {@code ItemTransforms.NO_TRANSFORMS}
 * and would take the sprite's carefully tuned display block with it.</p>
 *
 * <p>So the flag is answered here. It cannot be scoped to a display context, because {@code
 * isCustomRenderer()} takes none and vanilla asks it once per draw; the renderer therefore receives
 * the inventory, the item frame and the dropped stack as well, and pays those back by drawing the
 * quads this model still holds — see {@link WandItemRenderer#drawSprite}.</p>
 *
 * <p>The overlay is the load-bearing part. Taking over {@code isCustomRenderer()} would cost the
 * {@code custom_model_data} overrides in {@code wand.json}, which is exactly how each of the 150
 * wands gets its icon, and those override models are baked one level below this one, so a plain
 * wrapper never sees them. {@link #overrides()} therefore answers with the same predicates, but each
 * id's model wrapped in this class in turn: the id resolution stays vanilla's, and whatever model it
 * lands on still reports itself as custom-rendered.</p>
 */
public final class WandItemModel extends BakedModelWrapper<BakedModel> {

    public WandItemModel(BakedModel original) {
        super(original);
    }

    /** The contexts a player's hands actually use. Everything else is drawn as its sprite. */
    public static boolean isMeshContext(ItemDisplayContext context) {
        return context == ItemDisplayContext.FIRST_PERSON_LEFT_HAND
                || context == ItemDisplayContext.FIRST_PERSON_RIGHT_HAND
                || context == ItemDisplayContext.THIRD_PERSON_LEFT_HAND
                || context == ItemDisplayContext.THIRD_PERSON_RIGHT_HAND;
    }

    private static final java.util.concurrent.atomic.AtomicBoolean REPORTED = new java.util.concurrent.atomic.AtomicBoolean();
    private static final java.util.concurrent.atomic.AtomicBoolean FLAT_REPORTED = new java.util.concurrent.atomic.AtomicBoolean();

    /** Probe counters: how often vanilla asks this model the two questions that pick a path. */
    public static final java.util.concurrent.atomic.AtomicInteger ASKED = new java.util.concurrent.atomic.AtomicInteger();
    public static final java.util.concurrent.atomic.AtomicInteger TYPES = new java.util.concurrent.atomic.AtomicInteger();
    public static final java.util.concurrent.atomic.AtomicInteger PASSES = new java.util.concurrent.atomic.AtomicInteger();

    @Override
    public boolean isCustomRenderer() {
        ASKED.incrementAndGet();
        // Not "this model has no quads" but "a renderer will decide": the renderer checks the display
        // context and hands every non-hand view straight back to the quads below.
        if (REPORTED.compareAndSet(false, true)) {
            org.slf4j.LoggerFactory.getLogger("magicraft-client")
                    .info("magicraft: wand model asked for its renderer");
        }
        return true;
    }

    @Override
    public ItemTransforms getTransforms() {
        // Inherited on purpose: the sprite display block is also the pose the mesh is placed in.
        return this.originalModel.getTransforms();
    }

    /**
     * Applies the display transform but keeps this wrapper as the model being drawn.
     *
     * <p>This is the one method that must not simply delegate: {@code BakedModelWrapper} answers
     * with {@code originalModel.applyTransform(...)}, whose result is the <em>unwrapped</em> model.
     * {@code ItemRenderer.renderItemModelRaw} reassigns its model from that return value and then
     * asks <em>that</em> model {@code isCustomRenderer()}, so a plain delegation quietly hands the
     * draw back to the flat sprite before the custom renderer is ever consulted — the log shows the
     * ask, then nothing.</p>
     */
    @Override
    public BakedModel applyTransform(ItemDisplayContext context, com.mojang.blaze3d.vertex.PoseStack pose,
                                     boolean applyLeftHandTransform) {
        net.minecraft.client.renderer.block.model.ItemTransform transform =
                this.originalModel.getTransforms().getTransform(context);
        if (transform != null) {
            transform.apply(applyLeftHandTransform, pose);
        }
        return this;
    }

    @Override
    public List<net.minecraft.client.renderer.RenderType> getRenderTypes(ItemStack stack) {
        TYPES.incrementAndGet();
        if (FLAT_REPORTED.compareAndSet(false, true)) {
            org.slf4j.LoggerFactory.getLogger("magicraft-client")
                    .info("magicraft: wand model's flat quads were drawn");
        }
        return this.originalModel.getRenderTypes(stack);
    }

    @Override
    public List<BakedModel> getRenderPasses(ItemStack stack) {
        PASSES.incrementAndGet();
        return this.originalModel.getRenderPasses(stack);
    }

    @Override
    public TextureAtlasSprite getParticleIcon() {
        return this.originalModel.getParticleIcon();
    }

    /** Untouched: the particle a dropped wand breaks into is still the icon it was painted as. */
    @Override
    public List<BakedQuad> getQuads(BlockState state, Direction side, RandomSource random) {
        return this.originalModel.getQuads(state, side, random);
    }

    @Override
    public boolean useAmbientOcclusion() {
        return this.originalModel.useAmbientOcclusion();
    }

    @Override
    public boolean isGui3d() {
        return this.originalModel.isGui3d();
    }

    @Override
    public boolean usesBlockLight() {
        return this.originalModel.usesBlockLight();
    }

    /**
     * The per-wand icons, one model deeper, re-wrapped so the flag survives selection.
     *
     * <p>The predicates themselves are vanilla's; only the selected model changes, and only by
     * gaining this class around it. An override that resolves to nothing keeps resolving to
     * nothing and falls through to this wrapper's own model, which is what a wand with the id
     * component stripped should do.</p>
     */
    @Override
    public BakedOverrides overrides() {
        BakedOverrides original = this.originalModel.overrides();
        if (original == null || original.getOverrides().isEmpty()) {
            return original;
        }
        return new WrappedOverrides(original);
    }

    /** Vanilla's predicates, this class's flag: selection unchanged, the result still a hand mesh. */
    private final class WrappedOverrides extends BakedOverrides {

        private final BakedOverrides delegate;

        private WrappedOverrides(BakedOverrides delegate) {
            this.delegate = delegate;
        }

        @Override
        public BakedModel findOverride(ItemStack stack, ClientLevel level, LivingEntity entity, int seed) {
            BakedModel found = this.delegate.findOverride(stack, level, entity, seed);
            if (found == null || found instanceof WandItemModel) {
                return found;
            }
            return new WandItemModel(found);
        }

        @Override
        public com.google.common.collect.ImmutableList<BakedOverride> getOverrides() {
            return this.delegate.getOverrides();
        }
    }

    /** True when this stack should be drawn as geometry in the given context. */
    public static boolean wantsMesh(ItemStack stack, ItemDisplayContext context) {
        return !stack.isEmpty() && stack.getItem() instanceof WandItem && isMeshContext(context);
    }

    /** The wand's colourway for this stack, or white when it is not a wand at all. */
    public static int tintFor(ItemStack stack) {
        if (stack.isEmpty() || !(stack.getItem() instanceof WandItem)) {
            return 0xFFFFFFFF;
        }
        WandDef def = WandItem.wandDef(stack);
        return WandModels.tintFor(def);
    }
}
