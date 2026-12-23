package com.magicraft;

import com.magicraft.data.RelicDef;
import com.magicraft.data.RelicDefs;
import com.magicraft.data.WandDef;
import com.magicraft.data.WandDefs;
import com.magicraft.item.RelicItem;
import com.magicraft.item.WandItem;
import com.magicraft.registry.MagItems;
import com.magicraft.relic.RelicEffects;
import com.magicraft.relic.RelicNotes;
import com.magicraft.relic.RelicText;
import com.magicraft.wand.WandSlots;
import net.minecraft.server.MinecraftServer;
import net.minecraft.world.item.ItemStack;
import net.neoforged.bus.api.SubscribeEvent;
import net.neoforged.fml.common.EventBusSubscriber;
import net.neoforged.neoforge.event.server.ServerStartedEvent;

import java.io.IOException;
import java.io.Writer;
import java.nio.charset.StandardCharsets;
import java.nio.file.Files;
import java.nio.file.Path;
import java.util.ArrayList;
import java.util.List;

/**
 * Development-time export of the relic table, triggered by {@code -Dmagicraft.audit=<file>}.
 *
 * <p>Relic balance lives in a large generated table, and the only honest way to review it is to
 * read every row back the way the game would show it: name, decoded description, the extra note for
 * rows this port cannot implement, and the resulting wand slot count. Writing it from the live
 * registries means the file cannot drift from the code.</p>
 */
@EventBusSubscriber(modid = MagicraftMod.MOD_ID)
public final class RelicAudit {

    private RelicAudit() {}

    @SubscribeEvent
    public static void onServerStarted(ServerStartedEvent event) {
        String target = System.getProperty("magicraft.audit");
        if (target == null || target.isBlank()) {
            return;
        }
        MinecraftServer server = event.getServer();
        List<String> lines = new ArrayList<>();
        lines.add("== 遗物 ==");
        for (RelicDef def : RelicDefs.all().values()) {
            ItemStack stack = RelicItem.of(MagItems.RELIC.get(), def.id());
            lines.add(String.format("%d | %s | %s | 提示词条 %d | 上限 %d",
                    def.id(), def.nameZh(), RelicText.describe(def),
                    stack.getTooltipLines(net.minecraft.world.item.Item.TooltipContext.of(
                                    server.overworld()), null,
                            net.minecraft.world.item.TooltipFlag.Default.NORMAL).size(),
                    def.maxCount()));
            String note = RelicNotes.of(def.id());
            if (note != null) {
                lines.add("    备注: " + note);
            }
        }
        lines.add("== 法杖 ==");
        for (WandDef def : WandDefs.all().values()) {
            lines.add(String.format("%d | %s | 格数 %d | 魔力 %.0f | 冷却 %.2fs | 基础格 %d",
                    def.id(), def.nameZh(), def.slotCount(), def.maxMana(),
                    def.cooldownTicks() / 20.0f, WandSlots.baseSlots(def)));
        }
        appendSpells(lines);
        try {
            SummonAudit.append(server, lines);
        } catch (RuntimeException e) {
            lines.add("召唤 结论: FAIL 审计异常 " + e);
        }
        try {
            CraftAudit.append(server, lines);
        } catch (RuntimeException e) {
            lines.add("合成 结论: FAIL 审计异常 " + e);
        }
        try {
            HarpoonAudit.append(server, lines);
        } catch (RuntimeException e) {
            lines.add("鱼叉 结论: FAIL 审计异常 " + e);
        }
        try {
            RelicWiringAudit.append(server, lines);
        } catch (RuntimeException e) {
            lines.add("接线 结论: FAIL 审计异常 " + e);
        }
        lines.add("== 遗物实现面 ==");
        lines.add("常量总数 " + RelicDefs.all().size());
        SurvivalAudit.append(server, lines);
        try {
            DimensionAudit.append(server, lines);
        } catch (RuntimeException e) {
            lines.add("维度 结论: FAIL 审计异常 " + e);
        }
        try {
            DungeonAudit.append(server, lines);
        } catch (RuntimeException e) {
            lines.add("怪物 结论: FAIL 审计异常 " + e);
        }
        try {
            Path path = Path.of(target);
            if (path.getParent() != null) {
                Files.createDirectories(path.getParent());
            }
            try (Writer writer = Files.newBufferedWriter(path, StandardCharsets.UTF_8)) {
                for (String line : lines) {
                    writer.write(line);
                    writer.write('\n');
                }
            }
            MagicraftMod.LOGGER.info("Magicraft audit written to {}", path.toAbsolutePath());
        } catch (IOException e) {
            MagicraftMod.LOGGER.error("Magicraft audit failed", e);
        }
    }

    /**
     * Every spell row, grouped by how the caster actually treats it.
     *
     * <p>Reading 367 wysiwyg rows one at a time is not feasible, so the dump marks which ones a
     * projectile path implements, which are enhancers folded into the next spell, and which are
     * passives that only retune the wand.</p>
     */
    private static void appendSpells(List<String> lines) {
        lines.add("== 法术 ==");
        java.util.Map<com.magicraft.spell.SpellType, Integer> counts = new java.util.EnumMap<>(
                com.magicraft.spell.SpellType.class);
        for (com.magicraft.data.SpellDef def : com.magicraft.data.SpellDefs.all().values()) {
            counts.merge(def.type(), 1, Integer::sum);
            String path;
            if (def.isProjectile()) {
                path = def.type() == com.magicraft.spell.SpellType.SUMMON ? "召唤物" : "投射物";
            } else if (def.isPassive()) {
                path = "被动(法杖)";
            } else {
                path = "强化(下一法术)";
            }
            lines.add(String.format("%d | L%d | %s | %s | 耗蓝 %d | 格 %d | 伤害 %.1f",
                    def.id(), def.level(), def.nameZh(), path, def.manaCost(), def.slotCost(), def.mcDamage()));
        }
        StringBuilder summary = new StringBuilder("法术总数 ").append(
                com.magicraft.data.SpellDefs.all().size()).append(" (");
        counts.forEach((type, count) -> summary.append(type).append(' ').append(count).append(' '));
        summary.append(')');
        lines.add(summary.toString());
        com.magicraft.spell.PassiveSet probe = com.magicraft.spell.PassiveSet.of(
                com.magicraft.data.SpellDefs.all().keySet().stream()
                        .filter(id -> {
                            com.magicraft.data.SpellDef def = com.magicraft.data.SpellDefs.get(id);
                            return def != null && def.isPassive();
                        })
                        .sorted()
                        .toList());
        lines.add("被动已实现效果: 魔力上限 +" + probe.maxManaBonusPercent() + "% / 平回魔 "
                + probe.manaRegenFlat() + " / 回魔倍率 " + probe.manaRegenMultiplier()
                + " / 终伤倍率 " + probe.finalDamageMultiplier() + " / 移速 " + probe.moveSpeedBonus()
                + " / 均匀散射 " + probe.evenSpread() + " / 蓄力 " + probe.chargeCapacity()
                + " / 停回魔 " + probe.stopsRegeneration());
        lines.add("被动暂未实现: " + String.join("、", probe.unsupported()));
    }
}
