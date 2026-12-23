package com.magicraft.mob;

/**
 * One monster of Magicraft's roster, decoded for Minecraft's scale.
 *
 * <p>The source game keeps 378 rows in {@code UnitConfig}; this record is the subset a Minecraft
 * entity actually needs, with the two conversions that do not survive being done lazily:</p>
 *
 * <ul>
 *   <li><b>Health.</b> A Magicraft spider has 50 HP and the final boss 1,230,000. Both have to fit
 *       under a Minecraft attribute that stops at 1024, and both have to feel right against a
 *       player with 20. A straight multiply cannot do that, so {@link #mcHealth} is a power law
 *       anchored on the spider — {@code 8 * (hp/50)^0.38} — capped per grade at
 *       {@code Monster 110}, {@code Elite 220}, {@code Boss 400}. That puts a 50-HP spider at 5, a
 *       chapter-1 elite at 46 and the chapter-5 boss at 372, and stops the roster's 1e8 test rows
 *       from dwarfing the last boss.</li>
 *   <li><b>Speed.</b> Magicraft moves in units per second, Minecraft in blocks per tick. The
 *       mapping is linear with a floor and a ceiling, because a stationary turret and a 20-speed
 *       interceptor must both stay legible.</li>
 * </ul>
 *
 * <p>{@link #form} and {@link #archetype} are the two axes the rest of the mod cares about: what
 * it looks like, and what it does. They are stored per row rather than derived at runtime so the
 * audit file can print them and a datapack could override one row without touching code.</p>
 */
public record MonsterDef(
        int id,
        int family,
        int variant,
        String unitType,
        String nameZh,
        String nameEn,
        int chapter,
        boolean endless,
        int difficulty,
        int sourceHp,
        float sourceSpeed,
        boolean fly,
        Form form,
        Archetype archetype,
        float scale,
        float mcHealth,
        float damage,
        float mcSpeed,
        int spawnWeight,
        String controller,
        String note) {

    /** Health a monster has when it has no row of its own: four hearts. */
    public static final float DEFAULT_HEALTH = 8.0f;

    public boolean isBoss() {
        return "Boss".equals(this.unitType) || this.archetype == Archetype.BOSS;
    }

    public boolean isElite() {
        return "Elite".equals(this.unitType) || this.archetype == Archetype.ELITE;
    }

    /** True for the three grades that get a boss bar and a knockback-immune body. */
    public boolean isMajor() {
        return isBoss() || isElite();
    }

    /** The name to show, already localised by the caller's choice. */
    public String name(boolean chinese) {
        String zh = this.nameZh == null || this.nameZh.isEmpty() ? this.nameEn : this.nameZh;
        String en = this.nameEn == null || this.nameEn.isEmpty() ? this.nameZh : this.nameEn;
        return chinese ? zh : en;
    }

    /** Bands 0..3 in the source data are difficulty tiers; the roster calls them base/A/B. */
    public String difficultyBand() {
        return switch (this.difficulty) {
            case 0 -> "base";
            case 1 -> "A";
            case 2 -> "B";
            default -> "?";
        };
    }

    /** Hitbox width, form width times this row's size. */
    public float width() {
        return this.form.width() * this.scale;
    }

    /** Hitbox height, form height times this row's size. */
    public float height() {
        return this.form.height() * this.scale;
    }

    public String key() {
        return this.form.key() + "/" + this.archetype.key() + "/ch" + this.chapter;
    }
}
