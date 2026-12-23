package com.magicraft.registry;

import com.magicraft.MagicraftMod;
import com.magicraft.wand.WandData;
import com.mojang.serialization.Codec;
import net.minecraft.core.component.DataComponentType;
import net.minecraft.core.registries.Registries;
import net.minecraft.network.codec.ByteBufCodecs;
import net.neoforged.neoforge.registries.DeferredRegister;

import java.util.function.Supplier;

/** Data components attached to Magicraft items. */
public final class MagComponents {

    public static final DeferredRegister<DataComponentType<?>> COMPONENTS =
            DeferredRegister.create(Registries.DATA_COMPONENT_TYPE, MagicraftMod.MOD_ID);

    /** The wand's slots, mana pool and fire delay. */
    public static final Supplier<DataComponentType<WandData>> WAND_DATA =
            COMPONENTS.register("wand_data", () -> DataComponentType.<WandData>builder()
                    .persistent(WandData.CODEC)
                    .networkSynchronized(WandData.STREAM_CODEC)
                    .build());

    /** Which Magicraft spell a spell item stands for. */
    public static final Supplier<DataComponentType<Integer>> SPELL_ID =
            COMPONENTS.register("spell_id", () -> DataComponentType.<Integer>builder()
                    .persistent(Codec.INT)
                    .networkSynchronized(ByteBufCodecs.VAR_INT)
                    .build());

    /** Which wand definition a wand item was made from. */
    public static final Supplier<DataComponentType<Integer>> WAND_ID =
            COMPONENTS.register("wand_id", () -> DataComponentType.<Integer>builder()
                    .persistent(Codec.INT)
                    .networkSynchronized(ByteBufCodecs.VAR_INT)
                    .build());

    /** Which relic definition a relic item stands for. */
    public static final Supplier<DataComponentType<Integer>> RELIC_ID =
            COMPONENTS.register("relic_id", () -> DataComponentType.<Integer>builder()
                    .persistent(Codec.INT)
                    .networkSynchronized(ByteBufCodecs.VAR_INT)
                    .build());

    /** Relic counter used by 荆棘之环 style effects that build up over hits. */
    public static final Supplier<DataComponentType<Integer>> RELIC_CHARGE =
            COMPONENTS.register("relic_charge", () -> DataComponentType.<Integer>builder()
                    .persistent(Codec.INT)
                    .networkSynchronized(ByteBufCodecs.VAR_INT)
                    .build());

    private MagComponents() {}
}
