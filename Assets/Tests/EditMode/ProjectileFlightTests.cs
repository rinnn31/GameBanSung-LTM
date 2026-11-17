using System.Collections.Generic;
using GunGunAZ.Shared.Simulation;
using GunGunAZ.Shared.Terrain;
using NUnit.Framework;
using UnityEngine;

namespace GunGunAZ.Tests {
    /// <summary>Test va chạm đạn (B3, phần ProjectileSim). Map 100 pixel = 1 đơn vị.</summary>
    public class ProjectileFlightTests {
        private static readonly FlightSettings S = FlightSettings.Default;

        private static TerrainMask Map(int w = 3000, int h = 1000) => new TerrainMask(w, h, 100f);

        private static void FillRect(TerrainMask t, int x0, int y0, int x1, int y1) {
            for (int y = y0; y < y1; y++)
                for (int x = x0; x < x1; x++)
                    t.SetSolid(x, y, true);
        }

        private struct Result {
            public FlightStatus Status;
            public Vector2 Pos;
            public int HitSlot;
            public int Steps;
        }

        private static Result Fly(Vector2 pos, Vector2 vel, TerrainMask t, List<HitTarget> players = null,
            int owner = 0, float wind = 0f, FlightSettings? settings = null) {
            FlightSettings s = settings ?? S;
            float age = 0f;
            for (int i = 1; i <= 100000; i++) {
                FlightStatus st = ProjectileFlight.Step(ref pos, ref vel, ref age, wind, owner, t, players, s, out int slot);
                if (st != FlightStatus.Flying) return new Result { Status = st, Pos = pos, HitSlot = slot, Steps = i };
            }
            Assert.Fail("Đạn bay mãi không dừng");
            return default;
        }

        [Test]
        public void ShootIntoWall_HitsAtWallSurface() {
            TerrainMask t = Map();
            FillRect(t, 1500, 0, 1600, 1000);             // tường x = 15..16

            Result r = Fly(new Vector2(5f, 5f), new Vector2(25f, 0f), t);

            Assert.AreEqual(FlightStatus.Hit, r.Status);
            Assert.AreEqual(-1, r.HitSlot, "Chạm đất, không chạm người");
            Assert.AreEqual(15f, r.Pos.x, 0.011f, "Điểm chạm ở mặt tường");
        }

        [Test]
        public void ThinWall_IsNotTunneled_AtHighSpeed() {
            TerrainMask t = Map();
            FillRect(t, 1500, 0, 1502, 1000);             // tường mỏng 2px

            Result r = Fly(new Vector2(5f, 5f), new Vector2(200f, 0f), t);

            Assert.AreEqual(FlightStatus.Hit, r.Status);
            Assert.AreEqual(15f, r.Pos.x, 0.011f);
        }

        [Test]
        public void ShootOffSideOfMap_IsOutOfMap() {
            TerrainMask t = Map();

            Result r = Fly(new Vector2(25f, 5f), new Vector2(25f, 5f), t);

            Assert.AreEqual(FlightStatus.OutOfMap, r.Status);
            Assert.GreaterOrEqual(r.Pos.x, t.WorldWidth - 0.01f);
        }

        [Test]
        public void FallThroughBottomHole_IsOutOfMap() {
            TerrainMask t = Map();

            Result r = Fly(new Vector2(10f, 5f), Vector2.zero, t);

            Assert.AreEqual(FlightStatus.OutOfMap, r.Status);
            Assert.AreEqual(0f, r.Pos.y, 0.011f);
        }

        [Test]
        public void FlyingAboveTopOfMap_KeepsFlying_ThenComesBack() {
            TerrainMask t = Map(h: 300);                  // đỉnh map y = 3
            FillRect(t, 0, 0, 3000, 100);                  // mặt đất y = 1

            Result r = Fly(new Vector2(5f, 1.5f), new Vector2(5f, 20f), t);

            Assert.AreEqual(FlightStatus.Hit, r.Status, "Bay vượt đỉnh map rồi rơi lại xuống đất");
            Assert.AreEqual(1f, r.Pos.y, 0.011f);
        }

        [Test]
        public void HitsOtherPlayerHitbox() {
            TerrainMask t = Map();
            var players = new List<HitTarget> { new HitTarget(0, new Vector2(5f, 5f)), new HitTarget(2, new Vector2(12f, 5f)) };

            Result r = Fly(new Vector2(5.6f, 5.4f), new Vector2(25f, 0f), t, players, owner: 0, settings: NoGravity());

            Assert.AreEqual(FlightStatus.Hit, r.Status);
            Assert.AreEqual(2, r.HitSlot);
            Assert.AreEqual(11.5f, r.Pos.x, 0.011f, "Chạm mép hitbox (tâm 12, bán kính 0.5)");
        }

        [Test]
        public void DoesNotHitShooter_DuringGracePeriod() {
            TerrainMask t = Map();
            var players = new List<HitTarget> { new HitTarget(1, new Vector2(10f, 5f)) };

            // Đạn xuất phát ngay trong hitbox người bắn, bay ra ngoài.
            Result r = Fly(new Vector2(10f, 5.4f), new Vector2(10f, 0f), t, players, owner: 1, settings: NoGravity());

            Assert.AreNotEqual(1, r.HitSlot, "Không tự trúng mình lúc vừa bắn");
            Assert.AreEqual(FlightStatus.OutOfMap, r.Status);
        }

        [Test]
        public void CanHitShooter_AfterGracePeriod() {
            TerrainMask t = Map();
            var players = new List<HitTarget> { new HitTarget(1, new Vector2(10f, 5f)) };

            // Bắn thẳng lên, rơi lại trúng chính mình.
            Result r = Fly(new Vector2(10f, 6f), new Vector2(0f, 15f), t, players, owner: 1);

            Assert.AreEqual(FlightStatus.Hit, r.Status);
            Assert.AreEqual(1, r.HitSlot);
        }

        [Test]
        public void TooLongFlight_IsExpired() {
            TerrainMask t = Map();
            FlightSettings s = NoGravity();
            s.MaxLifetimeSeconds = 0.5f;

            Result r = Fly(new Vector2(5f, 5f), new Vector2(0f, 1f), t, settings: s);

            Assert.AreEqual(FlightStatus.Expired, r.Status);
            Assert.AreEqual(25, r.Steps, "0.5s / 0.02s = 25 bước");
        }

        [Test]
        public void Wind_ChangesWhereItLands() {
            TerrainMask t = Map();
            FillRect(t, 0, 0, 3000, 100);

            Result calm = Fly(new Vector2(10f, 1.5f), new Vector2(5f, 10f), t);
            Result windy = Fly(new Vector2(10f, 1.5f), new Vector2(5f, 10f), t, wind: 4f);

            Assert.Greater(windy.Pos.x, calm.Pos.x);
        }

        [Test]
        public void SameInput_TwoRuns_GiveIdenticalResult() {
            TerrainMask t = Map();
            FillRect(t, 0, 0, 3000, 120);
            FillRect(t, 1800, 120, 1900, 500);
            var players = new List<HitTarget> { new HitTarget(0, new Vector2(4f, 1.2f)), new HitTarget(3, new Vector2(16f, 1.2f)) };

            Result a = Fly(new Vector2(4.5f, 1.8f), new Vector2(14f, 9f), t, players, 0, -2.5f);
            Result b = Fly(new Vector2(4.5f, 1.8f), new Vector2(14f, 9f), t, players, 0, -2.5f);

            Assert.AreEqual(a.Status, b.Status);
            Assert.AreEqual(a.HitSlot, b.HitSlot);
            Assert.AreEqual(a.Steps, b.Steps);
            Assert.AreEqual(a.Pos.x, b.Pos.x);
            Assert.AreEqual(a.Pos.y, b.Pos.y);
        }

        private static FlightSettings NoGravity() {
            FlightSettings s = S;
            s.Gravity = 0f;
            return s;
        }
    }
}
