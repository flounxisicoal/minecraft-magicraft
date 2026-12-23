package com.magicraft.client;

import net.minecraft.client.renderer.entity.state.EntityRenderState;
import org.joml.Vector3f;

/** The handful of Magicraft projectile numbers the renderer needs, copied off the entity. */
public class BoltRenderState extends EntityRenderState {

    public int style;
    public float damage;
    /** Unit vector the bolt is flying along; the model is turned to follow it. */
    public final Vector3f heading = new Vector3f(0.0f, 0.0f, 1.0f);
}
