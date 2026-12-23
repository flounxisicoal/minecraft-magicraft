package com.magicraft;

import com.mojang.logging.LogUtils;
import com.magicraft.registry.MagBlocks;
import com.magicraft.registry.MagChunkGenerators;
import com.magicraft.registry.MagComponents;
import com.magicraft.registry.MagEntities;
import com.magicraft.registry.MagItems;
import com.magicraft.registry.MagLoot;
import com.magicraft.registry.MagMenus;
import com.magicraft.registry.MagRecipes;
import com.magicraft.registry.MagRift;
import net.neoforged.bus.api.IEventBus;
import net.neoforged.fml.common.Mod;
import net.neoforged.fml.ModContainer;
import net.minecraft.resources.ResourceLocation;
import org.slf4j.Logger;

@Mod(MagicraftMod.MOD_ID)
public class MagicraftMod {
    public static final String MOD_ID = "magicraft";
    public static final Logger LOGGER = LogUtils.getLogger();

    public MagicraftMod(IEventBus modEventBus, ModContainer modContainer) {
        LOGGER.info("Magicraft bootstrap");
        MagComponents.COMPONENTS.register(modEventBus);
        MagItems.ITEMS.register(modEventBus);
        MagItems.TABS.register(modEventBus);
        MagBlocks.BLOCKS.register(modEventBus);
        MagBlocks.ITEMS.register(modEventBus);
        MagRift.BLOCKS.register(modEventBus);
        MagRift.ITEMS.register(modEventBus);
        MagChunkGenerators.CODECS.register(modEventBus);
        MagRecipes.SERIALIZERS.register(modEventBus);
        MagLoot.SERIALIZERS.register(modEventBus);
        MagEntities.ENTITIES.register(modEventBus);
        MagMenus.MENUS.register(modEventBus);
    }

    public static ResourceLocation id(String path) {
        return ResourceLocation.fromNamespaceAndPath(MOD_ID, path);
    }
}
