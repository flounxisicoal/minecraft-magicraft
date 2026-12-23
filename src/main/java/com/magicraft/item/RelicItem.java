package com.magicraft.item;

import com.magicraft.data.RelicDef;
import com.magicraft.data.RelicDefs;
import com.magicraft.registry.MagComponents;
import net.minecraft.ChatFormatting;
import net.minecraft.core.component.DataComponents;
import net.minecraft.network.chat.Component;
import net.minecraft.world.item.Item;
import net.minecraft.world.item.ItemStack;
import net.minecraft.world.item.TooltipFlag;
import net.minecraft.world.item.component.CustomModelData;

import java.util.List;

/** A Magicraft relic: a passive bonus carried in the inventory. */
public class RelicItem extends Item {

    public RelicItem(Properties properties) {
        super(properties);
    }

    public static int relicId(ItemStack stack) {
        Integer id = stack.get(MagComponents.RELIC_ID.get());
        return id == null ? 0 : id;
    }

    public static ItemStack of(Item item, int relicId) {
        ItemStack stack = new ItemStack(item);
        stack.set(MagComponents.RELIC_ID.get(), relicId);
        stack.set(DataComponents.CUSTOM_MODEL_DATA, new CustomModelData(modelIndex(relicId)));
        return stack;
    }

    /**
     * Which relic sprite an id uses.
     *
     * <p>{@code relic.json} carries one override per relic generated straight from the id, so the
     * selector is the id itself. The old modulo of 64 was there because only eight hand drawn
     * sprites existed, and it made every relic in a group look the same.</p>
     */
    public static int modelIndex(int relicId) {
        return Math.max(1, relicId);
    }

    @Override
    public Component getName(ItemStack stack) {
        RelicDef def = RelicDefs.get(relicId(stack));
        return def == null ? super.getName(stack) : Component.literal(def.nameZh());
    }

    @Override
    public void appendHoverText(ItemStack stack, TooltipContext context, List<Component> lines, TooltipFlag flag) {
        RelicDef def = RelicDefs.get(relicId(stack));
        if (def == null) {
            return;
        }
        lines.add(Component.literal(def.nameEn()).withStyle(ChatFormatting.DARK_GRAY));
        String desc = com.magicraft.relic.RelicText.describe(def);
        // The description already carries one tooltip line per source line, so splitting on "\\"
        // again would leave stray backslashes in the text.
        for (String part : desc.split("\n")) {
            if (!part.isBlank()) {
                lines.add(Component.literal(part).withStyle(ChatFormatting.GOLD));
            }
        }
        String note = com.magicraft.relic.RelicNotes.of(def.id());
        if (note != null) {
            lines.add(Component.literal(note).withStyle(ChatFormatting.DARK_GRAY));
        }
    }
}
