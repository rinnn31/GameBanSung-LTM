using UnityEngine;

namespace GunGunAZ.Shared.Terrain {
    /// <summary>
    /// Mask địa hình dạng pixel (true = đất). Gốc (0,0) ở góc dưới-trái như Texture2D.
    /// Pure C#, dùng chung cho server và client. Mọi thao tác thay đổi địa hình chỉ dùng số nguyên
    /// để server và client cho cùng kết quả (DOC mục 8).
    /// </summary>
    public class TerrainMask {
        /// <summary>Ngưỡng alpha để coi một pixel là đất: alpha &gt; 0 (DOC mục 8).</summary>
        public const byte DefaultAlphaThreshold = 1;

        public int Width { get; private set; }
        public int Height { get; private set; }

        /// <summary>Số pixel PNG trên 1 đơn vị thế giới, dùng cho WorldToPixel/PixelToWorld.</summary>
        public float PixelsPerUnit { get; private set; }

        /// <summary>Số pixel đặc hiện tại. Cập nhật mỗi lần SetSolid/CarveCircle.</summary>
        public int SolidCount { get; private set; }

        private readonly bool[] _solid;

        public TerrainMask(int width, int height, float pixelsPerUnit = 100f) {
            if (width < 0 || height < 0) {
                throw new System.ArgumentOutOfRangeException(nameof(width), "Kích thước mask phải >= 0.");
            }
            if (pixelsPerUnit <= 0f) {
                throw new System.ArgumentOutOfRangeException(nameof(pixelsPerUnit), "PixelsPerUnit phải > 0.");
            }

            Width = width;
            Height = height;
            PixelsPerUnit = pixelsPerUnit;
            _solid = new bool[width * height];
            SolidCount = 0;
        }

        /// <summary>
        /// Tạo mask từ mảng alpha (Width*Height phần tử, theo hàng, hàng 0 ở dưới cùng).
        /// Pixel có alpha &gt;= alphaThreshold là đất.
        /// </summary>
        public static TerrainMask FromAlpha(byte[] alpha, int width, int height,
            float pixelsPerUnit = 100f, byte alphaThreshold = DefaultAlphaThreshold) {
            if (alpha == null) throw new System.ArgumentNullException(nameof(alpha));
            if (alpha.Length < width * height) {
                throw new System.ArgumentException("Mảng alpha nhỏ hơn width*height.", nameof(alpha));
            }

            TerrainMask mask = new TerrainMask(width, height, pixelsPerUnit);
            int count = 0;
            for (int i = 0; i < width * height; i++) {
                bool solid = alpha[i] >= alphaThreshold;
                mask._solid[i] = solid;
                if (solid) count++;
            }
            mask.SolidCount = count;

            return mask;
        }

        /// <summary>Ngoài biên trả false.</summary>
        public bool IsSolid(int x, int y) {
            if (x < 0 || x >= Width || y < 0 || y >= Height) return false;

            return _solid[y * Width + x];
        }

        public void SetSolid(int x, int y, bool solid) {
            if (x < 0 || x >= Width || y < 0 || y >= Height) return;

            int i = y * Width + x;
            if (_solid[i] == solid) return;

            _solid[i] = solid;
            SolidCount += solid ? 1 : -1;
        }

        /// <summary>
        /// Xóa mọi pixel (x, y) thỏa (x-cx)² + (y-cy)² &lt;= r², kẹp trong biên. Chỉ dùng số nguyên nên tất định.
        /// Trả về vùng bị ảnh hưởng (hình vuông bao quanh vòng tròn, đã kẹp trong biên);
        /// RectInt rỗng (width/height = 0) nếu vòng tròn nằm ngoài map hoặc r &lt; 0.
        /// </summary>
        public RectInt CarveCircle(int cx, int cy, int r) {
            if (r < 0) return new RectInt(0, 0, 0, 0);

            // Dùng long để không tràn số khi tâm nằm rất xa map.
            long minXl = (long)cx - r, maxXl = (long)cx + r;
            long minYl = (long)cy - r, maxYl = (long)cy + r;
            if (maxXl < 0 || maxYl < 0 || minXl >= Width || minYl >= Height) {
                return new RectInt(0, 0, 0, 0);
            }

            int minX = (int)System.Math.Max(0L, minXl);
            int maxX = (int)System.Math.Min(Width - 1L, maxXl);
            int minY = (int)System.Math.Max(0L, minYl);
            int maxY = (int)System.Math.Min(Height - 1L, maxYl);

            long r2 = (long)r * r;
            int removed = 0;
            for (int y = minY; y <= maxY; y++) {
                long dy = (long)y - cy;
                long dy2 = dy * dy;
                int row = y * Width;
                for (int x = minX; x <= maxX; x++) {
                    long dx = (long)x - cx;
                    if (dx * dx + dy2 > r2) continue;

                    int i = row + x;
                    if (!_solid[i]) continue;

                    _solid[i] = false;
                    removed++;
                }
            }
            SolidCount -= removed;

            return new RectInt(minX, minY, maxX - minX + 1, maxY - minY + 1);
        }

        /// <summary>Đổi tọa độ thế giới → pixel: RoundToInt(world * PixelsPerUnit). Chỉ server gọi để tính tâm nổ.</summary>
        public Vector2Int WorldToPixel(Vector2 world) {
            return new Vector2Int(
                Mathf.RoundToInt(world.x * PixelsPerUnit),
                Mathf.RoundToInt(world.y * PixelsPerUnit));
        }

        /// <summary>Đổi đơn vị thế giới → số pixel (bán kính nổ...): RoundToInt(units * PixelsPerUnit).</summary>
        public int WorldToPixel(float units) {
            return Mathf.RoundToInt(units * PixelsPerUnit);
        }

        /// <summary>Tọa độ thế giới của góc dưới-trái pixel (x, y).</summary>
        public Vector2 PixelToWorld(int x, int y) {
            return new Vector2(x / PixelsPerUnit, y / PixelsPerUnit);
        }

        /// <summary>Chiều rộng map theo đơn vị thế giới.</summary>
        public float WorldWidth => Width / PixelsPerUnit;

        /// <summary>Chiều cao map theo đơn vị thế giới.</summary>
        public float WorldHeight => Height / PixelsPerUnit;
    }
}
