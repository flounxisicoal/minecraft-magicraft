package com.magicraft.item;

import com.magicraft.data.SpellDef;
import com.magicraft.data.SpellDefs;
import net.minecraft.ChatFormatting;
import net.minecraft.network.chat.Component;
import net.minecraft.world.item.Item;
import net.minecraft.world.item.ItemStack;
import net.minecraft.world.item.TooltipFlag;

import java.util.List;

/**
 * A single Magicraft spell as an item, which is what a player slots into a wand.
 *
 * <p>The spell id lives on the stack, so one item type covers all 404 spells; the model is chosen
 * from the spell's own icon through {@code custom_model_data}.</p>
 */
public class SpellItem extends Item {

    public SpellItem(Properties properties) {
        super(properties);
    }

    /** Spell id carried by this stack, or 0 when the stack is malformed. */
    public static int spellId(ItemStack stack) {
        Integer id = stack.get(com.magicraft.registry.MagComponents.SPELL_ID.get());
        return id == null ? 0 : id;
    }

    public static ItemStack of(Item item, int spellId) {
        ItemStack stack = new ItemStack(item);
        stack.set(com.magicraft.registry.MagComponents.SPELL_ID.get(), spellId);
        SpellDef def = SpellDefs.get(spellId);
        if (def != null) {
            stack.set(net.minecraft.core.component.DataComponents.CUSTOM_MODEL_DATA,
                    new net.minecraft.world.item.component.CustomModelData(iconIndex(def)));
        }
        return stack;
    }

    /**
     * Stable 1-based index of a spell's icon, used as the model selector.
     *
     * <p>{@code spell.json} declares one override per icon in {@link SpellIcons} order, so the
     * selector must be that table's index; a hash of the icon string picks an unrelated model.</p>
     */
    public static int iconIndex(SpellDef def) {
        return com.magicraft.data.SpellIcons.index(def.icon());
    }

    @Override
    public Component getName(ItemStack stack) {
        SpellDef def = SpellDefs.get(spellId(stack));
        return def == null ? super.getName(stack) : Component.literal(def.nameZh());
    }

    @Override
    public void appendHoverText(ItemStack stack, TooltipContext context, List<Component> lines, TooltipFlag flag) {
        SpellDef def = SpellDefs.get(spellId(stack));
        if (def == null) {
            return;
        }
        lines.add(Component.literal(def.nameEn()).withStyle(ChatFormatting.DARK_GRAY));
        lines.add(Component.literal("等级 " + def.level() + "  ·  蓝耗 " + def.manaCost()
                + "  ·  占用 " + def.slotCost()).withStyle(ChatFormatting.GRAY));
        if (def.damage() > 0) {
            lines.add(Component.literal(String.format("伤害 %.1f", def.mcDamage()))
                    .withStyle(ChatFormatting.RED));
        }
        String desc = com.magicraft.spell.SpellText.describe(def);
        // The description already carries one tooltip line per source line, so splitting on a
        // backslash again would leave stray characters in the text.
        for (String part : desc.split("\n")) {
            if (!part.isBlank()) {
                lines.add(Component.literal(part).withStyle(ChatFormatting.DARK_PURPLE));
            }
        }
    }
}
