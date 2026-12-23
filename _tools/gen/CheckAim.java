import org.joml.Matrix3f;
import org.joml.Vector3f;

/**
 * Proves the two orientation formulas the renderers use actually point the models the right way.
 *
 * <p>Both were wrong at least once and both mistakes looked fine in code: the bolt built its yaw
 * with an extra negation and flew backwards down its own path, and the summon was turned by
 * {@code -yaw} when Minecraft entity models look down -Z and need {@code 180 - yaw}. Neither can be
 * caught by counting vertices, so this compiles the same arithmetic the renderers run and checks
 * the transformed forward axis against the intended direction.</p>
 */
public final class CheckAim {

    private static int failures;

    public static void main(String[] args) {
        checkBolt();
        checkSummon();
        if (failures > 0) {
            System.out.println("FAIL: " + failures + " orientation problem(s)");
            System.exit(1);
        }
        System.out.println("PASS: both renderers point their models along the intended axis");
    }

    /** The bolt aims its +Z forward axis straight down the flight path. */
    private static void checkBolt() {
        float[][] headings = {
                {0, 0, 1}, {1, 0, 0}, {-1, 0, 0}, {0, 0, -1},
                {0, 1, 0}, {0, -1, 0}, {0.7f, 0.4f, -0.6f}, {-0.3f, -0.8f, 0.5f},
        };
        for (float[] heading : headings) {
            Vector3f h = new Vector3f(heading[0], heading[1], heading[2]).normalize();
            // Exactly what MagicBoltRenderer.render does.
            float yaw = (float) Math.toDegrees(Math.atan2(h.x, h.z));
            float pitch = (float) Math.toDegrees(Math.asin(-h.y));
            Matrix3f rotation = new Matrix3f().rotationY((float) Math.toRadians(yaw));
            rotation.mul(new Matrix3f().rotationX((float) Math.toRadians(pitch)));
            Vector3f forward = rotation.transform(new Vector3f(0.0f, 0.0f, 1.0f));
            report("bolt", h, forward, 0.001f);
        }
    }

    /**
     * The summon's facing. Minecraft entity models look down -Z, so the renderer turns them by
     * {@code 180 - yaw}; the check confirms that puts the model's -Z axis along the yaw direction.
     */
    private static void checkSummon() {
        float[] yaws = {0.0f, 90.0f, 180.0f, -90.0f, 45.0f, -135.0f};
        for (float yaw : yaws) {
            Matrix3f rotation = new Matrix3f().rotationY((float) Math.toRadians(180.0f - yaw));
            Vector3f modelForward = rotation.transform(new Vector3f(0.0f, 0.0f, -1.0f));
            report("summon", yawFacing(yaw), modelForward, 0.001f);
        }
    }

    /**
     * The unit vector a Minecraft yaw points at.
     *
     * <p>Yaw 0 is +Z (south) and grows anticlockwise seen from above, so yaw 90 is -X (west) — not
     * +X. Getting this backwards is easy because the usual atan2 form points the other way, and it
     * is exactly the kind of sign error this audit exists to catch.</p>
     */
    private static Vector3f yawFacing(float yaw) {
        double radians = Math.toRadians(yaw);
        return new Vector3f((float) -Math.sin(radians), 0.0f, (float) Math.cos(radians));
    }

    private static void report(String label, Vector3f wanted, Vector3f got, float tolerance) {
        boolean ok = wanted.distance(got) <= tolerance;
        if (!ok) {
            failures++;
        }
        System.out.printf((ok ? "PASS " : "FAIL ") + "%s wanted %s got %s%n", label, fmt(wanted), fmt(got));
    }

    private static String fmt(Vector3f v) {
        return String.format("(%.3f,%.3f,%.3f)", v.x, v.y, v.z);
    }
}
