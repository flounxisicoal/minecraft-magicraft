package com.magicraft.item;

import com.magicraft.data.SpellDefs;
import com.magicraft.data.WandDef;
import com.magicraft.data.WandDefs;
import com.magicraft.registry.MagComponents;
import com.magicraft.spell.SpellCaster;
import com.magicraft.wand.WandData;
import net.minecraft.ChatFormatting;
import net.minecraft.network.chat.Component;
import net.minecraft.server.level.ServerLevel;
import net.minecraft.sounds.SoundEvents;
import net.minecraft.world.InteractionHand;
import net.minecraft.world.InteractionResult;
import net.minecraft.world.entity.LivingEntity;
import net.minecraft.world.entity.player.Player;
import net.minecraft.world.item.Item;
import net.minecraft.world.item.ItemStack;
import net.minecraft.world.item.TooltipFlag;
import net.minecraft.world.item.component.CustomModelData;
import net.minecraft.core.component.DataComponents;
import net.minecraft.world.level.Level;
import net.minecraft.world.phys.Vec3;

import java.util.List;

/**
 * A Magicraft wand: right click fires, holding down keeps firing, and every wand keeps its own
 * mana tank plus fire delay inside its item component.
 */
public class WandItem extends Item {

    public WandItem(Properties properties) {
        super(properties);
    }

    /** Builds a fresh wand from the definition table. */
    public static ItemStack create(Item item, int wandId) {
        WandDef def = WandDefs.get(wandId);
        if (def == null) {
            def = WandDefs.get(1);
        }
        ItemStack stack = new ItemStack(item);
        stack.set(MagComponents.WAND_ID.get(), def.id());
        stack.set(MagComponents.WAND_DATA.get(), startingData(def));
        stack.set(DataComponents.CUSTOM_MODEL_DATA, new CustomModelData(modelIndex(def)));
        return stack;
    }

    /**
     * Which wand sprite this wand uses.
     *
     * <p>{@code wand.json} carries one override per wand id, generated from the wand's own name and
     * tier, so the selector is the id. It used to fold the id into 1..8 because only eight shared
     * sprites existed, which left a hundred and fifty wands wearing eight pictures.</p>
     */
    public static int modelIndex(WandDef def) {
        return Math.max(1, def.id());
    }

    public static WandDef wandDef(ItemStack stack) {
        Integer id = stack.get(MagComponents.WAND_ID.get());
        WandDef def = id == null ? null : WandDefs.get(id);
        return def == null ? WandDefs.get(1) : def;
    }

    private static WandData startingData(WandDef def) {
        int slots = Math.max(1, def.slotCount());
        int[] start = parseSlots(def.startSpells(), slots);
        java.util.List<Integer> list = new java.util.ArrayList<>(slots);
        for (int value : start) {
            list.add(value);
        }
        return new WandData(list, def.maxMana(), 0);
    }

    /**
     * Reads a wand's built-in spells.
     *
     * <p>The source table stores them as space separated {@code spellId:slot} pairs, so
     * {@code "30121:0 10161:3"} means spell 30121 in slot 0 and spell 10161 in slot 3. Older data
     * used a plain comma separated id list, so a bare integer still lands in the next free slot.</p>
     */
    private static int[] parseSlots(String raw, int slots) {
        int[] out = new int[slots];
        if (raw == null || raw.isEmpty()) {
            return out;
        }
        String trimmed = raw.trim();
        // A pure number list (no ':' anywhere) is the legacy positional form.
        if (!trimmed.contains(":") && trimmed.contains(",")) {
            String[] parts = trimmed.split(",");
            for (int i = 0; i < slots && i < parts.length; i++) {
                out[i] = parseInt(parts[i].trim());
            }
            return out;
        }
        int next = 0;
        for (String token : trimmed.split("[\\s,]+")) {
            if (token.isEmpty()) {
                continue;
            }
            int colon = token.indexOf(':');
            int id;
            int slot;
            try {
                if (colon < 0) {
                    id = Integer.parseInt(token);
                    slot = next++;
                } else {
                    id = Integer.parseInt(token.substring(0, colon).trim());
                    slot = Integer.parseInt(token.substring(colon + 1).trim());
                }
            } catch (NumberFormatException ignored) {
                continue;
            }
            if (slot < 0 || slot >= slots) {
                continue;
            }
            out[slot] = Math.max(0, id);
        }
        return out;
    }

    private static int parseInt(String text) {
        try {
            return Integer.parseInt(text);
        } catch (NumberFormatException ignored) {
            return 0;
        }
    }

    @Override
    public InteractionResult use(Level level, Player player, InteractionHand hand) {
        ItemStack stack = player.getItemInHand(hand);
        if (player.isShiftKeyDown()) {
            // Sneaking opens the wand's assembly view instead of firing.
            if (level instanceof ServerLevel server && player instanceof net.minecraft.server.level.ServerPlayer serverPlayer) {
                int index = findInventoryIndex(player, stack);
                if (index >= 0) {
                    com.magicraft.wand.WandMenu.open(serverPlayer, index);
                }
            }
            return InteractionResult.SUCCESS;
        }
        if (!(level instanceof ServerLevel server)) {
            return InteractionResult.SUCCESS;
        }
        fire(server, player, stack);
        // The cast flick. A wand is not a bow, so nothing about the use pose should raise it; it just
        // needs the arm to move on the tick a spell leaves. The held model reads attack strength for
        // its swing, so this drives the same animation a weapon swing would.
        player.swing(hand, true);
        player.startUsingItem(hand);
        return InteractionResult.CONSUME;
    }

    /** Inventory slot holding this exact stack, used to hand the menu the wand it edits. */
    private static int findInventoryIndex(Player player, ItemStack stack) {
        for (int i = 0; i < player.getInventory().getContainerSize(); i++) {
            if (player.getInventory().getItem(i) == stack) {
                return i;
            }
        }
        return -1;
    }

    /** Widens the spell list when a socket relic (钻孔器, 魔法枷锁) pushed the wand's capacity up. */
    private static WandData grown(WandData data, int slots) {
        if (data.slotCount() >= slots) {
            return data;
        }
        java.util.List<Integer> list = new java.util.ArrayList<>(data.spells());
        while (list.size() < slots) {
            list.add(0);
        }
        return new WandData(list, data.mana(), data.cooldown());
    }

    @Override
    public void onUseTick(Level level, LivingEntity entity, ItemStack stack, int remaining) {
        if (!(level instanceof ServerLevel server) || !(entity instanceof Player player)) {
            return;
        }
        // Automatic weapons keep firing while the button is held.
        if (remaining % 2 == 0) {
            fire(server, player, stack);
        }
    }

    /**
     * 蓄力模式: holding the button banks casts instead of firing them.
     *
     * <p>The wand reads the banked count when the button comes back up and fires everything at once,
     * which is what turns a slow wand into a burst weapon. Charges are kept per player rather than
     * per stack because a held wand is a single stack for the whole hold.</p>
     */
    private static final java.util.Map<java.util.UUID, int[]> BANKED = new java.util.concurrent.ConcurrentHashMap<>();
    private static final java.util.Map<java.util.UUID, Long> BANKED_TICK = new java.util.concurrent.ConcurrentHashMap<>();

    private static void fire(ServerLevel level, Player player, ItemStack stack) {
        WandDef def = wandDef(stack);
        WandData data = stack.getOrDefault(MagComponents.WAND_DATA.get(), WandData.empty(def.slotCount(), def.maxMana()));
        com.magicraft.spell.PassiveSet passives = com.magicraft.spell.PassiveSet.of(data.spells());
        // 悬浮球: with the orb slotted the wand stops casting and instead keeps an orb circling the
        // caster, which bills the wand once a second for as long as it stays out.
        com.magicraft.data.SpellDef orb = passives.sacrificeBall();
        if (orb != null) {
            summonOrb(level, player, stack, def, data, orb);
            return;
        }
        if (passives.chargeCapacity() > 0) {
            bankCharge(player, passives);
            return;
        }
        if (data.cooldown() > 0) {
            return;
        }
        // 专注护符: standing still shortens the interval, cooldown and scatter of this cast.
        boolean standingStill = player.getDeltaMovement().horizontalDistanceSqr() < 1.0E-4
                && player.onGround();
        Vec3 aim = player.getLookAngle();
        // 冷却剂 cuts every cooldown, 注能手印 shortens the volley for wands with several spells.
        int castable = 0;
        for (int spellId : data.spells()) {
            if (spellId != 0) {
                castable++;
            }
        }
        float relicCooldown = com.magicraft.relic.RelicEffects.coolantCooldownMultiplier(player)
                * com.magicraft.relic.RelicEffects.infusionCooldownMultiplier(player, castable);
        SpellCaster.CastResult result = SpellCaster.castWand(level, player, def, data, aim,
                SpellCaster.isCreative(player),
                com.magicraft.relic.RelicEffects.cooldownMultiplier(player, standingStill) * relicCooldown, true);
        if (!result.cast()) {
            if (data.mana() < 1 && !player.isCreative()) {
                player.displayClientMessage(Component.translatable("message.magicraft.no_mana")
                        .withStyle(ChatFormatting.AQUA), true);
            }
            return;
        }
        stack.set(MagComponents.WAND_DATA.get(), result.data());
        // 捕鱼叉 appends a linking harpoon to whatever this cast fired.
        com.magicraft.data.SpellDef harpoon = passives.harpoon();
        if (harpoon != null) {
            com.magicraft.spell.CrossWand.fireHarpoon(level, player, harpoon, aim,
                    def.damageCorrection() / 100.0f);
        }
        // 狴犴: the recall is its own skill on its own cooldown, so it rides the same press without
        // costing the cast — the row is meant to add a second source of damage, not replace one.
        com.magicraft.relic.BianSwords.tryRecall(level, player, stack);
        // 共鸣符文 / 广域增幅 live on the player's other wands and answer this cast.
        com.magicraft.spell.CrossWand.afterCast(level, player, stack, aim);
        // 复制手套: a second cast may fly off in a random direction.
        for (int extra = 0; extra < com.magicraft.relic.RelicEffects.replicaCopies(player); extra++) {
            SpellCaster.replicaCast(level, player, def, data, aim);
        }
    }

    /**
     * 悬浮球: keeps one orb of the wand's own mana circling the caster.
     *
     * <p>The orb is a bolt in every mechanical sense — it hits what it passes, and it carries the
     * wand's damage correction — but it is pinned to the caster and billed per second from that same
     * wand. Casting again while an orb is already out is a no-op, so holding the button cannot stack
     * free orbs.</p>
     */
    private static void summonOrb(ServerLevel level, Player player, ItemStack stack, WandDef def,
                                  WandData data, com.magicraft.data.SpellDef orb) {
        if (data.mana() <= 0.0f) {
            player.displayClientMessage(Component.translatable("message.magicraft.no_mana")
                    .withStyle(ChatFormatting.AQUA), true);
            return;
        }
        // 递归器 lets a second and third orb share the ring; without it one orb is the whole summon.
        int orbs = 1 + com.magicraft.relic.RelicEffects.extraOrbs(player);
        int live = liveOrbs(level, player);
        if (live >= orbs) {
            return;
        }
        for (int ring = live; ring < orbs; ring++) {
            com.magicraft.entity.MagicBolt bolt = new com.magicraft.entity.MagicBolt(level, player, orb.id(),
                    Math.max(1.0f, orb.mcDamage() * def.damageCorrection() / 100.0f),
                    player.getLookAngle(), 0.35);
            bolt.setOrbit(true);
            bolt.setHovering(true);
            // The orb lives as long as the mana does; the bill ends it, not a timer.
            bolt.setLifetime(20 * 60);
            bolt.bindOrbit(orb.float1(), findInventoryIndex(player, stack));
            bolt.setOrbitSlot(ring, orbs);
            level.addFreshEntity(bolt);
        }
        level.playSound(null, player.getX(), player.getY(), player.getZ(),
                SoundEvents.AMETHYST_BLOCK_CHIME, net.minecraft.sounds.SoundSource.PLAYERS, 0.6f, 0.9f);
    }

    /** How many 悬浮球 orbs the player currently has out. */
    private static int liveOrbs(ServerLevel level, Player player) {
        int found = 0;
        for (com.magicraft.entity.MagicBolt existing : level.getEntitiesOfClass(
                com.magicraft.entity.MagicBolt.class, player.getBoundingBox().inflate(6.0),
                b -> b.orbiting() && b.getOwner() == player)) {
            if (!existing.isRemoved()) {
                found++;
            }
        }
        return found;
    }

    /** Adds one charge, capped by the wand's 蓄力模式 row and paced by its interval. */
    private static void bankCharge(Player player, com.magicraft.spell.PassiveSet passives) {
        int capacity = Math.max(1, passives.chargeCapacity());
        long now = player.level().getGameTime();
        long last = BANKED_TICK.getOrDefault(player.getUUID(), Long.MIN_VALUE);
        long gap = Math.max(1, Math.round(passives.chargeInterval() * 20.0f));
        if (last != Long.MIN_VALUE && now - last < gap) {
            return;
        }
        int[] held = BANKED.computeIfAbsent(player.getUUID(), key -> new int[1]);
        if (held[0] >= capacity) {
            return;
        }
        held[0]++;
        BANKED_TICK.put(player.getUUID(), now);
        player.level().playSound(null, player.getX(), player.getY(), player.getZ(),
                SoundEvents.AMETHYST_BLOCK_CHIME, net.minecraft.sounds.SoundSource.PLAYERS,
                0.35f, 1.2f + held[0] * 0.15f);
    }

    /** Releases the bank: one cast per charge, all in the same tick. */
    private static void releaseCharges(ServerLevel level, Player player, ItemStack stack) {
        int[] held = BANKED.remove(player.getUUID());
        BANKED_TICK.remove(player.getUUID());
        int count = held == null ? 0 : held[0];
        if (count <= 0) {
            return;
        }
        WandDef def = wandDef(stack);
        WandData data = stack.getOrDefault(MagComponents.WAND_DATA.get(),
                WandData.empty(def.slotCount(), def.maxMana()));
        for (int i = 0; i < count; i++) {
            // Every charge after the first ignores the cooldown the previous one just set; the burst
            // is meant to land together, and the wand pays for it with one long cooldown afterwards.
            data = castOnce(level, player, stack, data, def, i == 0);
        }
        stack.set(MagComponents.WAND_DATA.get(), data);
    }

    /** One cast of the held wand; returns the wand data as it stands afterwards. */
    private static WandData castOnce(ServerLevel level, Player player, ItemStack stack, WandData data,
                                     WandDef def, boolean honourCooldown) {
        if (honourCooldown && data.cooldown() > 0) {
            return data;
        }
        Vec3 aim = player.getLookAngle();
        boolean standingStill = player.getDeltaMovement().horizontalDistanceSqr() < 1.0E-4 && player.onGround();
        int occupied = 0;
        for (int spellId : data.spells()) {
            if (spellId != 0) {
                occupied++;
            }
        }
        float relicCooldown = com.magicraft.relic.RelicEffects.coolantCooldownMultiplier(player)
                * com.magicraft.relic.RelicEffects.infusionCooldownMultiplier(player, occupied);
        SpellCaster.CastResult result = SpellCaster.castWand(level, player, def, data, aim,
                SpellCaster.isCreative(player),
                com.magicraft.relic.RelicEffects.cooldownMultiplier(player, standingStill) * relicCooldown,
                !honourCooldown);
        if (!result.cast()) {
            return data;
        }
        for (int extra = 0; extra < com.magicraft.relic.RelicEffects.replicaCopies(player); extra++) {
            SpellCaster.replicaCast(level, player, def, data, aim);
        }
        return result.data();
    }

    @Override
    public ItemStack finishUsingItem(ItemStack stack, Level level, LivingEntity entity) {
        ItemStack result = super.finishUsingItem(stack, level, entity);
        if (level instanceof ServerLevel server && entity instanceof Player player) {
            releaseCharges(server, player, stack);
        }
        return result;
    }

    @Override
    public boolean releaseUsing(ItemStack stack, Level level, LivingEntity entity, int remaining) {
        if (level instanceof ServerLevel server && entity instanceof Player player) {
            releaseCharges(server, player, stack);
        }
        return super.releaseUsing(stack, level, entity, remaining);
    }

    /**
     * 剑士披风: while sprinting, the held wand casts for free on a short cooldown.
     *
     * <p>The relic promises invulnerability during the sprint cast, which translates to a few ticks
     * of {@code invulnerableTime} for the caster rather than a lasting effect.</p>
     */
    private static void swordsmanCast(ServerLevel level, Player player, ItemStack stack) {
        float cooldownSeconds = com.magicraft.relic.RelicEffects.swordsmanCooldown(player);
        if (cooldownSeconds <= 0.0f || player.tickCount % Math.max(1, Math.round(cooldownSeconds * 20.0f)) != 0) {
            return;
        }
        WandDef def = wandDef(stack);
        WandData data = stack.getOrDefault(MagComponents.WAND_DATA.get(), WandData.empty(def.slotCount(), def.maxMana()));
        if (data.cooldown() > 0) {
            return;
        }
        SpellCaster.CastResult result = SpellCaster.castWand(level, player, def, data.withMana(def.maxMana()),
                player.getLookAngle(), true);
        if (!result.cast()) {
            return;
        }
        // Free cast: the mana tank keeps its old level, only the cooldown is spent.
        stack.set(MagComponents.WAND_DATA.get(), result.data().withMana(data.mana()));
        int invuln = com.magicraft.relic.RelicEffects.swordsmanInvulnTicks(player);
        player.invulnerableTime = Math.max(player.invulnerableTime, invuln);
        level.sendParticles(net.minecraft.core.particles.ParticleTypes.SWEEP_ATTACK,
                player.getX(), player.getY() + 1.0, player.getZ(), 4, 0.4, 0.3, 0.4, 0.02);
    }

    @Override
    public void inventoryTick(ItemStack stack, Level level, net.minecraft.world.entity.Entity entity, int slot, boolean selected) {
        if (!level.isClientSide) {
            WandDef def = wandDef(stack);
            WandData data = stack.get(MagComponents.WAND_DATA.get());
            if (data == null) {
                stack.set(MagComponents.WAND_DATA.get(), startingData(def));
                return;
            }
            // 梅林帽 raises the tank and 梅林法袍 the refill rate, so both caps come from the relics.
            com.magicraft.spell.PassiveSet passives = com.magicraft.spell.PassiveSet.of(data.spells());
            float cap = def.maxMana();
            float regenPerSecond = def.manaRegen();
            if (entity instanceof Player player) {
                cap = com.magicraft.wand.RelicMana.maxMana(player, def, passives);
                regenPerSecond += com.magicraft.relic.RelicEffects.manaRegenBonus(player);
                data = grown(data, com.magicraft.wand.WandSlots.slotsFor(player, def));
                if (selected && player.isSprinting() && level instanceof ServerLevel server) {
                    swordsmanCast(server, player, stack);
                }
            }
            // Passive spells live in the same slot list as castable ones and retune the wand itself:
            // 宁静之花 adds flat regen per second, 守护杖灵 multiplies it, 魔能转化仪 turns it off.
            regenPerSecond += passives.manaRegenFlat();
            regenPerSecond *= passives.manaRegenMultiplier();
            if (passives.stopsRegeneration()) {
                regenPerSecond = 0.0f;
            }
            WandData updated = data;
            if (updated.cooldown() > 0) {
                updated = updated.withCooldown(updated.cooldown() - 1);
            }
            if (updated.mana() < cap && level.getGameTime() % 10 == 0) {
                float regen = regenPerSecond / 20.0f * 10.0f;
                updated = updated.withMana(Math.min(cap, updated.mana() + regen));
            }
            if (updated.mana() > cap) {
                updated = updated.withMana(cap);
            }
            if (updated != data) {
                stack.set(MagComponents.WAND_DATA.get(), updated);
            }
        }
    }

    @Override
    public boolean isBarVisible(ItemStack stack) {
        return true;
    }

    @Override
    public int getBarWidth(ItemStack stack) {
        WandDef def = wandDef(stack);
        WandData data = stack.get(MagComponents.WAND_DATA.get());
        float mana = data == null ? 0 : data.mana();
        return Math.round(13.0f * Math.min(1.0f, mana / Math.max(1.0f, def.maxMana())));
    }

    @Override
    public int getBarColor(ItemStack stack) {
        return 0x2E9BFF;
    }

    @Override
    public Component getName(ItemStack stack) {
        return Component.literal(wandDef(stack).nameZh());
    }

    @Override
    public void appendHoverText(ItemStack stack, TooltipContext context, List<Component> lines, TooltipFlag flag) {
        WandDef def = wandDef(stack);
        WandData data = stack.get(MagComponents.WAND_DATA.get());
        lines.add(Component.literal(def.nameEn()).withStyle(ChatFormatting.DARK_GRAY));
        float mana = data == null ? def.maxMana() : data.mana();
        lines.add(Component.literal(String.format("魔力 %.0f / %.0f", mana, def.maxMana()))
                .withStyle(ChatFormatting.BLUE));
        lines.add(Component.literal(String.format("间隔 %.2fs   射速 %d   伤害 %d%%",
                def.shootInterval(), Math.max(1, def.shootCount()), Math.round(def.damageCorrection())))
                .withStyle(ChatFormatting.GRAY));
        lines.add(Component.literal("按住右键连续施法，潜行右键装配法术").withStyle(ChatFormatting.DARK_GREEN));
        if (data != null) {
            StringBuilder sb = new StringBuilder("槽位: ");
            for (int i = 0; i < data.slotCount(); i++) {
                int id = data.spellAt(i);
                if (id == 0) {
                    sb.append("[空]");
                } else {
                    var spell = SpellDefs.get(id);
                    sb.append('[').append(spell == null ? id : spell.nameZh()).append(']');
                }
            }
            lines.add(Component.literal(sb.toString()).withStyle(ChatFormatting.DARK_PURPLE));
            appendPassiveLines(data, lines);
        }
    }

    /**
     * Shows what the seated passive spells are actually doing.
     *
     * <p>Passives have no projectile, so without this the only evidence they exist is the name in
     * the slot list. Anything the port cannot honour yet is named separately rather than quietly
     * promising an effect that never happens.</p>
     */
    private static void appendPassiveLines(WandData data, List<Component> lines) {
        com.magicraft.spell.PassiveSet passives = com.magicraft.spell.PassiveSet.of(data.spells());
        if (passives.isEmpty()) {
            return;
        }
        if (passives.maxManaBonusPercent() > 0.0f) {
            lines.add(Component.literal(String.format("魔力上限 +%.0f%%", passives.maxManaBonusPercent()))
                    .withStyle(ChatFormatting.AQUA));
        }
        if (passives.maxManaFlat() > 0) {
            lines.add(Component.literal("魔力上限 +" + passives.maxManaFlat()).withStyle(ChatFormatting.AQUA));
        }
        float regen = passives.manaRegenFlat();
        if (regen > 0.0f) {
            lines.add(Component.literal(String.format("回魔 +%.0f/秒", regen)).withStyle(ChatFormatting.AQUA));
        }
        if (passives.manaRegenMultiplier() != 1.0f) {
            lines.add(Component.literal(String.format("回魔 ×%.2f", passives.manaRegenMultiplier()))
                    .withStyle(ChatFormatting.AQUA));
        }
        if (passives.stopsRegeneration()) {
            lines.add(Component.literal("停止自然回魔").withStyle(ChatFormatting.RED));
        }
        if (passives.finalDamageMultiplier() != 1.0f) {
            lines.add(Component.literal(String.format("最终伤害 ×%.2f", passives.finalDamageMultiplier()))
                    .withStyle(ChatFormatting.GOLD));
        }
        if (passives.moveSpeedBonus() > 0.0f) {
            lines.add(Component.literal(String.format("移速 +%.0f%%", passives.moveSpeedBonus() * 100.0f))
                    .withStyle(ChatFormatting.GREEN));
        }
        if (passives.evenSpread()) {
            lines.add(Component.literal("散射均匀").withStyle(ChatFormatting.GRAY));
        }
        if (passives.chargeCapacity() > 0) {
            lines.add(Component.literal("蓄力上限 " + passives.chargeCapacity() + " 发").withStyle(ChatFormatting.GRAY));
        }
        List<String> pending = passives.unsupported();
        if (!pending.isEmpty()) {
            lines.add(Component.literal("暂未实现: " + String.join("、", pending))
                    .withStyle(ChatFormatting.DARK_GRAY));
        }
    }

    @Override
    public int getUseDuration(ItemStack stack, LivingEntity entity) {
        return 72000;
    }

    @Override
    public boolean canAttackBlock(net.minecraft.world.level.block.state.BlockState state, Level level,
                                  net.minecraft.core.BlockPos pos, Player player) {
        return false;
    }
}
