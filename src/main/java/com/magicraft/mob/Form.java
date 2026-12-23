package com.magicraft.mob;

/**
 * The body a monster is built from.
 *
 * <p>Magicraft ships 378 monster rows, but almost all of them share one of a handful of
 * silhouettes: a spider is a flat body on eight legs whether it is a 蜘蛛 or a 远古蜘蛛. The roster is
 * therefore split into two independent axes — the {@code Form} decides what the thing <em>looks</em>
 * like and how tall it stands, and the {@link Archetype} decides what it <em>does</em>. That split is
 * what makes 378 rows tractable: 15 models and 30 behaviours, not 378 of each.</p>
 *
 * <p>The order here is part of the save format: {@link #ordinal()} is what a
 * {@code MagicMonster} stores, so new forms are appended rather than inserted.</p>
 */
public enum Form {

    /** Flat carapace, eight legs, fangs. 蜘蛛 family. */
    SPIDER(0.9f, 0.7f),

    /** A wobbling cube: slimes, 聚合怪, 套娃怪. */
    SLIME(0.8f, 0.8f),

    /** Humanoid with arms and legs. The gungeon kin, 骷髅士兵, 无头射手. */
    WALKER(0.6f, 1.8f),

    /** Body plus a pair of beating wings: 肉蝇, 蝙蝠, 刺针蜂. */
    FLYER(0.8f, 0.7f),

    /** Head plus trailing segments: 蜈蚣, 骨虫, 蠕虫. */
    WORM(0.7f, 0.6f),

    /** One great eye on a stalk, sometimes with tentacles: 暴躁之眼, 深渊眼球. */
    EYE(0.9f, 0.9f),

    /** Box chassis with a cannon: the endless-era machines. */
    MECH(1.0f, 1.0f),

    /** Stem under a bulb of petals: 食人花, 蘑菇, 睡莲. */
    PLANT(0.8f, 1.2f),

    /** Skull with a hinged jaw: 头骨, 国王头骨. */
    SKULL(0.8f, 0.8f),

    /** A core orb ringed by shards: 食腐球, 毒囊, 环绕球. */
    ORB(0.7f, 0.7f),

    /** Hooded wisp with empty sleeves: 幽灵, 暴走幽灵, 虚空. */
    GHOST(0.7f, 1.5f),

    /** Heavy humanoid: 筋肉人, 撕裂者, 冰巨人, 蹒跚者. */
    BRUTE(0.9f, 1.9f),

    /** A fixed emplacement: 炮台, 激光阵列控制塔. It never walks, only rotates. */
    TURRET(1.0f, 1.0f),

    /** The gate keeper silhouette: a horned titan with a crown of shards. */
    BOSS(1.6f, 2.6f);

    private final float width;
    private final float height;

    Form(float width, float height) {
        this.width = width;
        this.height = height;
    }

    /** Base hitbox width in blocks, before the per-monster scale is applied. */
    public float width() {
        return this.width;
    }

    /** Base hitbox height in blocks, before the per-monster scale is applied. */
    public float height() {
        return this.height;
    }

    /** True when the body is meant to float rather than stand on the floor. */
    public boolean isAirborne() {
        return this == FLYER || this == GHOST || this == ORB;
    }

    /** Clamped decode, so a save written by a newer build cannot crash an older one. */
    public static Form of(int ordinal) {
        Form[] all = values();
        return all[Math.max(0, Math.min(all.length - 1, ordinal))];
    }

    /** Stable name used by the audit file and the data generator. */
    public String key() {
        return name().toLowerCase(java.util.Locale.ROOT);
    }
}
