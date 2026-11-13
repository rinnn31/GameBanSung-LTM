namespace GunGunAZ.Shared.Terrain {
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
    }
}
