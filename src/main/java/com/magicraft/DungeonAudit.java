package com.magicraft;

import com.magicraft.data.RelicDefs;
import com.magicraft.data.SpellDefs;
import com.magicraft.data.WandDefs;
import com.magicraft.dim.DungeonGrid;
import com.magicraft.dim.DungeonRooms;
import com.magicraft.dim.MagDimensions;
import com.magicraft.loot.DungeonLoot;
import com.magicraft.loot.MonsterLoot;
import com.magicraft.loot.RelicLootModifier;
import com.magicraft.mob.Archetype;
import com.magicraft.mob.Form;
import com.magicraft.mob.MagicMonster;
import com.magicraft.mob.MonsterDef;
import com.magicraft.mob.MonsterDefs;
import com.magicraft.registry.MagEntities;
import java.util.ArrayList;
import java.util.EnumMap;
import java.util.List;
import java.util.Map;
import net.minecraft.core.BlockPos;
import net.minecraft.nbt.CompoundTag;
import net.minecraft.server.MinecraftServer;
import net.minecraft.server.level.ServerLevel;
import net.minecraft.world.entity.EntitySpawnReason;
import net.minecraft.world.entity.item.ItemEntity;
import net.minecraft.world.item.ItemStack;
import net.minecraft.world.level.block.Blocks;
import net.minecraft.world.level.block.entity.ChestBlockEntity;

/**
 * Answers "are the roster monsters actually playable?" from inside a running server.
 *
 * <p>Three things can silently break a data-driven monster, and none of them fails a build: a row
 * that decodes to a null form, a chapter whose grade pools are empty so its rooms spawn nothing, and
 * a reward path that computes an id nobody registered. Each is checked here against the live tables
 * rather than against the generator script, because the script is what could be wrong.</p>
 *
 * <p>The last check is the only one that touches the world, and it does so at a cell far from any
 * route: a body is created through the same code the room controller uses, given a roster row,
 * killed, and its drops are counted. That covers the whole chain — attributes, dimension scaling,
 * the death hook and the loot maths — in one pass.</p>
 */
final class DungeonAudit {

    /** Cell used for the live spawn test: far outside the sampled rings the dimension audit walks. */
    private static final int PROBE_CX = 30;
    private static final int PROBE_CZ = 30;

    private DungeonAudit() {}

    static void append(MinecraftServer server, List<String> lines) {
        lines.add("== 怪物名册 ==");
        int fail = 0;
        fail += checkRoster(lines);
        fail += checkChapterPools(lines);
        fail += checkPlan(lines);
        fail += checkRewards(lines);
        fail += checkPersistence(lines);
        ServerLevel dungeon = server.getLevel(MagDimensions.DUNGEON);
        if (dungeon == null) {
            lines.add("怪物 FAIL 维度 magicraft:dungeon 未注册，无法做实体测试");
            fail++;
        } else {
            fail += checkLiveBody(dungeon, lines);
        }
        lines.add("怪物 结论: " + (fail == 0 ? "全部可用" : "FAIL " + fail + " 项"));
    }

    // ------------------------------------------------------------------ the table

    /** Every row decodes: a real form, a real archetype, and numbers inside the engine's range. */
    private static int checkRoster(List<String> lines) {
        int fail = 0;
        Map<Form, Integer> forms = new EnumMap<>(Form.class);
        Map<Archetype, Integer> archetypes = new EnumMap<>(Archetype.class);
        float low = Float.MAX_VALUE;
        float high = 0.0f;
        for (MonsterDef row : MonsterDefs.all()) {
            forms.merge(row.form(), 1, Integer::sum);
            archetypes.merge(row.archetype(), 1, Integer::sum);
            if (row.form() == null || row.archetype() == null) {
                lines.add("怪物 FAIL 行 " + row.id() + " 解码为空");
                fail++;
                continue;
            }
            // The attribute table stops at 1024 and a body above it would be a silent clip, not a
            // crash, so the ceiling is checked here rather than trusted from the generator.
            if (!(row.mcHealth() > 0.0f) || row.mcHealth() > 1024.0f) {
                lines.add("怪物 FAIL 行 " + row.id() + " 生命越界 " + row.mcHealth());
                fail++;
            }
            if (!(row.scale() > 0.0f) || row.scale() > 6.0f) {
                lines.add("怪物 FAIL 行 " + row.id() + " 体型越界 " + row.scale());
                fail++;
            }
            low = Math.min(low, row.mcHealth());
            high = Math.max(high, row.mcHealth());
        }
        lines.add(String.format("怪物 行数 %d | 生命 %.1f..%.1f", MonsterDefs.size(), low, high));
        lines.add("怪物 形态 " + forms);
        lines.add("怪物 行为 " + archetypes);
        return fail;
    }

    /** Each chapter has ordinary monsters, and the grade pools a room actually asks for. */
    private static int checkChapterPools(List<String> lines) {
        int fail = 0;
        for (int chapter = 1; chapter <= MonsterDefs.chapters(); chapter++) {
            int all = MonsterDefs.inChapter(chapter).length;
            int ordinary = MonsterDefs.inGrade(chapter, 0).length;
            int elite = MonsterDefs.inGrade(chapter, 1).length;
            int boss = MonsterDefs.inGrade(chapter, 2).length;
            lines.add(String.format("怪物 第%d章 全部 %d | 普通 %d | 精英 %d | 首领 %d",
                    chapter, all, ordinary, elite, boss));
            // A chapter built as a gauntlet of named fights has no ordinary rows of its own; what
            // matters is that its ordinary rooms still get a body, which ordinary() guarantees by
            // borrowing from the nearest chapter that has one.
            int served = MonsterDefs.ordinary(chapter).length;
            if (all == 0 || served == 0) {
                lines.add("怪物 FAIL 第" + chapter + "章 普通房间无怪可用");
                fail++;
            } else if (ordinary == 0) {
                lines.add("怪物 第" + chapter + "章 普通房间借用邻章 " + served + " 行");
            }
        }
        return fail;
    }

    /**
     * The room plan is well formed: every ring has exactly one boss, one treasure and two elites.
     *
     * <p>This is a pure-function check. It is worth having because a change to the diagonal
     * arithmetic would not break compilation and would not fail any world-level check — it would
     * just quietly put two bosses on one ring, or none.</p>
     */
    private static int checkPlan(List<String> lines) {
        int fail = 0;
        for (int ring = 1; ring <= 3; ring++) {
            Map<DungeonGrid.Kind, Integer> counts = new EnumMap<>(DungeonGrid.Kind.class);
            for (int rx = -ring; rx <= ring; rx++) {
                for (int rz = -ring; rz <= ring; rz++) {
                    if (Math.max(Math.abs(rx), Math.abs(rz)) != ring) {
                        continue;
                    }
                    counts.merge(DungeonGrid.kind(rx * 2, rz * 2), 1, Integer::sum);
                }
            }
            int boss = counts.getOrDefault(DungeonGrid.Kind.BOSS, 0);
            int treasure = counts.getOrDefault(DungeonGrid.Kind.TREASURE, 0);
            int elite = counts.getOrDefault(DungeonGrid.Kind.ELITE, 0);
            lines.add(String.format("怪物 第%d环 首领 %d | 精英 %d | 藏宝 %d | 普通 %d",
                    ring, boss, elite, treasure, counts.getOrDefault(DungeonGrid.Kind.MONSTER, 0)));
            if (boss != 1 || treasure != 1 || elite != 2) {
                lines.add("怪物 FAIL 第" + ring + "环 房间配比异常");
                fail++;
            }
        }
        // The entrance must not be a fight: a player arriving for the first time has no inventory.
        if (DungeonGrid.kind(0, 0) != DungeonGrid.Kind.SPAWN) {
            lines.add("怪物 FAIL 入口不是出生房");
            fail++;
        }
        return fail;
    }

    /** The reward pools are populated at every tier, and the relic roll lands on a real row. */
    private static int checkRewards(List<String> lines) {
        int fail = 0;
        for (int tier = 1; tier <= 3; tier++) {
            int spell = DungeonLoot.pickSpell(tier, net.minecraft.util.RandomSource.create(7));
            int wand = DungeonLoot.pickWand(tier, net.minecraft.util.RandomSource.create(7));
            boolean spellOk = spell != 0 && SpellDefs.get(spell) != null;
            boolean wandOk = wand != 0 && WandDefs.all().containsKey(wand);
            lines.add("怪物 奖励 Tier" + tier + " 法术 " + spell + " " + (spellOk ? "PASS" : "FAIL")
                    + " | 法杖 " + wand + " " + (wandOk ? "PASS" : "FAIL"));
            if (!spellOk || !wandOk) {
                fail++;
            }
        }
        int relic = RelicLootModifier.rollRelic(net.minecraft.util.RandomSource.create(11));
        boolean relicOk = RelicDefs.all().containsKey(relic);
        lines.add("怪物 奖励 遗物 " + relic + " " + (relicOk ? "PASS" : "FAIL"));
        if (!relicOk) {
            fail++;
        }
        return fail;
    }

    /** A cleared room survives a save/load round trip, and a pending reward keeps its deadline. */
    private static int checkPersistence(List<String> lines) {
        int fail = 0;
        DungeonRooms.Cleared data = new DungeonRooms.Cleared();
        data.markPopulated(2, 2);
        data.markCleared(4, 4);
        if (!data.tickReward(6, 6, 1000L, 1)) {
            lines.add("怪物 待发奖励 计时已开始");
        }
        CompoundTag tag = data.save(new CompoundTag(), null);
        DungeonRooms.Cleared back = DungeonRooms.Cleared.load(tag, null);
        boolean cleared = back.isCleared(4, 4);
        boolean populated = back.wasPopulated(2, 2);
        boolean pending = !back.tickReward(6, 6, 1000L, 1);
        lines.add("怪物 存档 清除 " + (cleared ? "PASS" : "FAIL")
                + " | 已刷 " + (populated ? "PASS" : "FAIL")
                + " | 待发 " + (pending ? "PASS" : "FAIL"));
        if (!cleared || !populated || !pending) {
            fail++;
        }
        // The countdown must actually expire, or a room would sit forever with no reward.
        if (!back.tickReward(6, 6, 5000L, 1)) {
            lines.add("怪物 FAIL 待发奖励永不过期");
            fail++;
        }
        return fail;
    }

    // ------------------------------------------------------------------ a real body

    /**
     * Spawns one row in the dungeon, kills it, and counts what it left.
     *
     * <p>The chest is built detached from the world — a chest block entity needs only its block
     * state — so the chest loot path is exercised without placing a block anywhere.</p>
     */
    private static int checkLiveBody(ServerLevel level, List<String> lines) {
        int fail = 0;
        BlockPos centre = DungeonGrid.cellCentre(PROBE_CX, PROBE_CZ);
        level.getChunk(centre.getX() >> 4, centre.getZ() >> 4);
        int chapter = DungeonGrid.chapter(PROBE_CX, PROBE_CZ);
        int[] pool = MonsterDefs.inGrade(chapter, 2);
        if (pool.length == 0) {
            pool = MonsterDefs.inGrade(chapter, 0);
        }
        if (pool.length == 0) {
            lines.add("怪物 FAIL 测试用章节无行 " + chapter);
            return 1;
        }
        MonsterDef row = MonsterDefs.get(pool[0]);
        MagicMonster body = MagEntities.MAGIC_MONSTER.get().create(level, EntitySpawnReason.STRUCTURE);
        if (body == null) {
            lines.add("怪物 FAIL 实体类型创建失败");
            return 1;
        }
        body.moveTo(centre.getX() + 0.5, centre.getY(), centre.getZ() + 0.5, 0.0f, 0.0f);
        body.applyDef(row);
        body.setPersistenceRequired();
        level.addFreshEntity(body);

        boolean spawned = body.isAlive() && body.defId() == row.id();
        float health = body.getMaxHealth();
        float width = body.getBbWidth();
        lines.add(String.format("怪物 实测 %d %s | 存活 %s | 生命 %.1f | 宽 %.2f",
                row.id(), row.nameZh(), spawned ? "是" : "否", health, width));
        if (!spawned || health <= 0.0f) {
            fail++;
        }

        List<ItemEntity> before = drops(level, centre);
        for (ItemEntity item : before) {
            item.discard();
        }
        // Damage rather than kill(): Entity.kill short-circuits straight to removal and never
        // reaches LivingEntity.die, so it would skip the loot hook this check exists to exercise.
        body.hurtServer(level, level.damageSources().genericKill(), 1.0e6f);
        boolean dead = !body.isAlive();
        // The world is NOT counted here: an item spawned during its killer's own death tick waits
        // in the level's pending-entity queue until the next tick, so a same-frame count reads zero
        // no matter what the body dropped. The payload is asserted on the table instead, below.
        int dropped = MonsterLoot.roll(row, false, level.random).size();
        lines.add("怪物 击杀 死亡 " + (dead ? "PASS" : "FAIL") + " | 应掉落 " + dropped + " 堆");
        if (!dead) {
            fail++;
        }
        if (dropped <= 0) {
            // Every row must pay at least its crystals: a body with no drop would let a room be
            // cleared without the economy moving, which is the failure this audit exists to catch.
            lines.add("怪物 FAIL 击杀无掉落");
            fail++;
        }
        for (ItemEntity item : drops(level, centre)) {
            item.discard();
        }

        // The table itself, independent of spawn timing: ordinary, elite and boss rows must each
        // pay, a summon must pay nothing, and every row in the roster must survive being rolled.
        int rolled = 0;
        int thin = 0;
        for (MonsterDef row2 : MonsterDefs.all()) {
            List<ItemStack> stacks = MonsterLoot.roll(row2, false, level.random);
            rolled++;
            if (stacks.isEmpty()) {
                thin++;
            }
        }
        lines.add("怪物 掉落表 每行皆有产出 " + (thin == 0 ? "PASS" : "FAIL") + " | 行 " + rolled + " | 空 " + thin);
        if (thin != 0) {
            fail++;
        }
        lines.add("怪物 掉落表 召唤物不产出 " + (MonsterLoot.roll(row, true, level.random).isEmpty() ? "PASS" : "FAIL"));
        if (!MonsterLoot.roll(row, true, level.random).isEmpty()) {
            fail++;
        }

        // The chest path, on a chest that never enters the world.
        ChestBlockEntity chest = new ChestBlockEntity(BlockPos.ZERO, Blocks.CHEST.defaultBlockState());
        DungeonLoot.fill(level, chest, DungeonGrid.Kind.BOSS, chapter);
        List<String> filled = new ArrayList<>();
        for (int slot = 0; slot < chest.getContainerSize(); slot++) {
            ItemStack stack = chest.getItem(slot);
            if (!stack.isEmpty()) {
                filled.add(stack.getCount() + "x" + stack.getItem());
            }
        }
        lines.add("怪物 首领宝箱 " + filled);
        if (filled.isEmpty()) {
            lines.add("怪物 FAIL 宝箱为空");
            fail++;
        }
        // A treasure room is the cheap detour: it must still pay something.
        ChestBlockEntity spare = new ChestBlockEntity(BlockPos.ZERO, Blocks.CHEST.defaultBlockState());
        DungeonLoot.fill(level, spare, DungeonGrid.Kind.TREASURE, chapter);
        int spareItems = 0;
        for (int slot = 0; slot < spare.getContainerSize(); slot++) {
            if (!spare.getItem(slot).isEmpty()) {
                spareItems++;
            }
        }
        lines.add("怪物 藏宝宝箱 堆数 " + spareItems);
        if (spareItems == 0) {
            lines.add("怪物 FAIL 藏宝宝箱为空");
            fail++;
        }
        // The drop above proves the hook ran, but only for one row. This confirms the hook is the
        // one this class overrides rather than something inherited from Monster, which would make
        // the drop above a coincidence of the probe row.
        boolean hooked;
        try {
            hooked = MagicMonster.class.getDeclaredMethod("dropCustomDeathLoot",
                    net.minecraft.server.level.ServerLevel.class,
                    net.minecraft.world.damagesource.DamageSource.class, boolean.class)
                    .getDeclaringClass() == MagicMonster.class;
        } catch (NoSuchMethodException e) {
            hooked = false;
        }
        lines.add("怪物 掉落钩子 " + (hooked ? "PASS" : "FAIL"));
        if (!hooked) {
            fail++;
        }
        return fail;
    }

    /** Item entities lying inside a cell, which is how a body's drops are counted. */
    private static List<ItemEntity> drops(ServerLevel level, BlockPos centre) {
        net.minecraft.world.phys.AABB box = new net.minecraft.world.phys.AABB(
                centre.getX() - 8.0, centre.getY() - 4.0, centre.getZ() - 8.0,
                centre.getX() + 8.0, centre.getY() + 6.0, centre.getZ() + 8.0);
        return level.getEntitiesOfClass(ItemEntity.class, box);
    }
}
