package com.magicraft.registry;

import com.magicraft.MagicraftMod;
import com.magicraft.wand.WandMenu;
import net.minecraft.core.registries.Registries;
import net.minecraft.world.inventory.MenuType;
import net.neoforged.neoforge.common.extensions.IMenuTypeExtension;
import net.neoforged.neoforge.registries.DeferredHolder;
import net.neoforged.neoforge.registries.DeferredRegister;

/** Container menus. */
public final class MagMenus {

    public static final DeferredRegister<MenuType<?>> MENUS =
            DeferredRegister.create(Registries.MENU, MagicraftMod.MOD_ID);

    public static final DeferredHolder<MenuType<?>, MenuType<WandMenu>> WAND =
            MENUS.register("wand", () -> IMenuTypeExtension.create(WandMenu::fromNetwork));

    private MagMenus() {}
}
