package com.magicraft.client;

import net.minecraft.client.renderer.entity.state.EntityRenderState;

/** The summon numbers the renderer needs, copied off the entity. */
public class SummonRenderState extends EntityRenderState {

    public int kind;
    public float power;
    /** Body yaw in degrees, so the figure and its tail face the way it is flying. */
    public float bodyYaw;
}
