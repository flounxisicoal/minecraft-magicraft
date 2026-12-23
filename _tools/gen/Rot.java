import org.joml.Matrix3f;
import org.joml.Vector3f;

public class Rot {
    static Vector3f aim(float hx, float hy, float hz, boolean negateYaw) {
        Vector3f h = new Vector3f(hx, hy, hz).normalize();
        float yaw = (float) Math.toDegrees(Math.atan2(h.x, h.z));
        float pitch = (float) Math.toDegrees(Math.asin(-h.y / Math.max(1e-4f, h.length())));
        Matrix3f m = new Matrix3f().identity();
        Matrix3f y = new Matrix3f().rotationY((float) Math.toRadians(negateYaw ? -yaw : yaw));
        Matrix3f x = new Matrix3f().rotationX((float) Math.toRadians(pitch));
        m.mul(y).mul(x);
        return m.transform(new Vector3f(0, 0, 1));
    }

    public static void main(String[] a) {
        float[][] cases = {{0,0,1},{1,0,0},{-1,0,0},{0,1,0},{0,-1,0},{0.7f,0.4f,-0.6f}};
        for (float[] c : cases) {
            System.out.printf("h=(%.1f,%.1f,%.1f)  current=%s  fixed=%s%n",
                c[0], c[1], c[2], aim(c[0],c[1],c[2],true), aim(c[0],c[1],c[2],false));
        }
    }
}
