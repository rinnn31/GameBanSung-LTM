using UnityEngine;

namespace GunGunAZ.GameCore.Terrain {
    public class TerrainMask {
        public int Width { get; private set; } = 0;
        public int Height { get; private set; } = 0;

        private readonly bool[] _solid;

        public TerrainMask(int width, int height) {
            Width = width;
            Height = height;
            _solid = new bool[Width * Height];
        }

        public static TerrainMask FromAlpha(byte[] bytes, int width, int height) {
            TerrainMask mask = new TerrainMask(width, height);
            for (int i = 0; i < width * height; i++) {
                mask._solid[i] = bytes[i] >= 128;
            }

            return mask;
        }

        public bool IsSolid(int x, int y) {
            if (x < 0 || x >= Width || y < 0 || y >= Height) return false;

            return _solid[y * Width + x];
        }

        public void SetSolid(int x, int y, bool solid) {
            if (x < 0 || x >= Width || y < 0 || y >= Height) return;
            _solid[y * Width + x] = solid;
        }

        public void Remove(int x, int y, TerrainMask mask) {
            for (int i = 0; i < mask.Width; i++) {
                if (x + i < 0 || x + i >= Width) continue;
                for (int j = 0; j < mask.Height; j++) {
                    if (y + j < 0 || y + j >= Height) continue;

                    if (mask.IsSolid(i, j)) {
                        SetSolid(x + i, y + j, false);
                    }
                }
            }
        }
    }
}
