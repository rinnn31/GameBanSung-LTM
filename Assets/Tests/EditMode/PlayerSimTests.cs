using GunGunAZ.Shared.Simulation;
using GunGunAZ.Shared.Terrain;
using NUnit.Framework;
using UnityEngine;

namespace GunGunAZ.Tests {
    /// <summary>Test lõi PlayerSim (B2). Map 100 pixel = 1 đơn vị.</summary>
    public class PlayerSimTests {
        private static readonly PlayerMotionSettings S = PlayerMotionSettings.Default;

        // Map rộng w px, cao h px; đất đặc từ hàng 0 tới hàng groundRows-1 (mặt đất ở y = groundRows/100).
        private static TerrainMask Flat(int w = 2000, int h = 600, int groundRows = 100) {
            TerrainMask t = new TerrainMask(w, h, 100f);
            for (int y = 0; y < groundRows; y++)
                for (int x = 0; x < w; x++)
                    t.SetSolid(x, y, true);
            return t;
        }

        private static void FillRect(TerrainMask t, int x0, int y0, int x1, int y1, bool solid) {
            for (int y = y0; y < y1; y++)
                for (int x = x0; x < x1; x++)
                    t.SetSolid(x, y, solid);
        }

        private class Body {
            public Vector2 Pos, Vel;
            public int Facing = 1;
            public float Budget;
            public int Dir;

            public MotionResult Step(TerrainMask t) =>
                PlayerMotion.Step(ref Pos, ref Vel, ref Facing, ref Budget, Dir, t, S);

            public bool Settled => PlayerMotion.IsSettled(Vel, Dir, Budget);
        }

        // Chạy tới khi đứng yên (hoặc rơi khỏi map). Trả kết quả bước cuối.
        private static MotionResult RunUntilSettled(Body b, TerrainMask t, int maxSteps = 2000) {
            for (int i = 0; i < maxSteps; i++) {
                MotionResult r = b.Step(t);
                if (r == MotionResult.FellOff) return r;
                if (b.Settled && PlayerMotion.IsGrounded(t, b.Pos)) return r;
            }
            Assert.Fail("Không ổn định sau " + maxSteps + " bước");
            return MotionResult.None;
        }

        [Test]
        public void Walk_UsesExactlyMoveBudget_ThenStops() {
            TerrainMask t = Flat();
            Body b = new Body { Pos = new Vector2(3f, 1f), Budget = 6f, Dir = 1 };

            for (int i = 0; i < 400; i++) Assert.AreEqual(MotionResult.None, b.Step(t));

            Assert.AreEqual(9f, b.Pos.x, 1e-3f, "Đi đúng 6 đơn vị");
            Assert.AreEqual(1f, b.Pos.y, 1e-3f, "Vẫn trên mặt đất");
            Assert.AreEqual(0f, b.Budget, 1e-6f);
            Assert.IsTrue(b.Settled);
        }

        [Test]
        public void Walk_Speed_IsMoveSpeedPerSecond() {
            TerrainMask t = Flat();
            Body b = new Body { Pos = new Vector2(3f, 1f), Budget = 100f, Dir = 1 };

            for (int i = 0; i < 50; i++) b.Step(t); // 1 giây

            Assert.AreEqual(5f, b.Pos.x, 1e-3f);
        }

        [Test]
        public void Walk_Left_UpdatesFacing() {
            TerrainMask t = Flat();
            Body b = new Body { Pos = new Vector2(10f, 1f), Budget = 1f, Dir = -1 };

            b.Step(t);

            Assert.AreEqual(-1, b.Facing);
            Assert.Less(b.Pos.x, 10f);
        }

        [Test]
        public void Walk_ClimbsSmallStep_ButStopsAtHighWall() {
            TerrainMask t = Flat();
            FillRect(t, 500, 100, 2000, 110, true);   // bậc cao 10px (< MaxStepUp 15px) từ x=5
            FillRect(t, 800, 110, 2000, 200, true);   // vách cao 90px từ x=8

            Body b = new Body { Pos = new Vector2(4f, 1f), Budget = 6f, Dir = 1 };
            for (int i = 0; i < 400; i++) b.Step(t);

            Assert.AreEqual(1.1f, b.Pos.y, 1e-3f, "Đã leo lên bậc nhỏ");
            Assert.Less(b.Pos.x, 8f, "Không vượt được vách cao");
            Assert.Greater(b.Pos.x, 7.9f, "Đi sát tới chân vách");
        }

        [Test]
        public void CarveGroundUnderFeet_PlayerFalls_AndLandsOnLowerGround() {
            TerrainMask t = Flat(groundRows: 100);
            FillRect(t, 0, 100, 2000, 300, true);    // nền cao: mặt đất y = 3
            Body b = new Body { Pos = new Vector2(10f, 3f) };
            Assert.IsTrue(PlayerMotion.IsGrounded(t, b.Pos));

            t.CarveCircle(1000, 300, 150);           // đục hố dưới chân (tới y = 1.5)

            Assert.AreEqual(MotionResult.None, RunUntilSettled(b, t));
            Assert.Less(b.Pos.y, 3f, "Đã rơi xuống");
            Assert.IsTrue(PlayerMotion.IsGrounded(t, b.Pos), "Đáp lên đất mới");
            Assert.AreEqual(1.5f, b.Pos.y, 0.02f, "Đáp ở đáy hố");
        }

        [Test]
        public void FallThroughBottom_ReturnsFellOff() {
            TerrainMask t = Flat();
            FillRect(t, 900, 0, 1100, 100, false);   // vực xuyên đáy ở x = 9..11
            Body b = new Body { Pos = new Vector2(10f, 3f) };

            Assert.AreEqual(MotionResult.FellOff, RunUntilSettled(b, t));
        }

        [Test]
        public void WalkOffMapEdge_ReturnsFellOff() {
            TerrainMask t = Flat(w: 500);
            Body b = new Body { Pos = new Vector2(4.5f, 1f), Budget = 6f, Dir = 1 };

            MotionResult r = MotionResult.None;
            for (int i = 0; i < 400 && r == MotionResult.None; i++) r = b.Step(t);

            Assert.AreEqual(MotionResult.FellOff, r);
        }

        [Test]
        public void Knockback_PushesPlayer_ThenLandsAndStops() {
            TerrainMask t = Flat();
            Body b = new Body { Pos = new Vector2(5f, 1f), Vel = new Vector2(8f, 4f) };

            Assert.AreEqual(MotionResult.None, RunUntilSettled(b, t));

            Assert.Greater(b.Pos.x, 6f, "Bị đẩy sang phải");
            Assert.AreEqual(1f, b.Pos.y, 1e-3f, "Đáp lại mặt đất");
            Assert.AreEqual(Vector2.zero, b.Vel);
        }

        [Test]
        public void Knockback_IntoWall_StopsAtWall() {
            TerrainMask t = Flat();
            FillRect(t, 700, 100, 800, 400, true);    // tường x = 7..8
            Body b = new Body { Pos = new Vector2(6f, 1f), Vel = new Vector2(30f, 2f) };

            RunUntilSettled(b, t);

            Assert.Less(b.Pos.x, 7f, "Không xuyên tường");
        }

        [Test]
        public void FitPosition_InsideGround_IsPushedUpToSurface() {
            TerrainMask t = Flat(groundRows: 200);   // mặt đất y = 2

            Vector2 fit = PlayerMotion.FitPosition(t, new Vector2(5f, 1.2f), S);

            Assert.AreEqual(5f, fit.x);
            Assert.AreEqual(2f, fit.y, 1e-3f);
            Assert.IsTrue(PlayerMotion.IsGrounded(t, fit));
        }

        [Test]
        public void FitPosition_InAir_ReturnsSamePoint() {
            TerrainMask t = Flat();
            Vector2 p = new Vector2(5f, 3.37f);

            Assert.AreEqual(p, PlayerMotion.FitPosition(t, p, S));
        }

        [Test]
        public void FindSpawn_ReturnsTopOfGround_OrZeroIfNoGround() {
            TerrainMask t = Flat(groundRows: 100);
            FillRect(t, 300, 100, 400, 250, true);    // đồi x = 3..4 cao tới y = 2.5
            FillRect(t, 600, 0, 700, 100, false);     // cột không có đất x = 6..7

            Assert.AreEqual(1f, PlayerMotion.FindSpawn(t, 1f).y, 1e-4f);
            Assert.AreEqual(2.5f, PlayerMotion.FindSpawn(t, 3.5f).y, 1e-4f);
            Assert.AreEqual(new Vector2(6.5f, 0f), PlayerMotion.FindSpawn(t, 6.5f));
        }

        [Test]
        public void SpawnInAir_FallsAndLandsOnGround() {
            TerrainMask t = Flat();
            Body b = new Body { Pos = new Vector2(5f, 4f) };

            Assert.AreEqual(MotionResult.None, RunUntilSettled(b, t));
            Assert.AreEqual(1f, b.Pos.y, 1e-3f);
        }

        [Test]
        public void NotSettled_WhileFalling() {
            TerrainMask t = Flat();
            Body b = new Body { Pos = new Vector2(5f, 4f) };

            b.Step(t);

            Assert.IsFalse(b.Settled);
        }

        [Test]
        public void SameInput_TwoRuns_GiveIdenticalResult() {
            TerrainMask t1 = Flat(), t2 = Flat();
            t1.CarveCircle(700, 100, 60);
            t2.CarveCircle(700, 100, 60);
            Body a = new Body { Pos = new Vector2(5f, 1f), Vel = new Vector2(6f, 5f), Budget = 3f, Dir = 1 };
            Body c = new Body { Pos = a.Pos, Vel = a.Vel, Budget = a.Budget, Dir = a.Dir };

            for (int i = 0; i < 300; i++) {
                a.Step(t1);
                c.Step(t2);
                Assert.AreEqual(a.Pos.x, c.Pos.x);
                Assert.AreEqual(a.Pos.y, c.Pos.y);
                Assert.AreEqual(a.Vel.x, c.Vel.x);
                Assert.AreEqual(a.Vel.y, c.Vel.y);
            }
        }
    }
}
