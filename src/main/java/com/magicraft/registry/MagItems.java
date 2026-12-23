package com.magicraft.registry;

import com.magicraft.MagicraftMod;
import com.magicraft.item.RelicItem;
import com.magicraft.item.SpellItem;
import com.magicraft.item.WandItem;
import net.minecraft.core.registries.Registries;
import net.minecraft.network.chat.Component;
import net.minecraft.resources.ResourceKey;
import net.minecraft.world.item.CreativeModeTab;
import net.minecraft.world.item.Item;
import net.minecraft.world.item.ItemStack;
import net.neoforged.neoforge.registries.DeferredHolder;
import net.neoforged.neoforge.registries.DeferredRegister;

/**
 * Items. Three item types cover the whole game: one spell, one wand and one relic, each carrying
 * its Magicraft id in a data component so the registries stay small.
 */
public final class MagItems {

    public static final DeferredRegister<Item> ITEMS =
            DeferredRegister.create(Registries.ITEM, MagicraftMod.MOD_ID);
    public static final DeferredRegister<CreativeModeTab> TABS =
            DeferredRegister.create(Registries.CREATIVE_MODE_TAB, MagicraftMod.MOD_ID);

    /**
     * Item properties for one of the three registered items.
     *
     * <p>Since 1.21.2 an item must be told its own registry key before construction, because the
     * description id is derived from it: leaving it out throws "Item id not set" while the register
     * event fires.</p>
     */
    private static Item.Properties props(String path) {
        return new Item.Properties()
                .stacksTo(1)
                .setId(ResourceKey.create(Registries.ITEM, MagicraftMod.id(path)));
    }

    public static final DeferredHolder<Item, SpellItem> SPELL =
            ITEMS.register("spell", () -> new SpellItem(props("spell")));

    public static final DeferredHolder<Item, WandItem> WAND =
            ITEMS.register("wand", () -> new WandItem(props("wand")));

    public static final DeferredHolder<Item, RelicItem> RELIC =
            ITEMS.register("relic", () -> new RelicItem(props("relic")));

    public static final DeferredHolder<CreativeModeTab, CreativeModeTab> TAB =
            TABS.register("magicraft", () -> CreativeModeTab.builder()
                    .title(Component.translatable("itemGroup.magicraft"))
                    .icon(() -> SpellItem.of(SPELL.get(), 10011))
                    .displayItems((params, output) -> {
                        // Every wand, spell and relic is reachable here: the tables are the only
                        // source of truth, so ordering the tab by them keeps the tab complete.
                        output.accept(MagBlocks.SPELL_CRYSTAL.get());
                        output.accept(MagBlocks.SPELL_ESSENCE.get());
                        output.accept(MagBlocks.SPELL_CRYSTAL_BLOCK_ITEM.get());
                        output.accept(MagBlocks.SPELL_CRYSTAL_ORE_ITEM.get());
                        output.accept(MagBlocks.DEEPSLATE_SPELL_CRYSTAL_ORE_ITEM.get());
                        com.magicraft.data.WandDefs.all().keySet().stream().sorted()
                                .forEach(id -> output.accept(com.magicraft.item.WandItem.create(WAND.get(), id)));
                        com.magicraft.data.SpellDefs.all().keySet().stream().sorted()
                                .forEach(id -> output.accept(SpellItem.of(SPELL.get(), id)));
                        com.magicraft.data.RelicDefs.all().keySet().stream().sorted()
                                .forEach(id -> output.accept(com.magicraft.item.RelicItem.of(RELIC.get(), id)));
                    })
                    .build());

    private MagItems() {}

    /** Convenience for debug commands. */
    public static ItemStack sampleWand(int wandId) {
        return com.magicraft.item.WandItem.create(WAND.get(), wandId);
    }
}
