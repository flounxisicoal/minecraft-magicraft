package com.magicraft.spell;

/**
 * What a spell actually does when cast. Mapped 1:1 from Magicraft's SpellAbilityType so the
 * port keeps the source game's behaviour classes instead of inventing new ones.
 */
public enum Behavior {
    NONE,
    /** Fast straight projectile. */
    BOLT,
    /** Slow rolling projectile that bounces along the ground. */
    ROLLBALL,
    /** Erratic weaving projectile. */
    BUTTERFLY,
    /** Instant hitscan beam. */
    LASER,
    /** Short-lived charge that detonates. */
    FUSE,
    /** Slow drifting orb that burns on contact, lingers for a long duration. */
    WISP,
    /** Pulls nearby entities toward a point and grinds them. */
    BLACK_HOLE,
    /** Instant radial burst centred on the caster. */
    NOVA,
    /** Restores wand mana on hit. */
    MANA_ABSORB,
    /** Wavy travelling projectile. */
    SERPENT,
    /** Continuous beam that damages every tick. */
    DISINTEGRATE,
    /** Lobbed charge that sticks and detonates. */
    MINE,
    /** High arcing projectile with a heavy impact. */
    METEOR,
    /** Projectile that cycles colours and pierces. */
    RAINBOW,
    /** Very fast short-lived projectile. */
    DASH,
    /** Persistent damaging aura around the projectile. */
    AURA,
    /** Wide sustained spray. */
    WASHER,
    /** Damage plus coin steal. */
    COIN,
    /** Bonus damage against mana-shielded targets. */
    BREAKER,
    /** Return-flight projectile. */
    BOOMERANG,
    /** Wide arc slash. */
    BLADE,
    /** Large slow projectile that can trap targets. */
    BUBBLE,
    /** Cone of short-range flame. */
    BREATH,
    /** Falling star with an area impact. */
    STAR,
    /** Blinks the caster forward. */
    TELEPORT,
    /** Thrown harpoon that pierces. */
    HARPOON,
    /** Multi-pellet spread. */
    SHOTGUN,
    /** Lingering damaging cloud. */
    MIST,
    /** Places an allied construct. */
    SUMMON,

    // ---- enhancers: modifier tags read by the cast pipeline ----
    E_DAMAGE, E_DURATION, E_POWER_SAVE, E_CRIT, E_SPEED, E_RADIUS, E_SUMMON_HP, E_THUNDER,
    E_FIRE, E_RADIUS_DOWN, E_END_TELEPORT, E_RANDOM_ROT, E_SACRIFICE, E_TEAM_SPRITE,
    E_REFRACTION, E_UNYIELDING, E_OVERDRIVE, E_FAT, E_REVERSE, E_LEVEL, E_SOULMATE,
    E_SPEED_TO_DURATION, E_RANDOM_TP, E_ON_OVER, E_ON_OVER_SPLIT, E_ON_MOVE, E_ON_ROTATE,
    E_ON_HIT,
    E_VOLLEY, E_MULTISHOT, E_TOTAL_SCATTER, E_PIERCE, E_LIGHTNING_CHAIN, E_HOVER, E_ORBIT,
    E_FOLLOW_CURSOR, E_HOMING, E_BOUNCE, E_SPLIT, E_FREEZE, E_PARASITE, E_MUCUS, E_VENOM,
    E_FOLLOW_OWNER, E_FUSION_SUMMON, E_PULL_CRYSTAL, E_LIFELINE, E_MIMIC,

    // ---- rune passives: wand-level modifiers ----
    P_SACRIFICE_BALL, P_EMPTY, P_MANA_ESSENCE, P_CHARGE, P_WAND_SPIRIT, P_FORCE_CD,
    P_EXTENDER, P_ECHO, P_MANA_INTERFACE, P_ALL_FIELD, P_EQUAL_ANGLE, P_UMBRELLA,
    P_HAMMER, P_LASER_BEAM, P_LETHAL_BLADE, P_EMBRYO, P_MANA_TENDRIL, P_MANA_TO_CHARGE,
    P_HARPOON, P_RUNE_RED, P_RUNE_GREEN, P_RUNE_BLUE;

    public boolean isEnhancer() {
        return name().startsWith("E_");
    }

    public boolean isPassive() {
        return name().startsWith("P_");
    }

    public boolean isProjectile() {
        return !isEnhancer() && !isPassive() && this != NONE;
    }
}
