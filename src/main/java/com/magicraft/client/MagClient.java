package com.magicraft.client;

import com.magicraft.client.model.MagicModels;
import com.magicraft.client.model.MonsterModels;
import com.magicraft.client.wand.WandClientExtensions;
import com.magicraft.client.wand.WandItemModel;
import com.magicraft.client.wand.WandModels;
import com.magicraft.registry.MagItems;
import com.magicraft.registry.MagEntities;
import com.magicraft.registry.MagMenus;
import net.neoforged.api.distmarker.Dist;
import net.neoforged.bus.api.SubscribeEvent;
import net.neoforged.fml.common.EventBusSubscriber;
import net.neoforged.neoforge.client.event.EntityRenderersEvent;
import net.neoforged.neoforge.client.event.ClientPlayerNetworkEvent;
import net.neoforged.neoforge.client.event.ClientTickEvent;
import net.neoforged.neoforge.client.event.ModelEvent;
import net.neoforged.neoforge.client.event.RegisterMenuScreensEvent;
import net.neoforged.neoforge.client.extensions.common.RegisterClientExtensionsEvent;
import net.minecraft.client.resources.model.BakedModel;
import net.minecraft.client.resources.model.ModelResourceLocation;
import net.minecraft.client.CameraType;
import net.minecraft.client.Minecraft;
import net.minecraft.client.Screenshot;

import java.io.File;
import java.util.Locale;

/** Client-only registration: entity models, projectile rendering and the wand screen. */
@EventBusSubscriber(modid = "magicraft", bus = EventBusSubscriber.Bus.MOD, value = Dist.CLIENT)
public final class MagClient {

    private static final org.slf4j.Logger LOGGER =
            org.slf4j.LoggerFactory.getLogger("magicraft-client");

    private MagClient() {}

    @SubscribeEvent
    public static void registerLayerDefinitions(EntityRenderersEvent.RegisterLayerDefinitions event) {
        event.registerLayerDefinition(MagicModels.BOLT_LAYER, MagicModels::boltLayer);
        for (int kind = 1; kind <= MagicModels.SUMMON_LAYERS.length; kind++) {
            final int rig = kind;
            event.registerLayerDefinition(MagicModels.SUMMON_LAYERS[kind - 1],
                    () -> MagicModels.summonLayer(rig));
        }
        event.registerLayerDefinition(MonsterModels.BIPED_LAYER, MonsterModels::bipedLayer);
        event.registerLayerDefinition(MonsterModels.HOUND_LAYER, MonsterModels::houndLayer);
        event.registerLayerDefinition(MonsterModels.MECH_LAYER, MonsterModels::mechLayer);
        event.registerLayerDefinition(WandModels.LAYER, WandModels::layer);
    }

    @SubscribeEvent
    public static void registerRenderers(EntityRenderersEvent.RegisterRenderers event) {
        event.registerEntityRenderer(MagEntities.MAGIC_BOLT.get(), MagicBoltRenderer::new);
        event.registerEntityRenderer(MagEntities.MAGIC_SUMMON.get(), SummonRenderer::new);
        event.registerEntityRenderer(MagEntities.MAGIC_MONSTER.get(), MonsterRenderer::new);
    }

    @SubscribeEvent
    public static void registerScreens(RegisterMenuScreensEvent event) {
        event.register(MagMenus.WAND.get(), WandScreen::new);
    }

    /**
     * Hangs the handheld mesh off the client's entity model set.
     *
     * <p>The wand is an item, so it has no renderer of its own to bake a layer for it; borrowing the
     * entity set is what keeps it on the same reload path as the monsters, which is also when the
     * texture it draws with is re-stitched.</p>
     */
    @SubscribeEvent
    public static void addLayers(EntityRenderersEvent.AddLayers event) {
        WandModels.bake(event.getEntityModels());
        LOGGER.info("magicraft: wand mesh baked, ready={}", WandModels.ready());
    }

    /** Points the item type at its geometry. */
    @SubscribeEvent
    public static void registerClientExtensions(RegisterClientExtensionsEvent event) {
        event.registerItem(WandClientExtensions.of(), MagItems.WAND.get());
        LOGGER.info("magicraft: registered client extension for {} (registered now = {})",
                MagItems.WAND.get(), event.isItemRegistered(MagItems.WAND.get()));
    }

    /**
     * Wraps the baked wand models so a hand view draws the mesh.
     *
     * <p>Every key whose path is the wand item is wrapped — {@code wand}, and one per wand id for the
     * {@code custom_model_data} overrides — because the override models are baked separately and
     * would otherwise keep answering "draw my quads". Wrapping the root alone would leave 149 of the
     * 150 wands flat in the hand.</p>
     */
    @SubscribeEvent
    public static void modifyBakingResult(ModelEvent.ModifyBakingResult event) {
        var models = event.getModels();
        int wrapped = 0;
        var sample = new java.util.ArrayList<String>();
        for (var key : models.keySet()) {
            if (key.id().getNamespace().equals("magicraft") && sample.size() < 3) {
                sample.add(key + " (variant=" + key.getVariant() + ")");
            }
        }
        LOGGER.info("magicraft: baking result has {} keys, magicraft sample={}", models.size(), sample);
        for (var entry : models.entrySet()) {
            ModelResourceLocation key = entry.getKey();
            if (!"magicraft".equals(key.id().getNamespace())) {
                continue;
            }
            String path = key.id().getPath();
            if (!"wand".equals(path) && !path.startsWith("wand_")) {
                continue;
            }
            BakedModel model = entry.getValue();
            if (model instanceof WandItemModel) {
                continue;
            }
            entry.setValue(new WandItemModel(model));
            wrapped++;
        }
        // Baked once per resource reload; a zero here means the wand is flat in the hand and there is
        // no other signal that says so, because nothing fails — the sprite path is a valid answer.
        LOGGER.info("magicraft: wrapped {} baked wand models for the held mesh", wrapped);
    }

    /**
     * Hands the dev player wands on entering a world, when asked for with a system property.
     *
     * <p>Typing a command into the game window is unreliable from an automated driver — the game
     * swallows keystrokes sent to it that way — and without a wand in hand the mesh path cannot be
     * checked at all. So the check asks for it in the launch line instead:
     * {@code -Dmagicraft.devGiveWand=N} gives N wands and a stack of spell items two seconds after
     * the player appears. Both items need no permission level, so this works in a survival world.</p>
     */
    @EventBusSubscriber(modid = "magicraft", bus = EventBusSubscriber.Bus.GAME, value = Dist.CLIENT)
    public static final class DevGive {

        /** Ticks to wait after the join, so the player is in world and the inventory is synched. */
        private static int countdown = -1;

        /**
         * Ticks left until the dev summon fires, or -1 when the property is absent.
         *
         * <p>Same reason as the wand: a summon rig cannot be photographed from a chat line typed by
         * a driver, because this window does not take keys posted to the process. Asking for it at
         * launch means an automated run reaches the in-game stage with the creatures already out.</p>
         */
        private static int summonTicks = -1;

        private DevGive() {}

        @SubscribeEvent
        public static void onLogIn(ClientPlayerNetworkEvent.LoggingIn event) {
            int wanted = devGiveCount();
            countdown = wanted > 0 ? 40 : -1;
            // Late enough that the world is fully settled: a rig spawned while the chunks are still
            // arriving gets culled before its first frame. When photographs are wanted, the summon
            // waits for the baseline round to finish instead, so the run starts empty.
            boolean photos = devShotKind() == 1 && devSummonKind() >= 0;
            summonTicks = devSummonKind() >= 0 && !photos ? 120 : -1;
            shotRound = 0;
            shotIndex = 0;
            shotRestore = null;
            staged = false;
            shotTicks = photos ? 60 : -1;
            if (wanted > 0) {
                LOGGER.info("magicraft: dev give armed, {} wands", wanted);
            }
            if (photos) {
                LOGGER.info("magicraft: dev photos armed, kind {}", devSummonKind());
            }
        }

        @SubscribeEvent
        public static void onSummonTick(ClientTickEvent.Post event) {
            if (summonTicks < 0) {
                return;
            }
            if (--summonTicks > 0) {
                return;
            }
            summonTicks = -1;
            var connection = net.minecraft.client.Minecraft.getInstance().getConnection();
            if (connection == null) {
                LOGGER.info("magicraft: dev summon skipped, no connection");
                return;
            }
            // Kind 0 is the bare command: the argument node starts at 1, so "summon 0" is a
            // parse error rather than the "all seven" branch.
            int kind = devSummonKind();
            connection.sendCommand(kind == 0 ? "magicraft summon" : "magicraft summon " + kind);
            LOGGER.info("magicraft: dev summon sent");
            if (shotRound == 1) {
                shotTicks = 40;
                LOGGER.info("magicraft: the summoned shots are armed");
            }
        }

        /**
         * Ticks left until the dev screenshot fires, or -1 when it was not asked for.
         *
         * <p>The camera and the screenshot both have to come from inside the game. This client
         * ignores keys posted to its window, so an outside driver cannot press F2 or F5, and the
         * last runs proved it by returning the same first-person frame three times. Grabbing
         * through {@link net.minecraft.client.Screenshot} and setting the camera type directly
         * needs no keystrokes at all.</p>
         */
        private static int shotTicks = -1;

        /** The camera type to restore once the run of shots is finished. */
        private static CameraType shotRestore = null;

        /** Which of the three views is next: 0 first person, 1 behind, 2 front. */
        private static int shotIndex = 0;

        /**
         * Whether the camera has already been staged.
         *
         * <p>Without this the staging request fires again on every tick that finds the restore
         * slot empty, and each teleport moves the player another few blocks: the run ended up
         * climbing across the map instead of photographing anything.</p>
         */
        private static boolean staged = false;

        /**
         * Round 0 photographs the empty gallery, round 1 the same seven rigs from the same spot.
         *
         * <p>Both rounds use one camera position, set once before the baseline, so the only pixels
         * that differ between the two sets are the creatures themselves.</p>
         */
        private static int shotRound = 0;

        /**
         * Takes the three views one at a time, a few ticks apart.
         *
         * <p>Either a shot or a camera change would be lost in a single tick: the capture reads
         * the framebuffer as it stood at the end of the last frame, so the view has to be rendered
         * at least once under the new camera before it is grabbed.</p>
         *
         * <p>The first pass runs before anything is summoned, from the spot the summon command
         * later moves the player to. That empty frame is the baseline: the live world behind the
         * rigs is flat grey terrain, and no colour palette can be separated from it on its own.
         * Subtracting the baseline leaves just the rigs.</p>
         */
        @SubscribeEvent
        public static void onShotTick(ClientTickEvent.Post event) {
            if (shotTicks < 0) {
                return;
            }
            if (--shotTicks > 0) {
                return;
            }
            Minecraft mc = Minecraft.getInstance();
            if (mc.player == null) {
                shotTicks = -1;
                LOGGER.info("magicraft: dev shot skipped, no player");
                return;
            }
            if (mc.level == null) {
                // The connection goes away on its own during the countdown; there is nothing to
                // photograph then and the frames would be of the title screen.
                shotTicks = -1;
                LOGGER.info("magicraft: dev shot skipped, level closed");
                return;
            }
            if (shotRestore == null) {
                // Stage once through the server, which is the only thing that can move this
                // player: the client ignores keys posted to its window, so it cannot turn round
                // by itself. Both rounds then stand on the very same spot and subtract cleanly.
                var connection = mc.getConnection();
                if (shotRound == 0 && !staged && connection != null) {
                    connection.sendCommand("magicraft summon stage");
                    staged = true;
                    LOGGER.info("magicraft: camera staged, {} shots to come", views().length);
                    shotTicks = 20;
                    return;
                }
                shotRestore = mc.options.getCameraType();
                shotIndex = 0;
            }
            if (shotIndex >= views().length) {
                mc.options.setCameraType(shotRestore);
                shotRestore = null;
                shotTicks = -1;
                if (shotRound == 0) {
                    // Baseline is in: now bring the rigs in and photograph the same view again.
                    shotRound = 1;
                    summonTicks = 20;
                    LOGGER.info("magicraft: baseline done, summoning the gallery");
                } else {
                    LOGGER.info("magicraft: dev shots done");
                }
                return;
            }
            CameraType view = views()[shotIndex];
            boolean switching = mc.options.getCameraType() != view;
            mc.options.setCameraType(view);
            if (switching) {
                // One more tick to draw the frame the new camera sees before capturing it.
                shotTicks = 3;
                return;
            }
            File dir = new File(mc.gameDirectory, "screenshots/魔力工艺");
            dir.mkdirs();
            String name = (shotRound == 0 ? "baseline_" : "summon_")
                    + (shotRound == 0 ? "" : devSummonKind() + "_") + shotIndex + "_"
                    + view.name().toLowerCase(Locale.ROOT);
            shotIndex++;
            Screenshot.grab(dir, name + ".png", mc.getMainRenderTarget(),
                    component -> LOGGER.info("magicraft: shot {} -> {}", name, component.getString()));
            shotTicks = 3;
        }

        /** The three camera views a run photographs, in the order they are taken. */
        private static CameraType[] views() {
            return new CameraType[] {CameraType.FIRST_PERSON, CameraType.THIRD_PERSON_BACK,
                    CameraType.THIRD_PERSON_FRONT};
        }

        @SubscribeEvent
        public static void onTick(ClientTickEvent.Post event) {
            if (countdown < 0) {
                return;
            }
            if (--countdown > 0) {
                return;
            }
            countdown = -1;
            var connection = net.minecraft.client.Minecraft.getInstance().getConnection();
            if (connection == null) {
                LOGGER.info("magicraft: dev give skipped, no connection");
                return;
            }
            connection.sendCommand("give @s magicraft:wand " + devGiveCount());
            connection.sendCommand("give @s magicraft:spell 12");
            // The give lands a tick or two later, so the wand is picked up for the hand afterwards:
            // a stack sitting in the inventory draws no hand view at all, and a mesh check that never
            // sees a hand is worth nothing.
            holdTicks = 20;
            LOGGER.info("magicraft: dev give sent");
        }

        /** Ticks left until the newly given wand is selected into the hand. */
        private static int holdTicks = -1;

        @SubscribeEvent
        public static void onHoldTick(ClientTickEvent.Post event) {
            if (holdTicks < 0) {
                return;
            }
            if (--holdTicks > 0) {
                return;
            }
            holdTicks = -1;
            var player = net.minecraft.client.Minecraft.getInstance().player;
            if (player == null) {
                return;
            }
            var inventory = player.getInventory();
            for (int slot = 0; slot < 9; slot++) {
                if (inventory.getItem(slot).getItem() instanceof com.magicraft.item.WandItem) {
                    inventory.selected = slot;
                    LOGGER.info("magicraft: dev give holding hotbar slot {}", slot);
                    probeTicks = 40;
                    return;
                }
            }
            LOGGER.info("magicraft: dev give found no wand in the hotbar");
        }

        /** Ticks left until the held-stack probe prints what the player is actually holding. */
        private static int probeTicks = -1;

        /** Whether the probe already took its second sample. */
        private static boolean probeRepeated;

        @SubscribeEvent
        public static void onProbeTick(ClientTickEvent.Post event) {
            if (probeTicks < 0) {
                return;
            }
            if (--probeTicks > 0) {
                return;
            }
            probeTicks = -1;
            var minecraft = net.minecraft.client.Minecraft.getInstance();
            var player = minecraft.player;
            if (player == null) {
                return;
            }
            var held = player.getMainHandItem();
            var model = minecraft.getItemRenderer().getModel(held, null, null, 0);
            LOGGER.info("magicraft: held={} mainHand={} camera={} screen={}",
                    player.getInventory().selected,
                    held.getItem(),
                    minecraft.options.getCameraType(),
                    minecraft.screen);
            LOGGER.info("magicraft: model for held stack = {} custom={} quads={}",
                    model.getClass().getName(),
                    model.isCustomRenderer(),
                    model.getQuads(null, null, net.minecraft.util.RandomSource.create(42L)).size());
            var extensions = net.neoforged.neoforge.client.extensions.common.IClientItemExtensions
                    .of(held);
            LOGGER.info("magicraft: extension for held stack = {} renderer={}",
                    extensions.getClass().getName(),
                    extensions.getCustomRenderer().getClass().getName());
            LOGGER.info("magicraft: model asks seen so far = isCustomRenderer {} / passes {} / types {}",
                    com.magicraft.client.wand.WandItemModel.ASKED.get(),
                    com.magicraft.client.wand.WandItemModel.PASSES.get(),
                    com.magicraft.client.wand.WandItemModel.TYPES.get());
            if (!probeRepeated) {
                // A second sample two seconds later tells growth apart from a one-off during the join.
                probeRepeated = true;
                probeTicks = 40;
            }
        }

        private static int devGiveCount() {
            try {
                return Integer.parseInt(System.getProperty("magicraft.devGiveWand", "0").trim());
            } catch (NumberFormatException e) {
                return 0;
            }
        }

        /** The summon family to conjure at launch, 0 for all seven, or -1 when not asked for. */
        private static int devSummonKind() {
            try {
                int kind = Integer.parseInt(System.getProperty("magicraft.devSummon", "-1").trim());
                return kind >= 0 && kind <= 7 ? kind : -1;
            } catch (NumberFormatException e) {
                return -1;
            }
        }

        /** 1 to take the three view screenshots after summoning, -1 when not asked for. */
        private static int devShotKind() {
            try {
                return Integer.parseInt(System.getProperty("magicraft.devShot", "-1").trim()) == 1 ? 1 : -1;
            } catch (NumberFormatException e) {
                return -1;
            }
        }
    }
}
