package com.magicraft.relic;

import com.magicraft.data.SpellDef;
import com.magicraft.data.SpellDefs;
import com.magicraft.data.WandDef;
import com.magicraft.entity.MagicBolt;
import com.magicraft.item.WandItem;
import com.magicraft.registry.MagComponents;
import com.magicraft.wand.WandData;
import java.util.List;
import net.minecraft.core.particles.ParticleTypes;
import net.minecraft.network.chat.Component;
import net.minecraft.server.level.ServerLevel;
import net.minecraft.sounds.SoundEvents;
import net.minecraft.sounds.SoundSource;
import net.minecraft.world.entity.player.Player;
import net.minecraft.world.item.ItemStack;
import net.minecraft.world.phys.Vec3;

/**
 * 狴犴: the flying swords that come back.
 *
 * <p>Magicraft's 狴犴 recall is a separate active skill with its own button. This port has no
 * keybinds, so the recall rides the wand's own trigger: with the relic worn and the wand held, a
 * normal swing sends the swords out instead of casting. They cut on the way out, turn around, and cut
 * again on the way back — which is the whole point of the row — then disappear when they reach the
 * caster (see {@link MagicBolt#setBianSword(int)}).</p>
 *
 * <p>通气烟斗 (烟斗, 32) is the one relic that reads "active skills get extra charges"; the swords are
 * this port's only cooldown-gated active skill, so the extra charge buys an extra sword per press.</p>
 */
public final class BianSwords {

    /** What one sword deals before the wand's own damage correction is applied. */
    private static final float SWORD_DAMAGE = 6.0f;
    /** How far each sword flies before it turns around, in ticks. */
    private static final int OUTBOUND_TICKS = 11;
    private static final double SPEED = 1.15;
    /** Sideways fan between the swords of one volley, in degrees. */
    private static final double FAN_DEGREES = 9.0;

    private BianSwords() {}

    /**
     * Sends the volley when the relic is worn and its cooldown has run out.
     *
     * @return true when the swords took the swing, so the wand must not cast this press
     */
    public static boolean tryRecall(ServerLevel level, Player player, ItemStack wand) {
        if (!RelicEffects.hasBian(player)) {
            return false;
        }
        RelicState state = RelicState.of(player);
        if (state.bianCooldown() > 0) {
            return false;
        }
        int swords = Math.max(1, RelicEffects.bianSwords(player) + RelicEffects.extraCharges(player));
        state.setBianCooldown(cooldownTicks(player, swords));

        WandDef def = WandItem.wandDef(wand);
        WandData data = wand.getOrDefault(MagComponents.WAND_DATA.get(),
                WandData.empty(def.slotCount(), def.maxMana()));
        int spellId = swordSpell(data);
        float damage = SWORD_DAMAGE * Math.max(0.1f, def.damageCorrection() / 100.0f);
        Vec3 aim = player.getLookAngle();
        for (int sword = 0; sword < swords; sword++) {
            double offset = (sword - (swords - 1) / 2.0) * FAN_DEGREES;
            Vec3 heading = com.magicraft.spell.SpellCaster.rotate(aim, offset, 0.0);
            MagicBolt bolt = new MagicBolt(level, player, spellId, damage, heading, SPEED);
            bolt.setBianSword(OUTBOUND_TICKS);
            bolt.setPierce(1);
            level.addFreshEntity(bolt);
        }
        level.sendParticles(ParticleTypes.SWEEP_ATTACK, player.getX(), player.getY() + 1.1, player.getZ(),
                3, 0.4, 0.2, 0.4, 0.0);
        level.playSound(null, player.getX(), player.getY(), player.getZ(),
                SoundEvents.PLAYER_ATTACK_SWEEP, SoundSource.PLAYERS, 0.7f, 1.1f);
        return true;
    }

    /** Ticks per volley: the row's own cooldown, shared out between the swords it now carries. */
    private static int cooldownTicks(Player player, int swords) {
        float seconds = Math.max(1.0f, RelicEffects.bianCooldownSeconds(player));
        return Math.max(1, Math.round(seconds * 20.0f / Math.max(1, swords)));
    }

    /**
     * The spell the swords look like: the wand's first projectile if it has one, else the plain bolt.
     *
     * <p>The bolt's body decides its particles and trail, so borrowing the slotted spell keeps 狴犴
     * visually consistent with the wand it is worn around.</p>
     */
    private static int swordSpell(WandData data) {
        List<Integer> slots = data.spells();
        for (int spellId : slots) {
            SpellDef def = SpellDefs.get(spellId);
            if (def != null && def.isProjectile()) {
                return spellId;
            }
        }
        return 10011;
    }

    /** Puts the cooldown on the toolbar so the player can see when the swords are back. */
    public static void tick(Player player) {
        RelicState state = RelicState.of(player);
        if (state.bianCooldown() <= 0) {
            return;
        }
        state.setBianCooldown(state.bianCooldown() - 1);
        if (state.bianCooldown() == 0) {
            player.displayClientMessage(Component.translatable("message.magicraft.bian_ready")
                    .withStyle(net.minecraft.ChatFormatting.GOLD), true);
        }
    }
}
