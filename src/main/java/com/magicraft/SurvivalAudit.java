package com.magicraft;

import com.magicraft.data.RelicDefs;
import com.magicraft.data.SpellDefs;
import com.magicraft.data.WandDefs;
import com.magicraft.registry.MagBlocks;
import com.magicraft.registry.MagRecipes;
import net.minecraft.core.Registry;
import net.minecraft.core.registries.BuiltInRegistries;
import net.minecraft.core.registries.Registries;
import net.minecraft.resources.ResourceKey;
import net.minecraft.resources.ResourceLocation;
import net.minecraft.server.MinecraftServer;
import net.minecraft.tags.TagKey;
import net.minecraft.world.item.crafting.RecipeHolder;
import net.minecraft.world.item.crafting.RecipeType;
import net.minecraft.world.level.block.Block;
import net.minecraft.world.level.levelgen.placement.PlacedFeature;
import net.neoforged.neoforge.registries.NeoForgeRegistries;

import java.util.ArrayList;
import java.util.List;

/**
 * Answers "can a survival player reach all of this?" from inside a running server.
 *
 * <p>Every piece of the survival route lives in data files, and a data pack that fails to parse
 * silently drops content: a misspelled loot table just means an ore that yields nothing. Nothing
 * short of asking the loaded registries can prove the chain is intact, so this walk reports, for
 * each link, whether it is actually present in the server that is running.</p>
 *
 * <p>Written into the audit file by {@link RelicAudit} so the same run that dumps the tables also
 * records whether those tables can be played.</p>
 */
final class SurvivalAudit {

    private SurvivalAudit() {}

    static void append(MinecraftServer server, List<String> lines) {
        List<String> failures = new ArrayList<>();
        lines.add("== 生存可得性 ==");

        // The ore is the floor of the economy: without it no crystal ever drops.
        block(lines, failures, "spell_crystal_ore");
        block(lines, failures, "deepslate_spell_crystal_ore");
        block(lines, failures, "spell_crystal_block");
        item(lines, failures, "spell_crystal");
        item(lines, failures, "spell_essence");
        item(lines, failures, "wand");
        item(lines, failures, "spell");
        item(lines, failures, "relic");

        // Worldgen: the placed feature (which names the configured one) and the biome hook that
        // installs it. A configured feature that nothing places is dead content.
        placed(lines, failures, server, "spell_crystal_ore");
        biomeModifier(lines, failures, server, "add_spell_crystal_ore");

        // Ore drops and the storage block. A missing table here is the quiet failure mode.
        loot(lines, failures, server, "blocks/spell_crystal_ore");
        loot(lines, failures, server, "blocks/deepslate_spell_crystal_ore");
        loot(lines, failures, server, "blocks/spell_crystal_block");

        // Mining speed and the iron-pickaxe gate both come from tags.
        tag(lines, failures, server, "minecraft:mineable/pickaxe", MagBlocks.SPELL_CRYSTAL_ORE.get());
        tag(lines, failures, server, "minecraft:mineable/pickaxe", MagBlocks.DEEPSLATE_SPELL_CRYSTAL_ORE.get());
        tag(lines, failures, server, "minecraft:needs_iron_tool", MagBlocks.SPELL_CRYSTAL_ORE.get());

        // The two routes from raw materials to castable magic, by serializer.
        serializer(lines, failures, server, MagRecipes.SPELL_CRAFT.get());
        serializer(lines, failures, server, MagRecipes.WAND_SOCKET.get());
        relicDrop(lines, failures, server);

        lines.add(String.format("法术 %d / 法杖 %d / 遗物 %d", SpellDefs.all().size(),
                WandDefs.all().size(), RelicDefs.all().size()));
        lines.add(failures.isEmpty()
                ? "结论: 全部可得 (FAIL 0)"
                : "结论: FAIL " + failures.size() + " 项 -> " + String.join(", ", failures));
    }

    private static void block(List<String> lines, List<String> failures, String path) {
        ResourceLocation id = MagicraftMod.id(path);
        boolean ok = BuiltInRegistries.BLOCK.containsKey(id);
        lines.add((ok ? "PASS " : "FAIL ") + "方块 " + id);
        if (!ok) {
            failures.add(id.toString());
        }
    }

    private static void item(List<String> lines, List<String> failures, String path) {
        ResourceLocation id = MagicraftMod.id(path);
        boolean ok = BuiltInRegistries.ITEM.containsKey(id);
        lines.add((ok ? "PASS " : "FAIL ") + "物品 " + id);
        if (!ok) {
            failures.add(id.toString());
        }
    }

    private static void placed(List<String> lines, List<String> failures, MinecraftServer server, String path) {
        ResourceLocation id = MagicraftMod.id(path);
        boolean ok;
        try {
            Registry<PlacedFeature> placed = server.registryAccess().lookupOrThrow(Registries.PLACED_FEATURE);
            ok = placed.containsKey(ResourceKey.create(Registries.PLACED_FEATURE, id))
                    && server.registryAccess().lookupOrThrow(Registries.CONFIGURED_FEATURE)
                            .get(ResourceKey.create(Registries.CONFIGURED_FEATURE, id)).isPresent();
        } catch (RuntimeException e) {
            ok = false;
        }
        lines.add((ok ? "PASS " : "FAIL ") + "世界生成 " + id);
        if (!ok) {
            failures.add(id.toString());
        }
    }

    private static void biomeModifier(List<String> lines, List<String> failures, MinecraftServer server, String path) {
        ResourceLocation id = MagicraftMod.id(path);
        boolean ok;
        try {
            ok = server.registryAccess().lookupOrThrow(NeoForgeRegistries.Keys.BIOME_MODIFIERS)
                    .get(ResourceKey.create(NeoForgeRegistries.Keys.BIOME_MODIFIERS, id)).isPresent();
        } catch (RuntimeException e) {
            ok = false;
        }
        lines.add((ok ? "PASS " : "FAIL ") + "生物群系修饰器 " + id);
        if (!ok) {
            failures.add(id.toString());
        }
    }

    private static void loot(List<String> lines, List<String> failures, MinecraftServer server, String path) {
        ResourceLocation id = MagicraftMod.id(path);
        boolean ok;
        try {
            ok = server.reloadableRegistries().getKeys(Registries.LOOT_TABLE).contains(id);
        } catch (RuntimeException e) {
            ok = false;
        }
        lines.add((ok ? "PASS " : "FAIL ") + "战利品表 " + id);
        if (!ok) {
            failures.add(id.toString());
        }
    }

    private static void tag(List<String> lines, List<String> failures, MinecraftServer server, String tagId, Block block) {
        TagKey<Block> tag = TagKey.create(Registries.BLOCK, ResourceLocation.parse(tagId));
        boolean ok;
        try {
            ok = server.registryAccess().lookupOrThrow(Registries.BLOCK).get(tag)
                    .map(holders -> holders.stream().anyMatch(h -> h.value() == block))
                    .orElse(false);
        } catch (RuntimeException e) {
            ok = false;
        }
        lines.add((ok ? "PASS " : "FAIL ") + "标签 " + tagId + " ∋ " + BuiltInRegistries.BLOCK.getKey(block));
        if (!ok) {
            failures.add(tagId);
        }
    }

    /**
     * Proves the relic drop hook works, end to end, by running it.
     *
     * <p>NeoForge keeps its loot modifier list in a private static, so the only honest test is to
     * run a real loot query: build the context a killed zombie would produce, let the modifiers
     * apply, and look for a relic in the result. A parsed-but-unregistered modifier and a
     * mis-registered one look identical from the outside; this tells them apart.</p>
     */
    private static void relicDrop(List<String> lines, List<String> failures, MinecraftServer server) {
        int hits = 0;
        String error = null;
        net.minecraft.resources.ResourceKey<net.minecraft.world.level.storage.loot.LootTable> zombieTable =
                net.minecraft.world.entity.EntityType.ZOMBIE.getDefaultLootTable().orElse(null);
        try {
            if (zombieTable == null) {
                throw new IllegalStateException("zombie has no loot table");
            }
            net.minecraft.server.level.ServerLevel level = server.overworld();
            for (int attempt = 0; attempt < 400 && hits == 0; attempt++) {
                net.minecraft.world.entity.player.Player player =
                        net.neoforged.neoforge.common.util.FakePlayerFactory.getMinecraft(level);
                net.minecraft.world.entity.LivingEntity victim =
                        net.minecraft.world.entity.EntityType.ZOMBIE.create(level, net.minecraft.world.entity.EntitySpawnReason.COMMAND);
                if (victim == null) {
                    break;
                }
                victim.setPos(player.getX(), player.getY(), player.getZ());
                net.minecraft.world.damagesource.DamageSource source =
                        level.damageSources().playerAttack(player);
                net.minecraft.world.level.storage.loot.LootParams params =
                        new net.minecraft.world.level.storage.loot.LootParams.Builder(level)
                                .withParameter(net.minecraft.world.level.storage.loot.parameters.LootContextParams.THIS_ENTITY, victim)
                                .withParameter(net.minecraft.world.level.storage.loot.parameters.LootContextParams.ORIGIN, victim.position())
                                .withParameter(net.minecraft.world.level.storage.loot.parameters.LootContextParams.DAMAGE_SOURCE, source)
                                .withOptionalParameter(net.minecraft.world.level.storage.loot.parameters.LootContextParams.ATTACKING_ENTITY, player)
                                .withOptionalParameter(net.minecraft.world.level.storage.loot.parameters.LootContextParams.LAST_DAMAGE_PLAYER, player)
                                .withLuck(0.0f)
                                .create(net.minecraft.world.level.storage.loot.parameters.LootContextParamSets.ENTITY);
                net.minecraft.world.level.storage.loot.LootContext context = new net.minecraft.world.level.storage.loot.LootContext.Builder(params)
                        .withOptionalRandomSource(net.minecraft.util.RandomSource.create(attempt))
                        .create(java.util.Optional.empty());
                it.unimi.dsi.fastutil.objects.ObjectArrayList<net.minecraft.world.item.ItemStack> loot =
                        it.unimi.dsi.fastutil.objects.ObjectArrayList.of();
                server.reloadableRegistries().getLootTable(zombieTable)
                        .getRandomItemsRaw(context, loot::add);
                loot = net.neoforged.neoforge.common.CommonHooks.modifyLoot(zombieTable.location(), loot, context);
                for (net.minecraft.world.item.ItemStack stack : loot) {
                    if (stack.getItem() instanceof com.magicraft.item.RelicItem) {
                        hits++;
                    }
                }
            }
        } catch (RuntimeException e) {
            error = e.getClass().getSimpleName() + ": " + e.getMessage();
        }
        boolean ok = hits > 0 && error == null;
        lines.add((ok ? "PASS " : "FAIL ") + "遗物战利品注入 (模拟击杀 x400 命中 " + hits + ")" + (error == null ? "" : " 错误: " + error));
        if (!ok) {
            failures.add("loot:relic_drop");
        }
    }

    /** Counts loaded recipes of one serializer; a custom type exists only if its json parsed. */    private static void serializer(List<String> lines, List<String> failures, MinecraftServer server,
                                   net.minecraft.world.item.crafting.RecipeSerializer<?> serializer) {
        long count = 0;
        for (RecipeHolder<?> holder : server.getRecipeManager().getRecipes()) {
            if (holder.value().getType() == RecipeType.CRAFTING && holder.value().getSerializer() == serializer) {
                count++;
            }
        }
        lines.add("配方 " + BuiltInRegistries.RECIPE_SERIALIZER.getKey(serializer) + " x" + count);
        if (count == 0) {
            failures.add("recipe:" + BuiltInRegistries.RECIPE_SERIALIZER.getKey(serializer));
        }
    }
}
