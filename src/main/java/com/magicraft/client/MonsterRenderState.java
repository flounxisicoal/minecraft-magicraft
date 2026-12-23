package com.magicraft.client;

import net.minecraft.client.renderer.entity.state.EntityRenderState;

/**
 * What the monster renderer needs to know about one {@code MagicMonster}.
 *
 * <p>{@link EntityRenderState} carries position and light but nothing about a body's gait or its
 * roster row, so those are copied here. {@code defId} is the important one: it is what lets the
 * client pick a rig, a tint and a name from the same table the server used, which is the whole
 * reason one entity type can stand in for 378 monsters.</p>
 */
public class MonsterRenderState extends EntityRenderState {

    /** Roster row, or -1 for a body spawned without one. */
    public int defId = -1;
    /** Index into the tint palette, already reduced to a family. */
    public int tintIndex;
    /** Which rig to draw, as a {@code Form} ordinal. */
    public int form;
    /** What the body is doing, as an {@code Archetype} ordinal, so the pose can react to it. */
    public int archetype;
    /** Size multiplier from the row. */
    public float scale = 1.0f;
    /** Body yaw in degrees: the renderer turns the model by it. */
    public float bodyYaw;
    /** Head pitch, for aiming and for looking up at a player on a ledge. */
    public float headPitch;
    /** Walking animation phase in radians, straight from the entity's own walk cycle. */
    public float walkPhase;
    /** How fast it is walking, 0..1 — the amplitude of the limb swing. */
    public float walkAmplitude;
    /** True for a boss or elite, which get a brighter emissive pass. */
    public boolean major;
}
