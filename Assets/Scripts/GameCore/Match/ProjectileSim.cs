using GunGunAZ.Shared.Simulation;
using UnityEngine;

namespace GunGunAZ.GameCore.Match {
    /// <summary>
    /// Hàm tích phân đạn theo đúng chữ ký hợp đồng (TASKS.md mục 1.4). Dùng cho CẢ server và client.
    /// Phần toán nằm ở <see cref="ProjectileMath"/> (Shared/Simulation) để test độc lập.
    /// </summary>
    public static class ProjectileSimMath {
        // TODO(B): thay 4 hằng số tạm dưới đây bằng GameConfig.FixedDt / Gravity / MaxProjectileSpeed /
        // MuzzleOffset khi A đẩy Shared/GameConfig.cs (A1). Giá trị lấy từ DOC mục 6.7.
        private const float FixedDt = 0.02f;
        private const float Gravity = -20f;
        private const float MaxProjectileSpeed = 25f;
        private const float MuzzleOffset = 0.6f;

        /// <summary>Một bước FixedDt: vel.x += wind*dt; vel.y += Gravity*dt; pos += vel*dt.</summary>
        public static void Integrate(ref Vector2 pos, ref Vector2 vel, float wind) {
            ProjectileMath.Integrate(ref pos, ref vel, wind, Gravity, FixedDt);
        }

        /// <summary>
        /// Origin = vị trí người bắn + MuzzleOffset theo hướng bắn; Velocity = Power * MaxProjectileSpeed theo hướng bắn.
        /// angle tính bằng độ, tương đối hướng nhìn (facing = +1/-1).
        /// </summary>
        public static void MakeShot(Vector2 shooterPos, int facing, float angle, float power,
            out Vector2 origin, out Vector2 velocity) {
            ProjectileMath.MakeShot(shooterPos, facing, angle, power, MaxProjectileSpeed, MuzzleOffset,
                out origin, out velocity);
        }
    }
}
