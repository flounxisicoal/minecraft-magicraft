package com.magicraft;

import com.magicraft.data.SpellDef;
import com.magicraft.data.SpellDefs;
import com.magicraft.item.RelicItem;
import com.magicraft.registry.MagItems;
import com.magicraft.relic.RelicEffects;
import net.minecraft.server.MinecraftServer;
import net.minecraft.world.entity.player.Player;
import net.minecraft.world.item.ItemStack;
import net.neoforged.neoforge.common.util.FakePlayerFactory;

import java.util.List;

/**
 * Checks that the harness tips actually move the numbers they claim to move.
 *
 * <p>A tip that is implemented but reads zero is worse than an honest "not implemented": the player
 * carries it, the tooltip promises something, and nothing happens. So each tip is given to a probe
 * player and the accessor that feeds 捕鱼叉 is read back with and without it.</p>
 */
public final class HarpoonAudit {

    private static final int[] TIPS = {961, 962, 963, 964, 965, 966, 967};

    private HarpoonAudit() {}

    public static void append(MinecraftServer server, List<String> lines) {
        lines.add("== 鱼叉刺 ==");
        Player probe = FakePlayerFactory.getMinecraft(server.overworld());
        int failures = 0;
        float baseDamage = RelicEffects.harpoonDamagePercent(probe);
        float baseFreeze = RelicEffects.harpoonFreezeSeconds(probe);
        int basePoison = RelicEffects.harpoonPoison(probe);
        float baseRadius = RelicEffects.harpoonChainRadius(probe);
        int baseCapacity = RelicEffects.harpoonExtraCapacity(probe);
        if (baseDamage != 0.0f || baseFreeze != 0.0f || basePoison != 0 || baseRadius != 0.0f
                || baseCapacity != 0) {
            lines.add("FAIL 未携带鱼叉刺时不应有加成");
            failures++;
        }
        SpellDef harpoon = null;
        for (SpellDef def : SpellDefs.all().values()) {
            if (def.behavior() == com.magicraft.spell.Behavior.P_HARPOON) {
                harpoon = def;
                break;
            }
        }
        lines.add("捕鱼叉法术: " + (harpoon == null ? "缺失" : harpoon.nameZh() + " / 容量 " + harpoon.int1()));
        if (harpoon == null) {
            lines.add("鱼叉 结论: FAIL 找不到 捕鱼叉");
            return;
        }
        for (int tip : TIPS) {
            ItemStack stack = RelicItem.of(MagItems.RELIC.get(), tip);
            // Read the name before handing the stack to the inventory: add() consumes the stack it is
            // given and leaves it empty, so a name read afterwards would just print Air.
            String name = stack.getHoverName().getString();
            probe.getInventory().add(stack);
            String effect;
            if (tip == 961) {
                effect = "伤害 +" + RelicEffects.harpoonDamagePercent(probe) + "%";
                if (RelicEffects.harpoonDamagePercent(probe) <= 0.0f) {
                    failures++;
                }
            } else if (tip == 962) {
                effect = "中毒 " + RelicEffects.harpoonPoison(probe) + " 层";
                if (RelicEffects.harpoonPoison(probe) <= 0) {
                    failures++;
                }
            } else if (tip == 963) {
                effect = "连锁 半径 " + RelicEffects.harpoonChainRadius(probe)
                        + " ×" + RelicEffects.harpoonChainMultiplier(probe);
                if (RelicEffects.harpoonChainRadius(probe) <= 0.0f
                        || RelicEffects.harpoonChainMultiplier(probe) <= 0.0f) {
                    failures++;
                }
            } else if (tip == 964) {
                effect = "冻结 " + RelicEffects.harpoonFreezeSeconds(probe) + " 秒";
                if (RelicEffects.harpoonFreezeSeconds(probe) <= 0.0f) {
                    failures++;
                }
            } else if (tip == 965) {
                effect = "伤害 +" + RelicEffects.harpoonDamagePercent(probe) + "% / 灼烧 "
                        + RelicEffects.harpoonBurnShare(probe, false);
                if (RelicEffects.harpoonBurnShare(probe, false) <= 0.0f) {
                    failures++;
                }
            } else if (tip == 966) {
                effect = "容量 +" + RelicEffects.harpoonExtraCapacity(probe);
                if (RelicEffects.harpoonExtraCapacity(probe) <= 0) {
                    failures++;
                }
            } else {
                effect = "自动鱼叉 " + RelicEffects.autoHarpoon(probe);
                if (!RelicEffects.autoHarpoon(probe)) {
                    failures++;
                }
            }
            lines.add(String.format("%d | %s | %s", tip, name, effect));
            probe.getInventory().clearContent();
        }
        lines.add("鱼叉 结论: " + (failures == 0 ? "全部生效" : "FAIL " + failures));
    }
}
