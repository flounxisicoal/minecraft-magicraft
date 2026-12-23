package com.magicraft.registry;

import com.magicraft.MagicraftMod;
import com.magicraft.entity.MagicBolt;
import com.magicraft.entity.MagicSummon;
import com.magicraft.mob.MagicMonster;
import net.minecraft.core.registries.BuiltInRegistries;
import net.minecraft.core.registries.Registries;
import net.minecraft.world.entity.EntityType;
import net.minecraft.world.entity.MobCategory;
import net.neoforged.neoforge.registries.DeferredHolder;
import net.neoforged.neoforge.registries.DeferredRegister;

/** Entity types used by the spell engine. */
public final class MagEntities {

    public static final DeferredRegister<EntityType<?>> ENTITIES =
            DeferredRegister.create(Registries.ENTITY_TYPE, MagicraftMod.MOD_ID);

    public static final DeferredHolder<EntityType<?>, EntityType<MagicBolt>> MAGIC_BOLT =
            ENTITIES.register("magic_bolt", () -> EntityType.Builder
                    .<MagicBolt>of(MagicBolt::new, MobCategory.MISC)
                    .sized(0.5f, 0.5f)
                    .clientTrackingRange(8)
                    .updateInterval(2)
                    .build(net.minecraft.resources.ResourceKey.create(Registries.ENTITY_TYPE,
                            MagicraftMod.id("magic_bolt"))));

    /** 召唤物: every 召唤 spell spawns one of these, specialised by its spell family. */
    public static final DeferredHolder<EntityType<?>, EntityType<MagicSummon>> MAGIC_SUMMON =
            ENTITIES.register("magic_summon", () -> EntityType.Builder
                    .of(MagicSummon::new, MobCategory.CREATURE)
                    .sized(0.7f, 0.7f)
                    .clientTrackingRange(10)
                    .updateInterval(2)
                    .build(net.minecraft.resources.ResourceKey.create(Registries.ENTITY_TYPE,
                            MagicraftMod.id("magic_summon"))));

    /**
     * Every row of the monster roster, as one entity type.
     *
     * <p>One type rather than 378 because a monster's identity is data ({@code MonsterDef}) and not
     * a class: the row id travels in synchronised data, so the client can pick model, tint and name
     * without its own copy of the table. The hitbox here is a placeholder — the body rewrites its
     * dimensions from the row's form and scale in {@code applyDef}.</p>
     */
    public static final DeferredHolder<EntityType<?>, EntityType<MagicMonster>> MAGIC_MONSTER =
            ENTITIES.register("magic_monster", () -> EntityType.Builder
                    .of(MagicMonster::new, MobCategory.MONSTER)
                    .sized(0.6f, 1.8f)
                    .clientTrackingRange(12)
                    .updateInterval(2)
                    .build(net.minecraft.resources.ResourceKey.create(Registries.ENTITY_TYPE,
                            MagicraftMod.id("magic_monster"))));

    private MagEntities() {}
}
