package com.magicraft.client;

import com.magicraft.client.model.MonsterModels;
import com.magicraft.mob.Archetype;
import com.magicraft.mob.Form;
import com.magicraft.mob.MagicMonster;
import com.magicraft.model.MonsterParts;
import com.mojang.blaze3d.vertex.PoseStack;
import com.mojang.blaze3d.vertex.VertexConsumer;
import com.mojang.math.Axis;
import net.minecraft.client.model.EntityModel;
import net.minecraft.client.renderer.MultiBufferSource;
import net.minecraft.client.renderer.entity.EntityRenderer;
import net.minecraft.client.renderer.entity.EntityRendererProvider;
import net.minecraft.client.renderer.texture.OverlayTexture;
import net.minecraft.resources.ResourceLocation;
import net.minecraft.util.Mth;

/**
 * Draws a {@code MagicMonster} with whichever of the three rigs its {@code Form} names.
 *
 * <p>The interesting problem here is that one entity type has to look like 378 different creatures.
 * Colour is the cheap half of that: the roster's family digit picks a hue from
 * {@link #FAMILY_TINTS}, so the eight 蜘蛛 variants of a chapter come out in eight related greens
 * rather than all being identical. The expensive half — a distinct silhouette per family — is what
 * {@link Form} and the three rigs provide; a body whose form has no rig yet falls back to the
 * biped, which at least reads as "a creature" instead of an empty spot.</p>
 *
 * <p>Grades are drawn, not narrated: a boss is bigger and gets a second, brighter pass so it stands
 * out in a crowd, which is the one visual job a name plate cannot do at distance.</p>
 */
public class MonsterRenderer extends EntityRenderer<MagicMonster, MonsterRenderState> {

    /**
     * One hue per roster family digit.
     *
     * <p>The families are contiguous blocks of ids (1001xx spiders, 1004xx slimes, 1013xx gungeon
     * kin...) and the digit in the hundreds place is what distinguishes them, so the palette is
     * indexed by {@code family % 16}. Several distinct colours rather than a gradient because a
     * gradient at this size reads as one muddy colour.</p>
     */
    private static final int[] FAMILY_TINTS = {
            0xC8D8FF, 0xA8E6A0, 0xFFD9A0, 0xFF9EC4,
            0xB9A0FF, 0x9FE6E0, 0xE8E8C0, 0xFFB08A,
            0x8FB8FF, 0xC6FF9E, 0xF0A0A0, 0xD0D0FF,
            0xA0FFD0, 0xFFC8F0, 0xE0D0A0, 0xA0C0C0,
    };

    private final MonsterModels.BipedModel biped;
    private final MonsterModels.HoundModel hound;
    private final MonsterModels.MechModel mech;

    public MonsterRenderer(EntityRendererProvider.Context context) {
        super(context);
        this.biped = new MonsterModels.BipedModel(context.bakeLayer(MonsterModels.BIPED_LAYER));
        this.hound = new MonsterModels.HoundModel(context.bakeLayer(MonsterModels.HOUND_LAYER));
        this.mech = new MonsterModels.MechModel(context.bakeLayer(MonsterModels.MECH_LAYER));
        this.shadowRadius = 0.5f;
    }

    @Override
    public MonsterRenderState createRenderState() {
        return new MonsterRenderState();
    }

    @Override
    public void extractRenderState(MagicMonster entity, MonsterRenderState state, float partialTick) {
        super.extractRenderState(entity, state, partialTick);
        state.defId = entity.defId();
        state.scale = entity.visualScale();
        state.major = entity.isMajor();
        state.form = entity.def() == null ? Form.WALKER.ordinal() : entity.def().form().ordinal();
        state.archetype = entity.def() == null ? Archetype.PASSIVE.ordinal()
                : entity.def().archetype().ordinal();
        state.tintIndex = entity.def() == null ? 0 : Math.floorMod(entity.def().family(), FAMILY_TINTS.length);
        state.bodyYaw = Mth.rotLerp(partialTick, entity.yBodyRotO, entity.yBodyRot);
        state.headPitch = Mth.lerp(partialTick, entity.xRotO, entity.getXRot());
        // The walk cycle the entity itself advances, so the limbs keep time with the actual motion
        // instead of with a client-side clock that drifts when the body is pushed or slowed.
        state.walkPhase = entity.walkAnimation.position(partialTick) * 0.6662f;
        state.walkAmplitude = Math.min(1.0f, entity.walkAnimation.speed(partialTick) * 1.6f);
    }

    @Override
    public void render(MonsterRenderState state, PoseStack pose, MultiBufferSource buffers, int packedLight) {
        Form form = Form.of(state.form);
        EntityModel<MonsterRenderState> model;
        ResourceLocation texture;
        switch (MonsterParts.rigFor(form)) {
            case "hound" -> {
                model = this.hound;
                texture = MonsterModels.HOUND_TEXTURE;
            }
            case "mech" -> {
                model = this.mech;
                texture = MonsterModels.MECH_TEXTURE;
            }
            default -> {
                model = this.biped;
                texture = MonsterModels.BIPED_TEXTURE;
            }
        }

        int rgb = FAMILY_TINTS[Math.floorMod(state.tintIndex, FAMILY_TINTS.length)];
        int tint = 0xFF000000 | rgb;

        pose.pushPose();
        pose.scale(state.scale, state.scale, state.scale);
        // Vanilla entity models face -Z, so a yaw of 0 must be turned right round before the body
        // faces +Z; using -yaw here would show every monster its own back.
        pose.mulPose(Axis.YP.rotationDegrees(180.0f - state.bodyYaw));

        model.setupAnim(state);
        VertexConsumer consumer = buffers.getBuffer(model.renderType(texture));
        model.renderToBuffer(pose, consumer, packedLight, OverlayTexture.NO_OVERLAY, tint);

        // A boss or elite gets a second unshaded pass at full brightness, which makes it glow
        // through fog and crowd. One extra draw for ~1% of the roster is cheaper than a name plate.
        if (state.major) {
            VertexConsumer glow = buffers.getBuffer(model.renderType(texture));
            model.renderToBuffer(pose, glow, 0xF000F0, OverlayTexture.NO_OVERLAY, tint);
        }

        pose.popPose();
        super.render(state, pose, buffers, packedLight);
    }
}
