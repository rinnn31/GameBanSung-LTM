using System.Collections.Generic;
using UnityEngine;

namespace GunGunAZ.GameCore.Data {
    public readonly struct Land {
        public readonly float MinX;
        public readonly float MaxX;
        public readonly float Y;
        public readonly int Row;
        public readonly int StartCol;
        public readonly int EndCol;

        public float Width => MaxX - MinX;
        public float CenterX => (MinX + MaxX) * 0.5f;

        public Land(float minX, float maxX, float y, int row, int startCol, int endCol) {
            MinX = minX;
            MaxX = maxX;
            Y = y;
            Row = row;
            StartCol = startCol;
            EndCol = endCol;
        }
    }

    public class WalkMask {
        public int Width { get; private set; }
        public int Height { get; private set; }
        public float HalfWidth => (Width * 0.5f) / GameConfig.PixelsPerUnit;
        public float HalfHeight => (Height * 0.5f) / GameConfig.PixelsPerUnit;

        public IReadOnlyList<Land> Lands => _lands;

        private bool[] _masks;
        private List<Land> _lands;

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

            mask.BuildLands();
            return mask;
        }

        private void BuildLands() {
            _lands = new List<Land>();
            float ppu = GameConfig.PixelsPerUnit;
            float halfW = Width * 0.5f;
            float halfH = Height * 0.5f;

            for (int y = 0; y < Height; y++) {
                int rowOffset = y * Width;
                int x = 0;

                while (x < Width) {
                    if (!_masks[rowOffset + x]) {
                        x++;
                        continue;
                    }

                    int startCol = x;
                    while (x < Width && _masks[rowOffset + x]) {
                        x++;
                    }
                    int endCol = x - 1;

                    float minX = (startCol - halfW) / ppu;
                    float maxX = (endCol + 1 - halfW) / ppu;
                    float surfaceY = (y + 1 - halfH) / ppu;

                    _lands.Add(new Land(minX, maxX, surfaceY, y, startCol, endCol));
                }
            }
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