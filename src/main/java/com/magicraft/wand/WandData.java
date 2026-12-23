package com.magicraft.wand;

import com.mojang.serialization.Codec;
import com.mojang.serialization.codecs.RecordCodecBuilder;
import io.netty.buffer.ByteBuf;
import net.minecraft.network.codec.ByteBufCodecs;
import net.minecraft.network.codec.StreamCodec;

import java.util.ArrayList;
import java.util.List;

/**
 * Everything a wand item stores: the spells sitting in its slots, the mana left in the tank and
 * the remaining fire delay.
 *
 * <p>Spell ids are Magicraft's own ids; 0 marks an empty slot. Slots are ordered left to right,
 * exactly as the wand GUI shows them.</p>
 */
public record WandData(List<Integer> spells, float mana, int cooldown) {

    public static final Codec<WandData> CODEC = RecordCodecBuilder.create(i -> i.group(
            Codec.INT.listOf().fieldOf("spells").forGetter(WandData::spells),
            Codec.FLOAT.fieldOf("mana").forGetter(WandData::mana),
            Codec.INT.fieldOf("cooldown").forGetter(WandData::cooldown)
    ).apply(i, WandData::new));

    public static final StreamCodec<ByteBuf, WandData> STREAM_CODEC = StreamCodec.composite(
            ByteBufCodecs.collection(ArrayList::new, ByteBufCodecs.VAR_INT), WandData::spells,
            ByteBufCodecs.FLOAT, WandData::mana,
            ByteBufCodecs.VAR_INT, WandData::cooldown,
            WandData::new);

    public WandData {
        List<Integer> copy = new ArrayList<>(spells.size());
        for (Integer id : spells) {
            copy.add(id == null ? 0 : id);
        }
        spells = List.copyOf(copy);
        if (mana < 0) {
            mana = 0;
        }
        if (cooldown < 0) {
            cooldown = 0;
        }
    }

    public static WandData empty(int slots, float maxMana) {
        List<Integer> list = new ArrayList<>(slots);
        for (int i = 0; i < slots; i++) {
            list.add(0);
        }
        return new WandData(list, maxMana, 0);
    }

    public int slotCount() {
        return spells.size();
    }

    public int spellAt(int slot) {
        return slot >= 0 && slot < spells.size() ? spells.get(slot) : 0;
    }

    public WandData withSpell(int slot, int spellId) {
        if (slot < 0 || slot >= spells.size()) {
            return this;
        }
        List<Integer> copy = new ArrayList<>(spells);
        copy.set(slot, spellId);
        return new WandData(copy, mana, cooldown);
    }

    public WandData withMana(float value) {
        return new WandData(spells, value, cooldown);
    }

    public WandData withCooldown(int value) {
        return new WandData(spells, mana, value);
    }

    public boolean isEmpty() {
        for (int id : spells) {
            if (id != 0) {
                return false;
            }
        }
        return true;
    }
}
