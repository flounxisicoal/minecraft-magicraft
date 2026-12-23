package com.magicraft.spell;

import com.magicraft.data.SpellDef;

import java.util.Locale;
import java.util.regex.Matcher;
import java.util.regex.Pattern;

/**
 * Turns a generated spell description into readable text.
 *
 * <p>The source tables embed placeholders such as {@code float1} or {@code int2&Multiplier}; this
 * resolves them against the same row so tooltips state the real numbers. The {@code &...} suffix
 * that follows a number says what that number means: {@code &Multiplier} and
 * {@code &FinalDamageMultiplier} are percentages the game applies as a factor, so
 * {@code ×float1&Multiplier} with float1 = 200 reads ×2 rather than ×200. {@code \} is a line
 * break. Every marker has to be folded into the number in front of it, otherwise a tooltip shows
 * "×200" where the game means "×2".</p>
 */
public final class SpellText {

    /** {@code ×float1&Multiplier}: a percentage applied as a factor, with or without the ×. */
    private static final Pattern FACTOR = Pattern.compile(
            "[x×]?(\\d+(?:\\.\\d+)?)&(?:FinalDamageMultiplier|ShortcutMultiplier|Multiplier)");

    /** {@code 15&Percent}: already a percentage. */
    private static final Pattern PERCENT = Pattern.compile("(\\d+(?:\\.\\d+)?)&Percent");

    /** {@code 4&range米}: metres, collapsing the duplicate unit the template sometimes carries. */
    private static final Pattern RANGE = Pattern.compile("(\\d+(?:\\.\\d+)?)&range米?");

    /** {@code 2&CD秒}: seconds. */
    private static final Pattern COOLDOWN = Pattern.compile("(\\d+(?:\\.\\d+)?)&CD秒?");

    private SpellText() {}

    /** Localised description with every placeholder resolved. */
    public static String describe(SpellDef def) {
        return describe(def, true);
    }

    /** Description in the requested language, with placeholders resolved and lines broken. */
    public static String describe(SpellDef def, boolean chinese) {
        if (def == null) {
            return "";
        }
        String raw = chinese ? def.descZh() : def.descEn();
        if (raw == null || raw.isEmpty()) {
            return "";
        }
        String out = raw
                .replace("float1", fmt(def.float1()))
                .replace("float2", fmt(def.float2()))
                .replace("float3", fmt(def.float3()))
                .replace("int1", Integer.toString(def.int1()))
                .replace("int2", Integer.toString(def.int2()))
                .replace("int3", Integer.toString(def.int3()));
        out = replace(FACTOR, out, m -> "×" + trim(Float.parseFloat(m.group(1)) / 100.0f));
        out = replace(PERCENT, out, m -> m.group(1) + "%");
        out = replace(RANGE, out, m -> m.group(1) + (chinese ? " 米" : "m"));
        out = replace(COOLDOWN, out, m -> m.group(1) + (chinese ? " 秒" : "s"));
        // &DMG sits right before the damage unit in every template, so the unit is already written.
        out = out.replace("&DMG", "").replace("RDF", "");
        return out.replace("\\", "\n").trim();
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

    private interface Replacement {
        String apply(Matcher matcher);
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
