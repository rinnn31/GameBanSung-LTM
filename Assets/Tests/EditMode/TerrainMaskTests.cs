using GunGunAZ.Shared.Terrain;
using NUnit.Framework;
using UnityEngine;

namespace GunGunAZ.Tests {
    public class TerrainMaskTests {
        // Mask đặc toàn bộ kích thước w x h.
        private static TerrainMask Full(int w, int h, float ppu = 100f) {
            byte[] alpha = new byte[w * h];
            for (int i = 0; i < alpha.Length; i++) alpha[i] = 255;
            return TerrainMask.FromAlpha(alpha, w, h, ppu);
        }

        // Đếm số pixel nguyên trong vòng tròn bán kính r (tâm nằm trong map, không chạm biên).
        private static int PixelsInCircle(int r) {
            int n = 0;
            for (int dy = -r; dy <= r; dy++)
                for (int dx = -r; dx <= r; dx++)
                    if (dx * dx + dy * dy <= r * r) n++;
            return n;
        }

        [Test]
        public void IsSolid_ReadsAlphaWithThreshold_AndOutsideIsFalse() {
            // Hàng 0 (dưới): đặc, trống. Hàng 1 (trên): alpha 1 (đặc vì > 0), alpha 0 (trống).
            byte[] alpha = { 255, 0, 1, 0 };
            TerrainMask mask = TerrainMask.FromAlpha(alpha, 2, 2);

            Assert.IsTrue(mask.IsSolid(0, 0));
            Assert.IsFalse(mask.IsSolid(1, 0));
            Assert.IsTrue(mask.IsSolid(0, 1));
            Assert.IsFalse(mask.IsSolid(1, 1));
            Assert.AreEqual(2, mask.SolidCount);

            Assert.IsFalse(mask.IsSolid(-1, 0));
            Assert.IsFalse(mask.IsSolid(0, -1));
            Assert.IsFalse(mask.IsSolid(2, 0));
            Assert.IsFalse(mask.IsSolid(0, 2));
        }

        [Test]
        public void SetSolid_UpdatesSolidCount_AndIgnoresOutOfBounds() {
            TerrainMask mask = new TerrainMask(4, 4);
            Assert.AreEqual(0, mask.SolidCount);

            mask.SetSolid(1, 1, true);
            mask.SetSolid(1, 1, true); // đặt lại cùng giá trị không đếm 2 lần
            Assert.AreEqual(1, mask.SolidCount);

            mask.SetSolid(1, 1, false);
            Assert.AreEqual(0, mask.SolidCount);

            mask.SetSolid(10, 10, true);
            Assert.AreEqual(0, mask.SolidCount);
        }

        [Test]
        public void CarveCircle_RemovesExactlyPixelsInRadius() {
            TerrainMask mask = Full(64, 64);
            int before = mask.SolidCount;
            const int cx = 32, cy = 32, r = 10;

            RectInt dirty = mask.CarveCircle(cx, cy, r);

            Assert.AreEqual(before - PixelsInCircle(r), mask.SolidCount);
            Assert.AreEqual(new RectInt(cx - r, cy - r, 2 * r + 1, 2 * r + 1), dirty);

            for (int y = 0; y < 64; y++) {
                for (int x = 0; x < 64; x++) {
                    int dx = x - cx, dy = y - cy;
                    bool inside = dx * dx + dy * dy <= r * r;
                    Assert.AreEqual(!inside, mask.IsSolid(x, y), $"Pixel ({x},{y})");
                }
            }
        }

        [Test]
        public void CarveCircle_RadiusZero_RemovesOnlyCenter() {
            TerrainMask mask = Full(8, 8);
            mask.CarveCircle(3, 4, 0);

            Assert.AreEqual(63, mask.SolidCount);
            Assert.IsFalse(mask.IsSolid(3, 4));
            Assert.IsTrue(mask.IsSolid(4, 4));
        }

        [Test]
        public void CarveCircle_SameParamsTwice_IsDeterministic() {
            TerrainMask a = Full(100, 80);
            TerrainMask b = Full(100, 80);
            int[,] carves = { { 20, 30, 7 }, { 25, 33, 9 }, { 90, 5, 12 }, { 50, 79, 4 } };

            for (int i = 0; i < carves.GetLength(0); i++) {
                RectInt ra = a.CarveCircle(carves[i, 0], carves[i, 1], carves[i, 2]);
                RectInt rb = b.CarveCircle(carves[i, 0], carves[i, 1], carves[i, 2]);
                Assert.AreEqual(ra, rb);
            }

            Assert.AreEqual(a.SolidCount, b.SolidCount);
            for (int y = 0; y < 80; y++)
                for (int x = 0; x < 100; x++)
                    Assert.AreEqual(a.IsSolid(x, y), b.IsSolid(x, y), $"Pixel ({x},{y})");
        }

        [Test]
        public void CarveCircle_SamePlaceAgain_RemovesNothingMore() {
            TerrainMask mask = Full(40, 40);
            mask.CarveCircle(20, 20, 6);
            int after = mask.SolidCount;

            mask.CarveCircle(20, 20, 6);

            Assert.AreEqual(after, mask.SolidCount);
        }

        [Test]
        public void CarveCircle_NearEdges_ClampsWithoutError() {
            TerrainMask mask = Full(30, 20);

            RectInt corner = mask.CarveCircle(0, 0, 5);
            Assert.AreEqual(new RectInt(0, 0, 6, 6), corner);

            RectInt topRight = mask.CarveCircle(29, 19, 5);
            Assert.AreEqual(new RectInt(24, 14, 6, 6), topRight);

            // Tâm nằm ngoài map nhưng vòng tròn cắt vào map.
            RectInt partial = mask.CarveCircle(-3, 10, 5);
            Assert.AreEqual(new RectInt(0, 5, 3, 11), partial);
            Assert.IsFalse(mask.IsSolid(0, 10));
            Assert.IsTrue(mask.IsSolid(3, 10));

            int expected = 0;
            for (int y = 0; y < 20; y++)
                for (int x = 0; x < 30; x++)
                    if (mask.IsSolid(x, y)) expected++;
            Assert.AreEqual(expected, mask.SolidCount);
        }

        [Test]
        public void CarveCircle_CompletelyOutside_ReturnsEmptyRectAndChangesNothing() {
            TerrainMask mask = Full(10, 10);

            RectInt dirty = mask.CarveCircle(100, 100, 5);
            Assert.AreEqual(0, dirty.width);
            Assert.AreEqual(0, dirty.height);

            RectInt negative = mask.CarveCircle(5, 5, -1);
            Assert.AreEqual(0, negative.width);

            RectInt huge = mask.CarveCircle(int.MaxValue, int.MinValue, 10);
            Assert.AreEqual(0, huge.width);

            Assert.AreEqual(100, mask.SolidCount);
        }

        [Test]
        public void WorldToPixel_RoundsWithPixelsPerUnit() {
            TerrainMask mask = new TerrainMask(10, 10, 100f);

            Assert.AreEqual(new Vector2Int(250, 120), mask.WorldToPixel(new Vector2(2.5f, 1.2f)));
            Assert.AreEqual(new Vector2Int(0, 0), mask.WorldToPixel(Vector2.zero));
            Assert.AreEqual(new Vector2Int(-50, 3), mask.WorldToPixel(new Vector2(-0.5f, 0.0349f)));
            Assert.AreEqual(250, mask.WorldToPixel(2.5f));
        }

        [Test]
        public void PixelToWorld_AndWorldSize_UsePixelsPerUnit() {
            TerrainMask mask = new TerrainMask(400, 200, 100f);

            Assert.AreEqual(new Vector2(1.5f, 0.25f), mask.PixelToWorld(150, 25));
            Assert.AreEqual(4f, mask.WorldWidth, 1e-6f);
            Assert.AreEqual(2f, mask.WorldHeight, 1e-6f);
        }
    }
}
