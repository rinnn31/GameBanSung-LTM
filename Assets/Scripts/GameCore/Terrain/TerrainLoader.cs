using UnityEngine;

namespace GunGunAZ.GameCore.Terrain {
    public class TerrainLoader {
        public static TerrainMask LoadFromTexture(Texture2D texture) {
            int width = texture.width;
            int height = texture.height;

            byte[] data = new byte[width * height];
            for (int y = 0; y < height; y++) {
                for (int x = 0; x < width; x++) {
                    data[y * width + x] = (byte)(texture.GetPixel(x, y).a * 255);
                }
            }

            return TerrainMask.FromAlpha(data, width, height);  
        }

        public static TerrainMask LoadFromTexture(Texture2D texture, int width, int height, Vector2 texturePos) {
            byte[] data = new byte[width * height];
            for (int y = 0; y < texture.height; y++) {
                for (int x = 0; x < texture.width; x++) {
                    int rYPos = (int)texturePos.y + y;
                    int rXPos = (int)texturePos.x + x;

                    data[rYPos * width + rXPos] = (byte)(texture.GetPixel(x, y).a * 255);
                }
            }

            return TerrainMask.FromAlpha(data, width, height);
        }
    }
}
