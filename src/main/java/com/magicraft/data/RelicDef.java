package com.magicraft.data;

/** One row of Magicraft's RelicConfig, plus its localised name and description. */
public record RelicDef(
        int id,
        String nameZh,
        String nameEn,
        String descZh,
        int maxCount,
        int int1,
        int int2,
        int int3,
        float float1,
        float float2,
        float float3) {

    public String name(boolean chinese) {
        return chinese ? nameZh : nameEn;
    }

    public String description(boolean chinese) {
        return chinese ? descZh : "";
    }
}
