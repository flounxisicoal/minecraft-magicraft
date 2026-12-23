package com.magicraft.loot;

import com.magicraft.data.RelicDef;
import com.magicraft.data.RelicDefs;
import com.magicraft.item.RelicItem;
import com.magicraft.registry.MagItems;
import com.mojang.serialization.Codec;
import com.mojang.serialization.MapCodec;
import com.mojang.serialization.codecs.RecordCodecBuilder;
import it.unimi.dsi.fastutil.objects.ObjectArrayList;
import net.minecraft.util.RandomSource;
import net.minecraft.world.item.ItemStack;
import net.minecraft.world.level.storage.loot.LootContext;
import net.minecraft.world.level.storage.loot.predicates.LootItemCondition;
import net.neoforged.neoforge.common.loot.IGlobalLootModifier;
import net.neoforged.neoforge.common.loot.LootModifier;

import java.util.ArrayList;
import java.util.List;

/**
 * Puts the relic table into ordinary monster loot, which is the only source of relics in survival.
 *
 * <p>Magicraft's relics come from shops and chests; a port with no shop would otherwise leave all
 * 121 of them unreachable. Rather than editing hundreds of vanilla loot tables, one global modifier
 * hooks every dropper and decides whether to add a relic.</p>
 *
 * <p>Rarity follows {@link RelicDef#maxCount()}: a relic a player is allowed to stack ten of is a
 * common trinket, one they can only ever hold once is a trophy. Weighting by {@code 1/maxCount}
 * keeps the single-copy relics rare without a hand-written per-row table to maintain.</p>
 */
public class RelicLootModifier extends LootModifier {

    public static final MapCodec<RelicLootModifier> CODEC = RecordCodecBuilder.mapCodec(instance ->
            codecStart(instance)
                    .and(Codec.DOUBLE.fieldOf("chance").orElse(0.06D).forGetter(m -> m.chance))
                    .apply(instance, RelicLootModifier::new));

    private final double chance;

    public RelicLootModifier(LootItemCondition[] conditions, double chance) {
        super(conditions);
        this.chance = chance;
    }

    @Override
    protected ObjectArrayList<ItemStack> doApply(ObjectArrayList<ItemStack> generated, LootContext context) {
        RandomSource random = context.getRandom();
        if (random.nextDouble() >= chance) {
            return generated;
        }
        int id = rollRelic(random);
        if (id != 0) {
            generated.add(RelicItem.of(MagItems.RELIC.get(), id));
        }
        return generated;
    }

    /**
     * One relic id, weighted so that low {@code maxCount} rows are the rare ones.
     *
     * <p>The cumulative pick is over integer weights because the source game's rarity is a coarse
     * axis: widening it to floats would suggest a precision the table does not have.</p>
     */
    public static int rollRelic(RandomSource random) {
        List<RelicDef> pool = new ArrayList<>(RelicDefs.all().values());
        if (pool.isEmpty()) {
            return 0;
        }
        int total = 0;
        for (RelicDef def : pool) {
            total += weight(def);
        }
        int pick = random.nextInt(total);
        for (RelicDef def : pool) {
            pick -= weight(def);
            if (pick < 0) {
                return def.id();
            }
        }
        return pool.get(pool.size() - 1).id();
    }

    /** A relic that may be stacked more times shows up more often. */
    private static int weight(RelicDef def) {
        return Math.max(1, 11 - Math.min(10, def.maxCount()));
    }

    @Override
    public MapCodec<? extends IGlobalLootModifier> codec() {
        return CODEC;
    }
}
