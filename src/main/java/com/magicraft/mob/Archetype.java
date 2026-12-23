package com.magicraft.mob;

/**
 * What a monster does in a fight.
 *
 * <p>The roster's {@code controller} column names 166 different Unity component classes, but they
 * collapse into the behaviours below: a 霰弹怪 and a 狙击弹 differ in reach and cadence, not in
 * kind. Each constant carries the few numbers a body needs to act on it — engagement range, how
 * often it fires, how much faster it moves when it commits — so the AI in {@link MonsterBrain} is
 * one machine with a switch, not thirty classes.</p>
 *
 * <p>Ranges are in blocks and periods are in ticks. A recharge of {@code 0} means "no periodic
 * attack"; those archetypes act through contact or a one-shot burst instead.</p>
 */
public enum Archetype {

    /** 魔法弹-style pot shot from a distance. The default. */
    SHOOTER(14.0, 40, 0.55, 0.0),

    /** Fires a three-round spread when the player is close enough to barely miss. */
    SHOTGUNNER(9.0, 55, 0.5, 0.0),

    /** Long reach, long telegraph: the shot hurts. */
    SNIPER(26.0, 90, 0.0, 0.0),

    /** Holds a beam on the player while it can see them. */
    LASER(16.0, 45, 0.35, 0.0),

    /** Keeps its distance and circles; hard to corner. */
    KITER(16.0, 50, 0.8, 0.0),

    /** Walks into contact range and swings. */
    MELEE(3.0, 25, 1.0, 0.0),

    /** Sprints at the player from out of reach. */
    CHARGER(12.0, 70, 1.6, 0.0),

    /** Disappears and reappears behind its target. */
    BLINKER(14.0, 60, 0.9, 0.0),

    /** Throws itself bodily, lands, repeats. */
    LEAPER(10.0, 65, 1.1, 0.35),

    /** Waits in ambush until the player is almost on top of it. */
    AMBUSHER(4.0, 45, 1.2, 0.0),

    /** Drops its payload when it gets close, then dies. */
    EXPLODER(6.0, 0, 1.2, 0.0),

    /** Stands still and lobs. */
    TURRET(18.0, 35, 0.0, 0.0),

    /** Calls more of its own kind. */
    SUMMONER(12.0, 100, 0.4, 0.0),

    /** Drifts without engaging until something hurts it. */
    PASSIVE(0.0, 0, 0.0, 0.0),

    /** Bursts a ring of shots in every direction. */
    NOVA(8.0, 80, 0.3, 0.0),

    /** Weaves slowly and drones; harder to hit than a straight walker. */
    DRIFTER(12.0, 60, 0.45, 0.0),

    /** Elite: everything above, at a higher grade, with a second phase. */
    ELITE(16.0, 35, 0.7, 0.0),

    /** Boss: phase-driven pattern ladder, see {@code BossPhase}. */
    BOSS(24.0, 30, 0.5, 0.0);

    private final double range;
    private final int period;
    private final double chase;
    private final double hop;

    Archetype(double range, int period, double chase, double hop) {
        this.range = range;
        this.period = period;
        this.chase = chase;
        this.hop = hop;
    }

    /** Distance in blocks at which this behaviour would like to sit. */
    public double range() {
        return this.range;
    }

    /** Ticks between attacks, or 0 when it has no periodic attack. */
    public int period() {
        return this.period;
    }

    /** Speed multiplier while closing in; 0 means it never walks under its own power. */
    public double chase() {
        return this.chase;
    }

    /** Upward impulse of a leap, in blocks per tick. */
    public double hop() {
        return this.hop;
    }

    public boolean isRanged() {
        return this.range > 4.0 && this.period > 0;
    }

    /** True for the two grades that carry a phase ladder and a name plate. */
    public boolean isBoss() {
        return this == BOSS;
    }

    public boolean isElite() {
        return this == ELITE;
    }

    public static Archetype of(int ordinal) {
        Archetype[] all = values();
        return all[Math.max(0, Math.min(all.length - 1, ordinal))];
    }

    /** Stable name used by the audit file and the roster generator. */
    public String key() {
        return name().toLowerCase(java.util.Locale.ROOT);
    }

    /**
     * Decodes the roster's own {@code archetype} column.
     *
     * <p>The JSON uses hyphenated descriptions such as {@code ranged-shooter} or
     * {@code blinker-charger}; several name a hybrid, in which case the movement part wins,
     * because that is what the player reads first. Unknown or missing values fall back to
     * {@link #PASSIVE} rather than to a shooter: a monster that was never classified should idle
     * harmlessly instead of firing at nothing.</p>
     */
    public static Archetype fromKey(String key) {
        if (key == null || key.isBlank()) {
            return PASSIVE;
        }
        String k = key.trim().toLowerCase(java.util.Locale.ROOT);
        if (k.equals("boss") || k.startsWith("boss-")) {
            return BOSS;
        }
        if (k.equals("elite") || k.startsWith("elite-")) {
            return ELITE;
        }
        if (k.contains("summon")) {
            return SUMMONER;
        }
        if (k.contains("explod")) {
            return EXPLODER;
        }
        if (k.contains("blink")) {
            return BLINKER;
        }
        if (k.contains("ram") || k.contains("charger") && !k.contains("burst")) {
            return CHARGER;
        }
        if (k.contains("laser") || k.contains("drain")) {
            return LASER;
        }
        if (k.contains("kite")) {
            return KITER;
        }
        if (k.contains("jump") || k.contains("slam")) {
            return LEAPER;
        }
        if (k.contains("ambush") || k.contains("hide") || k.contains("burrow")) {
            return AMBUSHER;
        }
        if (k.contains("turret")) {
            return TURRET;
        }
        if (k.contains("minion") || k.contains("swarm")) {
            return MELEE;
        }
        if (k.contains("spin")) {
            return NOVA;
        }
        if (k.contains("shotgun")) {
            return SHOTGUNNER;
        }
        if (k.contains("melee") || k.contains("bite") || k.contains("tentacle") || k.contains("swim")) {
            return MELEE;
        }
        if (k.contains("shoot") || k.contains("gun") || k.contains("bullet")) {
            return SHOOTER;
        }
        if (k.contains("passive") || k.contains("wander")) {
            return PASSIVE;
        }
        if (k.contains("mixed")) {
            return SHOOTER;
        }
        if (k.contains("support") || k.contains("buffer")) {
            return PASSIVE;
        }
        return DRIFTER;
    }
}
