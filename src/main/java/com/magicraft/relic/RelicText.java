package com.magicraft.relic;

import com.magicraft.data.RelicDef;

import java.util.Locale;
import java.util.regex.Matcher;
import java.util.regex.Pattern;

/**
 * Resolves the placeholders inside relic descriptions.
 *
 * <p>The source game stores descriptions as templates. {@code int1}/{@code float2} are row values and
 * the {@code &...} suffix that follows a number says what that number means: {@code &Multiplier} and
 * {@code &FinalDamageMultiplier} are percentages the game applies as a factor (so
 * {@code ×130&FinalDamageMultiplier} reads ×1.3), {@code &range} is metres, {@code &CD} is seconds
 * and {@code &DMG} is damage already spelled out in the template. {@code Int1*PowFloat3} scales with
 * spell power and {@code \} is a line break. Every marker has to be folded into the number in front
 * of it, otherwise a tooltip shows "×200" where the game means "×2".</p>
 */
public final class RelicText {

    /** {@code Int1*PowFloat3} / {@code Float2*PowFloat1}: a value scaled by the spell's power. */
    private static final Pattern POWER_SCALED = Pattern.compile("([IF]loat\\d|Int\\d)\\*Pow[IF]loat(\\d)");

    /** {@code ×130&FinalDamageMultiplier}: a percentage applied as a factor, with or without the ×. */
    private static final Pattern FACTOR = Pattern.compile(
            "[x×]?(\\d+(?:\\.\\d+)?)&(?:FinalDamageMultiplier|ShortcutMultiplier|Multiplier)");

    /** {@code 15&Percent}: already a percentage. */
    private static final Pattern PERCENT = Pattern.compile("(\\d+(?:\\.\\d+)?)&Percent");

    /** {@code 4&range米}: metres, collapsing the duplicate unit the template sometimes carries. */
    private static final Pattern RANGE = Pattern.compile("(\\d+(?:\\.\\d+)?)&range米?");

    /** {@code 2&CD秒}: seconds. */
    private static final Pattern COOLDOWN = Pattern.compile("(\\d+(?:\\.\\d+)?)&CD秒?");

    private RelicText() {}

    public static String describe(RelicDef def) {
        if (def.descZh() == null) {
            return "";
        }
        // Power scaling is rewritten first: it matches the literal Int1/PowFloat3 markers, which the
        // number substitution below would otherwise destroy.
        String out = expandPowerScaling(def.descZh())
                .replace("float1", fmt(def.float1()))
                .replace("float2", fmt(def.float2()))
                .replace("float3", fmt(def.float3()))
                .replace("int1", Integer.toString(def.int1()))
                .replace("int2", Integer.toString(def.int2()))
                .replace("int3", Integer.toString(def.int3()));
        out = replace(FACTOR, out, m -> "×" + trim(Float.parseFloat(m.group(1)) / 100.0f));
        out = replace(PERCENT, out, m -> m.group(1) + "%");
        out = replace(RANGE, out, m -> m.group(1) + " 米");
        out = replace(COOLDOWN, out, m -> m.group(1) + " 秒");
        // &DMG sits right before "点伤害" in every template, so the unit is already written out.
        out = out.replace("&DMG", "")
                .replace("RDF", "")
                .replace("KeySprint", "冲刺键");
        return out.replace("\\", "\n").trim();
    }

    /** {@code Int1*PowFloat3&DMG} is read as "Int1 × 法术强度^float3", which is what it computes. */
    private static String expandPowerScaling(String text) {
        Matcher matcher = POWER_SCALED.matcher(text);
        StringBuilder out = new StringBuilder();
        while (matcher.find()) {
            matcher.appendReplacement(out, Matcher.quoteReplacement(
                    matcher.group(1) + "×(法术强度^float" + matcher.group(2) + ")"));
        }
        matcher.appendTail(out);
        return out.toString();
    }

    private interface Replacement {
        String apply(Matcher matcher);
    }

    private static String replace(Pattern pattern, String text, Replacement replacement) {
        Matcher matcher = pattern.matcher(text);
        StringBuilder out = new StringBuilder();
        while (matcher.find()) {
            matcher.appendReplacement(out, Matcher.quoteReplacement(replacement.apply(matcher)));
        }
        matcher.appendTail(out);
        return out.toString();
    }

    /** Drops trailing zeros so factors read as ×1.3 rather than ×1.30. */
    private static String trim(float value) {
        String text = String.format(Locale.ROOT, "%.2f", value);
        while (text.endsWith("0")) {
            text = text.substring(0, text.length() - 1);
        }
        if (text.endsWith(".")) {
            text = text.substring(0, text.length() - 1);
        }
        return text;
    }

    private static String fmt(float value) {
        if (value == Math.rint(value)) {
            return Integer.toString((int) value);
        }
        return trim(value);
    }
}
