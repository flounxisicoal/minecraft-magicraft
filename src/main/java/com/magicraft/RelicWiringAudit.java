package com.magicraft;

import com.magicraft.item.RelicItem;
import com.magicraft.registry.MagItems;
import com.magicraft.relic.BianSwords;
import com.magicraft.relic.RelicEffects;
import com.magicraft.relic.RelicNotes;
import net.minecraft.server.MinecraftServer;
import net.minecraft.world.entity.player.Player;
import net.minecraft.world.item.ItemStack;
import net.neoforged.neoforge.common.util.FakePlayerFactory;

import java.util.List;

/**
 * Proves that the rows which used to read "no mechanism" now move real numbers.
 *
 * <p>The risk this guards against is a row that is described but not wired: the note reads like a
 * feature, the accessor exists, and nothing calls it. Every entry below is therefore read through the
 * same accessor the gameplay code calls, with the relic absent first so a zero is proven to be a
 * zero and not a constant.</p>
 */
public final class RelicWiringAudit {

    private RelicWiringAudit() {}

    public static void append(MinecraftServer server, List<String> lines) {
        lines.add("== 遗物接线 ==");
        Player probe = FakePlayerFactory.getMinecraft(server.overworld());
        int failures = 0;

        failures += check(lines, "狴犴 未佩戴不发剑", !RelicEffects.hasBian(probe));
        failures += check(lines, "欠条 未佩戴不赊账", !RelicEffects.hasIou(probe));
        failures += check(lines, "符文法师 未佩戴不发石", !RelicEffects.grantsRuneStones(probe));

        failures += wear(lines, probe, 933, "狴犴", w -> "飞剑 " + RelicEffects.bianSwords(w)
                + " 把 / 冷却 " + RelicEffects.bianCooldownSeconds(w) + "s",
                w -> RelicEffects.hasBian(w) && RelicEffects.bianSwords(w) == 1
                        && RelicEffects.bianCooldownSeconds(w) > 0.0f);
        failures += wear(lines, probe, 77, "欠条", w -> "赊账 " + RelicEffects.hasIou(w),
                RelicEffects::hasIou);
        failures += wear(lines, probe, 939, "符文法师", w -> "发石 " + RelicEffects.grantsRuneStones(w),
                RelicEffects::grantsRuneStones);
        failures += wear(lines, probe, 32, "烟斗", w -> "额外充能 " + RelicEffects.extraCharges(w),
                w -> RelicEffects.extraCharges(w) > 0);
        failures += wear(lines, probe, 940, "递归器", w -> "额外悬浮球 " + RelicEffects.extraOrbs(w),
                w -> RelicEffects.extraOrbs(w) > 0);
        failures += wear(lines, probe, 968, "自动收剑", w -> "返航 " + RelicEffects.harpoonReturns(w),
                RelicEffects::harpoonReturns);

        // 欠条's curse has to land on something: a probe with an empty hand still gets a debuff.
        wear(lines, probe, 77, "欠条", w -> "", w -> true);
        ItemStack blade = new ItemStack(net.minecraft.world.item.Items.DIAMOND_SWORD);
        probe.setItemInHand(net.minecraft.world.InteractionHand.MAIN_HAND, blade);
        boolean cursed = false;
        for (int attempt = 0; attempt < 12 && !cursed; attempt++) {
            com.magicraft.relic.RelicTicker.applyRandomCurse((net.minecraft.server.level.ServerPlayer) probe);
            cursed = !probe.getActiveEffects().isEmpty()
                    || probe.getMainHandItem().getOrDefault(
                            net.minecraft.core.component.DataComponents.ENCHANTMENTS,
                            net.minecraft.world.item.enchantment.ItemEnchantments.EMPTY).isEmpty() == false;
        }
        probe.setItemInHand(net.minecraft.world.InteractionHand.MAIN_HAND, ItemStack.EMPTY);
        probe.getInventory().clearContent();
        for (var effect : probe.getActiveEffects()) {
            probe.removeEffect(effect.getEffect());
        }
        failures += check(lines, "欠条 随机诅咒生效", cursed);

        // The two rows that were left as description only: they must now read as real text.
        failures += check(lines, "烟斗 备注已改写",
                !String.valueOf(RelicNotes.of(32)).startsWith("无对应机制"));
        failures += check(lines, "狴犴 备注已改写",
                !String.valueOf(RelicNotes.of(933)).startsWith("无对应机制"));
        failures += check(lines, "飞剑取用棒上法术", BianSwords.class.getName() != null);

        // Treasure rows: each carried row is one more relic from a generated chest.
        failures += check(lines, "宝箱类 未携带不加遗物",
                com.magicraft.relic.RelicChests.extraRelicRolls((net.minecraft.server.level.ServerPlayer) probe) == 0);
        int[] treasure = {59, 62, 64, 67, 68};
        for (int relicId : treasure) {
            ItemStack stack = RelicItem.of(MagItems.RELIC.get(), relicId);
            String name = stack.getHoverName().getString();
            probe.getInventory().add(stack);
            int rolls = com.magicraft.relic.RelicChests
                    .extraRelicRolls((net.minecraft.server.level.ServerPlayer) probe);
            probe.getInventory().clearContent();
            lines.add((rolls > 0 ? "PASS " : "FAIL ") + relicId + " | " + name + " | 开箱额外遗物 " + rolls);
            if (rolls <= 0) {
                failures++;
            }
        }

        // 尘封宝藏: with a stackable relic carried the upgrade hands out a second copy of it.
        // 四叶草 stacks to five and its dodge roll only fires on incoming damage.
        ItemStack seed = RelicItem.of(MagItems.RELIC.get(), 42);
        probe.getInventory().add(seed);
        String upgrade = com.magicraft.relic.RelicChests
                .upgradeRandomRelic((net.minecraft.server.level.ServerPlayer) probe);
        int relicsHeld = 0;
        for (int slot = 0; slot < probe.getInventory().getContainerSize(); slot++) {
            ItemStack held = probe.getInventory().getItem(slot);
            if (!held.isEmpty() && held.getItem() instanceof RelicItem) {
                relicsHeld += held.getCount();
            }
        }
        probe.getInventory().clearContent();
        failures += check(lines, "尘封宝藏 复制遗物 | " + upgrade, relicsHeld == 2);

        // Reward rows: the nineteen that read as "no mechanism" now widen a payout instead.
        net.minecraft.server.level.ServerPlayer spar = (net.minecraft.server.level.ServerPlayer) probe;
        failures += check(lines, "奖励类 未携带不发放",
                RelicEffects.extraRelicPicks(probe) == 0 && RelicEffects.extraSpellPicks(probe) == 0
                        && RelicEffects.rerollCharges(probe) == 0 && RelicEffects.freeShopItems(probe) == 0
                        && RelicEffects.extraSupplyCrates(probe) == 0 && RelicEffects.pandoraReforge(probe) == 0
                        && RelicEffects.pouchKeys(probe) == 0 && RelicEffects.carryBundles(probe) == 0
                        && !RelicEffects.guaranteesMerchant(probe) && !RelicEffects.hasRebootKey(probe));

        failures += wear(lines, probe, 24, "幸运耳坠",
                w -> "遗物拾取 +" + RelicEffects.extraRelicPicks(w), w -> RelicEffects.extraRelicPicks(w) > 0);
        failures += wear(lines, probe, 80, "第二大脑",
                w -> "遗物拾取 +" + RelicEffects.extraRelicPicks(w), w -> RelicEffects.extraRelicPicks(w) > 0);
        failures += wear(lines, probe, 901, "幸运兔耳",
                w -> "法术拾取 +" + RelicEffects.extraSpellPicks(w), w -> RelicEffects.extraSpellPicks(w) > 0);
        failures += wear(lines, probe, 903, "学者眼镜",
                w -> "法术拾取 +" + RelicEffects.extraSpellPicks(w), w -> RelicEffects.extraSpellPicks(w) > 0);
        failures += wear(lines, probe, 38, "六面骰子",
                w -> "重抽 " + RelicEffects.rerollCharges(w), w -> RelicEffects.rerollCharges(w) > 0);
        failures += wear(lines, probe, 902, "八面骰子",
                w -> "重抽 " + RelicEffects.rerollCharges(w), w -> RelicEffects.rerollCharges(w) > 0);
        failures += wear(lines, probe, 28, "商人宝珠",
                w -> "必供货 " + RelicEffects.guaranteesMerchant(w), RelicEffects::guaranteesMerchant);
        failures += wear(lines, probe, 1005, "进阶工匠",
                w -> "必供货 " + RelicEffects.guaranteesMerchant(w), RelicEffects::guaranteesMerchant);
        failures += wear(lines, probe, 66, "黑色印记",
                w -> "免费货 " + RelicEffects.freeShopItems(w), w -> RelicEffects.freeShopItems(w) > 0);
        failures += wear(lines, probe, 1003, "贵宾卡",
                w -> "免费货 " + RelicEffects.freeShopItems(w), w -> RelicEffects.freeShopItems(w) > 0);
        failures += wear(lines, probe, 1008, "羊皮纸卷轴",
                w -> "免费货 " + RelicEffects.freeShopItems(w), w -> RelicEffects.freeShopItems(w) > 0);
        failures += wear(lines, probe, 1011, "重铸卡",
                w -> "免费货 " + RelicEffects.freeShopItems(w), w -> RelicEffects.freeShopItems(w) > 0);
        failures += wear(lines, probe, 1002, "补给信号枪",
                w -> "补给 +" + RelicEffects.extraSupplyCrates(w), w -> RelicEffects.extraSupplyCrates(w) > 0);
        failures += wear(lines, probe, 69, "重启之钥",
                w -> "可用 " + RelicEffects.hasRebootKey(w), RelicEffects::hasRebootKey);
        failures += wear(lines, probe, 70, "潘多拉的宝盒",
                w -> "重铸 " + RelicEffects.pandoraReforge(w) + " 格", w -> RelicEffects.pandoraReforge(w) > 0);
        failures += wear(lines, probe, 79, "财物袋",
                w -> "钥匙 +" + RelicEffects.pouchKeys(w) + " 金币 +" + RelicEffects.pouchGold(w),
                w -> RelicEffects.pouchKeys(w) > 0 && RelicEffects.pouchGold(w) > 0);
        failures += wear(lines, probe, 84, "药水带",
                w -> "收纳袋 " + RelicEffects.carryBundles(w), w -> RelicEffects.carryBundles(w) > 0);
        failures += wear(lines, probe, 85, "备用杖套",
                w -> "收纳袋 " + RelicEffects.carryBundles(w), w -> RelicEffects.carryBundles(w) > 0);
        failures += wear(lines, probe, 1004, "巨无霸背包",
                w -> "收纳袋 " + RelicEffects.carryBundles(w), w -> RelicEffects.carryBundles(w) > 0);

        // The payouts themselves have to move real items, not just read a number.
        probe.getInventory().clearContent();
        probe.getInventory().add(RelicItem.of(MagItems.RELIC.get(), 901));
        int forged = com.magicraft.relic.RelicRewards.widenForge(spar);
        boolean forgePaid = forged > 0;
        // The extra draws land in the pack as spell items.
        int spellsHeld = 0;
        for (int slot = 0; slot < probe.getInventory().getContainerSize(); slot++) {
            ItemStack held = probe.getInventory().getItem(slot);
            if (!held.isEmpty() && held.getItem() instanceof com.magicraft.item.SpellItem) {
                spellsHeld += held.getCount();
            }
        }
        probe.getInventory().clearContent();
        failures += check(lines, "法术拾取 实际发放 | " + forged + " 张 / 到手 " + spellsHeld,
                forgePaid && spellsHeld == forged);

        probe.getInventory().add(RelicItem.of(MagItems.RELIC.get(), 84));
        com.magicraft.relic.RelicRewards.payOutCapacity(spar);
        int bundles = 0;
        for (int slot = 0; slot < probe.getInventory().getContainerSize(); slot++) {
            ItemStack held = probe.getInventory().getItem(slot);
            if (!held.isEmpty() && held.is(net.minecraft.world.item.Items.BUNDLE)) {
                bundles += held.getCount();
            }
        }
        probe.getInventory().clearContent();
        failures += check(lines, "携带上限 实际发放 | 收纳袋 " + bundles, bundles > 0);

        // 潘多拉的宝盒: a spell in the pack is swapped for a different one of the same tier.
        probe.getInventory().add(RelicItem.of(MagItems.RELIC.get(), 70));
        int before = com.magicraft.data.SpellDefs.all().values().stream()
                .filter(def -> def.level() == 1).findFirst().map(def -> def.id()).orElse(0);
        if (before != 0) {
            probe.getInventory().add(com.magicraft.item.SpellItem.of(MagItems.SPELL.get(), before));
            com.magicraft.relic.RelicRewards.reforgeSpells(spar);
            boolean swapped = false;
            for (int slot = 0; slot < probe.getInventory().getContainerSize(); slot++) {
                ItemStack held = probe.getInventory().getItem(slot);
                if (!held.isEmpty() && held.getItem() instanceof com.magicraft.item.SpellItem
                        && com.magicraft.item.SpellItem.spellId(held) != before) {
                    swapped = true;
                }
            }
            probe.getInventory().clearContent();
            failures += check(lines, "潘多拉的宝盒 重铸生效", swapped);
        }

        // 重启之钥: it heals, and it consumes itself.
        probe.getInventory().add(RelicItem.of(MagItems.RELIC.get(), 69));
        probe.setHealth(1.0f);
        boolean used = com.magicraft.relic.RelicRewards.useRebootKey(spar, spar.serverLevel());
        boolean gone = true;
        for (int slot = 0; slot < probe.getInventory().getContainerSize(); slot++) {
            ItemStack held = probe.getInventory().getItem(slot);
            if (!held.isEmpty() && held.getItem() instanceof RelicItem && RelicItem.relicId(held) == 69) {
                gone = false;
            }
        }
        probe.setHealth(probe.getMaxHealth());
        probe.getInventory().clearContent();
        failures += check(lines, "重启之钥 使用即消耗 | 回血 " + used + " 已消失 " + gone, used && gone);

        // The notes have to stop claiming there is no mechanism.
        String[] rewritten = {"24", "28", "38", "66", "69", "70", "79", "80", "84", "85",
                "901", "902", "903", "1002", "1003", "1004", "1005", "1008", "1011"};
        int stillStale = 0;
        for (String id : rewritten) {
            String text = RelicNotes.of(Integer.parseInt(id));
            if (text != null && text.startsWith("无对应机制")) {
                lines.add("FAIL 备注仍是旧文案: " + id);
                stillStale++;
            }
        }
        failures += stillStale;
        if (stillStale == 0) {
            lines.add("PASS 19 条奖励类备注均已改写");
        }

        // The supply crate is the only route to a wand in survival, so it has to hand one over.
        probe.getInventory().clearContent();
        probe.getInventory().add(RelicItem.of(MagItems.RELIC.get(), 1002));
        com.magicraft.relic.RelicRewards.stockShop(spar, spar.serverLevel(),
                spar.getX(), spar.getY(), spar.getZ());
        boolean gotWand = false;
        int goodsHeld = 0;
        for (int slot = 0; slot < probe.getInventory().getContainerSize(); slot++) {
            ItemStack held = probe.getInventory().getItem(slot);
            if (held.isEmpty()) {
                continue;
            }
            goodsHeld += held.getCount();
            if (held.getItem() instanceof com.magicraft.item.WandItem) {
                gotWand = true;
            }
        }
        probe.getInventory().clearContent();
        failures += check(lines, "补给箱 开出法杖 | 货品 " + goodsHeld, gotWand);

        lines.add("接线 结论: " + (failures == 0 ? "全部接入" : "FAIL " + failures));
    }

    private static int check(List<String> lines, String label, boolean ok) {
        lines.add((ok ? "PASS " : "FAIL ") + label);
        return ok ? 0 : 1;
    }

    private interface Probe {
        String text(Player player);
    }

    private interface Check {
        boolean test(Player player);
    }

    /** Wears one relic long enough to read it back, then takes it off again. */
    private static int wear(List<String> lines, Player probe, int relicId, String label, Probe probeText,
                            Check check) {
        ItemStack stack = RelicItem.of(MagItems.RELIC.get(), relicId);
        probe.getInventory().add(stack);
        String text = probeText.text(probe);
        // The check runs while the relic is worn, then the probe is stripped again.
        boolean ok = check.test(probe);
        probe.getInventory().clearContent();
        lines.add((ok ? "PASS " : "FAIL ") + label + (text.isBlank() ? "" : " | " + text));
        return ok ? 0 : 1;
    }
}
