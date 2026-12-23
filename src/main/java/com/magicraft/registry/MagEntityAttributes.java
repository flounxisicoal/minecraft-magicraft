package com.magicraft.registry;

import com.magicraft.MagicraftMod;
import com.magicraft.entity.MagicSummon;
import com.magicraft.mob.MagicMonster;
import net.neoforged.bus.api.SubscribeEvent;
import net.neoforged.fml.common.EventBusSubscriber;
import net.neoforged.neoforge.event.entity.EntityAttributeCreationEvent;

/** Attribute tables for Magicraft's own entities. */
@EventBusSubscriber(modid = MagicraftMod.MOD_ID, bus = EventBusSubscriber.Bus.MOD)
public final class MagEntityAttributes {

    private MagEntityAttributes() {}

    @SubscribeEvent
    public static void registerAttributes(EntityAttributeCreationEvent event) {
        event.put(MagEntities.MAGIC_SUMMON.get(), MagicSummon.createAttributes().build());
        event.put(MagEntities.MAGIC_MONSTER.get(), MagicMonster.createAttributes().build());
    }
}
