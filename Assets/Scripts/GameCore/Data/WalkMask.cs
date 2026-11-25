using UnityEngine;

namespace GunGunAZ.GameCore.Data {
    public class WalkMask {
        public int Width { get; private set; }
        public int Height { get; private set; }

        private bool[] _masks;

        public static WalkMask FromTexture(Texture2D texture) {
            WalkMask mask = new WalkMask();

            mask.Width = texture.width;
            mask.Height = texture.height;

            Color32[] pixels = texture.GetPixels32();
            mask._masks = new bool[pixels.Length];
            Color32 white = new Color32(255, 255, 255, 255);

            for (int i = 0; i < pixels.Length; i++) {
                mask._masks[i] = pixels[i].Equals(white);
            }

            return mask;
        }

        // Tọa độ thế giới -> chỉ số cột pixel (gốc (0,0) ở giữa ảnh)
        private int ToCol(float x) {
            return Mathf.FloorToInt(x * GameConfig.PixelsPerUnit) + Width / 2;
        }

        // Tọa độ thế giới -> chỉ số hàng pixel
        private int ToRow(float y) {
            return Mathf.FloorToInt(y * GameConfig.PixelsPerUnit) + Height / 2;
        }

        public bool IsSolidAt(float x, float y) {
            int px = ToCol(x);
            int py = ToRow(y);

            if (px >= 0 && py >= 0 && px < Width && py < Height) {
                return _masks[py * Width + px];
            }
            return false;
        }

        // Tìm mặt đứng cao nhất trong khoảng [lowerY, upperY] (tọa độ thế giới) tại cột x.
        // surfaceY trả về độ cao thế giới của MÉP TRÊN hàng pixel trắng (chỗ chân đứng).
        public bool FindSurface(float x, float lowerY, float upperY, out float surfaceY) {
            surfaceY = 0;

            if (lowerY > upperY) {
                return false;
            }

            int px = ToCol(x);
            if (px < 0 || px >= Width) {
                return false;
            }

            int rowLow = Mathf.Max(ToRow(lowerY), 0);
            int rowHigh = Mathf.Min(ToRow(upperY), Height - 1);

            for (int y = rowHigh; y >= rowLow; y--) {
                if (_masks[y * Width + px]) {
                    surfaceY = (y + 1 - Height / 2) / GameConfig.PixelsPerUnit;
                    return true;
                }
            }

            return false;
        }

        // Có mặt đứng nào nằm bên dưới vị trí pos (tọa độ thế giới) không,
        // KHÔNG tính khối đặc đang đứng lên.
        // - Đang đứng trên platform: bỏ qua platform đó, hỏi xem phía dưới nó còn gì không.
        // - Đang ở trên không: tìm mặt đứng đầu tiên phía dưới.
        public bool HasSurfaceBelow(Vector2 pos) {
            int px = ToCol(pos.x);
            if (px < 0 || px >= Width) {
                return false;
            }

            int row = Mathf.Min(ToRow(pos.y) - 1, Height - 1);

            // Bỏ qua các hàng trắng liên tiếp ngay dưới chân (chính là platform đang đứng)
            while (row >= 0 && _masks[row * Width + px]) {
                row--;
            }

            // Tìm pixel trắng tiếp theo bên dưới
            for (; row >= 0; row--) {
                if (_masks[row * Width + px]) {
                    return true;
                }
            }

            return false;
        }
    }
}