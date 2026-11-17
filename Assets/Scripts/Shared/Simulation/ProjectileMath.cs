using UnityEngine;

namespace GunGunAZ.Shared.Simulation {
    /// <summary>
    /// Toán quỹ đạo đạn thuần, nhận mọi thông số vật lý qua tham số để test độc lập.
    /// Server (ProjectileSim) và client (ProjectileView) dùng chung qua <c>ProjectileSimMath</c>
    /// nên đạn bay giống nhau (DOC mục 6.4). Không dùng Random, không dùng Time.deltaTime.
    /// </summary>
    public static class ProjectileMath {
        /// <summary>
        /// Một bước tích phân dt (Euler bán ẩn, đúng thứ tự trong DOC 6.4):
        /// vel.x += wind*dt; vel.y += gravity*dt; pos += vel*dt.
        /// gravity âm = kéo xuống, wind dương = thổi sang phải.
        /// </summary>
        public static void Integrate(ref Vector2 pos, ref Vector2 vel, float wind, float gravity, float dt) {
            vel.x += wind * dt;
            vel.y += gravity * dt;
            pos.x += vel.x * dt;
            pos.y += vel.y * dt;
        }

        /// <summary>
        /// Hướng bắn đơn vị: (facing * cos(a), sin(a)). angleDeg tương đối hướng nhìn, kẹp trong [-90, 90].
        /// facing &gt;= 0 coi là nhìn phải (+1), &lt; 0 là nhìn trái (-1).
        /// </summary>
        public static Vector2 Direction(int facing, float angleDeg) {
            float a = Mathf.Clamp(angleDeg, -90f, 90f) * Mathf.Deg2Rad;
            int f = facing < 0 ? -1 : 1;
            return new Vector2(f * Mathf.Cos(a), Mathf.Sin(a));
        }

        /// <summary>
        /// Điểm xuất phát và vận tốc đầu của phát bắn:
        /// origin = shooterPos + dir * muzzleOffset; velocity = dir * clamp01(power) * maxSpeed.
        /// </summary>
        public static void MakeShot(Vector2 shooterPos, int facing, float angleDeg, float power,
            float maxSpeed, float muzzleOffset, out Vector2 origin, out Vector2 velocity) {
            Vector2 dir = Direction(facing, angleDeg);
            origin = shooterPos + dir * muzzleOffset;
            velocity = dir * (Mathf.Clamp01(power) * maxSpeed);
        }
    }
}
