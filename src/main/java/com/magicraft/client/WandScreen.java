package com.magicraft.client;

import com.magicraft.MagicraftMod;
import com.magicraft.data.SpellDef;
import com.magicraft.data.SpellDefs;
import com.magicraft.data.WandDef;
import com.magicraft.item.SpellItem;
import com.magicraft.item.WandItem;
import com.magicraft.registry.MagComponents;
import com.magicraft.wand.WandData;
import com.magicraft.wand.WandMenu;
import net.minecraft.ChatFormatting;
import net.minecraft.client.gui.GuiGraphics;
import net.minecraft.client.gui.screens.inventory.AbstractContainerScreen;
import net.minecraft.network.chat.Component;
import net.minecraft.resources.ResourceLocation;
import net.minecraft.world.entity.player.Inventory;
import net.minecraft.world.item.ItemStack;
import net.minecraft.world.inventory.Slot;

import java.util.ArrayList;
import java.util.List;

/**
 * Wand assembly screen.
 *
 * <p>Beyond the vanilla slots it draws the wand's own numbers and, inside each socket, the spell
 * that sits there together with the socket number, mirroring how Magicraft's own wand view explains
 * a build. Sockets are laid out six per row over three rows, sockets a wand does not have are drawn
 * dimmed, and locked sockets are marked so a player can tell a sealed socket from a free one.</p>
 */
public class WandScreen extends AbstractContainerScreen<WandMenu> {

    private static final ResourceLocation BACKGROUND = MagicraftMod.id("textures/gui/wand.png");

    public WandScreen(WandMenu menu, Inventory inventory, Component title) {
        super(menu, inventory, title);
        this.imageWidth = 176;
        this.imageHeight = 216;
        this.inventoryLabelY = this.imageHeight - 108;
        this.titleLabelX = 8;
        this.titleLabelY = 6;
    }

    @Override
    public void render(GuiGraphics graphics, int mouseX, int mouseY, float partialTick) {
        this.renderBackground(graphics, mouseX, mouseY, partialTick);
        super.render(graphics, mouseX, mouseY, partialTick);
        this.renderTooltip(graphics, mouseX, mouseY);
        renderSpellTooltip(graphics, mouseX, mouseY);
    }

    @Override
    protected void renderBg(GuiGraphics graphics, float partialTick, int mouseX, int mouseY) {
        graphics.blit(net.minecraft.client.renderer.RenderType::guiTextured, BACKGROUND,
                this.leftPos, this.topPos, 0.0f, 0.0f, this.imageWidth, this.imageHeight,
                this.imageWidth, this.imageHeight);
        drawSealedSockets(graphics);
    }

    /** Dims the sockets this wand does not have, so the grid reads as capacity rather than empty room. */
    private void drawSealedSockets(GuiGraphics graphics) {
        for (int i = 0; i < WandMenu.SPELL_SLOTS; i++) {
            Slot slot = this.menu.slots.get(1 + i);
            boolean active = slot.isActive();
            boolean locked = isLocked(i);
            if (active && !locked) {
                continue;
            }
            int x = this.leftPos + slot.x;
            int y = this.topPos + slot.y;
            graphics.fill(x, y, x + 18, y + 18, active ? 0x77402A10 : 0x990A0810);
            if (locked) {
                graphics.drawString(this.font, "锁", x + 5, y + 5, 0xA07840, false);
            }
        }
    }

    private boolean isLocked(int index) {
        ItemStack wand = this.menu.slots.get(0).getItem();
        return wand.getItem() instanceof WandItem && WandItem.wandDef(wand).isSlotLocked(index);
    }

    /** Spell numbers for the socket under the cursor, so enhancer effects are legible in place. */
    private void renderSpellTooltip(GuiGraphics graphics, int mouseX, int mouseY) {
        for (int i = 0; i < WandMenu.SPELL_SLOTS; i++) {
            var slot = this.menu.slots.get(1 + i);
            if (!slot.hasItem() || !slot.isActive()) {
                continue;
            }
            if (!isHovering(slot.x, slot.y, 16, 16, mouseX, mouseY)) {
                continue;
            }
            SpellDef def = SpellDefs.get(SpellItem.spellId(slot.getItem()));
            if (def == null) {
                return;
            }
            List<Component> lines = new ArrayList<>();
            lines.add(Component.literal(def.nameZh() + "  " + def.nameEn()).withStyle(ChatFormatting.LIGHT_PURPLE));
            lines.add(Component.literal("等级 " + def.level() + "  蓝耗 " + def.manaCost()
                    + "  占格 " + def.slotCost()).withStyle(ChatFormatting.GRAY));
            if (def.damage() > 0) {
                lines.add(Component.literal(String.format("伤害 %.1f  间隔 %.2fs", def.mcDamage(),
                        Math.max(0.05f, def.duration()))).withStyle(ChatFormatting.RED));
            }
            // SpellText already breaks the description into lines, so splitting again on a
            // backslash would leave stray characters in the tooltip.
            String desc = com.magicraft.spell.SpellText.describe(def);
            for (String part : desc.split("\n")) {
                if (!part.isBlank()) {
                    lines.add(Component.literal(part).withStyle(ChatFormatting.DARK_PURPLE));
                }
            }
            graphics.renderComponentTooltip(this.font, lines, mouseX, mouseY);
            return;
        }
    }

    @Override
    protected void renderLabels(GuiGraphics graphics, int mouseX, int mouseY) {
        graphics.drawString(this.font, this.title, this.titleLabelX, this.titleLabelY, 0xE8E0FF, false);
        ItemStack wand = menu.slots.get(0).getItem();
        if (wand.getItem() instanceof WandItem) {
            drawWandHeader(graphics, wand);
        }
        graphics.drawString(this.font, this.playerInventoryTitle, this.inventoryLabelX, this.inventoryLabelY,
                0xA79FC0, false);
    }

    /** One stats line above the socket grid plus the socket captions. */
    private void drawWandHeader(GuiGraphics graphics, ItemStack wand) {
        WandDef def = WandItem.wandDef(wand);
        WandData data = wand.get(MagComponents.WAND_DATA.get());
        float mana = data == null ? def.maxMana() : data.mana();
        String stats = String.format("魔力 %.0f/%.0f   间隔 %.2fs   伤害 %d%%   格 %d",
                mana, def.maxMana(), def.shootInterval(), Math.round(def.damageCorrection()),
                data == null ? def.slotCount() : data.slotCount());
        graphics.drawString(this.font, stats, 8, 18, 0x8FD3FF, false);

        for (int i = 0; i < WandMenu.SPELL_SLOTS; i++) {
            Slot slot = menu.slots.get(1 + i);
            if (!slot.isActive()) {
                continue;
            }
            // Socket number rides in the top-left corner of the well itself.
            graphics.drawString(this.font, Integer.toString(i + 1), slot.x + 1, slot.y + 1, 0x7A7498, false);
            ItemStack stack = slot.getItem();
            if (stack.isEmpty()) {
                continue;
            }
            SpellDef spell = SpellDefs.get(SpellItem.spellId(stack));
            String label = spell == null || spell.nameZh().isEmpty() ? "?"
                    : spell.nameZh().substring(0, 1);
            graphics.drawString(this.font, label, slot.x + 10, slot.y + 9, 0xD8C8FF, true);
        }
    }
}
