package com.magicraft.client.model;

import com.magicraft.MagicraftMod;
import com.magicraft.client.BoltRenderState;
import com.magicraft.client.SummonRenderState;
import com.magicraft.model.PartSpec;
import com.magicraft.model.SummonParts;
import net.minecraft.client.model.EntityModel;
import net.minecraft.client.model.geom.ModelLayerLocation;
import net.minecraft.client.model.geom.ModelPart;
import net.minecraft.client.model.geom.PartPose;
import net.minecraft.client.model.geom.builders.CubeListBuilder;
import net.minecraft.client.model.geom.builders.LayerDefinition;
import net.minecraft.client.model.geom.builders.MeshDefinition;
import net.minecraft.client.model.geom.builders.PartDefinition;
import net.minecraft.client.renderer.RenderType;
import net.minecraft.resources.ResourceLocation;
import net.minecraft.util.Mth;

import java.util.LinkedHashMap;
import java.util.List;
import java.util.Map;

/**
 * Builds the Magicraft entity models from {@link PartSpec} rows and animates them.
 *
 * <p>Both families share one trick: the {@link PartSpec} list is the single description of the
 * shape, so the mesh here and the painted texture in {@code _tools/gen} cannot drift apart — a
 * box is always textured by the island its own row reserves. Animation is procedural on purpose:
 * the bolt is a spiked crystal that spins and breathes, and each summon family has its own rig and
 * its own idle motion.</p>
 */
public final class MagicModels {

    public static final ModelLayerLocation BOLT_LAYER =
            new ModelLayerLocation(MagicraftMod.id("magic_bolt"), "main");

    /** One layer per summon family, in {@link SummonParts#RIG_NAMES} order. */
    public static final ModelLayerLocation[] SUMMON_LAYERS = summonLayers();

    public static final ResourceLocation BOLT_TEXTURE =
            MagicraftMod.id("textures/entity/magic_bolt.png");

    /** One atlas per summon family, in kind order. */
    public static final ResourceLocation[] SUMMON_TEXTURES = summonTextures();

    public static final int BOLT_TEXTURE_WIDTH = 64;
    public static final int BOLT_TEXTURE_HEIGHT = 64;

    private MagicModels() {}

    private static ModelLayerLocation[] summonLayers() {
        ModelLayerLocation[] out = new ModelLayerLocation[SummonParts.RIG_NAMES.length];
        for (int i = 0; i < out.length; i++) {
            out[i] = new ModelLayerLocation(
                    MagicraftMod.id("magic_summon/" + SummonParts.RIG_NAMES[i]), "main");
        }
        return out;
    }

    private static ResourceLocation[] summonTextures() {
        ResourceLocation[] out = new ResourceLocation[SummonParts.RIG_NAMES.length];
        for (int i = 0; i < out.length; i++) {
            out[i] = MagicraftMod.id("textures/entity/summon_" + SummonParts.RIG_NAMES[i] + ".png");
        }
        return out;
    }

    /** Turns spec rows into a layer definition. */
    public static LayerDefinition layer(List<PartSpec> parts, int textureWidth, int textureHeight) {
        MeshDefinition mesh = new MeshDefinition();
        PartDefinition root = mesh.getRoot();
        for (PartSpec part : parts) {
            root.addOrReplaceChild(
                    part.name(),
                    CubeListBuilder.create()
                            .texOffs(part.u(), part.v())
                            .addBox(part.ox(), part.oy(), part.oz(),
                                    part.w(), part.h(), part.d()),
                    PartPose.offsetAndRotation(part.px(), part.py(), part.pz(),
                            part.rotX(), part.rotY(), part.rotZ()));
        }
        return LayerDefinition.create(mesh, textureWidth, textureHeight);
    }

    public static LayerDefinition boltLayer() {
        return layer(PartSpec.BOLT, BOLT_TEXTURE_WIDTH, BOLT_TEXTURE_HEIGHT);
    }

    /** Layer for one summon family; {@code kind} is clamped to the seven that exist. */
    public static LayerDefinition summonLayer(int kind) {
        return layer(SummonParts.forKind(kind), SummonParts.ATLAS, SummonParts.ATLAS);
    }

    /**
     * The bolt: three crystal prisms locked round a hot core, plus a flat ring that widens the
     * silhouette. Everything spins about its own axis so a fast projectile reads as a spiked star
     * instead of a ball.
     */
    public static final class BoltModel extends EntityModel<BoltRenderState> {

        private final ModelPart core;
        private final ModelPart crystalX;
        private final ModelPart crystalY;
        private final ModelPart crystalZ;
        private final ModelPart ring;

        public BoltModel(ModelPart root) {
            super(root, RenderType::entityTranslucentEmissive);
            this.core = root.getChild("core");
            this.crystalX = root.getChild("crystal_x");
            this.crystalY = root.getChild("crystal_y");
            this.crystalZ = root.getChild("crystal_z");
            this.ring = root.getChild("ring");
        }

        @Override
        public void setupAnim(BoltRenderState state) {
            super.setupAnim(state);
            float spin = state.ageInTicks * 0.42f;
            this.crystalX.setRotation(spin, spin * 0.7f, 0.0f);
            this.crystalY.setRotation(spin * 0.9f, 0.0f, spin * 0.5f);
            this.crystalZ.setRotation(0.0f, -spin * 0.8f, spin * 0.6f);

            // The core breathes and swells with the spell's damage.
            float pulse = 1.0f + Mth.sin(state.ageInTicks * 0.9f) * 0.12f;
            float growth = 0.75f + Math.min(1.4f, state.damage * 0.035f);
            float coreScale = pulse * growth;
            this.core.xScale = coreScale;
            this.core.yScale = coreScale;
            this.core.zScale = coreScale;

            // Beam-style spells stretch thin, void-style spells bloom.
            float wide = 1.0f;
            float tall = 1.0f;
            if (state.style == 3) {
                tall = 0.45f;
                wide = 1.5f;
            } else if (state.style == 4) {
                wide = 1.6f;
                tall = 1.6f;
            }
            this.crystalX.xScale = wide;
            this.crystalY.yScale = tall;
            this.crystalZ.zScale = wide;

            this.ring.setRotation(0.0f, -spin * 0.6f, 0.0f);
            this.ring.yScale = 1.0f + Mth.sin(state.ageInTicks * 0.5f) * 0.3f;
        }
    }

    /**
     * A summon rig: one {@code EntityModel} over the parts of a single family.
     *
     * <p>The rig is generic over the part names because the seven families share no forks and do
     * not need one — a lookup table keyed by name is enough to drive each family's own idle motion,
     * and it keeps all seven silhouettes inside one small class instead of seven that differ only
     * in their field lists.</p>
     *
     * <p>Parts are grouped by role for animation: a name ending {@code _l}/{@code _r} is a paired
     * limb, one starting {@code glow_} is an emissive accent that pulses instead of swaying, and
     * anything else idles. Nothing here reads a name it did not find, so a rig may omit any of
     * them.</p>
     */
    public static final class SummonModel extends EntityModel<SummonRenderState> {

        private final int kind;
        private final Map<String, ModelPart> parts;
        private final Map<String, Float> restY;
        private final List<String> order;

        /**
         * @param kind the family this rig draws, used only to pick the idle motion
         */
        public SummonModel(ModelPart root, int kind, List<PartSpec> specs) {
            super(root, RenderType::entityTranslucentEmissive);
            this.kind = Math.max(1, Math.min(7, kind));
            this.parts = new LinkedHashMap<>();
            this.restY = new LinkedHashMap<>();
            this.order = new java.util.ArrayList<>(specs.size());
            for (PartSpec spec : specs) {
                ModelPart part = root.getChild(spec.name());
                this.parts.put(spec.name(), part);
                // The baked pivot height, kept so the idle bob can be added to it each frame
                // instead of accumulating on itself.
                this.restY.put(spec.name(), part.y);
                this.order.add(spec.name());
            }
        }

        /**
         * Lifts every part by one shared offset: the whole creature floats as a unit.
         *
         * <p>Structural boxes — a pedestal, a collar, a nest's mass — have nothing to swing, so
         * without this they would be welded to the floor while their neighbours moved, which reads
         * as a rig coming apart. A single shared bob is what keeps the silhouette intact.</p>
         */
        private void bob(float dy) {
            for (Map.Entry<String, ModelPart> entry : this.parts.entrySet()) {
                entry.getValue().y = this.restY.get(entry.getKey()) + dy;
            }
        }

        /** Every part of this rig, in the order the spec listed them. */
        public List<String> partNames() {
            return this.order;
        }

        /** One part by name, or null when this rig has no such box. */
        public ModelPart part(String name) {
            return this.parts.get(name);
        }

        @Override
        public void setupAnim(SummonRenderState state) {
            super.setupAnim(state);
            float t = state.ageInTicks;
            switch (this.kind) {
                case 1 -> animatePop(t);
                case 2 -> animateSkull(t);
                case 3 -> animateHand(t);
                case 4 -> animateLight(t);
                case 5 -> animateGrimoire(t);
                case 6 -> animateGenie(t);
                default -> animateHive(t);
            }
        }

        /** 啵啵: a heavy squash-and-stretch bounce with flippers beating against it. */
        private void animatePop(float t) {
            bob(Mth.sin(t * 0.16f) * 0.9f);
            ModelPart body = get("body");
            if (body != null) {
                // A real hop: the body squashes flat on landing and stretches thin at the top.
                float hop = Mth.sin(t * 0.16f);
                float squash = 1.0f - Math.max(0.0f, -hop) * 0.22f + Math.max(0.0f, hop) * 0.12f;
                body.yScale = squash;
                body.xScale = 1.0f + (1.0f - squash) * 0.6f;
                body.zScale = body.xScale;
                bump("body", Math.abs(hop) * 3.2f);
            }
            ModelPart base = get("base");
            if (base != null) {
                base.yScale = 1.0f - Math.abs(Mth.sin(t * 0.16f)) * 0.25f;
            }
            float flap = Mth.sin(t * 0.22f) * 0.55f;
            setRot("fin_l", 0.0f, 0.0f, 0.6f - flap);
            setRot("fin_r", 0.0f, 0.0f, -0.6f + flap);
            pulse(t * 0.2f, 0.28f);
        }

        /** 克总之颅: the jaw works, and the six trailing segments run a wave down the chain. */
        private void animateSkull(float t) {
            bob(Mth.sin(t * 0.07f) * 1.1f);
            ModelPart cranium = get("cranium");
            if (cranium != null) {
                bump("cranium", Mth.sin(t * 0.07f) * 0.5f);
                cranium.yRot = Mth.sin(t * 0.05f) * 0.18f;
            }
            setRot("jaw", 0.08f + Math.max(0.0f, Mth.sin(t * 0.11f)) * 0.35f, 0.0f, 0.0f);
            // The chain curves the other way the further down it goes, so the wave reads as drift.
            for (String side : new String[]{"tent_l", "tent_r", "tent_c"}) {
                wave(side, "a", 0.30f, 0.30f, t, 0.0f);
                wave(side, "b", 0.55f, 0.22f, t, 0.9f);
            }
            pulse(t * 0.15f, 0.35f);
        }

        /** 克总之手: fingers crawl open and shut around the glowing palm. */
        private void animateHand(float t) {
            bob(Mth.sin(t * 0.06f) * 0.8f);
            setRot("forearm", 0.10f + Mth.sin(t * 0.06f) * 0.12f, 0.0f, 0.0f);
            float crawl = Mth.sin(t * 0.09f);
            String[] fingers = {"finger_a", "finger_b", "finger_c", "finger_d"};
            for (int i = 0; i < fingers.length; i++) {
                float phase = i * 0.7f;
                float open = Math.max(0.0f, Mth.sin(t * 0.09f + phase));
                // Each knuckle takes less of the curl than the one below it.
                float baseZ = switch (i) {
                    case 0 -> 0.38f;
                    case 1 -> 0.12f;
                    case 2 -> -0.12f;
                    default -> -0.38f;
                };
                wave(fingers[i], "a", baseZ, 0.25f, t, phase * -1.0f);
                wave(fingers[i], "b", baseZ * 1.6f, 0.30f * open, t, phase * -1.0f);
            }
            setRot("thumb_a", -0.45f + crawl * 0.15f, 0.0f, 0.55f);
            setRot("thumb_b", -0.55f + crawl * 0.2f, 0.0f, 0.75f);
            pulse(t * 0.25f, 0.45f);
        }

        /** 光之柱: a slow bob with the ring turning under the crown and the fins shivering. */
        private void animateLight(float t) {
            bob(Mth.sin(t * 0.05f) * 1.4f);
            ModelPart shaft = get("shaft");
            if (shaft != null) {
                shaft.yScale = 1.0f + Mth.sin(t * 0.05f) * 0.04f;
            }
            ModelPart ring = get("glow_ring");
            if (ring != null) {
                // Sits at a fixed height and spins flat; the yaw is doubled by the baked 45 degrees.
                ring.yRot = 0.7854f + t * 0.10f;
                bump("ring", Mth.sin(t * 0.08f) * 1.2f);
            }
            String[] fins = {"fin_a", "fin_b", "fin_c", "fin_d"};
            for (int i = 0; i < fins.length; i++) {
                ModelPart fin = get(fins[i]);
                if (fin != null) {
                    fin.xRot = Mth.sin(t * 0.12f + i * 1.57f) * 0.08f;
                }
            }
            pulse(t * 0.18f, 0.38f);
        }

        /** 自行魔导书: the covers breathe open and shut while the quill writes in the air. */
        private void animateGrimoire(float t) {
            bob(Mth.sin(t * 0.06f) * 1.0f);
            float open = Mth.sin(t * 0.07f) * 0.14f;
            setRot("cover_l", 0.0f, 0.0f, 0.20f + open);
            setRot("cover_r", 0.0f, 0.0f, -0.20f - open);
            setRot("page_l", 0.0f, 0.0f, 0.20f + open * 0.6f);
            setRot("page_r", 0.0f, 0.0f, -0.20f - open * 0.6f);
            setRot("quill", 0.35f + Mth.sin(t * 0.13f) * 0.35f, 0.0f,
                    -0.25f + Mth.cos(t * 0.11f) * 0.3f);
            setRot("ribbon", Mth.sin(t * 0.16f) * 0.3f, 0.0f, 0.35f + Mth.cos(t * 0.14f) * 0.25f);
            ModelPart book = get("spine");
            if (book != null) {
                bump("spine", Mth.sin(t * 0.06f) * 1.0f);
                book.xRot = Mth.sin(t * 0.05f) * 0.08f;
            }
            pulse(t * 0.2f, 0.42f);
        }

        /** 巨灵: the head lolls, the jaws chew and the three flame layers flicker out of phase. */
        private void animateGenie(float t) {
            bob(Mth.sin(t * 0.045f) * 1.2f);
            ModelPart skull = get("skull");
            if (skull != null) {
                bump("skull", Mth.sin(t * 0.06f) * 0.8f);
                skull.xRot = Mth.sin(t * 0.045f) * 0.08f;
                skull.yRot = Mth.sin(t * 0.035f) * 0.12f;
            }
            setRot("jaw", Math.max(0.0f, Mth.sin(t * 0.08f)) * 0.28f, 0.0f, 0.0f);
            setRot("horn_l", -0.5f + Mth.sin(t * 0.09f) * 0.1f, 0.0f, 0.5f);
            setRot("horn_r", -0.5f + Mth.sin(t * 0.09f + 1.0f) * 0.1f, 0.0f, -0.5f);
            // Flames do not simply breathe: each layer flickers at its own rate and scale.
            flame("glow_flame_a", t, 0.16f, 0.10f, 0.0f);
            flame("glow_flame_b", t, 0.23f, 0.14f, 1.1f);
            flame("glow_flame_c", t, 0.31f, 0.18f, 2.3f);
            pulse(t * 0.22f, 0.4f);
        }

        /** 自爆虫巢: the lobes knead and the whole nest swells, faster as it heats up. */
        private void animateHive(float t) {
            bob(Mth.sin(t * 0.11f) * 0.7f);
            ModelPart mass = get("mass");
            float swell = 1.0f + Mth.sin(t * 0.13f) * 0.07f;
            if (mass != null) {
                mass.xScale = swell;
                mass.zScale = swell;
                mass.yScale = 2.0f - swell;
            }
            String[] lobes = {"lobe_a", "lobe_b", "lobe_c", "lobe_d"};
            for (int i = 0; i < lobes.length; i++) {
                ModelPart lobe = get(lobes[i]);
                if (lobe != null) {
                    lobe.xRot = Mth.sin(t * 0.10f + i * 1.4f) * 0.18f;
                    lobe.zRot = Mth.cos(t * 0.09f + i * 1.1f) * 0.18f;
                }
            }
            setRot("tendril_l", 0.45f + Math.max(0.0f, Mth.sin(t * 0.19f)) * 0.5f, 0.0f, 0.0f);
            setRot("tendril_r", 0.45f + Math.max(0.0f, Mth.sin(t * 0.19f + 1.6f)) * 0.5f, 0.0f, 0.0f);
            pulse(t * 0.3f, 0.5f);
        }

        /** One flame layer: it flickers in scale and drifts sideways a little. */
        private void flame(String name, float t, float rate, float amount, float phase) {
            ModelPart part = get(name);
            if (part == null) {
                return;
            }
            float f = Mth.sin(t * rate + phase);
            part.xScale = 1.0f + f * amount;
            part.zScale = 1.0f - f * amount * 0.6f;
            part.yScale = 1.0f + Mth.sin(t * rate * 1.7f + phase) * amount * 1.4f;
            part.xRot = Mth.sin(t * rate * 0.8f + phase) * 0.12f;
            part.zRot = Mth.cos(t * rate * 0.9f + phase) * 0.12f;
        }

        /** Emissive accents flash on a shared beat so they read as one glow. */
        private void pulse(float phase, float amount) {
            float level = 1.0f + Mth.sin(phase) * amount;
            for (Map.Entry<String, ModelPart> entry : this.parts.entrySet()) {
                if (entry.getKey().startsWith("glow_")) {
                    entry.getValue().xScale = level;
                    entry.getValue().yScale = level;
                    entry.getValue().zScale = level;
                }
            }
        }

        /**
         * Swings one segment of a chain, e.g. {@code tent_l} + {@code b} is the part {@code tent_l_b}.
         *
         * <p>The segments hang off the root rather than off each other, so a wave running down a
         * chain is faked by giving each link its own phase and a larger base angle.</p>
         */
        private void wave(String stem, String segment, float base, float amount, float t, float phase) {
            ModelPart part = get(stem + "_" + segment);
            if (part == null) {
                return;
            }
            part.xRot = base + Mth.sin(t * 0.12f + phase + base) * amount;
        }

        private ModelPart get(String name) {
            return this.parts.get(name);
        }

        /** Moves one part a little off its authored height, on top of the shared bob. */
        private void bump(String name, float dy) {
            ModelPart part = get(name);
            if (part != null) {
                part.y = this.restY.get(name) + dy;
            }
        }

        private void setRot(String name, float x, float y, float z) {
            ModelPart part = get(name);
            if (part != null) {
                part.setRotation(x, y, z);
            }
        }
    }
}
