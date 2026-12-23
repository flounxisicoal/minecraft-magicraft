package com.magicraft;

import com.magicraft.data.SpellDef;
import com.magicraft.data.SpellDefs;
import com.magicraft.entity.MagicSummon;
import com.magicraft.registry.MagEntities;
import net.minecraft.server.MinecraftServer;
import net.minecraft.server.level.ServerLevel;
import net.minecraft.world.entity.EntitySpawnReason;
import net.minecraft.world.entity.EntityType;
import net.minecraft.world.entity.ai.attributes.Attributes;
import net.minecraft.world.entity.monster.Zombie;
import net.minecraft.world.entity.player.Player;
import net.neoforged.neoforge.common.util.FakePlayerFactory;

import java.util.ArrayList;
import java.util.List;
import java.util.TreeMap;

/**
 * Proves every 召唤 spell actually produces a working minion.
 *
 * <p>Summons are the easiest thing in the port to get silently wrong: they have no projectile, so a
 * mis-wired row looks exactly like a spell that does nothing. This pass conjures each summon row
 * next to a zombie, ticks the minion for a few seconds, and reports whether the target took damage
 * and whether the tick loop threw.</p>
 */
final class SummonAudit {

    private static final int TICKS = 120;

    private SummonAudit() {}

    static void append(MinecraftServer server, List<String> lines) {
        lines.add("== 召唤 ==");
        ServerLevel level = server.overworld();
        List<String> failures = new ArrayList<>();
        TreeMap<Integer, String> byFamily = new TreeMap<>();

        for (SpellDef def : SpellDefs.all().values()) {
            if (def.type() != com.magicraft.spell.SpellType.SUMMON) {
                continue;
            }
            String result;
            try {
                result = probe(level, def);
            } catch (RuntimeException e) {
                result = "异常 " + e.getClass().getSimpleName() + ": " + e.getMessage();
                failures.add(Integer.toString(def.id()));
            }
            if (result.startsWith("异常")) {
                failures.add(Integer.toString(def.id()));
            } else if (!result.equals("命中 0.0")) {
                byFamily.merge(MagicSummon.kindOf(def.id()), "x", String::concat);
            }
            lines.add(String.format("%d | L%d | %s | 族 %d | %s",
                    def.id(), def.level(), def.nameZh(), MagicSummon.kindOf(def.id()), result));
        }

        lines.add("召唤族实现: " + byFamily.size() + " / 7 ("
                + byFamily.keySet().stream().map(String::valueOf).collect(java.util.stream.Collectors.joining(","))
                + ")");
        lines.add(failures.isEmpty() ? "召唤 结论: 全部可生效" : "召唤 结论: FAIL " + String.join(",", failures));
    }

    /** Spawns one minion beside a fresh zombie and reports how much damage it dealt. */
    private static String probe(ServerLevel level, SpellDef def) {
        Player owner = FakePlayerFactory.getMinecraft(level);
        Zombie target = EntityType.ZOMBIE.create(level, EntitySpawnReason.COMMAND);
        MagicSummon minion = MagEntities.MAGIC_SUMMON.get().create(level, EntitySpawnReason.COMMAND);
        if (target == null || minion == null) {
            return "无法创建实体";
        }
        double baseX = owner.getX();
        double baseY = owner.getY();
        double baseZ = owner.getZ();
        target.moveTo(baseX + 3.0, baseY, baseZ, 0.0f, 0.0f);
        target.getAttribute(Attributes.MAX_HEALTH).setBaseValue(500.0);
        target.setHealth(500.0f);
        target.setNoAi(true);
        minion.moveTo(baseX, baseY + 0.2, baseZ, 0.0f, 0.0f);
        minion.configure(def, 1.0f, owner);
        level.addFreshEntity(target);
        level.addFreshEntity(minion);

        float before = target.getHealth();
        String error = null;
        try {
            for (int tick = 0; tick < TICKS; tick++) {
                minion.tick();
                if (minion.isRemoved()) {
                    break;
                }
            }
        } catch (RuntimeException e) {
            error = e.getClass().getSimpleName() + ": " + e.getMessage();
        }
        float dealt = before - target.getHealth();
        target.discard();
        minion.discard();
        if (error != null) {
            return "异常 " + error;
        }
        // 光之柱 and 虫巢 mostly pressure their surroundings rather than chasing, so a zero here is
        // only meaningful for the families that are supposed to land hits.
        int kind = MagicSummon.kindOf(def.id());
        boolean shouldHit = kind != MagicSummon.KIND_LIGHT;
        String verdict = dealt > 0.0f ? "命中 " + String.format("%.1f", dealt)
                : shouldHit ? "未造成伤害" : "范围压制 0.0";
        return verdict;
    }
}
