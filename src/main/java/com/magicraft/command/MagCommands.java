package com.magicraft.command;

import com.magicraft.MagicraftMod;
import com.magicraft.data.RelicDef;
import com.magicraft.data.RelicDefs;
import com.magicraft.data.SpellDef;
import com.magicraft.data.SpellDefs;
import com.magicraft.data.WandDef;
import com.magicraft.data.WandDefs;
import com.magicraft.entity.MagicSummon;
import com.magicraft.item.RelicItem;
import com.magicraft.item.SpellItem;
import com.magicraft.item.WandItem;
import com.magicraft.registry.MagEntities;
import com.magicraft.registry.MagItems;
import com.magicraft.relic.RelicState;
import com.magicraft.wand.RelicMana;
import com.mojang.brigadier.arguments.IntegerArgumentType;
import com.mojang.brigadier.builder.LiteralArgumentBuilder;
import net.minecraft.ChatFormatting;
import net.minecraft.commands.CommandSourceStack;
import net.minecraft.commands.Commands;
import net.minecraft.commands.arguments.EntityArgument;
import net.minecraft.network.chat.Component;
import net.minecraft.server.level.ServerLevel;
import net.minecraft.server.level.ServerPlayer;
import net.minecraft.world.entity.EntitySpawnReason;
import net.minecraft.world.entity.Relative;
import net.minecraft.world.item.ItemStack;
import net.minecraft.world.phys.Vec3;
import net.neoforged.bus.api.SubscribeEvent;
import net.neoforged.fml.common.EventBusSubscriber;
import net.neoforged.neoforge.event.RegisterCommandsEvent;

import java.util.ArrayList;
import java.util.List;
import java.util.Set;

/**
 * Debug commands for building a Magicraft loadout without hunting through the creative tab.
 *
 * <p>{@code /magicraft} hands out spells, wands and relics by their source-game ids, lists what each
 * table holds, and prints or edits the relic state (mana, gold, keys) so a relic can be tested in
 * the state it needs.</p>
 */
@EventBusSubscriber(modid = MagicraftMod.MOD_ID)
public final class MagCommands {

    private MagCommands() {}

    @SubscribeEvent
    public static void register(RegisterCommandsEvent event) {
        event.getDispatcher().register(root());
    }

    private static LiteralArgumentBuilder<CommandSourceStack> root() {
        return Commands.literal("magicraft")
                .requires(source -> source.hasPermission(0))
                .then(Commands.literal("spell")
                        .then(Commands.literal("all").executes(ctx -> {
                            ServerPlayer player = ctx.getSource().getPlayerOrException();
                            for (int id : SpellDefs.all().keySet()) {
                                give(player, SpellItem.of(MagItems.SPELL.get(), id));
                            }
                            ctx.getSource().sendSuccess(() -> Component.literal(
                                    "已给予全部法术 (" + SpellDefs.all().size() + " 个)"), false);
                            return SpellDefs.all().size();
                        }))
                        .then(Commands.argument("id", IntegerArgumentType.integer(1))
                                .executes(ctx -> {
                                    ServerPlayer player = ctx.getSource().getPlayerOrException();
                                    int id = IntegerArgumentType.getInteger(ctx, "id");
                                    SpellDef def = SpellDefs.get(id);
                                    if (def == null) {
                                        ctx.getSource().sendFailure(Component.literal("没有这个法术: " + id));
                                        return 0;
                                    }
                                    give(player, SpellItem.of(MagItems.SPELL.get(), id));
                                    ctx.getSource().sendSuccess(() -> Component.literal("已给予 " + def.nameZh()), false);
                                    return 1;
                                })
                                .then(Commands.literal("level")
                                        .then(Commands.argument("level", IntegerArgumentType.integer(1, 9))
                                                .executes(ctx -> {
                                                    ServerPlayer player = ctx.getSource().getPlayerOrException();
                                                    int id = IntegerArgumentType.getInteger(ctx, "id");
                                                    int level = IntegerArgumentType.getInteger(ctx, "level");
                                                    int picked = pickLevel(id, level);
                                                    if (picked == 0) {
                                                        ctx.getSource().sendFailure(Component.literal(
                                                                "这个法术没有该等级: " + id + " Lv" + level));
                                                        return 0;
                                                    }
                                                    give(player, SpellItem.of(MagItems.SPELL.get(), picked));
                                                    SpellDef def = SpellDefs.get(picked);
                                                    ctx.getSource().sendSuccess(() -> Component.literal(
                                                            "已给予 " + def.nameZh() + " Lv" + def.level()), false);
                                                    return 1;
                                                })))))
                .then(Commands.literal("wand")
                        .then(Commands.argument("id", IntegerArgumentType.integer(1))
                                .executes(ctx -> {
                                    ServerPlayer player = ctx.getSource().getPlayerOrException();
                                    int id = IntegerArgumentType.getInteger(ctx, "id");
                                    WandDef def = WandDefs.get(id);
                                    if (def == null) {
                                        ctx.getSource().sendFailure(Component.literal("没有这个法杖: " + id));
                                        return 0;
                                    }
                                    give(player, WandItem.create(MagItems.WAND.get(), id));
                                    ctx.getSource().sendSuccess(() -> Component.literal(
                                            "已给予 " + def.nameZh() + "（" + def.slotCount() + " 格）"), false);
                                    return 1;
                                }))
                        .then(Commands.literal("list").executes(ctx -> {
                            CommandSourceStack source = ctx.getSource();
                            List<String> names = new ArrayList<>();
                            for (WandDef def : WandDefs.all().values()) {
                                names.add(def.id() + "=" + def.nameZh());
                            }
                            source.sendSuccess(() -> Component.literal(String.join(", ", names))
                                    .withStyle(ChatFormatting.GRAY), false);
                            return names.size();
                        })))
                .then(Commands.literal("relic")
                        .then(Commands.literal("all").executes(ctx -> {
                            ServerPlayer player = ctx.getSource().getPlayerOrException();
                            for (int id : RelicDefs.all().keySet()) {
                                give(player, RelicItem.of(MagItems.RELIC.get(), id));
                            }
                            ctx.getSource().sendSuccess(() -> Component.literal(
                                    "已给予全部遗物 (" + RelicDefs.all().size() + " 个)"), false);
                            return RelicDefs.all().size();
                        }))
                        .then(Commands.literal("list").executes(ctx -> {
                            List<String> names = new ArrayList<>();
                            for (RelicDef def : RelicDefs.all().values()) {
                                names.add(def.id() + "=" + def.nameZh());
                            }
                            ctx.getSource().sendSuccess(() -> Component.literal(String.join(", ", names))
                                    .withStyle(ChatFormatting.GRAY), false);
                            return names.size();
                        }))
                        .then(Commands.argument("id", IntegerArgumentType.integer(1))
                                .executes(ctx -> {
                                    ServerPlayer player = ctx.getSource().getPlayerOrException();
                                    int id = IntegerArgumentType.getInteger(ctx, "id");
                                    RelicDef def = RelicDefs.get(id);
                                    if (def == null) {
                                        ctx.getSource().sendFailure(Component.literal("没有这个遗物: " + id));
                                        return 0;
                                    }
                                    give(player, RelicItem.of(MagItems.RELIC.get(), id));
                                    ctx.getSource().sendSuccess(() -> Component.literal("已给予 " + def.nameZh()), false);
                                    return 1;
                                })))
                .then(Commands.literal("summon")
                        .executes(ctx -> summon(ctx.getSource().getPlayerOrException(), 0))
                        // Back-off for photographing the gallery: the client cannot move its own
                        // camera (it ignores posted keys), so the server parks the player first.
                        .then(Commands.literal("stage")
                                .executes(ctx -> stage(ctx.getSource().getPlayerOrException())))
                        // "0" is accepted as well as the bare command: a launch flag that carries a
                        // kind number should not have to special-case its own all-seven value.
                        .then(Commands.literal("0")
                                .executes(ctx -> summon(ctx.getSource().getPlayerOrException(), 0)))
                        .then(Commands.argument("kind", IntegerArgumentType.integer(1, 7))
                                .executes(ctx -> summon(ctx.getSource().getPlayerOrException(),
                                        IntegerArgumentType.getInteger(ctx, "kind")))))
                .then(Commands.literal("state")
                        .executes(ctx -> {
                            ServerPlayer player = ctx.getSource().getPlayerOrException();
                            RelicState state = RelicState.of(player);
                            ctx.getSource().sendSuccess(() -> Component.literal(String.format(
                                    "护盾 %.1f  金币 %d  钥匙 %d  沙漏 %d  受伤加速 %d",
                                    state.shield(), state.gold(), state.keys(),
                                    state.hourglassCharges(), state.dashTicks())), false);
                            return 1;
                        })
                        .then(Commands.literal("gold")
                                .then(Commands.argument("amount", IntegerArgumentType.integer(0, 1_000_000))
                                        .executes(ctx -> {
                                            ServerPlayer player = ctx.getSource().getPlayerOrException();
                                            int amount = IntegerArgumentType.getInteger(ctx, "amount");
                                            RelicState.of(player).setGold(amount);
                                            ctx.getSource().sendSuccess(() -> Component.literal(
                                                    "金币设为 " + amount), false);
                                            return amount;
                                        })))
                        .then(Commands.literal("keys")
                                .then(Commands.argument("amount", IntegerArgumentType.integer(0, 1000))
                                        .executes(ctx -> {
                                            ServerPlayer player = ctx.getSource().getPlayerOrException();
                                            int amount = IntegerArgumentType.getInteger(ctx, "amount");
                                            RelicState.of(player).setKeys(amount);
                                            ctx.getSource().sendSuccess(() -> Component.literal(
                                                    "钥匙设为 " + amount), false);
                                            return amount;
                                        })))
                        .then(Commands.literal("shield")
                                .then(Commands.argument("amount", IntegerArgumentType.integer(0, 1000))
                                        .executes(ctx -> {
                                            ServerPlayer player = ctx.getSource().getPlayerOrException();
                                            int amount = IntegerArgumentType.getInteger(ctx, "amount");
                                            RelicState.of(player).setShield(amount);
                                            ctx.getSource().sendSuccess(() -> Component.literal(
                                                    "护盾设为 " + amount), false);
                                            return amount;
                                        }))))
                .then(Commands.literal("mana")
                        .executes(ctx -> {
                            ServerPlayer player = ctx.getSource().getPlayerOrException();
                            ItemStack wand = player.getMainHandItem();
                            if (!(wand.getItem() instanceof WandItem)) {
                                ctx.getSource().sendFailure(Component.literal("手上没有法杖"));
                                return 0;
                            }
                            float cap = RelicMana.maxMana(player, WandItem.wandDef(wand));
                            RelicMana.grant(player, cap);
                            ctx.getSource().sendSuccess(() -> Component.literal("魔力已充满"), false);
                            return 1;
                        })
                        .then(Commands.argument("amount", IntegerArgumentType.integer(1, 100000))
                                .executes(ctx -> {
                                    ServerPlayer player = ctx.getSource().getPlayerOrException();
                                    int amount = IntegerArgumentType.getInteger(ctx, "amount");
                                    RelicMana.grant(player, amount);
                                    ctx.getSource().sendSuccess(() -> Component.literal(
                                            "回复魔力 " + amount), false);
                                    return amount;
                                })))
                .then(Commands.literal("who")
                        .then(Commands.argument("target", EntityArgument.player())
                                .executes(ctx -> {
                                    ServerPlayer target = EntityArgument.getPlayer(ctx, "target");
                                    RelicState state = RelicState.of(target);
                                    ctx.getSource().sendSuccess(() -> Component.literal(target.getName().getString()
                                            + ": 护盾 " + state.shield() + " 金币 " + state.gold()
                                            + " 钥匙 " + state.keys()), false);
                                    return 1;
                                })));
    }

    /**
     * Conjures one summon beside the player, bypassing the wand.
     *
     * <p>Every summon rig lives on a wand slot, so looking at one without a wand in hand is hard.
     * This drops the creature straight into the world so a rig, its scale and its rest height can
     * be judged from every side. Kind 0 means "all seven", lined up as a two-row gallery in front
     * of the player: a single row wide enough for seven would run off both edges of a 70 degree
     * field of view at any distance close enough to judge a rig's face.</p>
     */
    private static int summon(ServerPlayer player, int kind) {
        int first = kind == 0 ? 1 : kind;
        int last = kind == 0 ? 7 : kind;
        ServerLevel level = (ServerLevel) player.level();
        Vec3 look = player.getLookAngle();
        // Flattened, so a player looking at their feet still gets the gallery laid out ahead of
        // them rather than growing out of the ground underneath.
        Vec3 ahead = new Vec3(look.x, 0.0, look.z).normalize();
        Vec3 side = new Vec3(-ahead.z, 0.0, ahead.x);
        int made = 0;
        for (int family = first; family <= last; family++) {
            SpellDef def = SpellDefs.get(20000 + family * 10 + 1);
            MagicSummon minion = MagEntities.MAGIC_SUMMON.get().create(level, EntitySpawnReason.COMMAND);
            if (def == null || minion == null) {
                continue;
            }
            Vec3 at;
            if (kind == 0) {
                // Four in the front row, three behind them, using 2.6 blocks per column. Nine
                // blocks out that spans about eight blocks, which fits inside the 60 degree frame
                // at the client's 854 px width while leaving a clear gap between rigs.
                int slot = family - 1;
                double column = (slot % 4) - 1.5;
                double row = slot / 4;
                at = player.position()
                        .add(ahead.scale(9.0 + row * 4.5))
                        .add(side.scale(column * 2.6));
            } else {
                at = player.position().add(ahead.scale(3.0));
            }
            minion.moveTo(at.x, at.y, at.z, player.getYRot() + 180.0f, 0.0f);
            minion.configure(def, 1.0f, player);
            level.addFreshEntity(minion);
            made++;
        }
        int total = made;
        player.displayClientMessage(Component.literal("召唤 " + total + " 个 (kind "
                + first + ".." + last + ")"), false);
        return made;
    }

    /**
     * Parks the player at the spot the gallery is photographed from.
     *
     * <p>The client cannot turn its own camera during an automated run — keys posted to the window
     * are ignored — so the viewpoint is set here instead, one teleport that also sets the pitch.
     * The gallery is laid out from this same spot, so a baseline shot of the empty view and a shot
     * of the summons differ only by the creatures.</p>
     */
    private static int stage(ServerPlayer player) {
        ServerLevel level = (ServerLevel) player.level();
        Vec3 look = player.getLookAngle();
        Vec3 ahead = new Vec3(look.x, 0.0, look.z).normalize();
        double x = player.getX() - ahead.x * 4.5;
        double z = player.getZ() - ahead.z * 4.5;
        // The height stays put: an elevated player spawns a floating gallery, since the summon
        // places every rig at the player's own feet.
        double y = player.getY();
        player.teleportTo(level, x, y, z, Set.of(), player.getYRot(), 6.0f, false);
        player.displayClientMessage(Component.literal(String.format("机位 %.2f %.2f %.2f", x,
                y, z)), false);
        return 1;
    }

    /** Finds the spell row with the wanted base id and level, since each level is its own row. */
    private static int pickLevel(int baseId, int level) {
        SpellDef direct = SpellDefs.get(baseId);
        if (direct != null && direct.level() == level) {
            return baseId;
        }
        for (SpellDef def : SpellDefs.all().values()) {
            if (def.level() == level && def.nameZh().equals(direct == null ? "" : direct.nameZh())) {
                return def.id();
            }
        }
        return 0;
    }

    private static void give(ServerPlayer player, ItemStack stack) {
        if (!player.getInventory().add(stack)) {
            player.drop(stack, false);
        }
    }
}
