using System.Collections.Generic;
using GunGunAZ.Shared.Simulation;
using NUnit.Framework;
using UnityEngine;

namespace GunGunAZ.Tests {
    /// <summary>Test luật item (B4) và toán Hoán đổi / Mưa bom (B6, B7).</summary>
    public class ItemSystemTests {
        // ---------- Hồi chiêu ----------

        [Test]
        public void Cooldown_UsedAtTurnK_UsableAgainAtTurnKPlusN() {
            byte[] cd = new byte[3];
            const int slot = 1, n = 3;

            Assert.AreEqual(ItemUseCheck.Ok, ItemRules.CanUse(cd, slot, false));
            ItemRules.StartCooldown(cd, slot, n);                // dùng ở lượt k
            Assert.AreEqual(n, cd[slot], "Dùng xong: CooldownLeft = CooldownTurns");

            for (int turn = 1; turn < n; turn++) {               // lượt k+1 .. k+N-1
                ItemRules.TickCooldowns(cd);
                Assert.AreEqual(ItemUseCheck.OnCooldown, ItemRules.CanUse(cd, slot, false), $"Lượt k+{turn}");
            }

            ItemRules.TickCooldowns(cd);                         // lượt k+N
            Assert.AreEqual(ItemUseCheck.Ok, ItemRules.CanUse(cd, slot, false));
        }

        [Test]
        public void Cooldown_NeverGoesBelowZero_AndOtherSlotsUnaffected() {
            byte[] cd = { 0, 2, 0 };

            ItemRules.TickCooldowns(cd);
            ItemRules.TickCooldowns(cd);
            ItemRules.TickCooldowns(cd);

            CollectionAssert.AreEqual(new byte[] { 0, 0, 0 }, cd);
        }

        [Test]
        public void OnlyOneItemPerTurn() {
            byte[] cd = new byte[3];

            Assert.AreEqual(ItemUseCheck.AlreadyUsedThisTurn, ItemRules.CanUse(cd, 2, itemUsedThisTurn: true));
        }

        [Test]
        public void InvalidSlot_IsRejected() {
            byte[] cd = new byte[3];

            Assert.AreEqual(ItemUseCheck.InvalidSlot, ItemRules.CanUse(cd, -1, false));
            Assert.AreEqual(ItemUseCheck.InvalidSlot, ItemRules.CanUse(cd, 3, false));
            Assert.AreEqual(ItemUseCheck.InvalidSlot, ItemRules.CanUse(null, 0, false));
        }

        [Test]
        public void StartCooldown_ClampsToByteRange() {
            byte[] cd = new byte[2];

            ItemRules.StartCooldown(cd, 0, 999);
            ItemRules.StartCooldown(cd, 1, -5);

            Assert.AreEqual(255, cd[0]);
            Assert.AreEqual(0, cd[1]);
        }

        // ---------- Hồi máu ----------

        [Test]
        public void Heal_AddsAmount_ButNotAboveMax() {
            Assert.AreEqual(80, ItemRules.ApplyHeal(50, 30, 100));
            Assert.AreEqual(100, ItemRules.ApplyHeal(85, 30, 100));
        }

        [Test]
        public void Heal_WhenFullHp_IsRejected() {
            Assert.IsFalse(ItemRules.CanHeal(100, 100));
            Assert.IsTrue(ItemRules.CanHeal(99, 100));
        }

        // ---------- Hoán đổi ----------

        private const float CenterY = 0.4f;

        [Test]
        public void Swap_PicksNearestOtherPlayerInRadius() {
            var alive = new List<HitTarget> {
                new HitTarget(0, new Vector2(10f, 1f)),   // người bắn
                new HitTarget(1, new Vector2(12f, 1f)),
                new HitTarget(2, new Vector2(11f, 1f)),
            };

            int target = ItemEffectMath.FindSwapTarget(new Vector2(10.9f, 1.4f), alive, 0, 3f, CenterY);

            Assert.AreEqual(2, target);
        }

        [Test]
        public void Swap_NeverPicksShooter_EvenIfClosest() {
            var alive = new List<HitTarget> {
                new HitTarget(0, new Vector2(10f, 1f)),
                new HitTarget(3, new Vector2(12f, 1f)),
            };

            Assert.AreEqual(3, ItemEffectMath.FindSwapTarget(new Vector2(10f, 1.4f), alive, 0, 3f, CenterY));
        }

        [Test]
        public void Swap_NobodyInRadius_ReturnsMinusOne() {
            var alive = new List<HitTarget> {
                new HitTarget(0, new Vector2(10f, 1f)),
                new HitTarget(1, new Vector2(20f, 1f)),
            };

            Assert.AreEqual(-1, ItemEffectMath.FindSwapTarget(new Vector2(10f, 1.4f), alive, 0, 3f, CenterY));
        }

        [Test]
        public void Swap_DeadPlayersNotInList_AreNotPicked() {
            // Người chết không có trong danh sách alivePlayers (resolver lọc trước).
            var alive = new List<HitTarget> { new HitTarget(0, new Vector2(10f, 1f)) };

            Assert.AreEqual(-1, ItemEffectMath.FindSwapTarget(new Vector2(11f, 1.4f), alive, 0, 3f, CenterY));
        }

        [Test]
        public void Swap_EqualDistance_PicksFirstInList() {
            var alive = new List<HitTarget> {
                new HitTarget(1, new Vector2(9f, 1f)),
                new HitTarget(2, new Vector2(11f, 1f)),
            };

            Assert.AreEqual(1, ItemEffectMath.FindSwapTarget(new Vector2(10f, 1.4f), alive, 0, 3f, CenterY));
        }

        // ---------- Mưa bom ----------

        [Test]
        public void BombRain_PlansPositionsAndTimesPerDoc() {
            List<BombDrop> drops = ItemEffectMath.PlanBombRain(new Vector2(10f, 2f), count: 5, spread: 1f,
                dropHeight: 8f, mapTopY: 50f, interval: 0.3f, dt: 0.02f);

            Assert.AreEqual(5, drops.Count);
            float[] xs = { 8f, 9f, 10f, 11f, 12f };
            for (int i = 0; i < 5; i++) {
                Assert.AreEqual(i, drops[i].Index);
                Assert.AreEqual(xs[i], drops[i].Origin.x, 1e-5f);
                Assert.AreEqual(10f, drops[i].Origin.y, 1e-5f);
                Assert.AreEqual(i * 15, drops[i].SpawnTick, "0.3s = 15 tick");
            }
        }

        [Test]
        public void BombRain_HeightClampedToMapTop() {
            List<BombDrop> drops = ItemEffectMath.PlanBombRain(new Vector2(10f, 7f), 3, 1f, 8f, mapTopY: 9.41f,
                interval: 0.3f, dt: 0.02f);

            foreach (BombDrop d in drops) Assert.AreEqual(9.41f, d.Origin.y, 1e-5f);
        }

        [Test]
        public void BombRain_EvenCount_IsSymmetric() {
            List<BombDrop> drops = ItemEffectMath.PlanBombRain(new Vector2(0f, 0f), 4, 2f, 1f, 100f, 0.1f, 0.02f);

            Assert.AreEqual(-3f, drops[0].Origin.x, 1e-5f);
            Assert.AreEqual(-1f, drops[1].Origin.x, 1e-5f);
            Assert.AreEqual(1f, drops[2].Origin.x, 1e-5f);
            Assert.AreEqual(3f, drops[3].Origin.x, 1e-5f);
        }

        [Test]
        public void BombRain_ZeroCount_IsEmpty() {
            Assert.AreEqual(0, ItemEffectMath.PlanBombRain(Vector2.zero, 0, 1f, 1f, 10f, 0.3f, 0.02f).Count);
        }
    }
}
