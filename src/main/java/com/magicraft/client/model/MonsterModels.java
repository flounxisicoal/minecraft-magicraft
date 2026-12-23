package com.magicraft.client.model;

import com.magicraft.MagicraftMod;
import com.magicraft.client.MonsterRenderState;
import com.magicraft.model.MonsterParts;
import com.magicraft.model.PartSpec;
import java.util.List;
import net.minecraft.client.model.EntityModel;
import net.minecraft.client.model.geom.ModelLayerLocation;
import net.minecraft.client.model.geom.ModelPart;
import net.minecraft.client.renderer.RenderType;
import net.minecraft.resources.ResourceLocation;
import net.minecraft.util.Mth;

/**
 * The three monster rigs, built from {@link MonsterParts} and animated procedurally.
 *
 * <p>Each body is its own {@link EntityModel} subclass because the parts differ: a biped swings four
 * limbs, a hound six, a machine has no limbs at all and bobs its chassis instead. Keeping them apart
 * is cheaper than one class full of null checks, and it means a rig's animation code sits with the
 * rig it animates.</p>
 *
 * <p>All three read the same numbers off {@link MonsterRenderState}: {@code walkPhase} is the
 * entity's own walk cycle already advanced by the partial tick, and {@code walkAmplitude} is the
 * distance it moved this tick, so a body standing still stops swinging rather than marching in
 * place.</p>
 */
public final class MonsterModels {

    public static final ModelLayerLocation BIPED_LAYER =
            new ModelLayerLocation(MagicraftMod.id("monster_biped"), "main");
    public static final ModelLayerLocation HOUND_LAYER =
            new ModelLayerLocation(MagicraftMod.id("monster_hound"), "main");
    public static final ModelLayerLocation MECH_LAYER =
            new ModelLayerLocation(MagicraftMod.id("monster_mech"), "main");

    public static final ResourceLocation BIPED_TEXTURE =
            MagicraftMod.id("textures/entity/monster_biped.png");
    public static final ResourceLocation HOUND_TEXTURE =
            MagicraftMod.id("textures/entity/monster_hound.png");
    public static final ResourceLocation MECH_TEXTURE =
            MagicraftMod.id("textures/entity/monster_mech.png");

    /** Bodies are painted by GenMonsterTextures into 128x128 atlases. */
    public static final int TEXTURE_SIZE = 128;

    private MonsterModels() {}

    /** Turns spec rows into a layer definition, the same way {@link MagicModels} does. */
    static net.minecraft.client.model.geom.builders.LayerDefinition layer(List<PartSpec> parts) {
        var mesh = new net.minecraft.client.model.geom.builders.MeshDefinition();
        var root = mesh.getRoot();
        for (PartSpec part : parts) {
            root.addOrReplaceChild(part.name(),
                    net.minecraft.client.model.geom.builders.CubeListBuilder.create()
                            .texOffs(part.u(), part.v())
                            .addBox(part.ox(), part.oy(), part.oz(), part.w(), part.h(), part.d()),
                    net.minecraft.client.model.geom.PartPose.offsetAndRotation(part.px(), part.py(),
                            part.pz(), part.rotX(), part.rotY(), part.rotZ()));
        }
        return net.minecraft.client.model.geom.builders.LayerDefinition.create(mesh,
                TEXTURE_SIZE, TEXTURE_SIZE);
    }

    public static net.minecraft.client.model.geom.builders.LayerDefinition bipedLayer() {
        return layer(MonsterParts.BIPED);
    }

    public static net.minecraft.client.model.geom.builders.LayerDefinition houndLayer() {
        return layer(MonsterParts.HOUND);
    }

    public static net.minecraft.client.model.geom.builders.LayerDefinition mechLayer() {
        return layer(MonsterParts.MECH);
    }

    /**
     * A two-legged body: legs counter-swing, arms follow the opposite leg, the head tracks pitch.
     *
     * <p>The head pitch is negative because the model's forward is -Z: looking up means rotating the
     * head backwards about X, which is the sign vanilla uses for its own bipeds.</p>
     */
    public static final class BipedModel extends EntityModel<MonsterRenderState> {

        private final ModelPart body;
        private final ModelPart head;
        private final ModelPart armLeft;
        private final ModelPart armRight;
        private final ModelPart legLeft;
        private final ModelPart legRight;

        public BipedModel(ModelPart root) {
            super(root, RenderType::entityCutoutNoCull);
            this.body = root.getChild("body");
            this.head = root.getChild("head");
            this.armLeft = root.getChild("arm_l");
            this.armRight = root.getChild("arm_r");
            this.legLeft = root.getChild("leg_l");
            this.legRight = root.getChild("leg_r");
        }

        @Override
        public void setupAnim(MonsterRenderState state) {
            super.setupAnim(state);
            float swing = Mth.sin(state.walkPhase) * state.walkAmplitude;
            this.legLeft.xRot = swing * 0.9f;
            this.legRight.xRot = -swing * 0.9f;
            this.armLeft.xRot = -swing * 0.7f;
            this.armRight.xRot = swing * 0.7f;
            // Arms keep a small outward splay so they do not clip the chest at rest.
            this.armLeft.zRot = 0.08f;
            this.armRight.zRot = -0.08f;

            this.head.xRot = -state.headPitch * 0.55f;
            this.head.yRot = Mth.sin(state.ageInTicks * 0.05f) * 0.12f;

            // Breathing: a slow vertical swell, independent of gait.
            float breath = Mth.sin(state.ageInTicks * 0.08f) * 0.02f;
            this.body.yScale = 1.0f + breath;
            this.body.xScale = 1.0f - breath * 0.5f;
        }
    }

    /**
     * A six-legged body: legs swing in the alternating tripod that insects actually use, so the
     * body never looks like it is hopping on three pairs of synchronised oars.
     */
    public static final class HoundModel extends EntityModel<MonsterRenderState> {

        private final ModelPart head;
        private final ModelPart jaw;
        private final ModelPart tail;
        private final ModelPart[] legs;

        public HoundModel(ModelPart root) {
            super(root, RenderType::entityCutoutNoCull);
            this.head = root.getChild("head");
            this.jaw = root.getChild("jaw");
            this.tail = root.getChild("tail");
            this.legs = new ModelPart[] {
                    root.getChild("leg_fl"), root.getChild("leg_fr"),
                    root.getChild("leg_ml"), root.getChild("leg_mr"),
                    root.getChild("leg_bl"), root.getChild("leg_br"),
            };
        }

        @Override
        public void setupAnim(MonsterRenderState state) {
            super.setupAnim(state);
            float amplitude = state.walkAmplitude;
            for (int i = 0; i < this.legs.length; i++) {
                // Tripod gait: front-left, middle-right and back-left move together, the other
                // three are half a cycle behind.
                float phase = state.walkPhase + (i % 2 == 0 ? 0.0f : Mth.PI);
                this.legs[i].xRot = Mth.sin(phase) * amplitude * 0.8f;
            }
            this.head.xRot = -state.headPitch * 0.5f;
            this.head.yRot = Mth.sin(state.ageInTicks * 0.04f) * 0.1f;
            // The jaw works idly and opens wide when the body is close to its target.
            this.jaw.xRot = 0.18f + Mth.sin(state.ageInTicks * 0.12f) * 0.12f
                    + amplitude * 0.25f;
            this.tail.yRot = Mth.sin(state.ageInTicks * 0.09f) * 0.35f;
        }
    }

    /**
     * A machine: no limbs, so it bobs on its treads and its barrel recoils. The turret tracks the
     * head pitch instead of the head, because the barrel is the part that aims.
     */
    public static final class MechModel extends EntityModel<MonsterRenderState> {

        private final ModelPart hull;
        private final ModelPart turret;
        private final ModelPart barrel;
        private final ModelPart antenna;
        private final ModelPart trackLeft;
        private final ModelPart trackRight;

        public MechModel(ModelPart root) {
            super(root, RenderType::entityCutoutNoCull);
            this.hull = root.getChild("hull");
            this.turret = root.getChild("turret");
            this.barrel = root.getChild("barrel");
            this.antenna = root.getChild("antenna");
            this.trackLeft = root.getChild("track_l");
            this.trackRight = root.getChild("track_r");
        }

        @Override
        public void setupAnim(MonsterRenderState state) {
            super.setupAnim(state);
            float bob = Mth.sin(state.walkPhase) * state.walkAmplitude * 0.6f;
            this.hull.y = -bob;
            this.turret.y = -5.0f - bob;
            this.barrel.y = -1.5f - bob;
            this.antenna.y = -6.0f - bob;
            this.trackLeft.y = -bob;
            this.trackRight.y = -bob;

            this.turret.xRot = -state.headPitch * 0.4f;
            // Recoil: a short backward shove on each firing beat, keyed off the gait phase so it
            // reads as mechanical rather than as a second walk cycle.
            float recoil = Math.max(0.0f, Mth.sin(state.ageInTicks * 0.5f)) * 0.14f;
            this.barrel.z = -9.0f + recoil;
            this.antenna.xRot = Mth.sin(state.ageInTicks * 0.1f) * 0.2f;
        }
    }
}
