using GunGunAZ.Shared.Simulation;
using NUnit.Framework;
using UnityEngine;

namespace GunGunAZ.Tests {
    /// <summary>Test phần toán đạn (B3, phần ProjectileSimMath). Thông số giống DOC mục 6.7.</summary>
    public class ProjectileSimTests {
        private const float Dt = 0.02f;
        private const float Gravity = -20f;
        private const float MaxSpeed = 25f;
        private const float Muzzle = 0.6f;

        // Bay từ (origin, vel) tới khi rơi xuống dưới độ cao ban đầu. Trả vị trí lúc đó và số bước.
        private static Vector2 FlyUntilBackToStartHeight(Vector2 pos, Vector2 vel, float wind, out int steps) {
            float startY = pos.y;
            steps = 0;
            do {
                ProjectileMath.Integrate(ref pos, ref vel, wind, Gravity, Dt);
                steps++;
            } while (pos.y >= startY && steps < 100000);
            return pos;
        }

        [Test]
        public void Integrate_OneStep_FollowsFormulaOrder() {
            Vector2 pos = new Vector2(1f, 2f);
            Vector2 vel = new Vector2(3f, 4f);

            ProjectileMath.Integrate(ref pos, ref vel, 5f, Gravity, Dt);

            // vel cập nhật trước, rồi pos dùng vel mới.
            Assert.AreEqual(3f + 5f * Dt, vel.x, 1e-6f);
            Assert.AreEqual(4f + Gravity * Dt, vel.y, 1e-6f);
            Assert.AreEqual(1f + vel.x * Dt, pos.x, 1e-6f);
            Assert.AreEqual(2f + vel.y * Dt, pos.y, 1e-6f);
        }

        [Test]
        public void ShootStraightUp_NoWind_FallsBackAtSameX_InExpectedTime() {
            ProjectileMath.MakeShot(Vector2.zero, 1, 90f, 1f, MaxSpeed, Muzzle, out Vector2 origin, out Vector2 vel);

            Vector2 end = FlyUntilBackToStartHeight(origin, vel, 0f, out int steps);

            Assert.AreEqual(origin.x, end.x, 1e-3f, "Không gió thì không lệch ngang");
            // Tính tay: t = 2v/|g| = 2*25/20 = 2.5s = 125 bước.
            Assert.That(steps, Is.InRange(123, 127));
        }

        [Test]
        public void Shoot45Degrees_NoWind_RangeMatchesHandCalculation() {
            ProjectileMath.MakeShot(Vector2.zero, 1, 45f, 1f, MaxSpeed, Muzzle, out Vector2 origin, out Vector2 vel);

            Vector2 end = FlyUntilBackToStartHeight(origin, vel, 0f, out _);

            // Tính tay: tầm xa = v²/|g| = 625/20 = 31.25 (sai số do bước rời rạc 0.02s).
            Assert.AreEqual(31.25f, end.x - origin.x, 0.6f);
        }

        [Test]
        public void Wind_PushesProjectileInItsDirection() {
            ProjectileMath.MakeShot(Vector2.zero, 1, 60f, 0.8f, MaxSpeed, Muzzle, out Vector2 origin, out Vector2 vel);

            Vector2 calm = FlyUntilBackToStartHeight(origin, vel, 0f, out _);
            Vector2 right = FlyUntilBackToStartHeight(origin, vel, 5f, out _);
            Vector2 left = FlyUntilBackToStartHeight(origin, vel, -5f, out _);

            Assert.Greater(right.x, calm.x, "Gió dương thổi sang phải");
            Assert.Less(left.x, calm.x, "Gió âm thổi sang trái");
        }

        [Test]
        public void SameInput_TwoRuns_GiveIdenticalTrajectory() {
            Vector2 p1 = new Vector2(3.3f, 7.1f), v1 = new Vector2(12.7f, 9.9f);
            Vector2 p2 = p1, v2 = v1;

            for (int i = 0; i < 500; i++) {
                ProjectileMath.Integrate(ref p1, ref v1, -3.7f, Gravity, Dt);
                ProjectileMath.Integrate(ref p2, ref v2, -3.7f, Gravity, Dt);
                Assert.AreEqual(p1.x, p2.x);
                Assert.AreEqual(p1.y, p2.y);
                Assert.AreEqual(v1.x, v2.x);
                Assert.AreEqual(v1.y, v2.y);
            }
        }

        [Test]
        public void MakeShot_OriginAndVelocity_FollowAimDirection() {
            Vector2 shooter = new Vector2(10f, 5f);

            ProjectileMath.MakeShot(shooter, 1, 0f, 0.5f, MaxSpeed, Muzzle, out Vector2 origin, out Vector2 vel);
            Assert.AreEqual(10.6f, origin.x, 1e-5f);
            Assert.AreEqual(5f, origin.y, 1e-5f);
            Assert.AreEqual(12.5f, vel.x, 1e-5f);
            Assert.AreEqual(0f, vel.y, 1e-5f);

            ProjectileMath.MakeShot(shooter, 1, 90f, 1f, MaxSpeed, Muzzle, out origin, out vel);
            Assert.AreEqual(10f, origin.x, 1e-5f);
            Assert.AreEqual(5.6f, origin.y, 1e-5f);
            Assert.AreEqual(0f, vel.x, 1e-4f);
            Assert.AreEqual(25f, vel.y, 1e-4f);
        }

        [Test]
        public void MakeShot_FacingLeft_MirrorsHorizontally() {
            ProjectileMath.MakeShot(Vector2.zero, 1, 30f, 1f, MaxSpeed, Muzzle, out Vector2 oR, out Vector2 vR);
            ProjectileMath.MakeShot(Vector2.zero, -1, 30f, 1f, MaxSpeed, Muzzle, out Vector2 oL, out Vector2 vL);

            Assert.AreEqual(-oR.x, oL.x, 1e-5f);
            Assert.AreEqual(oR.y, oL.y, 1e-5f);
            Assert.AreEqual(-vR.x, vL.x, 1e-5f);
            Assert.AreEqual(vR.y, vL.y, 1e-5f);
        }

        [Test]
        public void MakeShot_ClampsPowerAndAngle() {
            ProjectileMath.MakeShot(Vector2.zero, 1, 0f, 2f, MaxSpeed, Muzzle, out _, out Vector2 tooStrong);
            Assert.AreEqual(MaxSpeed, tooStrong.magnitude, 1e-4f, "Power > 1 bị kẹp về 1");

            ProjectileMath.MakeShot(Vector2.zero, 1, 0f, -1f, MaxSpeed, Muzzle, out _, out Vector2 negative);
            Assert.AreEqual(0f, negative.magnitude, 1e-6f, "Power < 0 bị kẹp về 0");

            ProjectileMath.MakeShot(Vector2.zero, 1, 135f, 1f, MaxSpeed, Muzzle, out _, out Vector2 overAngle);
            Assert.AreEqual(0f, overAngle.x, 1e-4f, "Góc > 90 bị kẹp về 90");
            Assert.AreEqual(MaxSpeed, overAngle.y, 1e-4f);
        }
    }
}
