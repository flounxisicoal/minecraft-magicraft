package com.magicraft.client;

import com.magicraft.MagicraftMod;
import com.magicraft.data.WandDef;
import com.magicraft.item.RelicItem;
import com.magicraft.item.WandItem;
import com.magicraft.registry.MagComponents;
import com.magicraft.wand.WandData;
import net.minecraft.client.DeltaTracker;
import net.minecraft.client.Minecraft;
import net.minecraft.client.gui.GuiGraphics;
import net.minecraft.client.gui.LayeredDraw;
import net.minecraft.client.player.LocalPlayer;
import net.minecraft.world.item.ItemStack;
import net.neoforged.api.distmarker.Dist;
import net.neoforged.bus.api.SubscribeEvent;
import net.neoforged.fml.common.EventBusSubscriber;
import net.neoforged.neoforge.client.event.RegisterGuiLayersEvent;
import net.neoforged.neoforge.client.gui.VanillaGuiLayers;

/**
 * The in-game Magicraft readout: a mana bar for the held wand plus the relic tally.
 *
 * <p>Magicraft shows the wand's mana as a small tank under the crosshair and the carried relics as a
 * row of icons, so this layer sits just above the hotbar and draws both from data the client already
 * has: the wand's own component and the player's inventory.</p>
 */
@EventBusSubscriber(modid = MagicraftMod.MOD_ID, bus = EventBusSubscriber.Bus.MOD, value = Dist.CLIENT)
public final class MagHud {

    private MagHud() {}

    @SubscribeEvent
    public static void registerLayers(RegisterGuiLayersEvent event) {
        event.registerAbove(VanillaGuiLayers.HOTBAR, MagicraftMod.id("mana"), new Layer());
    }

    /** Draws the mana tank and relic count; a no-op unless a wand or relic is carried. */
    private static final class Layer implements LayeredDraw.Layer {

        @Override
        public void render(GuiGraphics graphics, DeltaTracker delta) {
            Minecraft minecraft = Minecraft.getInstance();
            LocalPlayer player = minecraft.player;
            if (player == null || minecraft.options.hideGui || minecraft.screen != null) {
                return;
            }
            ItemStack wand = heldWand(player);
            int width = graphics.guiWidth();
            int height = graphics.guiHeight();
            int y = height - 62;
            if (wand != null) {
                drawMana(graphics, minecraft, wand, width, y);
            }
            drawRelics(graphics, minecraft, player, width, height);
        }

        /** The wand to show: the held one, else the first wand anywhere in the hotbar. */
        private static ItemStack heldWand(LocalPlayer player) {
            for (int slot = 0; slot < 9; slot++) {
                ItemStack stack = player.getInventory().getItem(slot);
                if (stack.getItem() instanceof WandItem && (slot == player.getInventory().selected || stack == player.getMainHandItem())) {
                    return stack;
                }
            }
            return null;
        }

        private static void drawMana(GuiGraphics graphics, Minecraft minecraft, ItemStack wand, int width, int y) {
            WandDef def = WandItem.wandDef(wand);
            WandData data = wand.get(MagComponents.WAND_DATA.get());
            float mana = data == null ? def.maxMana() : data.mana();
            float cap = Math.max(1.0f, def.maxMana());
            float ratio = Math.min(1.0f, mana / cap);

            int barWidth = 92;
            int x = (width - barWidth) / 2;
            graphics.fill(x - 1, y - 1, x + barWidth + 1, y + 4, 0x80101018);
            graphics.fill(x, y, x + barWidth, y + 3, 0x60203050);
            graphics.fill(x, y, x + Math.max(0, Math.round(barWidth * ratio)), y + 3, 0xFF2E9BFF);
            String text = String.format("%.0f/%.0f", mana, def.maxMana());
            graphics.drawString(minecraft.font, text, width / 2 - minecraft.font.width(text) / 2, y - 11,
                    0x9FE0FF, true);
        }

        /** Relic icons in a row above the hotbar, matching how the source game lists the bag. */
        private static void drawRelics(GuiGraphics graphics, Minecraft minecraft, LocalPlayer player, int width, int height) {
            int count = 0;
            int x = 4;
            int y = height - 52;
            for (int slot = 0; slot < player.getInventory().getContainerSize() && count < 12; slot++) {
                ItemStack stack = player.getInventory().getItem(slot);
                if (!(stack.getItem() instanceof RelicItem)) {
                    continue;
                }
                graphics.renderItem(stack, x, y);
                x += 17;
                count++;
            }
        }
    }
}
