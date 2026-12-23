package com.magicraft.model;

import java.util.List;

/**
 * One textured box of a Magicraft entity model, described as plain numbers.
 *
 * <p>This type deliberately imports nothing from Minecraft: the geometry builder in
 * {@code com.magicraft.client.model} turns these rows into a {@code LayerDefinition}, and the
 * texture generator in {@code _tools/gen} paints the matching UV islands from the very same rows.
 * Keeping one source of truth means a cube can never end up textured by an island that belongs to
 * a different part.</p>
 *
 * <p>{@code u}/{@code v} are the top-left corner of the vanilla box net, {@code w}/{@code h}/
 * {@code d} the box size and {@code ox}/{@code oy}/{@code oz} the minimum corner relative to the
 * model origin (16 units = one block).</p>
 *
 * <p>Parts rotate about their own {@code pivot} rather than the model origin, which is how a head
 * nods about the neck instead of swinging round the navel, and how the three orbiting motes can be
 * placed away from the body without turning into pogo sticks. The pivot is stored separately from
 * the box offset so a part can orbit without its cube moving with it.</p>
 */
public record PartSpec(String name, int u, int v, int w, int h, int d,
                       float ox, float oy, float oz,
                       float px, float py, float pz,
                       float rotX, float rotY, float rotZ) {

    /** Width of this box's UV net: the four side faces plus the two cap faces side by side. */
    public int netWidth() {
        return 2 * (this.w + this.d);
    }

    /** Height of this box's UV net: one side face stacked under its cap. */
    public int netHeight() {
        return this.h + this.d;
    }

    /** Right edge (exclusive) of the UV net. */
    public int maxU() {
        return this.u + this.netWidth();
    }

    /** Bottom edge (exclusive) of the UV net. */
    public int maxV() {
        return this.v + this.netHeight();
    }

    /**
     * The six faces of the vanilla box net as {@code {u, v, w, h, shade}} rows, ordered
     * west, north, east, south, up, down. Shade is the brightness multiplier that sells the
     * volume of a rounded-looking blob.
     */
    public int[][] faces() {
        int du = this.u + this.d;
        int dv = this.v + this.d;
        int dw = du + this.w;
        return new int[][] {
                {this.u, dv, this.d, this.h, 66},
                {du, dv, this.w, this.h, 84},
                {dw, dv, this.d, this.h, 74},
                {dw + this.d, dv, this.w, this.h, 92},
                {du, this.v, this.w, this.d, 108},
                {dw, this.v, this.w, this.d, 52},
        };
    }

    /** A part that spins about its own centre. */
    public static PartSpec box(String name, int u, int v, int w, int h, int d,
                               float ox, float oy, float oz) {
        return new PartSpec(name, u, v, w, h, d, ox, oy, oz,
                ox + w * 0.5f, oy + h * 0.5f, oz + d * 0.5f, 0.0f, 0.0f, 0.0f);
    }

    /** A part hinged at {@code pivot}, used for limbs, horns and the halo. */
    public static PartSpec hinged(String name, int u, int v, int w, int h, int d,
                                  float ox, float oy, float oz,
                                  float px, float py, float pz,
                                  float rotX, float rotY, float rotZ) {
        return new PartSpec(name, u, v, w, h, d, ox, oy, oz, px, py, pz, rotX, rotY, rotZ);
    }

    /** Shape of a flying spell bolt: a core with three crossing prisms and an optional ring. */
    public static final List<PartSpec> BOLT = List.of(
            box("core", 0, 0, 6, 6, 6, -3.0f, -3.0f, -3.0f),
            box("crystal_x", 0, 14, 12, 4, 4, -6.0f, -2.0f, -2.0f),
            box("crystal_y", 34, 14, 4, 12, 4, -2.0f, -6.0f, -2.0f),
            box("crystal_z", 0, 24, 4, 4, 12, -2.0f, -2.0f, -6.0f),
            box("ring", 0, 42, 14, 2, 14, -7.0f, -1.0f, -7.0f));
}
